using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace DarkFlare
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RuntimePanelView))]
    public partial class HudController : MonoBehaviour, IController
    {
        const float LowHealthThreshold = 0.25f;
        [SerializeField] RuntimePanelView _uiPanel;
        readonly List<IUnRegister> _eventRegistrations = new List<IUnRegister>();
        SceneSessionBinding _sessionBinding;
        LifecycleScope _scope;
        ProgressBar _healthBar;
        ProgressBar _manaBar;
        ProgressBar _cooldownBar;
        Label _goldLabel;
        Label _skillStatusLabel;
        Label _skillName;
        Label _skillDetails;
        Label _healthState;
        Label _manaState;
        VisualElement _healthCard;
        VisualElement _lowWarning;
        LocalizationService _localization;
        AccessibilityService _accessibility;
        GameInput _input;
        Tween _warningTween;
        VisualElement _pointerRoot;

        public HudSnapshot LastSnapshot { get; private set; }
        public AttributeRuntimeSnapshot RuntimeSnapshot { get; private set; }
        public int SessionBindCount => _sessionBinding?.BindCount ?? 0;
        public bool IsWarningAnimating => _warningTween.isAlive;

        public IArchitecture GetArchitecture()
        {
            return _sessionBinding.RequireArchitecture();
        }

        public void RefreshHud()
        {
            if (_healthBar == null) { return; }
            LastSnapshot = this.SendQuery(new GetHudSnapshotQuery());
            _goldLabel.text = L("hud.gold", LastSnapshot.Gold);
            RefreshDynamic();
        }

        static void DrawOrb(MeshGenerationContext context)
        {
            var bar = (ProgressBar)context.visualElement;
            Painter2D pen = context.painter2D;
            Vector2 center = bar.contentRect.center;
            float radius = Mathf.Min(bar.contentRect.width, bar.contentRect.height) * 0.5f - 5f;
            if (radius <= 0f) { return; }
            void Disc(Vector2 point, float size, Color color)
            {
                pen.BeginPath();
                pen.fillColor = color;
                pen.Arc(point, size, Angle.Degrees(0), Angle.Degrees(360));
                pen.Fill();
            }
            Disc(center, radius + 4f, new Color32(128, 107, 76, 255));
            Disc(center, radius + 3f, new Color32(40, 38, 40, 255));
            Disc(center, radius, new Color32(9, 8, 12, 255));
            if (bar.value > 0f)
            {
                float angle = Mathf.Asin(1f - 2f * bar.value) * Mathf.Rad2Deg;
                pen.BeginPath();
                pen.fillColor = bar.name == "health-bar" ? new Color32(157, 18, 27, 255) : new Color32(16, 72, 169, 255);
                pen.Arc(center, radius - 1f, Angle.Degrees(angle), Angle.Degrees(180f - angle));
                pen.ClosePath();
                pen.Fill();
            }
            Disc(center + new Vector2(-0.34f, -0.57f) * radius, radius * 0.14f, new Color(1, 1, 1, 0.48f));
        }

        void RefreshDynamic()
        {
            if (_healthBar == null) { return; }
            RuntimeSnapshot = this.SendQuery(new GetAttributeRuntimeQuery());
            AttributeRuntimeSnapshot state = RuntimeSnapshot;
            float health = state.MaxHealth > 0f ? Mathf.Clamp01(state.Health / state.MaxHealth) : 0f;
            float mana = state.MaxMana > 0f ? Mathf.Clamp01(state.Mana / state.MaxMana) : 0f;
            if (_healthBar.value != health) { _healthBar.MarkDirtyRepaint(); }
            if (_manaBar.value != mana) { _manaBar.MarkDirtyRepaint(); }
            _healthBar.value = health;
            _manaBar.value = mana;
            _healthBar.title = state.HasPlayer ? $"{state.Health:0.#} / {state.MaxHealth:0.#}" : L("hud.waiting_player");
            _manaBar.title = state.HasPlayer ? $"{state.Mana:0.#} / {state.MaxMana:0.#}" : L("hud.waiting_player");
            RefreshSkills();
            bool low = state.HasPlayer && state.Health > 0f && health <= LowHealthThreshold;
            _healthCard.EnableInClassList("hud-resource--low", low);
            _healthState.text = !state.HasPlayer ? L("hud.waiting_player") : state.Health <= 0f ? L("attributes.state.dead")
                : low ? L("hud.health.low") : string.Empty;
            _manaState.text = state.ResourceState == "recovering" ? L("hud.mana.recovery")
                : L("attributes.state." + state.ResourceState);
            bool animate = low && state.ResourceState != "paused" && state.ResourceState != "inactive"
                && _input.IsGameplayEnabled && _accessibility.Profile.AllowContinuousMotion;
            if (animate && !_warningTween.isAlive)
            {
                _warningTween = Tween.Custom(0.25f, 0.7f, 0.8f, ApplyWarning, Ease.InOutSine, -1, CycleMode.Yoyo);
            }
            else if (!animate) { StopWarning(); }
        }

        async UniTask RefreshLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(0.1), ignoreTimeScale: true,
                    cancellationToken: token).SuppressCancellationThrow();
                if (cancelled) { return; }
                RefreshDynamic();
            }
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (IsPointerInteraction(evt.target as VisualElement)) { _input?.ConsumeGameplayPointer(); }
        }

        bool BlocksGameplayPointer(Vector2 screenPosition)
        {
            IPanel panel = _pointerRoot?.panel;
            if (panel == null) { return false; }
            Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            VisualElement hit = panel.Pick(point);
            return IsPointerInteraction(hit);
        }

        void ApplyWarning(float opacity) { if (_lowWarning != null) { _lowWarning.style.opacity = opacity; } }
        void StopWarning()
        {
            if (_warningTween.isAlive) { _warningTween.Stop(); }
            ApplyWarning(0f);
        }
        void OnMotionChanged(MotionProfile profile) { RefreshDynamic(); }
        void OnInputModeChanged(GameInputMode mode) { RefreshDynamic(); }
        void OnLocaleChanged(string locale) { RefreshHud(); RefreshBindings(); }

        void RefreshBindings()
        {
            VisualElement root = _uiPanel.Root;
            ApplicationInputService input = ApplicationHost.Current.Input;
            Set("hud-inventory-binding", RebindableInputAction.PlayerToggleMenu);
            Set("hud-pause-binding", RebindableInputAction.PlayerPause);
            Set("hud-attack-binding", RebindableInputAction.PlayerAttack);
            for (int i = 0; i < 6; i++) { Set("hud-flame-binding-" + i, RebindableInputAction.PlayerSkill1 + i); }
            RefreshEntryNames();
            void Set(string name, RebindableInputAction action)
            {
                Label label = root.Q<Label>(name);
                if (label == null) { return; }
                foreach (string className in new List<string>(label.GetClasses()))
                {
                    if (className.StartsWith("input-glyph--", StringComparison.Ordinal)) { label.RemoveFromClassList(className); }
                }
                InputGlyphToken glyph = input.GetGlyphToken(action);
                bool text = glyph.UsesTextFallback || glyph.GlyphId == "keyboard.keycap";
                if (!text) { label.AddToClassList("input-glyph--" + glyph.GlyphId.Replace('.', '-')); }
                label.EnableInClassList("hud-binding--text", text);
                label.text = text ? glyph.FallbackText : string.Empty;
                label.style.width = text ? new StyleLength(StyleKeyword.Auto) : new StyleLength(28f);
            }
        }

        void Awake() { EnsureComponents(); }
        void OnEnable()
        {
            EnsureComponents();
            _sessionBinding ??= new SceneSessionBinding(this, BindSession, UnbindSession);
            _uiPanel.Reloading += OnPanelReloading;
            _uiPanel.Reloaded += OnPanelReloaded;
            _sessionBinding.Enable();
        }
        void OnPanelReloading()
        {
            _sessionBinding?.Disable();
        }

        void OnPanelReloaded()
        {
            _sessionBinding?.Enable();
        }

        void OnDisable()
        {
            _uiPanel.Reloading -= OnPanelReloading;
            _uiPanel.Reloaded -= OnPanelReloaded;
            _sessionBinding?.Disable();
        }
        void OnValidate() { EnsureComponents(); }
        void EnsureComponents()
        {
            if (_uiPanel == null) { _uiPanel = GetComponent<RuntimePanelView>(); }
            if (_uiPanel == null && gameObject.scene.IsValid()) { _uiPanel = gameObject.AddComponent<RuntimePanelView>(); }
        }

        SceneSessionBindResult BindSession(IArchitecture architecture)
        {
            if (_uiPanel == null || _uiPanel.Renderer.panelSettings == null) { return SceneSessionBindResult.Failed; }
            VisualElement root = _uiPanel.Root;
            if (root?.panel == null) { return SceneSessionBindResult.Retry; }
            _healthBar = root.Q<ProgressBar>("health-bar");
            _manaBar = root.Q<ProgressBar>("mana-bar");
            _cooldownBar = root.Q<ProgressBar>("skill-cooldown");
            _goldLabel = root.Q<Label>("gold-label");
            _skillStatusLabel = root.Q<Label>("skill-status-label");
            _skillName = root.Q<Label>("hud-skill-name");
            _skillDetails = root.Q<Label>("hud-skill-details");
            _healthState = root.Q<Label>("hud-health-state");
            _manaState = root.Q<Label>("hud-mana-state");
            _healthCard = root.Q("health-card");
            _lowWarning = root.Q("hud-low-warning");
            if (_healthBar == null || _manaBar == null || _cooldownBar == null || _goldLabel == null
                || _skillStatusLabel == null || _skillName == null || _skillDetails == null
                || _healthState == null || _manaState == null || _healthCard == null || _lowWarning == null)
            {
                ApplicationLog.Error(LogEventIds.GameplayUi, "[HudController] HUD 缺少必要元素", this);
                return SceneSessionBindResult.Failed;
            }
            ApplicationHost host = ApplicationHost.Current;
            _localization = host.Localization;
            _accessibility = host.Accessibility;
            _input = architecture.GetUtility<GameInput>();
            _input.GameplayPointerBlocked += BlocksGameplayPointer;
            _pointerRoot = root;
            _healthBar.generateVisualContent += DrawOrb;
            _manaBar.generateVisualContent += DrawOrb;
            root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            BindSkillDetails(root);
            _localization.LocaleChanged += OnLocaleChanged;
            _accessibility.ProfileChanged += OnMotionChanged;
            _input.BindingDisplayChanged += RefreshBindings;
            _input.ModeChanged += OnInputModeChanged;
            _eventRegistrations.Add(this.RegisterEvent<ActorRegisteredEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<ActorUnregisteredEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<ActorResourceChangedEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<ActorDiedEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<ActorRevivedEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<GoldChangedEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<EquipmentChangedEvent>(_ => RefreshHud()));
            _eventRegistrations.Add(this.RegisterEvent<SkillCastRejectedEvent>(_ => RefreshDynamic()));
            _eventRegistrations.Add(this.RegisterEvent<ActorAttackedEvent>(_ => RefreshDynamic()));
            _eventRegistrations.Add(this.RegisterEvent<PlayerSkillsChangedEvent>(_ => RefreshDynamic()));
            _eventRegistrations.Add(this.RegisterEvent<SkillBoardChangedEvent>(_ => RefreshDynamic()));
            _eventRegistrations.Add(this.RegisterEvent<PlayerGrowthChangedEvent>(_ => RefreshDynamic()));
            _scope = host.CurrentSession.SceneScope.CreateChild("combat-hud");
            RefreshHud();
            RefreshBindings();
            _scope.Tasks.Run("refresh-combat-state", RefreshLoopAsync, failurePolicy: LifecycleTaskFailurePolicy.Report);
            return SceneSessionBindResult.Success;
        }

        void UnbindSession()
        {
            if (_healthBar != null) { _healthBar.generateVisualContent -= DrawOrb; }
            if (_manaBar != null) { _manaBar.generateVisualContent -= DrawOrb; }
            _pointerRoot?.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            UnbindSkillDetails();
            _pointerRoot = null;
            _scope?.BeginStop();
            _scope = null;
            StopWarning();
            foreach (IUnRegister registration in _eventRegistrations) { registration.UnRegister(); }
            _eventRegistrations.Clear();
            if (_localization != null) { _localization.LocaleChanged -= OnLocaleChanged; }
            if (_accessibility != null) { _accessibility.ProfileChanged -= OnMotionChanged; }
            if (_input != null)
            {
                _input.BindingDisplayChanged -= RefreshBindings;
                _input.GameplayPointerBlocked -= BlocksGameplayPointer;
                _input.ModeChanged -= OnInputModeChanged;
            }
            _localization = null;
            _accessibility = null;
            _input = null;
            _healthBar = null;
            _manaBar = null;
            _cooldownBar = null;
            _lowWarning = null;
            LastSnapshot = default;
            RuntimeSnapshot = default;
        }
        string L(string key, params object[] args) { return _localization.GetString("ui", key, args); }
        static string N(float value) { return ItemDetailFormatter.FormatNumber(value); }
    }
}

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
            Disc(center, radius + 5f, new Color32(7, 6, 8, 255));
            Disc(center, radius + 4f, new Color32(149, 139, 121, 255));
            Disc(center, radius + 3f, new Color32(48, 46, 47, 255));
            Disc(center, radius + 1f, new Color32(173, 126, 69, 255));
            Disc(center, radius, new Color32(9, 8, 12, 255));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                Vector2 stud = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius + 3f);
                Disc(stud, 2.5f, new Color32(34, 28, 25, 255));
                Disc(stud + Vector2.down * 0.6f, 1.4f, new Color32(211, 179, 125, 255));
            }

            // 所有明暗层共用一条水平水线，空球只保留玻璃反光。
            float inner = radius - 1f;
            float level = inner * (1f - 2f * bar.value);
            bool health = bar.name == "health-bar";
            Color edge = health ? new Color32(71, 3, 13, 255) : new Color32(3, 16, 63, 255);
            Color light = health ? new Color32(243, 34, 43, 255) : new Color32(23, 126, 255, 255);
            for (int i = 0; i < 10; i++)
            {
                float t = i / 10f;
                float size = inner * (1f - t * 0.88f);
                if (level >= size) { break; }
                float angle = Mathf.Asin(Mathf.Max(-1f, level / size)) * Mathf.Rad2Deg;
                pen.BeginPath();
                pen.fillColor = Color.Lerp(edge, light, Mathf.Sqrt(t));
                pen.Arc(center + Vector2.left * (t * inner * 0.22f), size,
                    Angle.Degrees(angle), Angle.Degrees(180f - angle));
                pen.ClosePath();
                pen.Fill();
            }
            if (bar.value > 0f && bar.value < 1f)
            {
                float width = Mathf.Sqrt(inner * inner - level * level);
                pen.BeginPath();
                pen.MoveTo(center + new Vector2(-width, level));
                pen.LineTo(center + new Vector2(width, level));
                pen.strokeColor = Color.Lerp(light, Color.white, 0.48f);
                pen.lineWidth = 1.5f;
                pen.Stroke();
            }
            Vector2 shine = center + new Vector2(-0.34f, -0.54f) * radius;
            Disc(shine, radius * 0.29f, new Color(1, 1, 1, 0.09f));
            Disc(shine, radius * 0.15f, new Color(1, 1, 1, 0.35f));
            Disc(shine + Vector2.up * 2f, radius * 0.07f, new Color(1, 1, 1, 0.85f));
            Disc(center + new Vector2(-0.62f, -0.32f) * radius, 1.7f, Color.white);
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

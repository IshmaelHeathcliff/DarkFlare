using UnityEngine;
using UnityEngine.Rendering;

namespace DarkFlare
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SortingGroup))]
    public sealed class WorldSortParticipant : MonoBehaviour, IController
    {
        [SerializeField]
        WorldSortCategory _category;

        [SerializeField]
        string _stableSortId;

        [SerializeField]
        Transform _sortAnchor;

        [SerializeField]
        SortingGroup _sortingGroup;

        [SerializeField]
        bool _requiresRuntimeIdentity;

        WorldSortKey _sortKey;
        WorldSortingSystem _sortingSystem;
        ApplicationHost _host;
        [SerializeField] bool _explicitRegistration;
        WorldSortRegistration _registration;
        bool _runtimeIdentityConfigured;
        int _appliedOrder = int.MinValue;
        int _appliedLayer = int.MinValue;
        Transform _display;
        Renderer _affixLabel;
        SpriteRenderer _source;
        SpriteRenderer _projected;
        ActorAnimatorController _actorAnimation;
        bool _projectile;
        SpriteRenderer[] _occluders;
        float _opacity = 1f;
        internal Transform DisplayRoot => _display != null ? _display : transform;
        internal Renderer AffixLabel => _affixLabel;

        internal void SetAffixObstructed(bool obstructed)
        {
            if (_affixLabel != null && _affixLabel.forceRenderingOff != obstructed)
            {
                _affixLabel.forceRenderingOff = obstructed;
            }
        }

        public WorldSortCategory Category => _category;

        public string StableSortId => _stableSortId;

        public Transform SortAnchor => _sortAnchor;

        public SortingGroup SortingGroup => _sortingGroup;

        public WorldSortKey SortKey => _sortKey;
        public bool IsRegistered => _registration != null && _registration.IsActive;
        public bool ExplicitRegistration => _explicitRegistration;
        public WorldSortRegistration Registration => _registration;
        public bool HasValidAnchor
        {
            get
            {
                if (_sortingGroup == null || _sortAnchor == null) { return false; }
                Vector3 position = _sortAnchor.position;
                return float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z)
                    && System.Math.Abs((double)position.y * WorldSortingSystem.QuantizationUnitsPerWorldUnit) < int.MaxValue - 1d;
            }
        }

        public void ConfigureExplicit(WorldSortCategory category, string stableSortId, Transform anchor)
        {
            ReleaseRegistration(); _explicitRegistration = true;
            _category = category; _stableSortId = stableSortId; _sortAnchor = anchor;
            _runtimeIdentityConfigured = true; EnsureComponents();
        }

        internal void AttachRegistration(WorldSortRegistration registration) { _registration = registration; }
        public void ReleaseRegistration() { _registration?.Dispose(); _registration = null; }

        public IArchitecture GetArchitecture()
        {
            return GameArchitectureProvider.RequireCurrent();
        }

        public void ConfigureIdentity(WorldSortCategory category, string stableSortId)
        {
            ReleaseRegistration();
            _category = category;
            _stableSortId = stableSortId;
            _runtimeIdentityConfigured = true;
            if (isActiveAndEnabled) { TryRegister(); }
        }

        void Awake()
        {
            EnsureComponents();
        }

        void OnEnable()
        {
            EnsureComponents();
            if (_explicitRegistration) { return; }

            if (ApplicationHost.TryGetCurrent(out ApplicationHost host))
            {
                _host = host;
                _host.SessionRunning += OnSessionRunning;
            }

            if (_requiresRuntimeIdentity && !_runtimeIdentityConfigured)
            {
                return;
            }

            TryRegister();
        }

        void OnDisable()
        {
            SetAffixObstructed(false);
            if (_host != null)
            {
                _host.SessionRunning -= OnSessionRunning;
                _host = null;
            }

            ReleaseRegistration();
            if (_display != null) { UpdateDisplay(null); }
            _sortingSystem = null;
        }

        void OnValidate()
        {
            EnsureComponents();
        }

        internal bool RefreshSortKey()
        {
            if (!TryRefreshSortKey(out bool changed)) { throw new System.InvalidOperationException("排序锚点无效"); }
            return changed;
        }

        internal bool TryRefreshSortKey(out bool changed, IsometricProjection projection = null)
        {
            changed = false;
            Transform anchor = _sortAnchor != null ? _sortAnchor : transform;
            Vector3 position = anchor.position;
            if (projection != null || _display != null)
            {
                position += UpdateDisplay(projection);
            }
            if (_sortingGroup == null || !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)
                || System.Math.Abs((double)position.y * WorldSortingSystem.QuantizationUnitsPerWorldUnit) >= int.MaxValue - 1d) { return false; }
            var nextKey = new WorldSortKey(Mathf.RoundToInt(position.y * WorldSortingSystem.QuantizationUnitsPerWorldUnit), _category, _stableSortId);
            changed = nextKey.QuantizedY != _sortKey.QuantizedY
                || nextKey.Category != _sortKey.Category
                || !string.Equals(nextKey.StableSortId, _sortKey.StableSortId, System.StringComparison.Ordinal);
            _sortKey = nextKey;
            return true;
        }

        internal void EnableOcclusionFade()
        {
            _occluders = GetComponentsInChildren<SpriteRenderer>(true);
        }

        internal void FadeOverPlayer(WorldSortParticipant player)
        {
            if (_occluders == null || player._projected == null) { return; }
            // 用脚底以上的身体范围判定，出手帧的透明留白不应触发整面墙淡出。
            var bounds = new Bounds(player._display.TransformPoint(0f, .54f, 0f),
                Vector3.Scale(player._display.lossyScale, new Vector3(.92f, 1.46f, 1f)));
            float target = 1f;
            if (_sortKey.CompareTo(player.SortKey) > 0)
            {
                foreach (SpriteRenderer sprite in _occluders)
                {
                    if (sprite.bounds.Intersects(bounds)) { target = 0.28f; break; }
                }
            }
            if (_opacity == target) { return; }
            float next = Mathf.MoveTowards(_opacity, target, Time.deltaTime * 6f);
            foreach (SpriteRenderer sprite in _occluders)
            {
                Color color = sprite.color;
                color.a *= next / _opacity;
                sprite.color = color;
            }
            _opacity = next;
        }

        // 物理根留在逻辑平面。静态物件在装配时已投影，独立特效在播放时投影。
        Vector3 UpdateDisplay(IsometricProjection projection)
        {
            if (_display == null)
            {
                _projectile = _category == WorldSortCategory.Effect && TryGetComponent<ProjectileController>(out _);
                if (!_projectile && _category != WorldSortCategory.Player && _category != WorldSortCategory.Monster && _category != WorldSortCategory.Loot)
                {
                    return Vector3.zero;
                }
                _display = new GameObject("Projected visual").transform;
                _display.SetParent(transform, false);
                Transform visual = transform.Find("Visual");
                if (visual != null) { visual.SetParent(_display, false); }
                if (_category == WorldSortCategory.Loot)
                {
                    Transform shadow = transform.Find("Shadow");
                    if (shadow != null) { shadow.SetParent(_display, false); }
                }
                if (_category == WorldSortCategory.Monster)
                {
                    transform.Find("HealthBar")?.SetParent(_display, false);
                    Transform label = transform.Find("AffixLabel");
                    if (label != null)
                    {
                        label.SetParent(_display, false);
                        _affixLabel = label.GetComponent<Renderer>();
                    }
                }
                // 角色动画直接写在刚体根的 SpriteRenderer 上，显示层跟随当前帧。
                if (TryGetComponent(out _source))
                {
                    _actorAnimation = GetComponent<ActorAnimatorController>();
                    _projected = _display.gameObject.AddComponent<SpriteRenderer>();
                    _projected.sharedMaterial = _source.sharedMaterial;
                    _projected.sortingLayerID = _source.sortingLayerID;
                    _projected.sortingOrder = _source.sortingOrder;
                }
            }
            Vector3 origin = transform.position;
            Vector3 target = projection == null ? origin : (Vector3)projection.Project(origin);
            _display.position = target;
            if (_projectile)
            {
                _display.right = projection == null ? transform.right : (Vector3)projection.Project(transform.right);
            }
            if (_source != null)
            {
                _source.forceRenderingOff = projection != null;
                _projected.enabled = projection != null && _source.enabled;
                Sprite frame = _actorAnimation != null ? _actorAnimation.ProjectFrame(_source.sprite, projection) : null;
                _projected.sprite = frame != null ? frame : _source.sprite;
                _projected.color = _source.color;
                _projected.flipX = frame == null && _source.flipX;
                _projected.flipY = _source.flipY;
            }
            return target - origin;
        }

        internal bool ApplySortingOrder(int sortingOrder, int layer)
        {
            if (_sortingGroup == null)
            {
                return false;
            }

            bool changed = false;
            if (_appliedLayer != layer)
            {
                _sortingGroup.sortingLayerID = layer; _appliedLayer = layer; changed = true;
            }

            if (_appliedOrder != sortingOrder)
            {
                _sortingGroup.sortingOrder = sortingOrder; _appliedOrder = sortingOrder; changed = true;
            }
            return changed;
        }

        void OnSessionRunning(GameSessionHost session)
        {
            if (session.IsBoundToScene(gameObject.scene))
            {
                TryRegister();
            }
        }

        void TryRegister()
        {
            if (IsRegistered || _explicitRegistration || (_requiresRuntimeIdentity && !_runtimeIdentityConfigured))
            {
                return;
            }

            if (_host != null
                && (_host.CurrentSession == null
                    || _host.CurrentSession.SceneScope.State != LifecycleScopeState.Active
                    || (_host.CurrentSession.HasBoundScene
                        && !_host.CurrentSession.IsBoundToScene(gameObject.scene))))
            {
                return;
            }

            ResolveSortingSystem().Register(this);
        }

        void EnsureComponents()
        {
            if (_sortingGroup == null)
            {
                _sortingGroup = GetComponent<SortingGroup>();
                _appliedLayer = int.MinValue; _appliedOrder = int.MinValue;
            }

            if (_sortAnchor == null)
            {
                Transform anchor = transform.Find("SortAnchor");
                _sortAnchor = anchor != null ? anchor : transform;
            }
        }

        WorldSortingSystem ResolveSortingSystem()
        {
            _sortingSystem ??= this.GetUtility<WorldSortingSystem>();
            return _sortingSystem;
        }
    }
}

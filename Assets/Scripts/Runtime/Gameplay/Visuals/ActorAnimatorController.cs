using System.Collections.Generic;
using UnityEngine;

namespace DarkFlare
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CombatActor))]
    public sealed class ActorAnimatorController : MonoBehaviour, IController
    {
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int DeathHash = Animator.StringToHash("Death");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int MovingHash = Animator.StringToHash("Moving");

        [SerializeField]
        Animator _animator;

        [SerializeField]
        SpriteRenderer _renderer;

        [SerializeField]
        [Tooltip("源动画未翻转时是否朝向右侧")]
        bool _sourceFacesRight = true;

        [SerializeField]
        [Min(0f)]
        float _movementThreshold = 0.05f;

        [SerializeField, Tooltip("行为动画桥独占攻击与移动表现；受伤、死亡仍使用战斗事件")]
        bool _behaviorDrivenAttack;
        readonly List<IUnRegister> _registrations = new List<IUnRegister>();
        SceneSessionBinding _binding;
        public bool BehaviorDrivenAttack => _behaviorDrivenAttack;
        internal void SetBehaviorDriven(bool enabled) { _behaviorDrivenAttack = enabled; }

        [SerializeField, Tooltip("等距地图使用的八向动画")] ActorDirectionSet _directions;
        MonsterController _monster;
        int _facing = 1;

        [Sirenix.OdinInspector.ShowInInspector, Sirenix.OdinInspector.LabelText("显示朝向（下为 0，右为 2）")]
        public int DisplayDirection => _facing;

        Vector2 _attackDirection;
        Rigidbody2D _rigidbody;
        CombatActor _actor;

        public IArchitecture GetArchitecture()
        {
            return _binding.RequireArchitecture();
        }

        void Awake()
        {
            EnsureComponents();
            _monster = GetComponent<MonsterController>();
            ApplyDefaultFacing();
        }

        void OnEnable()
        {
            _facing = 1;
            _attackDirection = Vector2.zero;
            _binding ??= new SceneSessionBinding(this, Bind, Unbind);
            _binding.Enable();
        }

        SceneSessionBindResult Bind(IArchitecture architecture)
        {
            _registrations.Add(this.RegisterEvent<ActorAttackedEvent>(OnActorAttacked));
            _registrations.Add(this.RegisterEvent<ActorDamagedEvent>(OnActorDamaged));
            _registrations.Add(this.RegisterEvent<ActorDiedEvent>(OnActorDied));
            _registrations.Add(this.RegisterEvent<ActorRevivedEvent>(OnActorRevived));
            return SceneSessionBindResult.Success;
        }

        void Unbind()
        {
            foreach (IUnRegister registration in _registrations) { registration.UnRegister(); }
            _registrations.Clear();
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.ResetTrigger(AttackHash);
                _animator.ResetTrigger(HitHash);
                _animator.SetBool(MovingHash, false);
            }
        }

        void OnDisable() { _binding?.Disable(); }
        void OnDestroy() { _binding?.Dispose(); }

        void FixedUpdate()
        {
            if (_animator == null || _rigidbody == null || _binding?.IsBound != true)
            {
                return;
            }

            Vector2 velocity = _actor != null && _actor.IsAlive ? _rigidbody.linearVelocity : Vector2.zero;
            bool isMoving = velocity.sqrMagnitude > _movementThreshold * _movementThreshold;
            if (!_behaviorDrivenAttack) { _animator.SetBool(MovingHash, isMoving); }

            float horizontal = this.GetUtility<WorldSortingSystem>().Projection?.Project(velocity).x ?? velocity.x;
            if (_renderer != null && Mathf.Abs(horizontal) > _movementThreshold)
            {
                _renderer.flipX = ResolveFlipX(_sourceFacesRight, horizontal);
            }
        }

        internal Sprite ProjectFrame(Sprite source, IsometricProjection projection)
        {
            if (_directions == null || projection == null) { return null; }
            if (_actor != null && _actor.IsAlive)
            {
                Vector2 direction = _rigidbody.linearVelocity;
                if (_monster != null)
                {
                    direction = _monster.BossRuntime?.Facing ?? _monster.BehaviorRuntime?.Facing ?? direction;
                }
                else if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == AttackHash && _attackDirection != Vector2.zero)
                {
                    direction = _attackDirection;
                }
                if (direction.sqrMagnitude > _movementThreshold * _movementThreshold)
                {
                    _facing = ActorDirectionSet.Facing(projection.Project(direction.normalized), _facing);
                }
            }
            return _directions.Resolve(source, _facing);
        }

        void OnValidate()
        {
            EnsureComponents();
            ApplyDefaultFacing();
        }

        void EnsureComponents()
        {
            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }

            _rigidbody = GetComponent<Rigidbody2D>();
            _actor = GetComponent<CombatActor>();
        }

        void ApplyDefaultFacing()
        {
            if (_renderer != null)
            {
                _renderer.flipX = !_sourceFacesRight;
            }
        }

        static bool ResolveFlipX(bool sourceFacesRight, float horizontalVelocity)
        {
            return sourceFacesRight ? horizontalVelocity < 0f : horizontalVelocity > 0f;
        }

        void OnActorAttacked(ActorAttackedEvent e)
        {
            if (_behaviorDrivenAttack || e.Actor != _actor || _actor == null || !_actor.IsAlive)
            {
                return;
            }

            _attackDirection = e.Direction;
            _animator.ResetTrigger(HitHash);
            _animator.SetTrigger(AttackHash);
        }

        void OnActorDamaged(ActorDamagedEvent e)
        {
            if (e.Actor != _actor
                || _actor == null
                || !_actor.IsAlive
                || e.Result == null
                || e.Result.Form != DamageForm.Hit || !e.Result.DidDealDamage)
            {
                return;
            }

            _animator.ResetTrigger(AttackHash);
            _animator.SetTrigger(HitHash);
        }

        void OnActorDied(ActorDiedEvent e)
        {
            if (e.Actor != _actor)
            {
                return;
            }

            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(HitHash);
            _animator.SetBool(MovingHash, false);
            _animator.SetTrigger(DeathHash);
        }

        void OnActorRevived(ActorRevivedEvent e)
        {
            if (e.Actor != _actor)
            {
                return;
            }

            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(HitHash);
            _animator.ResetTrigger(DeathHash);
            _animator.Rebind();
            _animator.Update(0f);
        }
    }
}

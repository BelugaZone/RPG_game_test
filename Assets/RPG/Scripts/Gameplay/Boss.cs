using UnityEngine;
using UnityEngine.AI;
using RPG.Core;

namespace RPG.Gameplay
{
    [RequireComponent(typeof(Health), typeof(NavMeshAgent))]
    public class Boss : MonoBehaviour
    {
        public float DetectRange = 15f;
        public float AttackRange = 2.5f;
        public float AttackCooldown = 2.0f;
        public float TurnSpeed = 8f;
        public Collider WeaponHitbox;

        [Header("Rewards")]
        public GameObject RewardPortal;
        public GameObject RewardChest;

        [Header("Attack 1 (Light)")]
        public float HitboxDelay1 = 0.5f;
        public float HitboxDuration1 = 0.2f;
        public float TotalAnimTime1 = 1.2f;
        
        [Header("Attack 2 (Heavy)")]
        public float HitboxDelay2 = 0.8f;
        public float HitboxDuration2 = 0.3f;
        public float TotalAnimTime2 = 2.5f;

        Animator _anim;
        Health _health;
        Transform _player;
        NavMeshAgent _agent;
        
        float _cd;
        bool _isDead;
        bool _isAttacking;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int Attack1Hash = Animator.StringToHash("Attack1");
        static readonly int Attack2Hash = Animator.StringToHash("Attack2");
        static readonly int DeadHash = Animator.StringToHash("Dead");

        void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _health = GetComponent<Health>();
            _agent = GetComponent<NavMeshAgent>();
            
            if (WeaponHitbox != null) WeaponHitbox.enabled = false;
        }

        void OnEnable() { EventBus.Subscribe<HealthChanged>(OnHealthChanged); }
        void OnDisable() { EventBus.Unsubscribe<HealthChanged>(OnHealthChanged); }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target != _health) return;
            if (_isDead) return;

            if (_health.HP <= 0)
            {
                _isDead = true;
                _isAttacking = false;
                if (_anim != null) _anim.SetTrigger(DeadHash);
                if (_agent != null && _agent.isOnNavMesh) _agent.isStopped = true;
                
                var cols = GetComponentsInChildren<Collider>();
                foreach(var c in cols) c.enabled = false;

                if (RewardPortal != null) RewardPortal.SetActive(true);
                if (RewardChest != null) RewardChest.SetActive(true);
            }
        }

        void Update()
        {
            if (_isDead) return;

            if (_player == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null) _player = go.transform;
            }
            if (_player == null) return;

            // 如果正在攻击，强制停止移动和转向，等待攻击结束
            if (_isAttacking)
            {
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                if (_anim != null) _anim.SetFloat(SpeedHash, 0f);
                return;
            }

            _cd -= Time.deltaTime;
            float dist = Vector3.Distance(transform.position, _player.position);

            if (dist <= DetectRange)
            {
                if (dist <= AttackRange)
                {
                    FacePlayer();
                    if (_agent.isOnNavMesh) _agent.isStopped = true;

                    if (_cd <= 0f)
                    {
                        bool useHeavy = Random.value > 0.6f; 
                        if (useHeavy)
                        {
                            StartCoroutine(AttackRoutine(Attack2Hash, HitboxDelay2, HitboxDuration2, TotalAnimTime2));
                        }
                        else
                        {
                            StartCoroutine(AttackRoutine(Attack1Hash, HitboxDelay1, HitboxDuration1, TotalAnimTime1));
                        }
                        _cd = AttackCooldown;
                    }
                }
                else
                {
                    if (_agent.isOnNavMesh)
                    {
                        _agent.isStopped = false;
                        _agent.SetDestination(_player.position);
                    }
                    else
                    {
                        FacePlayer();
                    }
                }
            }
            else if (_agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            if (_anim != null && _agent != null && !_isAttacking)
            {
                // 用 desiredVelocity.magnitude 而不是 velocity.magnitude，
                // 因为在有些情况下 velocity 可能更新不及时导致动画卡顿或滑动
                float speed = _agent.isStopped ? 0f : _agent.desiredVelocity.magnitude;
                _anim.SetFloat(SpeedHash, speed);
            }
        }

        System.Collections.IEnumerator AttackRoutine(int attackHash, float delay, float duration, float totalTime)
        {
            _isAttacking = true;
            if (_anim != null)
            {
                _anim.SetFloat(SpeedHash, 0f); // 确保在攻击时重置速度，防止滑步
                _anim.SetTrigger(attackHash);
            }
            
            yield return new WaitForSeconds(delay);
            if (WeaponHitbox != null) WeaponHitbox.enabled = true;
            
            yield return new WaitForSeconds(duration);
            if (WeaponHitbox != null) WeaponHitbox.enabled = false;
            
            float remaining = totalTime - (delay + duration);
            if (remaining > 0) yield return new WaitForSeconds(remaining);
            
            _isAttacking = false;
        }

        void FacePlayer()
        {
            Vector3 p = _player.position; 
            p.y = transform.position.y;
            Vector3 dir = p - transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                var target = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, TurnSpeed * Time.deltaTime);
            }
        }
    }
}

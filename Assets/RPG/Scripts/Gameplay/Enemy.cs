using UnityEngine;
using RPG.Core;

namespace RPG.Gameplay
{
    public class Enemy : MonoBehaviour
    {
        public float DetectRange = 8f;
        public float AttackRange = 1.8f;
        public float AttackCooldown = 1.5f;
        public float TurnSpeed = 8f;
        public BoxCollider EnemyHitbox;

        public string AnimAttack = "Attack";
        public string AnimDamage = "Damage";
        public string AnimDead = "Dead";

        Animator _anim;
        Health _health;
        Transform _player;
        float _cd;
        bool _isDead;

        int _damageHash;
        int _attackHash;
        int _deadHash;

        UnityEngine.AI.NavMeshAgent _agent;
        static readonly int SpeedHash = Animator.StringToHash("Speed");

        public float AttackHitboxDelay = 0.4f;
        public float AttackHitboxDuration = 0.2f;

        void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _health = GetComponent<Health>();
            _agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (EnemyHitbox != null) EnemyHitbox.enabled = false;
            
            _damageHash = Animator.StringToHash(AnimDamage);
            _attackHash = Animator.StringToHash(AnimAttack);
            _deadHash = Animator.StringToHash(AnimDead);
        }

        void OnEnable()  { EventBus.Subscribe<HealthChanged>(OnHealthChanged); }
        void OnDisable() { EventBus.Unsubscribe<HealthChanged>(OnHealthChanged); }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target != _health) return;
            if (_isDead) return;

            DisableHitbox();

            if (_health.HP <= 0)
            {
                _isDead = true;
                if (_anim != null) _anim.SetTrigger(_deadHash);
                var col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
            else
            {
                if (_anim != null) _anim.SetTrigger(_damageHash);
            }
        }

        void Update()
        {
            if (_health != null && _health.HP <= 0)
            {
                if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                {
                    _agent.isStopped = true;
                }
                return;
            }

            if (_player == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null) _player = go.transform;
            }
            if (_player == null) return;

            _cd -= Time.deltaTime;
            float d = HorizontalDistance(_player.position);

            if (d <= DetectRange)
            {
                if (d <= AttackRange)
                {
                    FacePlayer();
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = true;
                    if (_cd <= 0f)
                    {
                        if (_anim != null) _anim.SetTrigger(_attackHash);
                        StartCoroutine(HitboxRoutine());
                        _cd = AttackCooldown;
                    }
                }
                else
                {
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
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
            else if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            if (_anim != null && _agent != null)
            {
                _anim.SetFloat(SpeedHash, _agent.velocity.magnitude);
            }
        }

        System.Collections.IEnumerator HitboxRoutine()
        {
            yield return new WaitForSeconds(AttackHitboxDelay);
            EnableHitbox();
            yield return new WaitForSeconds(AttackHitboxDuration);
            DisableHitbox();
        }

        float HorizontalDistance(Vector3 p)
        {
            Vector3 a = transform.position; a.y = 0f;
            Vector3 b = p; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void FacePlayer()
        {
            Vector3 p = _player.position; p.y = transform.position.y;
            Vector3 dir = p - transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                var target = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, TurnSpeed * Time.deltaTime);
            }
        }

        // 由 attack_A 片段已烘焙的动画事件（EnableHitbox@0.4 / DisableHitbox@0.6）调用
        public void EnableHitbox()  { if (EnemyHitbox != null) EnemyHitbox.enabled = true; }
        public void DisableHitbox() { if (EnemyHitbox != null) EnemyHitbox.enabled = false; }
    }
}

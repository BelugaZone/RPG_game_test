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

        Animator _anim;
        Health _health;
        Transform _player;
        float _cd;

        static readonly int DamageTrigger = Animator.StringToHash("Damage");
        static readonly int AttackTrigger = Animator.StringToHash("Attack");

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _health = GetComponent<Health>();
            if (EnemyHitbox != null) EnemyHitbox.enabled = false;
        }

        void OnEnable()  { EventBus.Subscribe<HealthChanged>(OnHealthChanged); }
        void OnDisable() { EventBus.Unsubscribe<HealthChanged>(OnHealthChanged); }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target != _health) return;
            DisableHitbox();
            if (_anim != null) _anim.SetTrigger(DamageTrigger);
        }

        void Update()
        {
            if (_player == null)
            {
                // Deviation: player lookup via tag (not PlayerController.Instance) to avoid RPG.Gameplay → RPG.Player asmdef cycle.
                var go = GameObject.FindWithTag("Player");
                if (go != null) _player = go.transform;
            }
            if (_player == null) return;

            _cd -= Time.deltaTime;
            float d = HorizontalDistance(_player.position);

            if (d <= DetectRange)
            {
                FacePlayer();
                if (d <= AttackRange && _cd <= 0f)
                {
                    if (_anim != null) _anim.SetTrigger(AttackTrigger);
                    _cd = AttackCooldown;
                }
            }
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

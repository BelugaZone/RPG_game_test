## Task 5: Enemy（定点 AI + 动画事件打击盒 + 受击反应）

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/Enemy.cs`

**Interfaces:**
- Consumes: `RPG.Gameplay.HealthChanged`/`RPG.Gameplay.Health`（Task 1）、`RPG.Player.PlayerController.Instance.transform`（既有）、`RPG.Core.EventBus`（既有）、`UnityEngine.Animator`
- Produces: `class RPG.Gameplay.Enemy : MonoBehaviour`，公开字段 `DetectRange/AttackRange/AttackCooldown/EnemyHitbox/TurnSpeed`，公开方法 `EnableHitbox()`/`DisableHitbox()`（供 attack_A 片段已烘焙的动画事件调用）

- [ ] **Step 1: 创建 Enemy.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Gameplay/Enemy.cs`）：

```csharp
using UnityEngine;
using RPG.Core;
using RPG.Player;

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
            if (_anim != null) _anim.SetTrigger(DamageTrigger);
        }

        void Update()
        {
            if (PlayerController.Instance == null) return;
            if (_player == null) _player = PlayerController.Instance.transform;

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
```

- [ ] **Step 2: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/Enemy.cs Assets/RPG/Scripts/Gameplay/Enemy.cs.meta
git commit -m "feat(combat): add Enemy AI (idle+range attack) reusing attack_A anim events

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---


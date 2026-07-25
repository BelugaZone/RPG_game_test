## Task 4: EnemyHitboxTrigger（敌人打击盒命中玩家）

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs`

**Interfaces:**
- Consumes: `RPG.Player.PlayerHealth.Instance.TakeDamage(int)`（Task 2）
- Produces: `class RPG.Gameplay.EnemyHitboxTrigger : MonoBehaviour`，`public int Damage = 10`

- [ ] **Step 1: 创建 EnemyHitboxTrigger.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs`）：

```csharp
using UnityEngine;
using RPG.Player;

namespace RPG.Gameplay
{
    public class EnemyHitboxTrigger : MonoBehaviour
    {
        public int Damage = 10;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (PlayerHealth.Instance != null)
                PlayerHealth.Instance.TakeDamage(Damage);
        }
    }
}
```

- [ ] **Step 2: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs.meta
git commit -m "feat(combat): add EnemyHitboxTrigger to damage player on hit

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---


## Task 10: 集成验收（rpg-reviewer）

**Files:** 无（仅验证）

- [ ] **Step 1: Play 模式启动**

Run: `manage_editor(action="play")`，等待数秒后 `read_console(types=["error"])`。Expected: 无 error。

- [ ] **Step 2: 验收玩家攻击敌人**

（MCP 或人工）让玩家面向敌人左键攻击 4 次：
- 每次命中敌人扣血 25、播 `take_damage` 动画、头顶血条闪现并按比例下降。
- 无伤害 2s 后血条隐藏。
- 4 次后敌人血量 0，不死亡/不销毁，继续可被攻击。
Run: `read_console(types=["error"])` Expected: 无 error。

- [ ] **Step 3: 验收敌人攻击玩家**

让玩家靠近敌人 ≤1.8m：
- 敌人转身面向玩家、挥砍动画在挥砍帧开启打击盒、命中玩家扣血 10/次 + HUD 血条下降 + 震屏。
- 玩家血量到 0 后 HUD 显示空血条、不复活不重启。
Run: `read_console(types=["error"])` Expected: 无 error。

- [ ] **Step 4: 回归验证既有功能**

确认 Interactable/NPC 命中、背包(B)、换装(C)仍正常，未被本改动破坏。`manage_editor(action="stop")`。

- [ ] **Step 5: 验收通过后提交（如有场景/预制体微调）**

```bash
git add -A
git commit -m "chore(combat): final verification tweaks

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```
（若无改动则跳过本步）

---

## Self-Review

**1. Spec coverage：** 逐条对照 spec §3/§6：
- §3.1 Health → Task 1 ✓
- §3.2 PlayerHealth + HUDPanel 订阅 → Task 2 ✓
- §3.3 WeaponHitbox Enemy 分支 + Enemy tag → Task 3 ✓
- §3.4 Enemy 受击动画 + EnemyHealthBar → Task 5 + Task 6 ✓
- §3.5 敌人 AI + 复用动画事件 + EnemyHitboxTrigger + EnemyAnimator → Task 4/5/7 ✓
- §3.6 Enemy.prefab + 场景放置 → Task 8/9 ✓
- 验收标准 1–7 → Task 10 ✓

**2. Placeholder scan：** 无 TBD/TODO；每个代码步骤含完整代码；命令含期望输出。

**3. Type consistency：** `HealthChanged.Target`/`HP`/`MaxHP`、`Health.TakeDamage(int)`、`PlayerHealth.Instance.TakeDamage(int)`、`Enemy.EnableHitbox()/DisableHitbox()`、`EnemyHitboxTrigger.Damage`、`EnemyHealthBar.Fill` 在各任务间命名一致；动画 trigger 名 `Attack`/`Damage` 与 Enemy.cs 的 `Animator.StringToHash` 一致；`HealthChanged` 过滤分别用 `e.Target is PlayerHealth`（HUD）与 `e.Target != _health`（Enemy/EnemyHealthBar），无冲突。

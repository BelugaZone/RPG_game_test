## Task 9: 主场景放置敌人

**Files:**
- Modify: `Assets/RPG/Scenes/Main.unity`

- [ ] **Step 1: 定位玩家出生点**

用 `find_gameobjects(search_method="by_name", search_term="SpawnPoint")` 或读取 Player 当前位置，确定放置基准。

- [ ] **Step 2: 实例化 Enemy 到主场景**

用 `manage_gameobject(action="create", ...)` 或 `manage_scene` 在 `Main.unity` 中实例化 `Assets/RPG/Prefabs/Enemy.prefab`，位置 = 玩家出生点前方 5–6m（如 Player 位置 + forward*6），旋转面向玩家。

- [ ] **Step 3: 保存场景**

Run: `manage_scene(action="save")` 然后 `refresh_unity(wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scenes/Main.unity
git commit -m "feat(combat): place Enemy instance in Main scene

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---


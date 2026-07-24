# Task 1: InputRouter 完成报告

日期：2026-07-23

## 1. 创建/修改的文件

| 文件 | 操作 | 说明 |
|---|---|---|
| `Assets/RPG/Scripts/Core/InputRouter.cs` | 新建 | 逐字采用计划 `docs/superpowers/plans/2026-07-23-rpg-implementation.md` Task 1 Step 1 的实现，命名空间 `RPG.Core` |
| `Assets/RPG/Scripts/Core/Bootstrap.cs` | 修改 | `Init()` 中 `Systems` 物体在 `AddComponent<GameState>()` 之后追加 `go.AddComponent<InputRouter>();` |

## 2. 编译状态

- `refresh_unity` 成功（中途 WebSocket 断连一次，已自动恢复）。
- `read_console count=20`（error+warning 过滤）：**无红色 Error**。仅有 URP Package Samples 自带的 `CS0618` 弃用警告（KeepFrameFeature.cs，第三方示例代码，与本次改动无关）。

## 3. Play 模式验证结果

进入 Play 模式后经 `execute_code` 逐项断言，全部符合预期：

| 断言 | 期望 | 实际 |
|---|---|---|
| `InputRouter.Instance` | 非 null | True（Systems 物体上，DontDestroyOnLoad） |
| `Current` 初始值 | `InputContext.Gameplay` | Gameplay |
| 初始 `Cursor.lockState` | `Locked` | Locked |
| `PushContext(InputContext.UI)` 后 `Current` | `UI` | UI |
| Push(UI) 后 `Cursor.lockState` | `None` | None |
| Push(UI) 后 `Cursor.visible` | `True` | True |
| `PopContext()` 后 `Current` | `Gameplay` | Gameplay |
| Pop 后 `Cursor.lockState` | `Locked` | Locked |
| Pop 后 `Cursor.visible` | `False` | False |

Push/Pop 上下文栈与光标锁定/释放行为完全符合设计：UI 上下文释放光标，回到 Gameplay 上下文恢复锁定隐藏。

已 `manage_editor action=stop` 退出 Play 模式。

## 4. 接口约束确认（供后续任务）

- 静态 `InputRouter.Instance` ✓
- `PushContext(InputContext)` / `PopContext()` / `Current` ✓
- 只读属性齐备：`MoveAxis/LookAxis(Vector2)`、`JumpPressed/AttackPressed/SprintHeld/DashPressed/AltFreeCursor/InventoryPressed/EquipmentPressed/EscapePressed/InteractPressed(bool)`、`ZoomDelta(float)` ✓

## 疑虑

无。

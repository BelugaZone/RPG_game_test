# 存档系统重做 — 设计文档

日期：2026-07-25
分支：`feat/combat-enemy-demo`

## 目标

重做存档系统，支持 3 个存档槽位、ESC 暂停菜单、存档点方块交互存档。

## 决策汇总（已与用户确认）

1. 靠近存档点方块按 F → 打开存档槽位选择菜单（Save 模式），玩家选槽位写入。ESC 菜单的"存档"也用同一个槽位面板。
2. ESC 暂停菜单项：继续游戏 / 存档 / 加载存档 / 返回主菜单。
3. "返回主菜单"不自动存档，直接切场景。
4. 槽位显示信息：时间 + 场景名；空槽显示"空槽位"。
5. 存储用 PlayerPrefs（多 key）。
6. 主菜单"继续游戏"也走槽位选择（Load 模式），不再直接读最新档。
7. 取消退出自动存档（移除 `OnApplicationQuit` 自动保存）。
8. 暂停菜单打开时冻结世界 `Time.timeScale = 0`，关闭时恢复 1。
9. 存档覆盖前二次确认弹窗。
10. "新游戏"不清空槽位。

## 程序集分层（保持不变）

- `RPG.Core`：`SaveSystem`（存储）、`SaveData`/`SaveMeta`（纯数据）、`SceneLoader`、`InputRouter`、`GameState`。Core 不引用 Player/UI（反射桥接）。
- `RPG.Player`：`SaveApplier`（捕获/恢复玩家数据）。
- `RPG.UI`：`PauseMenuPanel`、`SaveSlotPanel`、`UIManager`、`MainMenuPanel`。
- `RPG.Interaction`：`SavePoint`、`IInteractable`、`InteractionDetector`。

## §1 数据与存储层（Core）

### `SaveData`（改）

现有字段保留：`pos[3]`、`rotY`、`equipSlots[]`、`equipIds[]`、`hp`、`scene`。
新增：`string saveTime`（ISO 时间 `yyyy-MM-dd HH:mm`，由 `SaveApplier` 写入）。

### `SaveMeta`（新增，纯数据，Core）

```csharp
[System.Serializable]
public class SaveMeta
{
    public string[] time = new string[3];   // 槽位时间，空串=无档
    public string[] scene = new string[3];  // 槽位场景名
    public bool[] exists = new bool[3];      // 槽位是否非空
}
```

用于 UI 列槽位时只读元信息（不解析全量 SaveData）。

### `SaveSystem`（改）

- `const int SlotCount = 3;`
- 槽位 key：`RPG_Save_1` / `RPG_Save_2` / `RPG_Save_3`（i=1..3）存 `SaveData` JSON。
- 元信息 key：`RPG_SaveMeta` 存 `SaveMeta` JSON。
- 公开 API：
  - `bool HasSlot(int slot)`（slot 1..3）
  - `SaveData LoadSlot(int slot)`
  - `void WriteSlot(int slot, SaveData d)` — 写数据 + 更新 meta（time/scene/exists）
  - `void ClearSlot(int slot)` — 删槽 key + 更新 meta
  - `SaveMeta GetMeta()` — 读 meta（缓存读取，避免每次解析三槽）
  - `void ClearAll()` — 清所有槽位（备用，"新游戏"可选）
- 移除：`OnApplicationQuit` 自动保存、`PendingData` 字段、`HasSave()/Write()/Load()/Clear()` 旧单槽 API（调用方迁移到槽位版本）。
- 保留 `Awake` 单例逻辑不变。

### `SaveApplier`（改）

- `Save(int slot, string scene)`：`Capture(p)` → 填 `saveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm")` → `SaveSystem.WriteSlot(slot, d)`。
- `Apply(SaveData d)`：不变（恢复 pos/rot/hp/装备，含相机 yaw 同步）。
- 移除 `CaptureForQuit()`。
- 反射桥接不变（`SceneLoader.SaveApplierBridge("Apply", d)` 仍通过反射调 `Apply`）。

## §2 ESC 暂停菜单 UI

### `UIManager`（改：单面板 → 栈式）

现有 `UIManager` 只跟踪单个 `_current`，打开新面板会 hide 旧面板且无法恢复。为支持"暂停菜单 → 槽位面板 → 存完回到暂停菜单"的嵌套，改为栈式：

```csharp
readonly Stack<UIPanel> _stack = new Stack<UIPanel>();
public UIPanel Current => _stack.Count > 0 ? _stack.Peek() : null;
public bool HasOpenPanel => _stack.Count > 0;
public void OpenPanel(UIPanel p)
{
    if (Current != null) Current.Hide();   // 隐藏下层，但保留在栈中
    _stack.Push(p);
    p.Show();
    InputRouter.Instance.PushContext(InputContext.UI);
}
public void ClosePanel()
{
    if (_stack.Count == 0) return;
    var top = _stack.Pop();
    top.Hide();
    InputRouter.Instance.PopContext();
    if (_stack.Count > 0) Current.Show();  // 重新显示下层
}
```

单面板场景（背包/换装/对话）行为与旧版一致（栈深度 1），向后兼容。

### `PauseMenuTrigger`（新增，RPG.UI，挂于 Main 场景）

职责：监听 `InputRouter.EscapePressed`：
- `Current == Gameplay` 且 ESC → `UIManager.OpenPanel(pausePanel)`，`Time.timeScale = 0`。
- `Current == UI` 且 `UIManager.Current == pausePanel`（即暂停菜单是栈顶）且 ESC → 关闭暂停菜单（`UIManager.ClosePanel()`，`Time.timeScale = 1`）。
- 槽位面板是栈顶时不处理 ESC（由 `SaveSlotPanel` 自管关闭，见下）。

> `InputRouter.EscapePressed` 在任何 context 都被设置，`PauseMenuTrigger` 据当前 context 与栈顶面板决定开/关。挂载点：Main 场景的一个常驻物体（UI Canvas 或 Systems），引用 `PauseMenuPanel`。放 RPG.UI 可直接调 `UIManager`，避免反射。

### `PauseMenuPanel`（新增，RPG.UI，继承 UIPanel）

按钮：继续游戏 / 存档 / 加载存档 / 返回主菜单。
- 继续 → `Time.timeScale = 1`；`UIManager.ClosePanel()`。
- 存档 → `UIManager.OpenPanel(saveSlotPanel)`；`saveSlotPanel.OpenSave()`。
- 加载 → `UIManager.OpenPanel(saveSlotPanel)`；`saveSlotPanel.OpenLoad()`。
- 返回主菜单 → `Time.timeScale = 1`；`SceneLoader.Instance.LoadScene("MainMenu")`。

### `SaveSlotPanel`（新增，RPG.UI，继承 UIPanel）

- 3 个槽位按钮，显示：槽号 + 时间 + 场景名（空槽"空槽位"）。
- `enum SlotMode { Save, Load }`。
- 公开方法：`OpenSave()`、`OpenLoad()`——**只设模式 + 刷新槽位显示**，**不 push UI context**（`UIManager.OpenPanel` 已 push，重复 push 会破坏 InputRouter 栈）。
- Save 模式按钮：若槽位已有档 → 二次确认弹窗 → `SaveApplier.Instance.Save(slot, 当前场景名)` → 刷新显示 → "已保存"反馈（按钮文字短暂变"已保存"，1.5s 后还原）。空槽直接存。
- Load 模式按钮：空槽禁用；非空 → `Time.timeScale = 1` → `SceneLoader.Instance.LoadFromSlot(slot)`。
- ESC 处理：`Update` 中若 `InputRouter.EscapePressed` 且本面板是 `UIManager.Current` → `UIManager.ClosePanel()`（关闭自己，回到下层暂停菜单或关闭）。Load 模式加载期间不响应（场景切换会替换）。
- 打开时刷新元信息显示（`SaveSystem.GetMeta()`）。

### 场景搭建（Unity MCP）

在 `Main` 场景现有 UI Canvas 下新增 `PauseMenuPanel` 与 `SaveSlotPanel` 面板（按钮按现有 `EquipmentPanel`/`InventoryPanel` 风格）。在 `MainMenu` 场景 Canvas 下也挂一个 `SaveSlotPanel`（供"继续"选槽）。

## §3 存档点方块（交互物件）

### `SavePointTriggered` 事件（新增，RPG.UIMessages）

```csharp
namespace RPG.UIMessages
{
    public struct SavePointTriggered { }
}
```

`RPG.Interaction` 不引用 `RPG.UI`（且 `RPG.UI` 已引用 `RPG.Interaction`，反向引用会成环），故 `SavePoint` 不直接调 `UIManager`，而是发事件，由 UI 侧监听打开面板。

### `SavePoint`（新增，RPG.Interaction，实现 IInteractable）

```csharp
public class SavePoint : MonoBehaviour, IInteractable
{
    public string GetHint() => "按 F 存档";
    public void Interact()
    {
        EventBus.Publish(new InteractHintChanged { Hint = "" });
        EventBus.Publish(new RPG.UIMessages.SavePointTriggered());
    }
}
```

- 复用 `InteractionDetector`（tag `Interactable` + F 键）。
- 方块打 Tag `Interactable`，挂 `BoxCollider(isTrigger)` + `SavePoint`。
- `InteractionDetector.OnTriggerEnter` 自动捕获 hint 并显示。

### `SaveSlotPanel` 监听 `SavePointTriggered`

`SaveSlotPanel`（UI）`OnEnable` 订阅 `SavePointTriggered`：收到且 `!UIManager.Instance.HasOpenPanel` 时 → `UIManager.OpenPanel(this)` + `OpenSave()`。`OnDisable` 取消订阅。这样存档点触发与暂停菜单"存档"走同一面板同一入口。

### 场景搭建（Unity MCP）

在 `Main` 场景 SpawnPoint 附近创建一个 Cube（缩放合适，醒目材质，例如亮蓝/黄），打 Tag `Interactable`，挂 `BoxCollider(trigger)` + `SavePoint`。

## §4 主菜单与加载流程衔接

### `MainMenuPanel`（改）

- "继续游戏" → 打开 `SaveSlotPanel`（Load 模式）选槽加载。
- "新游戏" → 不清档，`SceneLoader.LoadScene("Main")` 走 SpawnPoint。
- "退出"不变。
- "继续"按钮置灰条件：`SaveSystem.GetMeta()` 三槽全空 → 置灰。

### `SceneLoader`（改）

- `static bool PendingLoadSave` → `static int PendingLoadSlot = -1`（-1=走 SpawnPoint，>=0=加载指定槽）。
- `LoadScene(string scene)`：不再调 `SaveApplierBridge("Save", ...)`（取消切场景自动存档）。其余协程不变。
- `LoadRoutine` 末尾：`PendingLoadSlot >= 0` → `SaveSystem.LoadSlot(slot)` → 反射 `Apply(d)`；否则 SpawnPoint 传送。
- 新增 `public void LoadFromSlot(int slot)`：读 `SaveSystem.LoadSlot(slot).scene` → `PendingLoadSlot = slot` → `LoadScene(sceneName)`。
- `SaveApplierBridge("Apply", d)` 反射调用不变。

## 错误处理

- 槽位 JSON 解析失败：`LoadSlot` 返回 null，UI 视为空槽/加载失败，`Debug.LogWarning`。
- `SaveApplier.Save` 时无 PlayerController：`Debug.LogWarning`，跳过。
- 加载槽位 scene 名为空或场景不存在：`SceneManager.LoadSceneAsync` 会报错，UI 提前校验 `!string.IsNullOrEmpty(scene)`。
- 二次确认弹窗取消：不执行保存，保持槽位面板。

## 测试

- 编辑器 Play 模式手动验证（rpg-reviewer 代理）：
  1. Main 场景按 ESC → 暂停菜单出现，世界冻结，再按 ESC 关闭。
  2. 走到存档点 → 显示"按 F 存档" → 按 F → 槽位面板（Save）打开 → 选槽 1 存档 → "已保存"反馈，槽位显示时间+场景。
  3. 暂停菜单"加载" → 选槽 1 → 场景重载，玩家位置/朝向/装备恢复。
  4. 暂停菜单"返回主菜单" → 切 MainMenu → "继续游戏" → 槽位面板 → 选槽加载。
  5. 覆盖已有档 → 二次确认弹窗。
  6. Console 无红色错误。

## 不做（YAGNI）

- 缩略图存档预览。
- 自动档槽位。
- 退出自动存档。
- 设置项面板。
- 存档加密。
- 多场景独立存档。

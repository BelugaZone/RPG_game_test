# 药水效果与宝箱浏览面板 — 设计规格

- 日期: 2026-07-25
- 分支: feat/combat-enemy-demo
- 范围: 主场景（Main.unity）演示；跨场景能力由子项目 1 持久 UI 地基提供（ChestPanel 在持久 `UISystem.prefab` 中，任意场景的宝箱均可用）
- 关联: 在现有背包/装备/交互系统上增加"药水使用"与"宝箱浏览拾取"两项功能。依赖子项目 1（持久 UI 地基）已完成

## 1. 目标

1. 背包中的药水当前无效果。为药水添加使用效果：右键点击背包格 → 消耗一瓶 → 恢复 50 HP。
2. 重新设计宝箱交互：按 F 打开宝箱后显示一个类似背包的物品栏，展示箱内物品；点击物品格直接拾取放入背包。主场景宝箱放入 3 瓶药水。

## 2. 现状摘要

- `ItemDef`（ScriptableObject）: `ItemId/DisplayName/Description/Icon`。已有子类 `EquipmentDef`（Slot/MeshName）。无消耗品子类。
- `Potion.asset`: `ItemId=potion`，描述"Restores 50 HP when consumed"，但无任何效果代码。
- `Chest.cs`: 实现 `IInteractable`。按 F 时播放开箱动画+音效，并通过 `EventBus.Publish(ItemPickedUp{ItemId})` 将单个物品自动塞入背包。主场景宝箱 `ItemId=potion`。
- `InventoryModel`: 订阅 `ItemPickedUp`，按 `AllItemDefs` 注册表 `FindById` 解析后 `Add` 到 `List<ItemDef>`（无叠加）。
- `InventoryPanel`: 暗黑式面板（角色预览 + 装备槽 + 24 格背包）。背包格 `InventorySlot` 只支持拖拽换装，无"使用"操作。
- `PlayerHealth` + `GameState.PlayerHP/PlayerMaxHP`: 只有害伤路径（`TakeDamage`），无治疗路径。`HealthChanged` 事件由 HUD 订阅刷新血条。
- `InputRouter.InteractPressed` 仅在 Gameplay/Dialogue 上下文为真（UI 上下文被门控）。`EscapePressed` / `InventoryPressed` 始终可用。

## 3. 方案选型

**选定方案 A：专用 ChestPanel + ChestSlot + ConsumableDef 子类。**

- 优点: 各单元职责单一、可独立测试；完全沿用现有模式（`EquipmentDef` 子类、`UIPanel` 栈、`InventorySlot` 预制体视觉）。
- 代价: 新增 3 个脚本 + 1 个预制体配置。
- 否决方案 B（复用 InventoryPanel 显示箱子内容）: InventoryPanel 与角色预览相机/装备槽强耦合，强行塞"箱子模式"会引入分支、违反单一职责。
- 否决方案 C（保留自动拾取，仅加药水使用）: 不满足"打开箱子后显示物品栏、点击拾取"的明确需求。

## 4. 详细设计

### 4.1 药水使用（消耗品 + 治疗）

#### 4.1.1 数据层 — ConsumableDef

新增 `Assets/RPG/Scripts/Data/ConsumableDef.cs`（命名空间 `RPG.Data`），镜像 `EquipmentDef` 模式:

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Consumable")]
    public class ConsumableDef : ItemDef
    {
        [Min(0)] public int HealAmount = 50;
    }
}
```

将 `Assets/RPG/Data/Potion.asset` 的 `m_Script` GUID 从 `ItemDef` 改为 `ConsumableDef`，新增字段 `HealAmount: 50`；`ItemId=potion/DisplayName=Potion/Description=.../Icon` 不变。`InventoryModel.AllItemDefs` 已含此资产，`FindById("potion")` 仍命中。

`ItemIconFactory` 已对非 `EquipmentDef` 物品绘制药水符号，无需改动。

#### 4.1.2 玩家治疗 — PlayerHealth.Heal

`PlayerHealth` 新增:

```csharp
public void Heal(int amount)
{
    var gs = GameState.Instance;
    if (gs == null || amount <= 0) return;
    if (gs.PlayerHP <= 0 || gs.PlayerHP >= gs.PlayerMaxHP) return; // 死亡或满血不消耗
    gs.PlayerHP = Mathf.Min(gs.PlayerMaxHP, gs.PlayerHP + amount);
    EventBus.Publish(new HealthChanged { Target = this, HP = gs.PlayerHP, MaxHP = gs.PlayerMaxHP });
}
```

`HUDPanel` 已订阅 `HealthChanged`（且仅对 `PlayerHealth` 目标刷新），血条自动更新，无需改 HUD。

#### 4.1.3 使用触发 — 背包格右键

`InventorySlot` 增加 `IPointerClickHandler`:

```csharp
public void OnPointerClick(PointerEventData e)
{
    if (e.button != PointerEventData.InputButton.Right) return;
    _panel?.UseItem(this);
}
```

`InventoryPanel` 新增:

```csharp
public void UseItem(InventorySlot s)
{
    if (s == null || s.Item == null || Model == null) return;
    if (s.Item is RPG.Data.ConsumableDef con)
    {
        if (PlayerHealth.Instance == null) return;
        PlayerHealth.Instance.Heal(con.HealAmount);
        Model.Remove(s.Item);
    }
}
```

左键/拖拽行为不变。右键不触发 `IBeginDragHandler`（拖拽仅左键起），与装备拖拽零冲突。悬停 Tooltip 保留。

### 4.2 宝箱浏览面板

#### 4.2.1 Chest 数据与交互

`Chest.cs` 将单 `ItemId` 改为 `string[] ItemIds`，`Interact()` 不再自动塞背包，改为打开面板:

```csharp
public class Chest : MonoBehaviour, IInteractable
{
    public AudioClip OpenSound;
    public string[] ItemIds = { "potion", "potion", "potion" };
    bool _opened;
    Animator _anim;
    void Awake() { _anim = GetComponent<Animator>(); }
    public string GetHint() => _opened ? "按 F 打开箱子" : "按 F 开启宝箱";
    public void Interact()
    {
        if (!_opened)
        {
            _opened = true;
            if (_anim != null) _anim.SetTrigger("Open");
            if (OpenSound != null) AudioSource.PlayClipAtPoint(OpenSound, transform.position);
        }
        ChestPanel.Instance?.Open(this);
    }
}
```

- 首次按 F 播放开箱动画+音效（保留现有行为）；再次按 F 仅开面板。
- 移除原 `EventBus.Publish(ItemPickedUp)` 自动拾取，改为面板点击拾取。
- Hint 在开启后仍提示"按 F 打开箱子"（可重开）。

#### 4.2.2 ChestPanel

新增 `Assets/RPG/Scripts/UI/ChestPanel.cs`，继承 `UIPanel`，单例（同 `UIManager`/`PlayerHealth`/`SaveSlotPanel`）。**挂入持久 `Assets/Resources/UISystem.prefab`**（子项目 1 建立的地基），故任意场景的宝箱都能 `ChestPanel.Instance.Open(this)`。物品注册表经 `InventoryModel.Instance`（子项目 1 已持久化的单例）解析，无需场景内拖入引用。

```csharp
public class ChestPanel : UIPanel
{
    public static ChestPanel Instance { get; private set; }
    public Transform SlotGridRoot;
    public GameObject SlotPrefab;          // InventorySlot.prefab（运行时加 ChestSlot 组件）
    public TMP_Text HeaderLabel;
    readonly List<RPG.Data.ItemDef> _contents = new List<RPG.Data.ItemDef>();
    Chest _chest;

    protected override void Awake() { Instance = this; base.Awake(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Open(Chest chest)
    {
        _chest = chest;
        _contents.Clear();
        var inv = RPG.UI.InventoryModel.Instance;          // 持久单例（子项目 1）
        if (chest != null && inv != null)
            foreach (var id in chest.ItemIds)
            {
                var def = inv.FindById(id);
                if (def != null) _contents.Add(def);
            }
        UIManager.Instance.OpenPanel(this);   // push UI ctx → 解锁鼠标
        Refresh();
    }

    public void Take(int index)              // ChestSlot 点击回调
    {
        if (index < 0 || index >= _contents.Count) return;
        InventoryModel.Instance?.Add(_contents[index]);
        _contents.RemoveAt(index);
        Refresh();
    }

    void Update()
    {
        if (!IsOpen || InputRouter.Instance == null) return;
        if (InputRouter.Instance.EscapePressed || Input.GetKeyDown(KeyCode.F))
            UIManager.Instance.ClosePanel();
    }

    void Refresh()
    {
        // 清旧槽 → 按需实例化 SlotPrefab + ChestSlot 组件
        //   Icon = ItemIconFactory.Get(def)；空列表时 HeaderLabel="箱子空了"
    }
}
```

**F 关闭偏差说明:** `InputRouter.InteractPressed` 在 UI 上下文被门控，无法用它检测 F。面板直接读 `Input.GetKeyDown(KeyCode.F)` 满足"F 关闭"诉求；`EscapePressed` 始终可用处理 Esc。读取局限于面板内部，与 `InventoryPanel` 直接读 `InputRouter` 的做法一致，记录为既有架构模式的延续。

#### 4.2.3 ChestSlot

新增 `Assets/RPG/Scripts/UI/ChestSlot.cs`，复用 `InventorySlot.prefab` 视觉（80×80 暗色 Background+Icon+Label），运行时在槽位 GameObject 上加 `ChestSlot` 组件:

```csharp
public class ChestSlot : MonoBehaviour,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image Icon;
    public RPG.Data.ItemDef Item;
    ChestPanel _panel; int _index;
    public void Init(ChestPanel p, int i) { _panel = p; _index = i; }
    public void OnPointerClick(PointerEventData e) { _panel?.Take(_index); }
    public void OnPointerEnter(PointerEventData e) { if (Item != null) Tooltip.Instance?.Show(Item); }
    public void OnPointerExit(PointerEventData e) { Tooltip.Instance?.Hide(); }
}
```

`Refresh` 为每个 `ItemDef` 实例化一份预制体（宝箱物品数量小，不做对象池）。图标经 `ItemIconFactory.Get(def)`。点击 → `Take(index)` → 加入背包 / 从箱移除 / Refresh。不做拖拽（仅点击拾取，单向 箱子→背包）。

#### 4.2.4 Asmdef

`ChestPanel`（RPG.UI）引用 `Chest`（RPG.Interaction）。RPG.UI 的 asmdef 已引用 RPG.Interaction（子项目 1 已核实），无需改动。

### 4.3 场景连接

- **主场景宝箱**: `Chest` 组件 `ItemId: potion` → `ItemIds: ["potion","potion","potion"]`（3 瓶）。其余字段不变。
- **持久 `UISystem.prefab` 新增 ChestPanel 实例**: 参照 InventoryPanel 层级，挂 `ChestPanel`+`CanvasGroup`；接线 `SlotGridRoot`(GridLayoutGroup)/`SlotPrefab`(InventorySlot.prefab)/`HeaderLabel`(TMP_Text)。无需 `PlayerInventory` 引用（用 `InventoryModel.Instance`）。初始由 `UIPanel.Awake → SetClosedImmediate()` 隐藏。因在持久预制体中，任意场景的宝箱均可打开。
- **Potion.asset** 按 4.1.1 转为 `ConsumableDef`。

## 5. 数据流

```
[F near chest] → InteractionDetector.Interact → Chest.Interact
  → (first) anim+sound → ChestPanel.Instance.Open(this)
  → resolve ItemIds → ItemDef[] via InventoryModel.FindById
  → UIManager.OpenPanel (push UI ctx, unlock cursor) → Refresh → render ChestSlots

[Click chest slot] → ChestSlot.OnPointerClick → ChestPanel.Take(i)
  → InventoryModel.Add(def) → InventoryChanged → InventoryPanel.Refresh
  → _contents.RemoveAt(i) → Refresh chest

[Esc or F] → ChestPanel.Update → UIManager.ClosePanel (pop UI ctx)

[Right-click potion in backpack] → InventorySlot.OnPointerClick(Right)
  → InventoryPanel.UseItem → PlayerHealth.Heal(50)
  → HealthChanged → HUDPanel.UpdateHealth
  → InventoryModel.Remove(item) → InventoryChanged → Refresh
```

## 6. 验收标准

1. 主场景宝箱按 F → 开箱动画+音效 + 显示箱子面板（3 个药水格）。
2. 点击箱子里的药水 → 该格消失，背包对应格出现药水。
3. 按 Esc 或 F → 箱子面板关闭，鼠标锁定恢复。
4. 背包面板（B）中右键药水 → HP +50（上限 100），HUD 血条上涨，药水格清空。
5. HP 已满时右键药水 → 无变化（不消耗，Heal 早退）。
6. Console 0 红色错误。
7. 三瓶药水拿完后箱子面板显示"箱子空了"，仍可手动关闭。

## 7. 范围限定（YAGNI）

- 不做物品叠加（一瓶一格）。
- 不做箱子拿空自动关闭（手动 Esc/F）。
- 不做拖拽入箱（仅点击拾取，单向 箱子→背包）。
- 不修改背包预览相机/装备槽逻辑。
- 跨场景能力由子项目 1 持久 UI 地基提供，本子项目不在其他场景放宝箱（仅 Main 演示），但架构上任意场景可用。

## 8. 影响面（既有代码改动清单）

| 文件 | 改动 |
|---|---|
| `Data/ConsumableDef.cs` | 新增 |
| `Data/Potion.asset` | 脚本 GUID 改 ConsumableDef，加 HealAmount=50 |
| `Player/PlayerHealth.cs` | 加 `Heal(int)` |
| `UI/InventorySlot.cs` | 加 `IPointerClickHandler` 右键 |
| `UI/InventoryPanel.cs` | 加 `UseItem(InventorySlot)` |
| `Interaction/Chest.cs` | `ItemId`→`ItemIds[]`，Interact 开面板 |
| `UI/ChestPanel.cs` | 新增 |
| `UI/ChestSlot.cs` | 新增 |
| `Resources/UISystem.prefab` | 加 ChestPanel 实例并接线（持久层，跨场景） |
| `Scenes/Main.unity` | 宝箱 ItemIds×3 |

# 背包拖拽换装优化设计

- 日期：2026-07-25
- 状态：已批准（待复核）
- 范围：优化主场景 `Main.unity` 的背包面板——移除点击换装、改为纯拖拽装备/拆卸；为测试物品运行时生成简易彩色符号图标；背包网格池化复用并起用 `InventorySlot` 组件。

## 1. 背景与现有资产盘点

### 现状
- **`InventoryPanel.cs`**：暗黑式面板。左侧 = 玩家模型实时预览（`RenderTexture` + 专用预览相机 + `Preview` 层，打开时把玩家模型挪到该层）；右侧 = 已装备槽（Weapon/Shield）+ 背包网格。
- **换装交互全靠点击**：
  - 点装备槽 → `OnEquipSlotClicked` → `em.Unequip` → 回背包。
  - 点背包物品 → `OnBackpackItemClicked` → `Model.Remove` → 同槽旧装备回背包 → `em.Equip`。
- **性能/结构问题**：`RefreshBackpack` 每次都 `Destroy` 全部格子再 `Instantiate` 重建；`InventorySlot.cs`（已有 `Icon` Image + hover Tooltip）未被 `InventoryPanel` 使用，反而用 `EquipmentSlotButton.prefab`（Button + TMP_Text，无 Icon Image）。
- **图标全空**：`ItemDef.Icon` 字段存在，但所有物品 asset 的 `Icon: {fileID: 0}`，无任何图标素材。
- **测试物品**：`axe_A`/`sword_A`（Weapon）、`shield_A`/`shield_B`（Shield）、`Sword`（普通 Item）、`Potion`（消耗品）。
- **`EquipmentPanel.cs`**：已废弃空壳，不参与。
- **`EquipmentManager.cs`**：`Equip/Unequip` + `EquipmentChanged` 事件总线，模块化网格切换（按 `MeshName` 显隐角色内置网格）。不改。

### 关键约束
- 用户已确认：纯拖拽（移除点击换装）；运行时生成彩色符号图标；网格池化 + 起用 `InventorySlot`；保留左侧模型预览；用 EventSystem 拖拽接口。

## 2. 决策

1. **交互**：移除 `OnEquipSlotClicked`/`OnBackpackItemClicked`，装备/拆卸完全由拖拽完成。
2. **拖拽架构**：EventSystem 接口（`IBeginDragHandler/IDragHandler/IEndDragHandler/IDropHandler`）+ 共享拖拽幽灵。与现有 `InventorySlot`（已用 `IPointerEnter/Exit`）风格一致。
3. **图标**：`ItemIconFactory` 运行时按 `ItemId` 生成并缓存 64×64 Sprite；`ItemDef.Icon` 非空时优先用真图标（留手动替换口子）。
4. **网格**：固定 N 槽位池化，`Refresh` 只填 Icon/Item，不再 Destroy/Instantiate。起用 `InventorySlot` 组件承载槽位。
5. **预览**：不动。左侧模型预览（RenderTexture + Preview 层）保留。
6. **跨槽类型**：盾拖到 Weapon 槽等不合法操作 → 拒绝（不动、幽灵复位）。
7. **背包内重排**：不做（no-op）。

## 3. 设计

### 3.1 图标工厂 — `ItemIconFactory.cs`（新增）
静态类，`Assets/RPG/Scripts/UI/ItemIconFactory.cs`。

```csharp
public static class ItemIconFactory
{
    static readonly Dictionary<string, Sprite> _cache = new();
    public static Sprite Get(ItemDef def)
    {
        if (def == null) return null;
        if (def.Icon != null) return def.Icon;            // 手动图标优先
        if (_cache.TryGetValue(def.ItemId, out var s)) return s;
        s = Render(def);
        _cache[def.ItemId] = s;
        return s;
    }
    static Sprite Render(ItemDef def) { /* Texture2D 64×64, SetPixel 画底色 + 符号, Sprite.Create */ }
}
```

- **符号规则**（按类型 + 名字）：
  - `EquipmentDef` + `Slot==Weapon`：名字含 `axe` → 画斧符号，否则剑符号；底色钢蓝 `(0.25, 0.35, 0.55)`。
  - `EquipmentDef` + `Slot==Shield`：盾符号；底色棕 `(0.45, 0.30, 0.18)`。
  - 其余（Potion 等）：药水瓶符号；底色暗红 `(0.55, 0.18, 0.18)`。
- 符号用白色/浅色像素在 64×64 网格上手绘简笔形状（剑=竖线+横档，斧=柄+斧头块，盾=盾形轮廓，药水=瓶身+瓶颈）。
- `Texture2D` 用 `FilterMode.Point`、`Sprite.Create` 设 pivot `(0.5, 0.5)`。

### 3.2 拖拽幽灵 — `DragGhost.cs`（新增）
挂背包 Canvas 根上的单例 `Image`，`Assets/RPG/Scripts/UI/DragGhost.cs`。

```csharp
public class DragGhost : MonoBehaviour
{
    public static DragGhost Instance;
    Image _img; RectTransform _rt;
    void Awake() { Instance = this; _img = GetComponent<Image>(); _rt = (RectTransform)transform; _img.color = new(1,1,1,0); }
    public void Show(Sprite s) { _img.sprite = s; _img.color = Color.white; _rt.position = Input.mousePosition; }
    public void SetPos(Vector2 p) => _rt.position = p;
    public void Hide() => _img.color = new(1,1,1,0);
}
```

- **`RaycastTarget = false`**（Inspector 设或代码设），确保不挡 `OnDrop` 命中目标槽。
- 渲染在最上层（作为 Canvas 最后子物体 / `overrideSorting`）。

### 3.3 槽位 — `InventorySlot.cs`（改造）
`Assets/RPG/Scripts/UI/InventorySlot.cs`，新增槽位身份 + 4 个拖拽接口：

```csharp
public enum SlotKind { Backpack, Equip }
public class InventorySlot : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public Image Background;   // 槽底（RaycastTarget=true，挡射线）
    public Image Icon;        // 物品图标（RaycastTarget=false）
    public TMP_Text Label;    // 可选：空装备槽名/数量
    public ItemDef Item;
    public SlotKind Kind;
    public string EquipKey;   // Weapon/Shield（仅 Equip）
    public int Index;         // 背包格序号（仅 Backpack）

    InventoryPanel _panel;
    public void Init(InventoryPanel p) { _panel = p; }

    public void OnPointerEnter(PointerEventData e) { if (Item != null) Tooltip.Instance.Show(Item); }
    public void OnPointerExit(PointerEventData e) { Tooltip.Instance.Hide(); }

    public void OnBeginDrag(PointerEventData e)
    {
        if (Item == null) { e.Use(); return; }  // 空槽不允许拖起
        _panel.BeginDrag(this);
    }
    public void OnDrag(PointerEventData e) => DragGhost.Instance?.SetPos(e.position);
    public void OnEndDrag(PointerEventData e) => _panel.EndDrag();
    public void OnDrop(PointerEventData e) => _panel.DropOnto(this);
}
```

- 槽位只报事件，**不做移动逻辑**（逻辑在 `InventoryPanel`）。
- `Icon` 的 sprite 由 `Refresh` 时设 `ItemIconFactory.Get(Item)`；空槽 `Icon.enabled = false`。

### 3.4 面板控制器 — `InventoryPanel.cs`（重写背包区）
改动集中在背包/装备槽构建与拖拽移动；预览部分不动。

**构建（池化）**：
```csharp
public int BackpackCapacity = 24;
public GameObject SlotPrefab;          // InventorySlot.prefab

void BuildBackpack()
{
    for (int i = 0; i < BackpackCapacity; i++)
    {
        var go = Instantiate(SlotPrefab, SlotGridRoot);
        var slot = go.GetComponent<InventorySlot>();
        slot.Init(this);
        slot.Kind = SlotKind.Backpack;
        slot.Index = i;
        _backpackSlots.Add(slot);
    }
}
void BuildEquipSlots()
{
    foreach (var key in EquipSlots) // {"Weapon","Shield"}
    {
        var go = Instantiate(SlotPrefab, EquipSlotsRoot);
        var slot = go.GetComponent<InventorySlot>();
        slot.Init(this);
        slot.Kind = SlotKind.Equip;
        slot.EquipKey = key;
        _equipSlots[key] = slot;
    }
}
```

**Refresh（只填数据，不重建）**：
```csharp
void RefreshBackpack()
{
    for (int i = 0; i < _backpackSlots.Count; i++)
    {
        var s = _backpackSlots[i];
        var item = (Model != null && i < Model.Items.Count) ? Model.Items[i] : null;
        s.Item = item;
        if (item == null) { s.Icon.enabled = false; s.Label?.SetText(""); continue; }
        s.Icon.enabled = true;
        s.Icon.sprite = ItemIconFactory.Get(item);
        s.Label?.SetText(item is EquipmentDef ? "[E]" : "");
    }
}
void RefreshEquipSlots()
{
    var em = EquipmentManager.Instance;
    foreach (var kv in _equipSlots)
    {
        var s = kv.Value;
        string id = em != null && em.Current.TryGetValue(kv.Key, out var x) ? x : null;
        var def = id != null ? em.FindDef(id) : null;
        s.Item = def;
        if (def == null) { s.Icon.enabled = false; s.Label?.SetText(kv.Key); }
        else { s.Icon.enabled = true; s.Icon.sprite = ItemIconFactory.Get(def); s.Label?.SetText(""); }
    }
}
```

**拖拽移动逻辑**：
```csharp
InventorySlot _dragSource;
public void BeginDrag(InventorySlot s)
{
    _dragSource = s;
    DragGhost.Instance?.Show(ItemIconFactory.Get(s.Item));
}
public void EndDrag() { _dragSource = null; DragGhost.Instance?.Hide(); }

public void DropOnto(InventorySlot dst)
{
    var src = _dragSource;
    if (src == null || src == dst) return;
    var em = EquipmentManager.Instance;
    var model = Model;
    if (em == null || model == null) return;

    if (src.Kind == SlotKind.Backpack && dst.Kind == SlotKind.Equip)
    {
        var eq = src.Item as EquipmentDef;
        if (eq == null || eq.Slot != dst.EquipKey) return;          // 类型不符 → 拒绝
        model.Remove(eq);
        if (em.Current.TryGetValue(dst.EquipKey, out var oldId))
        {
            var oldDef = em.FindDef(oldId);
            if (oldDef != null) model.Add(oldDef);
        }
        em.Equip(eq);
    }
    else if (src.Kind == SlotKind.Equip && dst.Kind == SlotKind.Backpack)
    {
        if (!em.Current.TryGetValue(src.EquipKey, out var id)) return;
        var def = em.FindDef(id);
        em.Unequip(src.EquipKey);
        if (def != null) model.Add(def);
    }
    else if (src.Kind == SlotKind.Equip && dst.Kind == SlotKind.Equip)
    {
        return;  // 跨装备槽类型不合法 → 拒绝
    }
    // 背包→背包：no-op
}
```

- 移动成功后 `EquipmentChanged`/`InventoryChanged` 事件触发 `Refresh`（既有订阅），无需手动调。
- 删除 `OnEquipSlotClicked`/`OnBackpackItemClicked`/`BuildEquipSlots`(旧) 中 `onClick` 绑定。

### 3.5 预制体 — `InventorySlot.prefab`（新增）
`Assets/RPG/Prefabs/UI/InventorySlot.prefab`：
- 根 `GameObject` + `RectTransform`（约 80×80）+ `Image`（暗底 `Background`，`RaycastTarget=true`）+ `InventorySlot` 脚本。
- 子 `Icon`：`Image`（`RaycastTarget=false`），`Background` 引用指向根 Image。
- 子 `Label`：`TMP_Text`（可选，`RaycastTarget=false`）。
- 不再使用 `EquipmentSlotButton.prefab`（保留文件不删，避免破坏旧引用，但 `InventoryPanel` 不再引用它）。

### 3.6 场景重接 — `Main.unity`
- `InventoryPanel` 物体：
  - `SlotGridRoot`（GridLayoutGroup）下不再预放格子，`InventoryPanel.Start` 池化生成。
  - `EquipSlotsRoot` 下不再预放 `EquipmentSlotButton`，`Start` 生成 2 个 `InventorySlot`。
  - 挂 `DragGhost` 子物体（Canvas 根下，Image，`RaycastTarget=false`）。
  - `InventoryPanel.SlotPrefab` 引用指向新 `InventorySlot.prefab`。
- Canvas 需有 `GraphicRaycaster`（既有应已具备，缺失则补）。

## 4. 数据流

```
拖起背包物品
  → InventorySlot.OnBeginDrag → InventoryPanel.BeginDrag → DragGhost.Show(图标)
拖动 → OnDrag → DragGhost.SetPos(鼠标)
松开在 Weapon 槽
  → 目标槽 OnDrop → InventoryPanel.DropOnto(dst)
  → eq.Slot==dst.EquipKey? → Model.Remove(eq)
  → (旧装备) em.Unequip + Model.Add(旧)  → em.Equip(eq)
  → EventBus: EquipmentChanged → Refresh(装备槽+背包)
  → 模型预览: EquipmentManager 切网格显隐（既有）

拖起已装备槽 → 松开在背包网格
  → DropOnto → em.Unequip(src.EquipKey) + Model.Add(被卸装备)
  → EventBus: EquipmentChanged/InventoryChanged → Refresh
```

## 5. 涉及文件

**新增**
| 文件 | 说明 |
|---|---|
| `Assets/RPG/Scripts/UI/ItemIconFactory.cs` | 运行时按 ItemId 生成并缓存 64×64 符号 Sprite |
| `Assets/RPG/Scripts/UI/DragGhost.cs` | 拖拽幽灵单例 Image（不挡射线） |
| `Assets/RPG/Prefabs/UI/InventorySlot.prefab` | 槽位预制体（Background+Icon+Label，无 Button） |

**改动**
| 文件 | 改动 |
|---|---|
| `Assets/RPG/Scripts/UI/InventorySlot.cs` | 加 `SlotKind`/`EquipKey`/`Index`/`Item` + 4 个拖拽接口 + `Init` |
| `Assets/RPG/Scripts/UI/InventoryPanel.cs` | 池化构建 + 移除点击处理 + 拖拽移动逻辑 + Refresh 改填充 |
| `Assets/RPG/Scenes/Main.unity` | 重接 InventoryPanel（池化网格、2 装备槽、DragGhost、SlotPrefab 引用） |

**不动**
- `EquipmentManager.cs`、`InventoryModel.cs`、`ItemDef.cs`/`EquipmentDef.cs`、预览相机/层逻辑、`Tooltip.cs`。

## 6. 验收标准

1. B 键开关背包，左侧模型预览正常。
2. 背包物品显示彩色符号图标（剑/斧/盾/药水），装备槽有图标、空装备槽显示槽位名（Weapon/Shield）。
3. 拖背包武器到 Weapon 槽 → 装备，预览模型显示对应武器；旧武器（若有）回背包。
4. 拖盾到 Weapon 槽 → 拒绝（无变化）。
5. 拖已装备槽到背包网格 → 卸下回背包，预览模型空手。
6. hover 物品显示 Tooltip；拖拽幽灵跟随鼠标、松开自动隐藏、不挡 OnDrop 射线。
7. 多次开关/换装后面板无格子泄漏（池化稳定）。
8. Play 模式 Console 零红色错误。
9. 与既有攻击/受击/敌人/对话功能互不干扰。

## 7. 不在范围内

- 物品堆叠/数量、背包排序、拖拽到地面丢弃、消耗品使用逻辑、多套装备预设。
- `InventoryModel` 拆成纯数据 API（用户选择只到池化层，不做 Model 重构）。
- 背包内拖拽重排。
- 编辑器侧把图标烘焙进 asset（运行时生成即可）。

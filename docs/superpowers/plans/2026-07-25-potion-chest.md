# 药水效果与宝箱浏览面板（子项目 2）实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 为药水添加"右键使用恢复 50 HP"效果，并重新设计宝箱为"按 F 打开浏览面板、点击拾取"的暗黑式交互。主场景宝箱放 3 瓶药水。

**Architecture:** 新增 `ConsumableDef : ItemDef`（镜像 `EquipmentDef`）承载 `HealAmount`；`PlayerHealth.Heal` 提供治疗路径；`InventorySlot` 右键 → `InventoryPanel.UseItem` 消耗药水。`Chest` 改为 `string[] ItemIds` + 打开 `ChestPanel`（持久 `UISystem.prefab` 中单例）；`ChestSlot` 点击 → `Take` 加入背包。沿用现有 EventBus/UIManager 栈/ItemIconFactory。

**Tech Stack:** Unity 2022（URP）/ C# / TMP / Unity MCP（manage_asset, manage_scene, manage_gameobject, manage_components, manage_ui, manage_prefabs, execute_code, read_console, refresh_unity, manage_editor）/ 现有 EventBus + UIManager 栈 + 持久 UISystem.prefab（子项目 1 地基）。

**Spec:** `docs/superpowers/specs/2026-07-25-potion-chest-design.md`

## Global Constraints

- 命名空间沿用：`RPG.Data`（ConsumableDef）/ `RPG.UI`（ChestPanel/ChestSlot/InventorySlot/InventoryPanel）/ `RPG.Player`（PlayerHealth）/ `RPG.Interaction`（Chest）。
- asmdef 不改：RPG.UI 已引用 RPG.Interaction（子项目 1 核实）；RPG.Data 无引用（ConsumableDef 不依赖其它）。
- EventBus 事件不变：`HealthChanged`（治疗复用）/ `ItemPickedUp`（Chest 不再用，但事件保留供其它路径）/ `InventoryChanged`。
- 命名/文案沿用既有中文风格（"按 F 开启宝箱" / "箱子空了" / "Restores 50 HP when consumed."）。
- Console 0 红色为硬验收线。
- 子项目 1 地基（持久 UISystem.prefab + InventoryModel.Instance 单例 + Bootstrap DontDestroyOnLoad）已完成并验证；ChestPanel 挂入持久预制体，跨场景可用。
- 提交信息末尾附 `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`。
- **提交卫生：** 仅 `git add` 本任务明确列出的代码/资产/场景文件。**不要** `git add` `.superpowers/` 下任何文件（scratch）；不要 add 一次性 Editor 构建脚本（用完即删）。

---

## File Structure

| 文件 | 责任 | 改动 |
|---|---|---|
| `Data/ConsumableDef.cs` | 消耗品定义（HealAmount） | 新增 |
| `Data/Potion.asset` | 药水资产 | 脚本 GUID 改 ConsumableDef，加 HealAmount=50 |
| `Player/PlayerHealth.cs` | 玩家血量 | 加 `Heal(int)` |
| `UI/InventorySlot.cs` | 背包格 | 加 `IPointerClickHandler` 右键 |
| `UI/InventoryPanel.cs` | 背包面板 | 加 `UseItem(InventorySlot)` |
| `Interaction/Chest.cs` | 宝箱交互 | `ItemId`→`ItemIds[]`，Interact 开面板 |
| `UI/ChestPanel.cs` | 宝箱浏览面板 | 新增 |
| `UI/ChestSlot.cs` | 宝箱格（点击拾取） | 新增 |
| `Resources/UISystem.prefab` | 持久 UI 根 | 加 ChestPanel 实例并接线 |
| `Scenes/Main.unity` | 主场景 | 宝箱 ItemIds×3 |

---

### Task 1: ConsumableDef 数据层 + Potion.asset 转换

**Files:**
- Create: `Assets/RPG/Scripts/Data/ConsumableDef.cs`
- Modify: `Assets/RPG/Data/Potion.asset`

**Interfaces:**
- Produces: `RPG.Data.ConsumableDef : RPG.Data.ItemDef` with `public int HealAmount = 50;`。`Potion.asset` 的 `m_Script` 指向 ConsumableDef（GUID 在创建脚本后由 Unity 生成，需写入 asset）。`InventoryModel.AllItemDefs` 已含 Potion.asset，`FindById("potion")` 仍命中（ItemId 不变）。

- [ ] **Step 1: 创建 ConsumableDef.cs**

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

- [ ] **Step 2: 编译 + 拿到 ConsumableDef 脚本 GUID**

Run (MCP): `refresh_unity` (compile=request, wait_for_ready=true) → `read_console` (types=["error"], count="20")
Expected: 0 红色。

读 ConsumableDef.cs.meta 获取 GUID：
```bash
grep "^guid" Assets/RPG/Scripts/Data/ConsumableDef.cs.meta
```
记下该 GUID（下步骤用）。

- [ ] **Step 3: 转换 Potion.asset 为 ConsumableDef**

用 `execute_code`（C# 6 codedom，注意语法）或直接编辑 YAML：把 `Assets/RPG/Data/Potion.asset` 的 `m_Script` 的 `guid` 从 `419b4aac23bf9b543905e972e6d7985c`（ItemDef）改为 ConsumableDef 的 GUID，并在 `m_EditorClassIdentifier` 下新增 `HealAmount: 50`。`ItemId/DisplayName/Description/Icon` 不变。

execute_code 方式（推荐，安全）：
```csharp
var path = "Assets/RPG/Data/Potion.asset";
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>(path);
// 强制以 ConsumableDef 重新导入：先改 m_Script 引用再 reimport
UnityEngine.Debug.Log("[VERIFY] Potion asset type = " + so.GetType().Name);
return so.GetType().Name;
```
注意：直接改脚本 GUID 需要编辑 .asset YAML。最稳妥：用文本编辑/Edit 工具改 `Assets/RPG/Data/Potion.asset` 的两处（m_Script guid + 加 HealAmount 行），然后 `refresh_unity`。改后 `execute_code` 读 `so as RPG.Data.ConsumableDef`，确认 `HealAmount==50`。

- [ ] **Step 4: 验证转换**

```csharp
var path = "Assets/RPG/Data/Potion.asset";
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<RPG.Data.ConsumableDef>(path);
UnityEngine.Debug.Log("[VERIFY] Potion as ConsumableDef: " + (so != null) + " HealAmount=" + (so != null ? so.HealAmount : -1) + " ItemId=" + (so != null ? so.ItemId : "?"));
return so != null ? so.HealAmount.ToString() : "null";
```
Expected: `Potion as ConsumableDef: True HealAmount=50 ItemId=potion`。

- [ ] **Step 5: 提交**

```bash
git add Assets/RPG/Scripts/Data/ConsumableDef.cs Assets/RPG/Scripts/Data/ConsumableDef.cs.meta Assets/RPG/Data/Potion.asset
git commit -m "feat(data): ConsumableDef + Potion.asset converted (HealAmount=50)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```
确认 `git show --stat HEAD` 仅含上述文件，无 scratch。

---

### Task 2: PlayerHealth.Heal 治疗路径

**Files:**
- Modify: `Assets/RPG/Scripts/Player/PlayerHealth.cs`

**Interfaces:**
- Produces: `public void PlayerHealth.Heal(int amount)` —— 钳制到 `PlayerMaxHP`，更新 `GameState.PlayerHP`，发 `HealthChanged`。死亡或满血早退（不消耗）。HUDPanel 已订阅 `HealthChanged` 且仅对 `PlayerHealth` 目标刷新，血条自动更新。

- [ ] **Step 1: 加 Heal 方法**

在 `PlayerHealth` 类内（`TakeDamage` 之后）加：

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

`HealthChanged` struct 在 `RPG.Gameplay` 命名空间；`PlayerHealth` 已 `using RPG.Gameplay;`（既有 TakeDamage 已用之），无需新增 using。

- [ ] **Step 2: 编译 + Play 验证治疗**

Run: `refresh_unity` (compile=request) → `read_console` (error) → `manage_scene` (load Main) → `manage_editor` (play)
execute_code 验证：
```csharp
// 先扣血再治疗，验证 HUD 血条逻辑路径
var gs = RPG.Core.GameState.Instance;
gs.PlayerHP = 30;  // 受伤
var ph = UnityEngine.Object.FindObjectOfType<RPG.Player.PlayerHealth>();
ph.Heal(50);
UnityEngine.Debug.Log("[VERIFY] HP after Heal(50) from 30 = " + gs.PlayerHP + " (expect 80)");
// 满血早退
gs.PlayerHP = gs.PlayerMaxHP;
ph.Heal(50);
UnityEngine.Debug.Log("[VERIFY] HP at max + Heal(50) = " + gs.PlayerHP + " (expect " + gs.PlayerMaxHP + ", no over)");
return gs.PlayerHP.ToString();
```
Expected: `HP after Heal = 80`；满血 Heal 不超上限。→ `read_console` (error) → 0 红 → `manage_editor` (stop)

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Player/PlayerHealth.cs
git commit -m "feat(player): PlayerHealth.Heal for potion/consumable use

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 3: 背包右键使用药水（InventorySlot + InventoryPanel.UseItem）

**Files:**
- Modify: `Assets/RPG/Scripts/UI/InventorySlot.cs`
- Modify: `Assets/RPG/Scripts/UI/InventoryPanel.cs`

**Interfaces:**
- Consumes: `PlayerHealth.Instance.Heal(int)`（Task 2）、`InventoryModel.Remove(ItemDef)`（既有）、`ConsumableDef.HealAmount`（Task 1）。
- Produces: `InventorySlot.OnPointerClick`（右键 → `_panel.UseItem(this)`）、`InventoryPanel.UseItem(InventorySlot)`（消耗品 → Heal + Remove）。

- [ ] **Step 1: InventorySlot 加 IPointerClickHandler**

在 `InventorySlot` 的接口列表加 `IPointerClickHandler`（既有 `, IPointerExitHandler, IBeginDragHandler, ...`）。加方法：

```csharp
public void OnPointerClick(PointerEventData e)
{
    if (e.button != PointerEventData.InputButton.Right) return;
    _panel?.UseItem(this);
}
```

`PointerEventData` 在 `UnityEngine.EventSystems`（已 using）。右键不触发 `IBeginDragHandler`（拖拽仅左键起），与装备拖拽零冲突。

- [ ] **Step 2: InventoryPanel 加 UseItem**

在 `InventoryPanel` 类内加：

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

`InventoryPanel` 已 `using RPG.Player;`（既有 `using RPG.Player;`）和 `using RPG.Data;`，`PlayerHealth.Instance` 可达。

- [ ] **Step 3: 编译 + Play 验证右键使用**

Run: `refresh_unity` (compile) → `read_console` (error) → `manage_scene` (load Main) → `manage_editor` (play)
execute_code 验证（不经 UI 点击，直接调 UseItem 逻辑路径，因为模拟右键点击较复杂）：
```csharp
// 给背包加一瓶药水，扣血，调 UseItem，验证 HP 上升 + 药水被移除
var inv = RPG.UI.InventoryModel.Instance;
var gs = RPG.Core.GameState.Instance;
gs.PlayerHP = 40;
int before = inv.Items.Count;
// 找背包里第一个 ConsumableDef
RPG.Data.ItemDef potion = null;
foreach (var it in inv.Items) { if (it is RPG.Data.ConsumableDef) { potion = it; break; } }
if (potion == null) { UnityEngine.Debug.Log("[VERIFY] no consumable in inventory"); return "no-potion"; }
var panel = UnityEngine.Object.FindObjectOfType<RPG.UI.InventoryPanel>();
// 找到持有该 potion 的 backpack slot
RPG.UI.InventorySlot target = null;
var slots = panel.GetComponentsInChildren<RPG.UI.InventorySlot>(true);
foreach (var sl in slots) { if (sl.Item == potion) { target = sl; break; } }
if (target == null) { UnityEngine.Debug.Log("[VERIFY] slot not found"); return "no-slot"; }
panel.UseItem(target);
UnityEngine.Debug.Log("[VERIFY] HP 40->" + gs.PlayerHP + " (expect 90) | Items.Count " + before + "->" + inv.Items.Count + " (expect " + (before-1) + ")");
return "hp=" + gs.PlayerHP + " count=" + inv.Items.Count;
```
Expected: HP=90，Items.Count 减 1。→ 0 红 → stop

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/InventorySlot.cs Assets/RPG/Scripts/UI/InventoryPanel.cs
git commit -m "feat(ui): right-click consumable in backpack to heal

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 4: Chest 改为多物品 + 开面板

**Files:**
- Modify: `Assets/RPG/Scripts/Interaction/Chest.cs`

**Interfaces:**
- Consumes: `ChestPanel.Instance.Open(this)`（Task 5）。
- Produces: `Chest.ItemIds` (`string[]`)、`Chest.Interact()` 调 `ChestPanel.Instance?.Open(this)`。移除 `EventBus.Publish(ItemPickedUp)` 自动拾取。

- [ ] **Step 1: 改 Chest.cs**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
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
}
```

注意：`ChestPanel` 在 `RPG.UI` 命名空间；`Chest` 在 `RPG.Interaction`。RPG.Interaction 不引用 RPG.UI（会成环：UI→Interaction→UI）。但 `ChestPanel.Instance?.Open(this)` 是**单例静态访问**，编译期需可见类型 `RPG.UI.ChestPanel`。

**asmdef 检查**：RPG.Interaction 当前引用 `RPG.Core/RPG.Data/RPG.UIMessages`，**不引用 RPG.UI**。要让 `Chest` 编译期看到 `ChestPanel`，需让 RPG.Interaction 引用 RPG.UI —— 但这会形成 UI→Interaction→UI 循环。

**解法（避免循环）**：不在 Chest 里直接引用 `ChestPanel` 类型。改用反射或事件：
- 方案 a（推荐）：`ChestPanel` 在 `RPG.UIMessages`（或新消息）定义一个静态委托/事件 `Action<Chest> OnOpenRequested`，Chest 触发事件；ChestPanel 订阅。但 UIMessages 不引用 Interaction（Chest 类型）。
- 方案 b（最简，沿用项目反射风格）：`Chest.Interact` 用反射调 `RPG.UI.ChestPanel.Instance.Open(this)`，传 `this`（Chest 是 MonoBehaviour，作为 object 传）。ChestPanel.Open 接收 `object` 或 `Chest`？ChestPanel 在 UI，可见 Interaction 类型（UI→Interaction 已引用），故 ChestPanel.Open(Chest) 签名 OK；Chest 端用反射调它，不需编译期引用 ChestPanel 类型。

采用方案 b（与 SceneLoader 反射调 UIManager/SaveApplier 同风格）：

```csharp
public void Interact()
{
    if (!_opened)
    {
        _opened = true;
        if (_anim != null) _anim.SetTrigger("Open");
        if (OpenSound != null) AudioSource.PlayClipAtPoint(OpenSound, transform.position);
    }
    // 反射调 ChestPanel.Instance.Open(this)，避免 Interaction→UI 引用环
    var t = System.Type.GetType("RPG.UI.ChestPanel, RPG.UI");
    if (t != null)
    {
        var inst = t.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
        t.GetMethod("Open", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.Invoke(inst, new object[] { this });
    }
}
```

- [ ] **Step 2: 编译 + 0 红**

Run: `refresh_unity` (compile) → `read_console` (error)
Expected: 0 红（ChestPanel 尚未创建，但反射GetType返回 null 时安全跳过；编译不依赖 ChestPanel 存在）。注：此步仅编译，运行时 Open 会因 ChestPanel.Instance==null 而 no-op，待 Task 5/6 完成。

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Interaction/Chest.cs
git commit -m "feat(interaction): Chest holds ItemIds[] + opens panel (reflection)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 5: ChestPanel + ChestSlot 脚本

**Files:**
- Create: `Assets/RPG/Scripts/UI/ChestPanel.cs`
- Create: `Assets/RPG/Scripts/UI/ChestSlot.cs`

**Interfaces:**
- Consumes: `Chest.ItemIds`（Task 4，经 `object` 反射传入的 `Chest` 实例）、`InventoryModel.Instance.FindById/Add`（子项目 1）、`UIManager.Instance.OpenPanel/ClosePanel`（既有）、`ItemIconFactory.Get`（既有）、`Tooltip.Instance`（既有）、`InputRouter`（既有）。
- Produces: `ChestPanel.Instance.Open(Chest)`（被 Task 4 反射调用）、`ChestPanel.Take(int)`、`ChestSlot`（被 Refresh 实例化挂在 InventorySlot.prefab 上）。

- [ ] **Step 1: 创建 ChestPanel.cs**

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Data;
using RPG.Interaction;

namespace RPG.UI
{
    /// <summary>宝箱浏览面板：点击格子拾取到背包。挂入持久 UISystem.prefab（跨场景）。</summary>
    public class ChestPanel : UIPanel
    {
        public static ChestPanel Instance { get; private set; }
        public Transform SlotGridRoot;      // GridLayoutGroup 容器
        public GameObject SlotPrefab;        // InventorySlot.prefab（运行时加 ChestSlot 组件）
        public TMP_Text HeaderLabel;

        readonly List<ItemDef> _contents = new List<ItemDef>();
        Chest _chest;

        protected override void Awake() { Instance = this; base.Awake(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Open(Chest chest)
        {
            _chest = chest;
            _contents.Clear();
            var inv = InventoryModel.Instance;
            if (chest != null && inv != null)
            {
                foreach (var id in chest.ItemIds)
                {
                    var def = inv.FindById(id);
                    if (def != null) _contents.Add(def);
                }
            }
            if (UIManager.Instance != null) UIManager.Instance.OpenPanel(this);
            Refresh();
        }

        public void Take(int index)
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
            {
                if (UIManager.Instance != null) UIManager.Instance.ClosePanel();
            }
        }

        void Refresh()
        {
            if (SlotGridRoot == null) return;
            // 清旧槽
            for (int i = SlotGridRoot.childCount - 1; i >= 0; i--)
            {
                var go = SlotGridRoot.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(go);
                else DestroyImmediate(go);
            }
            // 按需实例化
            if (SlotPrefab != null)
            {
                for (int i = 0; i < _contents.Count; i++)
                {
                    var go = Instantiate(SlotPrefab, SlotGridRoot);
                    var cs = go.GetComponent<ChestSlot>();
                    if (cs == null) cs = go.AddComponent<ChestSlot>();
                    cs.Init(this, i);
                    cs.Item = _contents[i];
                    if (cs.Icon != null)
                    {
                        cs.Icon.enabled = true;
                        cs.Icon.sprite = ItemIconFactory.Get(_contents[i]);
                    }
                }
            }
            if (HeaderLabel != null)
                HeaderLabel.text = _contents.Count == 0 ? "箱子空了" : "宝箱";
        }
    }
}
```

- [ ] **Step 2: 创建 ChestSlot.cs**

```csharp
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Data;

namespace RPG.UI
{
    /// <summary>宝箱格子：点击拾取到背包。复用 InventorySlot.prefab 视觉，运行时加此组件。</summary>
    public class ChestSlot : MonoBehaviour,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Image Icon;
        public ItemDef Item;
        ChestPanel _panel;
        int _index;

        public void Init(ChestPanel p, int i) { _panel = p; _index = i; }

        public void OnPointerClick(PointerEventData e)
        {
            _panel?.Take(_index);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (Item != null) Tooltip.Instance?.Show(Item);
        }

        public void OnPointerExit(PointerEventData e)
        {
            Tooltip.Instance?.Hide();
        }
    }
}
```

- [ ] **Step 3: 编译 + 0 红**

Run: `refresh_unity` (compile) → `read_console` (error)
Expected: 0 红。注：ChestPanel 仍无场景实例（Task 6 挂入预制体），Instance==null，Chest.Interact 反射调用 no-op。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/ChestPanel.cs Assets/RPG/Scripts/UI/ChestPanel.cs.meta Assets/RPG/Scripts/UI/ChestSlot.cs Assets/RPG/Scripts/UI/ChestSlot.cs.meta
git commit -m "feat(ui): ChestPanel + ChestSlot (click-to-take browse panel)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 6: ChestPanel 挂入持久 UISystem.prefab

**Files:**
- Modify: `Assets/Resources/UISystem.prefab`

**Interfaces:** 无新接口。ChestPanel 实例 + CanvasGroup + 接线（SlotGridRoot/SlotPrefab/HeaderLabel）在持久预制体内。

- [ ] **Step 1: 在 UISystem.prefab 的 Canvas 下新建 ChestPanel 子物体**

用 `execute_code`（C# 6 codedom）或 manage_gameobject 在 `Assets/Resources/UISystem.prefab` 的 Canvas 下加一个空 GameObject `ChestPanel`，挂 `RPG.UI.ChestPanel` + `CanvasGroup`。

execute_code 方式（编辑预制体）：
```csharp
var path = "Assets/Resources/UISystem.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
// 找 Canvas
UnityEngine.Canvas canvas = root.GetComponentInChildren<Canvas>();
var go = new UnityEngine.GameObject("ChestPanel", typeof(UnityEngine.RectTransform));
go.transform.SetParent(canvas.transform, false);
var rt = (UnityEngine.RectTransform)go.transform;
rt.anchorMin = new UnityEngine.Vector2(0.5f, 0.5f);
rt.anchorMax = new UnityEngine.Vector2(0.5f, 0.5f);
rt.sizeDelta = new UnityEngine.Vector2(600, 400);
var cp = go.AddComponent<RPG.UI.ChestPanel>();
var cg = go.AddComponent<UnityEngine.CanvasGroup>();
// 子：HeaderLabel + SlotGridRoot
var hdr = new UnityEngine.GameObject("HeaderLabel", typeof(RectTransform), typeof(TMPro.TMP_Text));
hdr.transform.SetParent(go.transform, false);
var grid = new UnityEngine.GameObject("SlotGridRoot", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup));
grid.transform.SetParent(go.transform, false);
// 接线（需先获取 InventorySlot.prefab 引用）
var slotPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/RPG/Prefabs/UI/InventorySlot.prefab");
cp.SlotGridRoot = grid.transform;
cp.SlotPrefab = slotPrefab;
cp.HeaderLabel = hdr.GetComponent<TMPro.TMP_Text>();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEngine.Debug.Log("[VERIFY] ChestPanel added to UISystem.prefab");
return "saved";
```
注意 codedom C# 6：`new UnityEngine.GameObject(...)` 用显式类型，避免 target-typed new。TMP_Text 子物体需正确初始化（可简化为后续 manage_ui 接线）。若 codedom 拒绝某些语法，拆步或用 manage_ui/manage_gameobject MCP 补接线。

- [ ] **Step 2: 验证预制体含 ChestPanel**

```csharp
var path = "Assets/Resources/UISystem.prefab";
var root = UnityEditor.AssetDatabase.LoadAssetContents(path); // 修正见下
// 或用 Resources.Load
var prefab = UnityEngine.Resources.Load<UnityEngine.GameObject>("UISystem");
var cp = prefab.GetComponentInChildren<RPG.UI.ChestPanel>(true);
UnityEngine.Debug.Log("[VERIFY] UISystem has ChestPanel = " + (cp != null) + " | SlotGridRoot=" + (cp != null && cp.SlotGridRoot != null) + " | SlotPrefab=" + (cp != null && cp.SlotPrefab != null));
return cp != null ? "ok" : "missing";
```
Expected: `has ChestPanel = True`，三个字段接线非空。

- [ ] **Step 3: 编译 + Play 验证 Bootstrap 加载含 ChestPanel 的预制体**

Run: `refresh_unity` (compile) → `manage_scene` (load Main) → `manage_editor` (play) → 3s
execute_code：
```csharp
var cp = UnityEngine.Object.FindObjectOfType<RPG.UI.ChestPanel>();
UnityEngine.Debug.Log("[VERIFY] runtime ChestPanel.Instance = " + (RPG.UI.ChestPanel.Instance != null) + " root=UISystem? " + (cp != null && cp.transform.root.name == "UISystem"));
return cp != null ? cp.transform.root.name : "null";
```
Expected: `ChestPanel.Instance = True root=UISystem? True`。→ 0 红 → stop

- [ ] **Step 4: 提交**

```bash
git add Assets/Resources/UISystem.prefab Assets/Resources/UISystem.prefab.meta
git commit -m "feat(ui): mount ChestPanel into persistent UISystem.prefab

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 7: 主场景宝箱 ItemIds×3 + 端到端验收

**Files:**
- Modify: `Assets/RPG/Scenes/Main.unity`

**Interfaces:** 无。宝箱 `Chest.ItemIds` 设为 `["potion","potion","potion"]`。

- [ ] **Step 1: 改 Main 宝箱 ItemIds**

用 `execute_code` 或 manage_components/编辑 YAML：把 Main 场景中 Chest（GameObject name "Chest"）的 `Chest` 组件 `ItemId: potion` 改为 `ItemIds: ["potion","potion","potion"]`（注意：字段名变了，旧的 `ItemId` 单值字段会被 Unity 忽略，需确认为新数组字段赋值）。

execute_code（场景编辑）：
```csharp
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/RPG/Scenes/Main.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var chestGO = UnityEngine.GameObject.Find("Chest");
var chest = chestGO.GetComponent<RPG.Interaction.Chest>();
// ItemIds 已是 string[]，默认 ["potion","potion","potion"]，但场景实例可能持有旧的 ItemId 字段残留
// 确保设为新数组
chest.ItemIds = new string[] { "potion", "potion", "potion" };
UnityEditor.EditorUtility.SetDirty(chest);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(chestGO.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(chestGO.scene);
UnityEngine.Debug.Log("[VERIFY] Chest.ItemIds set, len=" + chest.ItemIds.Length);
return chest.ItemIds.Length.ToString();
```
Expected: len=3。

- [ ] **Step 2: 端到端验收（Play）**

Run: `manage_editor` (play) → 验证：
1. execute_code：`ChestPanel.Instance != null`（持久）。
2. 模拟开箱：`execute_code` 找场景 Chest，调 `chest.Interact()`（经反射或直接）→ `ChestPanel.Instance` 的 `_contents` 应有 3 项（反射读私有 `_contents`）。
   ```csharp
   var chest = UnityEngine.GameObject.Find("Chest").GetComponent<RPG.Interaction.Chest>();
   // 直接调 Interact（它会反射开 ChestPanel）
   chest.Interact();
   // 反射读 ChestPanel._contents.Count
   var cp = RPG.UI.ChestPanel.Instance;
   var f = typeof(RPG.UI.ChestPanel).GetField("_contents", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   var list = f.GetValue(cp) as System.Collections.IList;
   UnityEngine.Debug.Log("[VERIFY] after open: _contents.Count=" + list.Count + " (expect 3) | IsOpen=" + cp.IsOpen);
   return list.Count.ToString();
   ```
   Expected: Count=3, IsOpen=True。
3. 模拟拾取：调 `ChestPanel.Instance.Take(0)` → 验证背包多 1 瓶药水 + _contents.Count=2。
   ```csharp
   var inv = RPG.UI.InventoryModel.Instance;
   int invBefore = inv.Items.Count;
   RPG.UI.ChestPanel.Instance.Take(0);
   var cp = RPG.UI.ChestPanel.Instance;
   var f = typeof(RPG.UI.ChestPanel).GetField("_contents", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   var list = f.GetValue(cp) as System.Collections.IList;
   UnityEngine.Debug.Log("[VERIFY] after take: _contents.Count=" + list.Count + " (expect 2) | inv " + invBefore + "->" + inv.Items.Count);
   return list.Count.ToString();
   ```
   Expected: Count=2, inv +1。
4. 药水使用（验证 Task 1-3 链路）：背包里有药水（刚拾的），右键路径——用 execute_code 找背包 slot 调 panel.UseItem（同 Task 3 Step 3 验证）。
5. `read_console` (error) → 0 红 → stop

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scenes/Main.unity
git commit -m "feat(scene): Main chest stocked with 3 potions (ItemIds)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 8: 最终端到端验收

**Files:** 无（验收任务）

- [ ] **Step 1: 完整 Play 验收（对照 spec §6 七条）**

Run: `manage_scene` (load Main) → `manage_editor` (play) → 验证 7 条：
1. 宝箱按 F → 开箱动画+音效 + 显示面板（3 个药水格）。execute_code 调 `chest.Interact()` + 反射读 `_contents.Count==3`。
2. 点击药水格 → 该格消失，背包出现药水。execute_code 调 `Take(0)` + 读 inv.Items.Count+1 + _contents.Count-1。
3. Esc/F 关闭面板。execute_code 模拟 `Input.GetKeyDown` 不可行（Input 是实时），改为反射调 `UIManager.Instance.ClosePanel()` 验证 `ChestPanel.IsOpen==false`。
4. 背包右键药水 → HP+50（上限 100），药水格清空。execute_code：设 HP=40，找药水 slot 调 `panel.UseItem`，读 HP==90 + inv 减 1。
5. HP 已满右键药水 → 无变化。execute_code：设 HP=MaxHP，调 UseItem，读 HP 不变 + inv 不减（Heal 早退，但 UseItem 在 Heal 之前不 Remove——检查：UseItem 先 Heal 再 Remove；Heal 早退返回 false 不影响 Remove？看代码：`PlayerHealth.Instance.Heal(con.HealAmount); Model.Remove(s.Item);`——Heal 早退不阻止 Remove！这是 spec §6.5 要求"满血不消耗"的缺陷）。

**Step 1 发现的缺陷修复（spec §6.5）：** `InventoryPanel.UseItem` 在满血时仍会 `Model.Remove`（消耗药水）。spec 要求满血不消耗。修：
```csharp
public void UseItem(InventorySlot s)
{
    if (s == null || s.Item == null || Model == null) return;
    if (s.Item is RPG.Data.ConsumableDef con)
    {
        if (PlayerHealth.Instance == null) return;
        if (GameState.Instance != null && GameState.Instance.PlayerHP >= GameState.Instance.PlayerMaxHP) return; // 满血不消耗
        PlayerHealth.Instance.Heal(con.HealAmount);
        Model.Remove(s.Item);
    }
}
```
（死亡 HP<=0 也应不消耗——Heal 早退，但 Remove 会跑；加 `PlayerHP <= 0` 早退。综合：`if (gs == null || gs.PlayerHP <= 0 || gs.PlayerHP >= gs.PlayerMaxHP) return;`）

- [ ] **Step 2: 若 Step 1 发现 §6.5 缺陷，修复 InventoryPanel.UseItem**

应用上述早退守卫。重编译 + 重验 Step 5（满血不消耗：inv 不减、HP 不变）。

- [ ] **Step 3: 跨场景宝箱（地基验证）**

把 Task 7 的宝箱也放一个到 Forest 场景（或用 execute_code 在 Forest 动态创建一个 Chest 测试）。验证 Forest 里按 F 也能开 ChestPanel（因为持久）。本步可选——spec §7 说"仅 Main 演示"，但跨场景能力应验证一次。
execute_code：load Forest → play → 动态 `new GameObject` + `AddComponent<Chest>` → 设 ItemIds → 调 Interact → 验证 ChestPanel.Instance.Open 命中 + _contents.Count==3。

- [ ] **Step 4: 0 红最终确认 + 提交验收记录**

```bash
git add --all
git commit -m "test(verify): potion+chest end-to-end acceptance

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```
（若无文件变更——纯验收——跳过提交。若 Step 2 修了 UseItem，提交该修复。）

---

## Self-Review

**1. Spec coverage:**
- §4.1.1 ConsumableDef + Potion.asset → Task 1 ✓
- §4.1.2 PlayerHealth.Heal → Task 2 ✓
- §4.1.3 右键使用 → Task 3 ✓
- §4.2.1 Chest ItemIds + Interact → Task 4 ✓
- §4.2.2 ChestPanel → Task 5 ✓
- §4.2.3 ChestSlot → Task 5 ✓
- §4.2.4 asmdef → 不改（已引用）✓
- §4.3 场景连接（预制体+宝箱）→ Task 6+7 ✓
- §6 验收 7 条 → Task 8 ✓
- §6.5 满血不消耗 → Task 8 Step 1 发现 + Step 2 修 ✓（注意：UseItem 原代码未守满血，本计划在 Task 8 显式修复）

**2. Placeholder scan:** 无 TBD/TODO；每步含具体代码或具体 MCP 操作。Task 6 的 execute_code 因 codedom 限制可能需拆步，已注明 fallback（manage_ui/manage_gameobject）。

**3. Type consistency:**
- `ConsumableDef.HealAmount`（Task 1）→ Task 3 UseItem 用 `con.HealAmount` ✓
- `PlayerHealth.Heal(int)`（Task 2）→ Task 3 UseItem 调 `PlayerHealth.Instance.Heal(con.HealAmount)` ✓
- `Chest.ItemIds`（Task 4）→ Task 5 ChestPanel.Open 读 `chest.ItemIds` ✓
- `ChestPanel.Instance.Open(Chest)`（Task 5）→ Task 4 反射调（签名 `Open(Chest)`）✓
- `ChestSlot.Init(ChestPanel,int)`（Task 5）→ Refresh 内 `cs.Init(this, i)` ✓
- `ChestPanel.Take(int)`（Task 5）→ ChestSlot.OnPointerClick 调 `_panel?.Take(_index)` ✓
- `InventoryModel.Instance`（子项目 1）→ Task 5 Open/Take 用 ✓
- `UIManager.Instance.OpenPanel/ClosePanel`（既有）→ Task 5 用 ✓

**4. 顺序依赖:** Task 1（数据）→ Task 2（治疗）→ Task 3（使用，依赖 1+2）→ Task 4（Chest，依赖 Task 5 的 ChestPanel 存在但反射允许延后）→ Task 5（ChestPanel/ChestSlot 脚本）→ Task 6（挂入预制体，依赖 5）→ Task 7（场景+端到端，依赖 4+5+6）→ Task 8（验收+§6.5 修复）。Task 4 的反射调用允许 ChestPanel 在 Task 5 才创建（编译期无依赖）。顺序合理。

**5. 关键风险:**
- Task 6 的 execute_code 编辑预制体可能因 codedom C# 6 语法受限（TMP_Text 子物体创建、GridLayoutGroup 配置）。fallback：用 manage_ui/manage_gameobject MCP 逐步接线，或用一次性 Editor 脚本（Task 6 类似子项目 1 Task 6 的哨兵策略，但需自删）。
- §6.5 满血不消耗：原 spec 的 UseItem 代码未守满血/死亡，本计划在 Task 8 显式补守卫（spec §6.5 要求"不消耗"）。
- asmdef 循环：Chest（Interaction）不能直接引用 ChestPanel（UI），Task 4 用反射调用，与 SceneLoader 反射风格一致。

无遗漏。计划完整。

# 背包拖拽换装优化 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 把主场景背包面板从"点击换装"改为"纯拖拽装备/拆卸"，为测试物品运行时生成彩色符号图标，背包网格池化复用并起用 `InventorySlot` 组件。

**Architecture:** EventSystem 拖拽接口（`IBeginDrag/IDrag/IEndDrag/IDrop`）+ 共享拖拽幽灵。槽位只报事件，移动逻辑集中在 `InventoryPanel`。图标由 `ItemIconFactory` 运行时按 `ItemId` 生成并缓存。背包槽位固定数量池化，`Refresh` 只填数据不重建。

**Tech Stack:** Unity 2022 (URP)、TMP、Unity UI (uGUI)、EventSystem、`com.unity.test-framework 1.1.31`。命名空间 `RPG.UI` / `RPG.Data` / `RPG.Player` / `RPG.Core`。

## Global Constraints

- 命名空间：UI 脚本用 `RPG.UI`，数据用 `RPG.Data`，玩家用 `RPG.Player`，事件用 `RPG.Core.EventBus`。
- 不动 `EquipmentManager.cs`、`InventoryModel.cs`、`ItemDef.cs`/`EquipmentDef.cs`、预览相机/层逻辑、`Tooltip.cs`。
- 保留左侧模型预览（RenderTexture + Preview 层）不动。
- 物品 asset 的 `Icon` 字段保持空（运行时生成）；`ItemDef.Icon` 非空时优先用真图标。
- 装备槽固定 2 个：`Weapon`、`Shield`（`EquipmentManager.SlotContainers` 已定义）。
- 每个任务结束前：`read_console` 零红色错误；改脚本后 `refresh_unity compile=request wait_for_ready=true`。
- Play 模式验证用 `manage_editor action=play`，结束 `action=stop`。
- 不新增 Layer、不动物理矩阵。
- 提交信息末尾加 `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`。

**Spec:** `docs/superpowers/specs/2026-07-25-inventory-drag-drop-design.md`

---

## File Structure

| 文件 | 职责 | 新增/改动 |
|---|---|---|
| `Assets/RPG/Scripts/UI/ItemIconFactory.cs` | 按 `ItemId` 生成+缓存 64×64 符号 Sprite | 新增 |
| `Assets/RPG/Scripts/UI/DragGhost.cs` | 拖拽幽灵单例 Image（不挡射线） | 新增 |
| `Assets/RPG/Scripts/UI/InventorySlot.cs` | 槽位身份 + 4 拖拽接口 + Tooltip hover | 改造 |
| `Assets/RPG/Scripts/UI/InventoryPanel.cs` | 池化构建 + 拖拽移动逻辑 + Refresh 填充；删点击 | 重写 |
| `Assets/RPG/Prefabs/UI/InventorySlot.prefab` | 槽位预制体（Background+Icon+Label，无 Button） | 新增 |
| `Assets/RPG/Scenes/Main.unity` | 重接 InventoryPanel（DragGhost、SlotPrefab 引用、清理旧格子） | 改动 |
| `Assets/RPG/Tests/RPG.Tests.asmdef` | EditMode 测试程序集 | 新增 |
| `Assets/RPG/Tests/ItemIconFactoryTests.cs` | 图标工厂单测 | 新增 |

---

### Task 1: 图标工厂 `ItemIconFactory` + 单测

**Files:**
- Create: `Assets/RPG/Scripts/UI/ItemIconFactory.cs`
- Create: `Assets/RPG/Tests/RPG.Tests.asmdef`
- Create: `Assets/RPG/Tests/ItemIconFactoryTests.cs`

**Interfaces:**
- Produces: `static Sprite ItemIconFactory.Get(ItemDef def)` — 返回非空 Sprite；同 `ItemId` 缓存；`def.Icon` 非空时直接返回 `def.Icon`。

- [ ] **Step 1: 写失败的测试**

创建 `Assets/RPG/Tests/RPG.Tests.asmdef`：
```json
{
    "name": "RPG.Tests",
    "rootNamespace": "RPG.Tests",
    "references": ["RPG.UI", "RPG.Data", "UnityEngine"],
    "includePlatforms": ["Editor"],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": ["nunit.framework.dll"],
    "autoReferenced": false,
    "defineConstraints": ["UNITY_INCLUDE_TESTS"],
    "versionDefines": [],
    "noEngineReferences": false
}
```

创建 `Assets/RPG/Tests/ItemIconFactoryTests.cs`：
```csharp
using NUnit.Framework;
using RPG.Data;
using RPG.UI;
namespace RPG.Tests
{
    public class ItemIconFactoryTests
    {
        [Test]
        public void Get_ReturnsNonNullSprite_ForWeapon()
        {
            var def = ScriptableObject.CreateInstance<EquipmentDef>();
            def.ItemId = "sword_A";
            var s = ItemIconFactory.Get(def);
            Assert.IsNotNull(s);
        }

        [Test]
        public void Get_CachesByItemId_SameInstance()
        {
            var a = ScriptableObject.CreateInstance<EquipmentDef>();
            a.ItemId = "axe_A"; a.Slot = "Weapon";
            var b = ScriptableObject.CreateInstance<EquipmentDef>();
            b.ItemId = "axe_A"; b.Slot = "Weapon";
            Assert.AreSame(ItemIconFactory.Get(a), ItemIconFactory.Get(b));
        }

        [Test]
        public void Get_PrefersManualIcon_WhenSet()
        {
            // 构造一个 1x1 测试 Sprite 作为手动 Icon
            var tex = new UnityEngine.Texture2D(1,1);
            tex.SetPixel(0,0, UnityEngine.Color.white);
            tex.Apply();
            var manual = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0,0,1,1), new UnityEngine.Vector2(0.5f,0.5f));
            var def = ScriptableObject.CreateInstance<EquipmentDef>();
            def.ItemId = "manual_icon_test";
            def.Icon = manual;
            Assert.AreSame(manual, ItemIconFactory.Get(def));
        }
    }
}
```

- [ ] **Step 2: 运行测试确认失败**

Run via MCP: `run_tests mode=EditMode test_names=["RPG.Tests.ItemIconFactoryTests"]`，轮询 `get_test_job`。
Expected: FAIL — `ItemIconFactory` 不存在（编译错误）。

- [ ] **Step 3: 写最小实现**

创建 `Assets/RPG/Scripts/UI/ItemIconFactory.cs`：
```csharp
using System.Collections.Generic;
using UnityEngine;
using RPG.Data;

namespace RPG.UI
{
    /// <summary>
    /// 运行时按 ItemId 生成并缓存 64×64 彩色符号 Sprite。
    /// ItemDef.Icon 非空时优先返回手动图标。
    /// </summary>
    public static class ItemIconFactory
    {
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        const int Size = 64;

        public static Sprite Get(ItemDef def)
        {
            if (def == null) return null;
            if (def.Icon != null) return def.Icon;
            if (string.IsNullOrEmpty(def.ItemId)) return null;
            if (_cache.TryGetValue(def.ItemId, out var s)) return s;
            s = Render(def);
            _cache[def.ItemId] = s;
            return s;
        }

        static Sprite Render(ItemDef def)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var (bg, fg) = PickColors(def);
            Fill(tex, bg);
            DrawSymbol(tex, def, fg);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        static (Color bg, Color fg) PickColors(ItemDef def)
        {
            if (def is EquipmentDef eq)
            {
                if (eq.Slot == "Weapon") return (new Color(0.25f, 0.35f, 0.55f), new Color(0.85f, 0.88f, 0.95f));
                if (eq.Slot == "Shield") return (new Color(0.45f, 0.30f, 0.18f), new Color(0.92f, 0.85f, 0.65f));
            }
            return (new Color(0.55f, 0.18f, 0.18f), new Color(0.95f, 0.85f, 0.70f));
        }

        static void DrawSymbol(Texture2D tex, ItemDef def, Color fg)
        {
            if (def is EquipmentDef eq)
            {
                if (eq.Slot == "Weapon")
                {
                    if (def.ItemId != null && def.ItemId.ToLower().Contains("axe")) DrawAxe(tex, fg);
                    else DrawSword(tex, fg);
                }
                else if (eq.Slot == "Shield") DrawShield(tex, fg);
                else DrawDot(tex, fg);
            }
            else DrawPotion(tex, fg);
        }

        // 坐标系：x 向右，y 向上（SetPixel 用左下原点，这里统一按数学坐标处理）
        static void Fill(Texture2D tex, Color c)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) tex.SetPixel(x, y, c);
        }
        static void Px(Texture2D tex, int x, int y, Color c)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;
            tex.SetPixel(x, y, c);
        }
        static void VLine(Texture2D tex, int x, int y0, int y1, Color c)
        { for (int y = y0; y <= y1; y++) Px(tex, x, y, c); }
        static void HLine(Texture2D tex, int y, int x0, int x1, Color c)
        { for (int x = x0; x <= x1; x++) Px(tex, x, y, c); }

        static void DrawSword(Texture2D tex, Color c)
        {
            // 竖刃
            VLine(tex, 32, 14, 50, c);
            // 横档
            HLine(tex, 26, 26, 38, c);
            // 柄
            VLine(tex, 32, 8, 14, c);
            // 柄头
            HLine(tex, 10, 28, 36, c);
        }
        static void DrawAxe(Texture2D tex, Color c)
        {
            // 柄
            VLine(tex, 28, 8, 52, c);
            // 斧头块
            for (int y = 38; y <= 50; y++)
                for (int x = 28; x <= 44; x++) Px(tex, x, y, c);
            // 斧刃收窄
            for (int y = 36; y <= 37; y++) HLine(tex, y, 28, 40, c);
        }
        static void DrawShield(Texture2D tex, Color c)
        {
            // 盾形：上宽下尖
            for (int y = 16; y <= 48; y++)
            {
                int half;
                if (y >= 40) half = 14 - (y - 40) * 2;       // 顶部稍窄
                else if (y >= 28) half = 14;                  // 中部最宽
                else half = 14 - (28 - y) * 1;                // 底部收尖
                half = Mathf.Max(2, half);
                HLine(tex, y, 32 - half, 32 + half, c);
            }
            // 中央十字纹饰
            VLine(tex, 32, 24, 42, new Color(0.2f, 0.15f, 0.1f));
            HLine(tex, 33, 24, 40, new Color(0.2f, 0.15f, 0.1f));
        }
        static void DrawPotion(Texture2D tex, Color c)
        {
            // 瓶颈
            VLine(tex, 30, 44, 52, c);
            VLine(tex, 34, 44, 52, c);
            HLine(tex, 52, 30, 34, c);
            // 瓶身
            for (int y = 18; y <= 44; y++)
            {
                int half = (y < 30) ? (y - 16) : (44 - y < 14 ? 14 : 14);
                half = Mathf.Max(4, half);
                HLine(tex, y, 32 - half, 32 + half, c);
            }
        }
        static void DrawDot(Texture2D tex, Color c)
        {
            for (int y = 24; y <= 40; y++)
                for (int x = 24; x <= 40; x++) Px(tex, x, y, c);
        }
    }
}
```

- [ ] **Step 4: 运行测试确认通过**

`refresh_unity compile=request wait_for_ready=true` → `run_tests mode=EditMode test_names=["RPG.Tests.ItemIconFactoryTests"]` → `get_test_job`。
Expected: 3 tests PASS。

- [ ] **Step 5: 提交**

```bash
git add Assets/RPG/Scripts/UI/ItemIconFactory.cs Assets/RPG/Tests/
git commit -m "feat(inventory): runtime symbol icon factory + tests"
```

---

### Task 2: 拖拽幽灵 `DragGhost`

**Files:**
- Create: `Assets/RPG/Scripts/UI/DragGhost.cs`

**Interfaces:**
- Produces: `static DragGhost Instance`；`void Show(Sprite s)`、`void SetPos(Vector2 p)`、`void Hide()`。

- [ ] **Step 1: 写实现**

创建 `Assets/RPG/Scripts/UI/DragGhost.cs`：
```csharp
using UnityEngine;
using UnityEngine.UI;
namespace RPG.UI
{
    /// <summary>拖拽时跟随鼠标的幽灵图标单例。RaycastTarget 必须为 false，避免挡住 OnDrop。</summary>
    public class DragGhost : MonoBehaviour
    {
        public static DragGhost Instance { get; private set; }
        Image _img;
        RectTransform _rt;

        void Awake()
        {
            Instance = this;
            _img = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            _rt = (RectTransform)transform;
            _img.raycastTarget = false;
            _img.color = new Color(1, 1, 1, 0);
            // 置于顶层
            _rt.SetAsLastSibling();
        }

        public void Show(Sprite s)
        {
            _img.sprite = s;
            _img.color = Color.white;
            _rt.position = Input.mousePosition;
        }

        public void SetPos(Vector2 p) => _rt.position = p;

        public void Hide() => _img.color = new Color(1, 1, 1, 0);
    }
}
```

- [ ] **Step 2: 编译并查 Console**

`refresh_unity compile=request wait_for_ready=true` → `read_console count='10' types=["error"]`。
Expected: 无红色错误。

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/UI/DragGhost.cs
git commit -m "feat(inventory): drag ghost singleton"
```

---

### Task 3: 槽位 `InventorySlot` 改造

**Files:**
- Modify: `Assets/RPG/Scripts/UI/InventorySlot.cs`（整体替换）

**Interfaces:**
- Consumes: `Tooltip.Instance.Show/Hide`（既有）、`ItemIconFactory.Get`（Task 1）、`DragGhost.Instance`（Task 2）。
- Produces: `enum SlotKind { Backpack, Equip }`；`InventorySlot` 字段 `Background/Icon/Label/Item/Kind/EquipKey/Index`；方法 `Init(InventoryPanel)`；`InventoryPanel.BeginDrag/EndDrag/DropOnto`（Task 4 实现，本任务只调用）。

- [ ] **Step 1: 整体替换文件**

```csharp
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using RPG.Data;
namespace RPG.UI
{
    public enum SlotKind { Backpack, Equip }

    /// <summary>
    /// 背包/装备槽位。既是拖拽源也是落点。只报事件给 InventoryPanel，不做移动逻辑。
    /// Background 必须开启 raycastTarget 以接收 OnDrop；Icon/Label 关闭以不挡射线。
    /// </summary>
    public class InventorySlot : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public Image Background;
        public Image Icon;
        public TMP_Text Label;
        public ItemDef Item;
        public SlotKind Kind;
        public string EquipKey;   // Weapon/Shield（仅 Equip）
        public int Index;        // 背包格序号（仅 Backpack）

        InventoryPanel _panel;
        public void Init(InventoryPanel p) { _panel = p; }

        public void OnPointerEnter(PointerEventData e) { if (Item != null) Tooltip.Instance?.Show(Item); }
        public void OnPointerExit(PointerEventData e) { Tooltip.Instance?.Hide(); }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Item == null) return;                 // 空槽不允许拖起
            _panel?.BeginDrag(this);
        }

        public void OnDrag(PointerEventData e)
        {
            if (DragGhost.Instance != null) DragGhost.Instance.SetPos(e.position);
        }

        public void OnEndDrag(PointerEventData e) => _panel?.EndDrag();

        public void OnDrop(PointerEventData e) => _panel?.DropOnto(this);
    }
}
```

- [ ] **Step 2: 编译并查 Console**

`refresh_unity compile=request wait_for_ready=true` → `read_console count='10' types=["error"]`。
Expected: 无红色错误（`InventoryPanel` 此时还引用旧的 `OnEquipSlotClicked` 等会编译失败——属预期，Task 4 修复。若编译失败信息仅涉及 InventoryPanel 即可继续）。

实际预期：`InventoryPanel` 尚未改造，仍引用旧 `EquipmentSlotButton` 的 Button.onClick，但 `InventorySlot` 本身不依赖 `InventoryPanel.BeginDrag` 的存在即可编译（C# 只在调用处需要方法存在；`_panel?.BeginDrag` 需要 `InventoryPanel` 有该方法，否则编译失败）。**因此本任务会在 InventoryPanel 未改时编译失败**——这是正常的，Step 2 只确认 `InventorySlot.cs` 自身无语法错误；整体编译通过留到 Task 4 完成后。

> 说明：本任务与 Task 4 紧耦合，编译闭环在 Task 4 Step 4 验证。如需保持每任务可编译，可与 Task 4 合并执行。

- [ ] **Step 3: 提交（可与 Task 4 合并提交）**

如单独提交：
```bash
git add Assets/RPG/Scripts/UI/InventorySlot.cs
git commit -m "refactor(inventory): InventorySlot with drag interfaces + slot identity"
```

---

### Task 4: `InventoryPanel` 重写（池化 + 拖拽逻辑 + 移除点击）

**Files:**
- Modify: `Assets/RPG/Scripts/UI/InventoryPanel.cs`（替换背包/装备槽构建与 Refresh、删除点击处理；保留预览全部逻辑）

**Interfaces:**
- Consumes: `InventorySlot`（Task 3）、`ItemIconFactory`（Task 1）、`DragGhost`（Task 2）、`EquipmentManager`/`InventoryModel`/`EventBus`（既有）。
- Produces: `void BeginDrag(InventorySlot)`、`void EndDrag()`、`void DropOnto(InventorySlot)`。

- [ ] **Step 1: 重写文件**

把 `Assets/RPG/Scripts/UI/InventoryPanel.cs` 整体替换为：
```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Player;
using RPG.Data;
namespace RPG.UI
{
    /// <summary>
    /// 暗黑式装备/背包一体面板：
    ///   左侧 = 角色模型实时预览（RenderTexture + 专用预览相机）
    ///   右侧 = 已装备槽（Weapon/Shield）+ 背包网格
    /// 换装/拆卸完全通过拖拽完成（点击已移除）。
    /// 背包网格固定槽位池化，Refresh 只填数据不重建。
    /// </summary>
    public class InventoryPanel : UIPanel
    {
        [Header("Wiring")]
        public InventoryModel Model;
        public Transform SlotGridRoot;          // 背包格子容器（GridLayoutGroup）
        public Transform EquipSlotsRoot;        // 装备槽容器（Weapon/Shield）
        public GameObject SlotPrefab;           // InventorySlot.prefab
        public RawImage PreviewImage;           // 左侧模型预览
        public TMP_Text EquipmentHeader;        // 可选：当前装备文字
        public DragGhost Ghost;                 // 拖拽幽灵（场景中挂载）

        [Header("Preview")]
        public Vector3 PreviewOffset = new Vector3(0f, 1f, 2.6f);
        public float PreviewFov = 30f;

        [Header("Grid")]
        public int BackpackCapacity = 24;

        static readonly string[] EquipSlots = { "Weapon", "Shield" };

        readonly List<InventorySlot> _backpackSlots = new List<InventorySlot>();
        readonly Dictionary<string, InventorySlot> _equipSlots = new Dictionary<string, InventorySlot>();
        InventorySlot _dragSource;

        Camera _previewCam;
        RenderTexture _previewRT;
        Transform _playerModel;
        bool _built;

        protected override void Awake()
        {
            base.Awake();
        }

        void Start() { BuildAll(); }

        void OnDestroy()
        {
            EventBus.Unsubscribe<InventoryChanged>(OnInvChanged);
            EventBus.Unsubscribe<EquipmentChanged>(OnEqChanged);
            TeardownPreview();
        }

        void OnInvChanged(InventoryChanged _) => Refresh();
        void OnEqChanged(EquipmentChanged _) => Refresh();

        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (InputRouter.Instance.InventoryPressed)
            {
                if (IsOpen) UIManager.Instance.ClosePanel();
                else if (!UIManager.Instance.HasOpenPanel)
                {
                    if (!gameObject.activeSelf) gameObject.SetActive(true);
                    UIManager.Instance.OpenPanel(this);
                }
            }
            if (_playerModel != null && _previewLayer >= 0)
            {
                if (IsOpen && _playerModel.gameObject.layer != _previewLayer)
                    SetLayerRecursively(_playerModel, _previewLayer);
                else if (!IsOpen && _playerModel.gameObject.layer == _previewLayer)
                    RestorePlayerLayer();
            }
        }

        void RestorePlayerLayer()
        {
            if (_playerModel != null && _previewLayer >= 0)
                SetLayerRecursively(_playerModel, _restoreLayer);
        }

        protected virtual void OnEnable() { if (IsOpen) Refresh(); }

        void BuildAll()
        {
            if (_built) return;
            _built = true;
            EventBus.Subscribe<InventoryChanged>(OnInvChanged);
            EventBus.Subscribe<EquipmentChanged>(OnEqChanged);
            BuildEquipSlots();
            BuildBackpack();
            SetupPreview();
            Refresh();
        }

        void BuildBackpack()
        {
            if (SlotGridRoot == null || SlotPrefab == null) return;
            for (int i = 0; i < BackpackCapacity; i++)
            {
                var go = Instantiate(SlotPrefab, SlotGridRoot);
                go.name = "BackpackSlot_" + i;
                var slot = go.GetComponent<InventorySlot>();
                if (slot == null) { Debug.LogError("[InventoryPanel] SlotPrefab 缺少 InventorySlot 组件", this); continue; }
                slot.Init(this);
                slot.Kind = SlotKind.Backpack;
                slot.Index = i;
                _backpackSlots.Add(slot);
            }
        }

        void BuildEquipSlots()
        {
            if (EquipSlotsRoot == null || SlotPrefab == null) return;
            foreach (var key in EquipSlots)
            {
                var go = Instantiate(SlotPrefab, EquipSlotsRoot);
                go.name = "EquipSlot_" + key;
                var slot = go.GetComponent<InventorySlot>();
                if (slot == null) continue;
                slot.Init(this);
                slot.Kind = SlotKind.Equip;
                slot.EquipKey = key;
                _equipSlots[key] = slot;
            }
        }

        // ---- 拖拽逻辑（槽位只报事件，移动在此集中处理）----

        public void BeginDrag(InventorySlot s)
        {
            if (s == null || s.Item == null) return;
            _dragSource = s;
            if (Ghost != null) Ghost.Show(ItemIconFactory.Get(s.Item));
        }

        public void EndDrag()
        {
            _dragSource = null;
            if (Ghost != null) Ghost.Hide();
        }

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
                if (eq == null || eq.Slot != dst.EquipKey) return;           // 类型不符 → 拒绝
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
                return; // 跨装备槽类型不合法 → 拒绝
            }
            // 背包→背包：no-op（重排不在范围内）
        }

        // ---- Refresh（只填数据，不 Destroy/Instantiate）----

        void Refresh()
        {
            if (!_built) return;
            RefreshEquipSlots();
            RefreshBackpack();
        }

        void RefreshEquipSlots()
        {
            if (EquipSlotsRoot == null) return;
            var em = EquipmentManager.Instance;
            foreach (var kv in _equipSlots)
            {
                var s = kv.Value;
                if (s == null) continue;
                string id = em != null && em.Current.TryGetValue(kv.Key, out var x) ? x : null;
                var def = id != null ? em.FindDef(id) : null;
                s.Item = def;
                if (def == null)
                {
                    if (s.Icon != null) s.Icon.enabled = false;
                    if (s.Label != null) s.Label.text = kv.Key;
                }
                else
                {
                    if (s.Icon != null) { s.Icon.enabled = true; s.Icon.sprite = ItemIconFactory.Get(def); }
                    if (s.Label != null) s.Label.text = "";
                }
            }
            if (EquipmentHeader != null)
            {
                string w = em != null && em.Current.TryGetValue("Weapon", out var wid) ? wid : "-";
                string sh = em != null && em.Current.TryGetValue("Shield", out var sid) ? sid : "-";
                EquipmentHeader.text = "Weapon: " + w + "   Shield: " + sh;
            }
        }

        void RefreshBackpack()
        {
            if (SlotGridRoot == null) return;
            if (Model == null) return;
            var items = Model.Items;
            for (int i = 0; i < _backpackSlots.Count; i++)
            {
                var s = _backpackSlots[i];
                if (s == null) continue;
                var item = i < items.Count ? items[i] : null;
                s.Item = item;
                if (item == null)
                {
                    if (s.Icon != null) s.Icon.enabled = false;
                    if (s.Label != null) s.Label.text = "";
                }
                else
                {
                    if (s.Icon != null) { s.Icon.enabled = true; s.Icon.sprite = ItemIconFactory.Get(item); }
                    if (s.Label != null) s.Label.text = item is EquipmentDef ? "[E]" : "";
                }
            }
        }

        // ---- 预览（原逻辑不动）----

        void SetupPreview()
        {
            if (PreviewImage == null) return;
            var pc = PlayerController.Instance;
            if (pc == null) { PreviewImage.enabled = false; return; }
            _playerModel = pc.transform;

            int layer = -1;
            for (int i = 0; i < 32; i++)
                if (LayerMask.LayerToName(i) == "Preview") { layer = i; break; }
            if (layer < 0) { Debug.LogWarning("[InventoryPanel] 缺少 'Preview' Layer，模型预览禁用。", this); PreviewImage.enabled = false; return; }

            _previewRT = new RenderTexture(512, 512, 16) { antiAliasing = 4 };
            PreviewImage.texture = _previewRT;

            var camGo = new GameObject("InventoryPreviewCamera");
            camGo.hideFlags = HideFlags.HideAndDontSave;
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 0f);
            _previewCam.fieldOfView = PreviewFov;
            _previewCam.cullingMask = 1 << layer;
            _previewCam.targetTexture = _previewRT;
            _previewCam.enabled = false;

            _previewLayer = layer;
            _restoreLayer = pc.gameObject.layer;
        }

        int _previewLayer = -1, _restoreLayer = 0;

        void LateUpdate()
        {
            if (_previewCam == null || _playerModel == null || !IsOpen) return;
            Vector3 target = _playerModel.position + Vector3.up * PreviewOffset.y;
            _previewCam.transform.position = target + _playerModel.forward * PreviewOffset.z;
            _previewCam.transform.LookAt(target);
            _previewCam.Render();
        }

        protected virtual void OnDisable() { }

        void TeardownPreview()
        {
            if (_playerModel != null && _previewLayer >= 0)
                SetLayerRecursively(_playerModel, _restoreLayer);
            if (_previewCam != null) Destroy(_previewCam.gameObject);
            if (_previewRT != null) { _previewRT.Release(); Destroy(_previewRT); }
        }

        static void SetLayerRecursively(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayerRecursively(c, layer);
        }
    }
}
```

- [ ] **Step 2: 编译并查 Console**

`refresh_unity compile=request wait_for_ready=true` → `read_console count='20' types=["error"]`。
Expected: 无红色错误。若有 `EquipmentSlotButton` 旧引用报错，确认 `InventoryPanel` 已无 `SlotButtonPrefab`/`onClick` 字段。

- [ ] **Step 3: 提交（含 Task 3）**

```bash
git add Assets/RPG/Scripts/UI/InventorySlot.cs Assets/RPG/Scripts/UI/InventoryPanel.cs
git commit -m "feat(inventory): pooled slots + drag equip/unequip, remove click logic"
```

---

### Task 5: `InventorySlot.prefab` 预制体

**Files:**
- Create: `Assets/RPG/Prefabs/UI/InventorySlot.prefab`

**Interfaces:**
- Produces: 预制体根含 `InventorySlot` 脚本 + `Image`(Background, raycastTarget=true) + 子 `Image`(Icon, raycastTarget=false) + 子 `TMP_Text`(Label, raycastTarget=false)。字段 `Background/Icon/Label` 已在脚本组件上 wire。

- [ ] **Step 1: 用 MCP 创建预制体结构**

通过 `manage_gameobject` / `manage_components` 在场景临时创建后存为预制体，或用 `manage_ui`。推荐用 `manage_gameobject action=create` 在场景中搭好后 `manage_prefabs action=create_from_gameobject` 存盘。结构：

- 根 `InventorySlot`（RectTransform 80×80）+ `Image`（Color `0.15,0.15,0.15,0.75`，raycastTarget=true）+ `InventorySlot` 脚本。
  - 子 `Icon`（RectTransform 全填充，锚点 0..1，SizeDelta `-8,-8`）+ `Image`（raycastTarget=false）。
  - 子 `Label`（RectTransform 全填充，SizeDelta `-8,-8`）+ `TMP_Text`（字号 18，居中，raycastTarget=false，默认文字 ""）。

在 `InventorySlot` 脚本组件上 wire：`Background` = 根 Image，`Icon` = 子 Icon Image，`Label` = 子 Label TMP_Text。

- [ ] **Step 2: 存为预制体**

`manage_prefabs action=create_from_gameobject target=<根对象名/路径> prefab_path="Assets/RPG/Prefabs/UI/InventorySlot.prefab"`，然后从场景删除临时对象。

- [ ] **Step 3: 验证预制体**

`manage_asset action=get_info path="Assets/RPG/Prefabs/UI/InventorySlot.prefab"` 确认存在；`read_console count='10' types=["error"]` 无错。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Prefabs/UI/InventorySlot.prefab* Assets/RPG/Prefabs/UI/InventorySlot.prefab.meta
git commit -m "feat(inventory): InventorySlot prefab (bg+icon+label, no button)"
```

---

### Task 6: 场景重接 `Main.unity`

**Files:**
- Modify: `Assets/RPG/Scenes/Main.unity`（InventoryPanel 物体）

**Interfaces:**
- Consumes: `InventorySlot.prefab`（Task 5）、`DragGhost`（Task 2）、`InventoryPanel` 新字段（Task 4）。

- [ ] **Step 1: 定位 InventoryPanel 物体**

`find_gameobjects search_method=by_name search_term="InventoryPanel"` 取 instance id。读其 `InventoryPanel` 组件当前字段（`manage_components` 读或资源 `mcpforunity://scene/gameobject/{id}/components`）。

- [ ] **Step 2: 清理旧格子**

检查 `SlotGridRoot`（fileID 1315781371）与 `EquipSlotsRoot`（fileID 1497984016）下是否有预放子物体（旧 `EquipmentSlotButton` 实例）。若有，逐个删除——`Start` 现在会池化生成，不需要场景预放。用 `find_gameobjects by_path` 或读子层级后 `manage_gameobject action=delete`。

- [ ] **Step 3: 创建并挂载 DragGhost**

在 InventoryPanel 所在 Canvas 根下创建子物体 `DragGhost`：`manage_gameobject action=create name="DragGhost" parent="<Canvas路径>"` + 加 `Image` 组件（`manage_components action=add component_type=Image`），设 `raycastTarget=false`（`manage_components action=set_property`）。再加 `DragGhost` 脚本组件。

然后把 InventoryPanel 的 `Ghost` 字段指向该 DragGhost 对象：`manage_components action=set_property target=<InventoryPanel id> component_type=InventoryPanel property=Ghost value=<DragGhost instanceID>`。

- [ ] **Step 4: 重接 SlotPrefab 引用**

`InventoryPanel.SlotPrefab` 字段当前指向旧 `EquipmentSlotButton.prefab`（guid `9e62ded15f4d4ef1aaca80a361667e62`）。改为指向新 `InventorySlot.prefab`：
`manage_components action=set_property target=<InventoryPanel id> component_type=InventoryPanel property=SlotPrefab value={"path":"Assets/RPG/Prefabs/UI/InventorySlot.prefab"}`。

> 旧字段 `SlotButtonPrefab` 已在 Task 4 重写中改名为 `SlotPrefab`——确认组件上字段名。若 Inspector 仍显示旧名，刷新资源/重载场景。

- [ ] **Step 5: 确认 Canvas 有 GraphicRaycaster**

读 Canvas 组件，若无 `GraphicRaycaster` 则 `manage_components action=add component_type=GraphicRaycaster target=<Canvas id>`（拖拽 OnDrop 依赖它）。

- [ ] **Step 6: 保存场景**

`manage_scene action=save`。`read_console count='10' types=["error"]` 确认无错。

- [ ] **Step 7: 提交**

```bash
git add Assets/RPG/Scenes/Main.unity
git commit -m "feat(inventory): rewire Main scene — drag ghost, slot prefab, clean stale slots"
```

---

### Task 7: 验收（Play 模式 + Console + 行为核对）

**Files:** 无（验证任务）

**Interfaces:** 验证 Task 1–6 整体在 Play 模式可用。

- [ ] **Step 1: 静态检查**

`refresh_unity compile=request wait_for_ready=true` → `read_console count='30' types=["error"]`。
Expected: 零红色。

- [ ] **Step 2: EditMode 单测仍绿**

`run_tests mode=EditMode test_names=["RPG.Tests.ItemIconFactoryTests"]` → `get_test_job`。
Expected: 3 PASS。

- [ ] **Step 3: 进入 Play 模式**

`manage_editor action=play`，等待几秒，`read_console count='30' types=["error"]`。
Expected: 零红色（关注 `EquipmentManager`/`InventoryPanel`/`DragGhost` 相关报错）。

- [ ] **Step 4: 行为核对（截图或日志）**

按 B 开面板 → 截图 `manage_camera action=screenshot include_image=true`（或读 console 日志确认面板开启）。核对：
1. 背包物品显示彩色符号图标（剑/斧/盾/药水），装备槽空时显示 `Weapon`/`Shield` 文字。
2. hover 物品 → Tooltip 显示。
3. （人工/MCP 模拟）拖背包武器到 Weapon 槽 → 装备、预览模型显示武器；再拖到背包 → 卸下。
4. 拖盾到 Weapon 槽 → 拒绝（无变化）。

> 拖拽是运行时输入，MCP 无法直接模拟鼠标拖拽事件；此步以人工核对为主。若需自动化，可用 `execute_code` 在 Play 模式直接调 `EquipmentManager.Instance.Equip(def)` + `InventoryModel.Remove/Add` 验证数据流与 Refresh，等价验证逻辑路径。

- [ ] **Step 5: 停止 Play**

`manage_editor action=stop`。

- [ ] **Step 6: 验收报告**

如调用 `rpg-reviewer` agent，按其流程出报告。否则在 plan 末尾记录：Play 模式 Console 零红、EditMode 测试绿、行为核对通过。

- [ ] **Step 7: 最终提交（如有场景/资源变动未提交）**

```bash
git add -A
git commit -m "chore(inventory): verification pass"
```

---

## Self-Review

**1. Spec coverage：**
- §3.1 ItemIconFactory → Task 1 ✓
- §3.2 DragGhost → Task 2 ✓
- §3.3 InventorySlot 改造 → Task 3 ✓
- §3.4 InventoryPanel 重写（池化+Refresh+拖拽移动+删点击）→ Task 4 ✓
- §3.5 InventorySlot.prefab → Task 5 ✓
- §3.6 场景重接 → Task 6 ✓
- §6 验收标准 → Task 7 ✓
- §4 数据流 → Task 4 DropOnto 实现覆盖（背包→装备、装备→背包）✓
- §7 不在范围（背包重排/堆叠/消耗品使用）→ DropOnto 注释明确 no-op ✓

**2. Placeholder scan：** 无 TBD/TODO。Task 5/6 的 MCP 调用给出具体方法名与参数键名，非占位。Task 7 Step 4 标注拖拽无法 MCP 自动化的替代验证（execute_code 直调），非占位。

**3. Type consistency：**
- `SlotKind { Backpack, Equip }` 在 Task 3 定义，Task 4 `DropOnto` 用 `SlotKind.Backpack/Equip` 一致 ✓
- `InventorySlot` 字段 `Background/Icon/Label/Item/Kind/EquipKey/Index` 在 Task 3 定义，Task 4 Refresh 用同名字段 ✓
- `ItemIconFactory.Get(ItemDef)` Task 1 定义，Task 3/4 调用一致 ✓
- `DragGhost.Instance.Show/Hide/SetPos` Task 2 定义，Task 3/4 调用一致 ✓
- `InventoryPanel.BeginDrag/EndDrag/DropOnto` Task 4 定义，Task 3 调用一致 ✓
- `InventoryPanel.Ghost` 字段 Task 4 定义，Task 6 wire 一致 ✓
- `InventoryPanel.SlotPrefab` Task 4 定义（替换旧 `SlotButtonPrefab`），Task 6 重接一致 ✓

无类型/签名漂移。

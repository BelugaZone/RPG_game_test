## Task 6: 背包 + Tooltip

**Files:**
- Create: `Assets/RPG/Scripts/Data/ItemDef.cs`
- Create: `Assets/RPG/Scripts/UI/InventoryModel.cs`
- Create: `Assets/RPG/Scripts/UI/InventoryPanel.cs`
- Create: `Assets/RPG/Scripts/UI/InventorySlot.cs`
- Create: `Assets/RPG/Scripts/UI/Tooltip.cs`

**Interfaces:**
- Consumes: `UIPanel`, `UIManager`, `ItemPickedUp`, `InputRouter`
- Produces: `InventoryModel.Add(ItemDef)`、`InventoryModel.Items`（存档用）

- [ ] **Step 1: ItemDef（ScriptableObject）**

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Item")]
    public class ItemDef : ScriptableObject
    {
        public string ItemId;
        public string DisplayName;
        [TextArea] public string Description;
        public Sprite Icon;
    }
}
```

- [ ] **Step 2: InventoryModel + 订阅拾取**

```csharp
using System.Collections.Generic;
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class InventoryModel : MonoBehaviour
    {
        public List<RPG.Data.ItemDef> Items = new List<RPG.Data.ItemDef>();
        public RPG.Data.ItemDef[] AllItemDefs; // 编辑器里拖入 potion 等
        void Start() => EventBus.Subscribe<ItemPickedUp>(OnPick);
        void OnDestroy() => EventBus.Unsubscribe<ItemPickedUp>(OnPick);
        void OnPick(ItemPickedUp e)
        {
            var def = System.Array.Find(AllItemDefs, d => d.ItemId == e.ItemId);
            if (def != null) { Items.Add(def); EventBus.Publish(new InventoryChanged()); }
        }
    }
    public struct InventoryChanged { }
}
```

- [ ] **Step 3: InventorySlot + Tooltip**

```csharp
// InventorySlot.cs
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace RPG.UI
{
    public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image Icon;
        public RPG.Data.ItemDef Item;
        public void OnPointerEnter(PointerEventData e) { if (Item != null) Tooltip.Instance.Show(Item); }
        public void OnPointerExit(PointerEventData e) { Tooltip.Instance.Hide(); }
    }
}
```

```csharp
// Tooltip.cs
using UnityEngine;
using TMPro;
namespace RPG.UI
{
    public class Tooltip : MonoBehaviour
    {
        public static Tooltip Instance;
        public TMP_Text NameText, DescText;
        CanvasGroup _cg;
        void Awake() { Instance = this; _cg = GetComponent<CanvasGroup>(); _cg.alpha = 0; }
        public void Show(RPG.Data.ItemDef item)
        {
            NameText.text = item.DisplayName; DescText.text = item.Description; _cg.alpha = 1;
        }
        public void Hide() => _cg.alpha = 0;
        void Update() { if (_cg.alpha > 0) transform.position = Input.mousePosition + new Vector3(16, -16, 0); }
    }
}
```

- [ ] **Step 4: InventoryPanel**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class InventoryPanel : UIPanel
    {
        public InventorySlot[] Slots;
        public InventoryModel Model;
        void Start() { EventBus.Subscribe<InventoryChanged>(_ => Refresh()); Refresh(); }
        void Update()
        {
            if (InputRouter.Instance.InventoryPressed)
            {
                if (IsOpen) UIManager.Instance.ClosePanel();
                else if (!UIManager.Instance.HasOpenPanel) UIManager.Instance.OpenPanel(this);
            }
        }
        void Refresh()
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                var item = i < Model.Items.Count ? Model.Items[i] : null;
                Slots[i].Item = item;
                Slots[i].Icon.sprite = item != null ? item.Icon : null;
                Slots[i].Icon.enabled = item != null;
            }
        }
    }
}
```

- [ ] **Step 5: 装配背包 UI**

unity-mcp：Canvas 下建 InventoryPanel 物体（CanvasGroup + UIPanel 继承）含 4 个槽位 Image+Icon，建 Tooltip 物体（半透明背景+两行 TMP），创建 2 个 ItemDef 资产（potion/sword）拖入 InventoryModel.AllItemDefs。

- [ ] **Step 6: 验证**

Play：按 B 背包淡入、角色停走、悬停槽位出 Tooltip、按 B/Esc 淡出恢复操控；开箱后物品进背包。

---


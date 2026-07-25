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
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerClickHandler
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

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Right) return;
            _panel?.UseItem(this);
        }
    }
}

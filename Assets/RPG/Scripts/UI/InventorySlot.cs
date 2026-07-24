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

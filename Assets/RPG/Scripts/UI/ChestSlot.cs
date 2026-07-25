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

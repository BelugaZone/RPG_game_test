using System.Collections.Generic;
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class InventoryModel : MonoBehaviour
    {
        [Header("测试数据")]
        public RPG.Data.ItemDef[] StartingItems; // 测试换装：进入场景即放进背包
        [Space]
        public List<RPG.Data.ItemDef> Items = new List<RPG.Data.ItemDef>();
        public RPG.Data.ItemDef[] AllItemDefs; // 编辑器里拖入 potion 等

        public static InventoryModel Instance { get; private set; }

        void Start()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            EventBus.Subscribe<ItemPickedUp>(OnPick);
            if (StartingItems != null)
            {
                foreach (var def in StartingItems)
                {
                    if (def != null && !Items.Contains(def))
                        Items.Add(def);
                }
                if (Items.Count > 0)
                    EventBus.Publish(new InventoryChanged());
            }
        }
        void OnDestroy() { if (Instance == this) Instance = null; EventBus.Unsubscribe<ItemPickedUp>(OnPick); }
        void OnPick(ItemPickedUp e)
        {
            var def = FindById(e.ItemId);
            if (def != null) Add(def);
        }

        public RPG.Data.ItemDef FindById(string itemId)
        {
            if (AllItemDefs == null) return null;
            return System.Array.Find(AllItemDefs, d => d != null && d.ItemId == itemId);
        }

        public void Add(RPG.Data.ItemDef def)
        {
            if (def == null) return;
            Items.Add(def);
            EventBus.Publish(new InventoryChanged());
        }

        public bool Remove(RPG.Data.ItemDef def)
        {
            if (def == null) return false;
            bool ok = Items.Remove(def);
            if (ok) EventBus.Publish(new InventoryChanged());
            return ok;
        }
    }
    public struct InventoryChanged { }
}

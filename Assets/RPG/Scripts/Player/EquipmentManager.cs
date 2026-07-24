using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    /// <summary>装备切换事件（槽位 + 新装备，卸下时 def 为 null）。</summary>
    public struct EquipmentChanged
    {
        public string Slot;
        public RPG.Data.EquipmentDef Def;
    }

    public class EquipmentManager : MonoBehaviour
    {
        public static EquipmentManager Instance { get; private set; }
        public System.Collections.Generic.Dictionary<string, string> Current = new System.Collections.Generic.Dictionary<string, string>();
        public RPG.Data.EquipmentDef[] AllDefs;

        // 槽位 → 角色内置容器子物体名
        static readonly System.Collections.Generic.Dictionary<string, string> SlotContainers = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Weapon", "R_hand_container" },
            { "Shield", "L_shield_container" },
        };

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void Start()
        {
            // 初始隐藏所有装备容器的网格（空手进场）
            foreach (var kv in SlotContainers)
            {
                var container = FindBone(transform, kv.Value);
                if (container != null) SetChildrenVisible(container, false);
            }
        }

        public void Equip(RPG.Data.EquipmentDef def)
        {
            if (def == null) return;
            if (string.IsNullOrEmpty(def.ItemId) || string.IsNullOrEmpty(def.Slot) || string.IsNullOrEmpty(def.MeshName))
            {
                Debug.LogWarning("[EquipmentManager] EquipmentDef 未配置 ItemId/Slot/MeshName，跳过: " + (def != null ? def.name : "null"), def);
                return;
            }
            if (!SlotContainers.TryGetValue(def.Slot, out var containerName))
            {
                Debug.LogWarning("[EquipmentManager] 未知槽位: " + def.Slot + "（装备 " + def.ItemId + "）", this);
                return;
            }
            var container = FindBone(transform, containerName);
            if (container == null)
            {
                Debug.LogWarning("[EquipmentManager] 容器未找到: " + containerName + "（装备 " + def.ItemId + "）", this);
                return;
            }
            var mesh = FindBone(container, def.MeshName);
            if (mesh == null)
            {
                Debug.LogWarning("[EquipmentManager] 网格未找到: " + def.MeshName + "（装备 " + def.ItemId + "）", this);
                return;
            }
            // 同槽位先全部隐藏，再启用目标网格（替换换装）
            SetChildrenVisible(container, false);
            SetMeshVisible(mesh, true);
            Current[def.Slot] = def.ItemId;
            EventBus.Publish(new EquipmentChanged { Slot = def.Slot, Def = def });
        }

        public void Unequip(string slot)
        {
            if (string.IsNullOrEmpty(slot)) return;
            if (SlotContainers.TryGetValue(slot, out var containerName))
            {
                var container = FindBone(transform, containerName);
                if (container != null) SetChildrenVisible(container, false);
            }
            Current.Remove(slot);
            EventBus.Publish(new EquipmentChanged { Slot = slot, Def = null });
        }

        public RPG.Data.EquipmentDef FindDef(string itemId)
        {
            if (AllDefs == null) return null;
            return System.Array.Find(AllDefs, d => d != null && d.ItemId == itemId);
        }

        Transform FindBone(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root) { var r = FindBone(c, name); if (r != null) return r; }
            return null;
        }

        static void SetChildrenVisible(Transform container, bool visible)
        {
            for (int i = 0; i < container.childCount; i++)
                SetMeshVisible(container.GetChild(i), visible);
        }

        // 用 GameObject.SetActive 切换显隐（而非 Renderer.enabled）。
        // 内置武器/盾牌网格在预制体里部分是 activeSelf=false，仅切 renderer.enabled 无效。
        static void SetMeshVisible(Transform t, bool visible)
        {
            if (t.TryGetComponent<Renderer>(out _))
                t.gameObject.SetActive(visible);
        }
    }
}

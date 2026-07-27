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

        // 槽位 → 角色内置容器子物体名列表（支持主副手等多个容器同属一个槽位）
        static readonly System.Collections.Generic.Dictionary<string, string[]> SlotContainers = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "Weapon", new string[] { "R_hand_container", "L_hand_container" } },
            { "Shield", new string[] { "L_shield_container" } },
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
                foreach (var cName in kv.Value)
                {
                    var container = FindBone(transform, cName);
                    if (container != null) SetChildrenVisible(container, false);
                }
            }

            // 防止 Unity 的生命周期竞争（如 SceneLoader 跨场景恢复比 Start 执行得早，导致网格被错误隐藏）
            // 在此重新刷新当前 Current 里已记录的装备
            var alreadyEquippedIds = new System.Collections.Generic.List<string>(Current.Values);
            foreach(var itemId in alreadyEquippedIds)
            {
                var def = FindDef(itemId);
                if (def != null) Equip(def);
            }

            // 跨场景（非槽位）转移：在此处消费 SaveApplier 抓取的待恢复装备。
            // 必须由 Start 消费（新玩家上仅执行一次），否则 DeferApply 提前 Equip 的网格
            // 会被本方法“隐藏所有容器”覆盖，导致进新场景后手上装备消失。
            var pending = SaveApplier.ConsumePendingTransfer();
            if (pending != null)
            {
                if (GameState.Instance != null && pending.hp > 0)
                    GameState.Instance.PlayerHP = pending.hp;
                if (pending.equipSlots != null && pending.equipIds != null)
                {
                    int n = Mathf.Min(pending.equipSlots.Length, pending.equipIds.Length);
                    for (int i = 0; i < n; i++)
                    {
                        var id = pending.equipIds[i];
                        if (string.IsNullOrEmpty(id) || AllDefs == null) continue;
                        var def = System.Array.Find(AllDefs, x => x != null && x.ItemId == id);
                        if (def != null) Equip(def);
                    }
                }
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
            if (!SlotContainers.TryGetValue(def.Slot, out var containerNames))
            {
                Debug.LogWarning("[EquipmentManager] 未知槽位: " + def.Slot + "（装备 " + def.ItemId + "）", this);
                return;
            }
            
            Transform targetMesh = null;
            Transform targetContainer = null;
            
            // 同槽位先全部隐藏
            foreach (var cName in containerNames)
            {
                var container = FindBone(transform, cName);
                if (container != null)
                {
                    SetChildrenVisible(container, false);
                    if (targetMesh == null)
                    {
                        var mesh = FindBone(container, def.MeshName);
                        if (mesh != null)
                        {
                            targetMesh = mesh;
                            targetContainer = container;
                        }
                    }
                }
            }

            if (targetMesh == null)
            {
                Debug.LogWarning("[EquipmentManager] 网格未找到: " + def.MeshName + "（装备 " + def.ItemId + "）", this);
                return;
            }

            // 启用目标网格
            SetMeshVisible(targetMesh, true);
            Current[def.Slot] = def.ItemId;
            EventBus.Publish(new EquipmentChanged { Slot = def.Slot, Def = def });
        }

        public void Unequip(string slot)
        {
            if (string.IsNullOrEmpty(slot)) return;
            if (SlotContainers.TryGetValue(slot, out var containerNames))
            {
                foreach (var cName in containerNames)
                {
                    var container = FindBone(transform, cName);
                    if (container != null) SetChildrenVisible(container, false);
                }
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

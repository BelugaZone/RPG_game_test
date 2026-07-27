using System.Collections.Generic;
using UnityEngine;
using RPG.Core;

namespace RPG.Player
{
    /// <summary>存档桥接：捕获玩家数据写入指定槽位；从 SaveData 恢复玩家。</summary>
    public class SaveApplier : MonoBehaviour
    {
        public static SaveApplier Instance { get; private set; }

        /// <summary>跨场景（非槽位）转移用：抓取离开场景的玩家状态，在新场景 Apply。
        /// 槽位读档路径不使用它（走 Apply(slot data)）。</summary>
        static SaveData _pendingTransfer;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public static void CreateOnSystems()
        {
            if (Instance != null) return;
            var systems = GameObject.Find("Systems");
            if (systems != null) systems.AddComponent<SaveApplier>();
        }

        /// <summary>采集当前玩家数据并写入指定槽位（1..3）。</summary>
        public void Save(int slot, string scene)
        {
            var p = PlayerController.Instance;
            if (p == null) { Debug.LogWarning("[SaveApplier] 无 PlayerController，跳过保存。"); return; }
            var d = Capture(p);
            d.scene = scene;
            d.saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            if (SaveSystem.Instance != null) SaveSystem.Instance.WriteSlot(slot, d);
        }

        /// <summary>从存档恢复位置/朝向/HP/装备。场景切换后由 SceneLoader 反射调用。</summary>
        public void Apply(SaveData d)
        {
            if (d == null) return;
            ApplyToPlayer(d, PlayerController.Instance);
        }

        /// <summary>跨场景（非槽位）转移：抓取当前玩家装备/HP 到内存（不抓位置——目标场景用出生点）。
        /// 场景卸载前由 SceneLoader 反射调用。必须在 LoadSceneAsync 之前，否则 PlayerController.Instance 已随场景销毁。</summary>
        public void CaptureCurrent()
        {
            var p = PlayerController.Instance;
            if (p == null) { _pendingTransfer = null; return; }
            var d = Capture(p);
            // 跨场景不恢复位置（走目标场景出生点）；只保留 HP + 装备。
            d.pos = null;
            _pendingTransfer = d;
        }

        /// <summary>跨场景转移恢复入口（由 SceneLoader 反射调用）。
        /// 注意：此方法在新场景“激活之前”就会被调用（旧玩家尚存活、新玩家尚未 Awake），
        /// 因此绝不能在此消费 _pendingTransfer，否则会装备到即将销毁的旧玩家身上，
        /// 而新玩家的 EquipmentManager.Start 拿不到待恢复数据 → 进新场景手上装备消失。
        /// 实际恢复完全交由新玩家 EquipmentManager.Start 通过 ConsumePendingTransfer 完成。
        /// 本方法保留为反射入口，但不做任何事。
        /// </summary>
        public void ApplyPending()
        {
            // 故意留空：由新玩家 EquipmentManager.Start 消费 _pendingTransfer。
        }

        /// <summary>新场景玩家的 EquipmentManager.Start 调用：取出并清空跨场景待恢复装备。
        /// 由 Start（在新玩家上仅执行一次）消费，彻底消除“恢复 vs Start 隐藏”的竞态。</summary>
        public static SaveData ConsumePendingTransfer()
        {
            var d = _pendingTransfer;
            _pendingTransfer = null;
            return d;
        }

        void ApplyToPlayer(SaveData d, PlayerController p)
        {
            if (d == null || p == null) return;
            if (d.pos != null && d.pos.Length >= 3)
                p.Teleport(new Vector3(d.pos[0], d.pos[1], d.pos[2]), d.rotY);
            if (Camera.main != null)
            {
                var cf = Camera.main.GetComponent<CameraFollow>();
                if (cf != null) cf.SyncYaw(d.rotY);
            }
            if (GameState.Instance != null)
                GameState.Instance.PlayerHP = d.hp;

            var em = p.GetComponent<EquipmentManager>();
            if (em != null && d.equipSlots != null && d.equipIds != null)
            {
                int n = Mathf.Min(d.equipSlots.Length, d.equipIds.Length);
                for (int i = 0; i < n; i++)
                {
                    var id = d.equipIds[i];
                    if (string.IsNullOrEmpty(id) || em.AllDefs == null) continue;
                    var def = System.Array.Find(em.AllDefs, x => x != null && x.ItemId == id);
                    if (def != null) em.Equip(def);
                }
            }
        }

        static SaveData Capture(PlayerController p)
        {
            var d = new SaveData
            {
                pos = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z },
                rotY = p.transform.eulerAngles.y,
                hp = GameState.Instance != null ? GameState.Instance.PlayerHP : 100
            };
            var em = p.GetComponent<EquipmentManager>();
            if (em != null && em.Current != null && em.Current.Count > 0)
            {
                var slots = new List<string>();
                var ids = new List<string>();
                foreach (var kv in em.Current) { slots.Add(kv.Key); ids.Add(kv.Value); }
                d.equipSlots = slots.ToArray();
                d.equipIds = ids.ToArray();
            }
            return d;
        }
    }
}

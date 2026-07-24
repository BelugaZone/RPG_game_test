using System.Collections.Generic;
using UnityEngine;
using RPG.Core;

namespace RPG.Player
{
    /// <summary>
    /// 存档桥接：挂在 Systems 常驻物体上。
    /// 捕获玩家数据 → SaveSystem（Core）写盘；读取存档 → 恢复到玩家。
    /// 放在 RPG.Player 程序集以避免 Core ↔ Player 循环引用。
    /// </summary>
    public class SaveApplier : MonoBehaviour
    {
        public static SaveApplier Instance { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        /// <summary>由 Bootstrap 反射调用（RPG.Core 不能引用 RPG.Player，避免程序集成环）。</summary>
        public static void CreateOnSystems()
        {
            if (Instance != null) return;
            var systems = GameObject.Find("Systems");
            if (systems != null) systems.AddComponent<SaveApplier>();
        }

        /// <summary>采集当前玩家数据并写入 PlayerPrefs。</summary>
        public void Save(string scene)
        {
            var p = PlayerController.Instance;
            if (p == null)
            {
                Debug.LogWarning("[SaveApplier] 场景中无 PlayerController，跳过保存。");
                return;
            }
            var d = Capture(p);
            d.scene = scene;
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.PendingData = d;
                SaveSystem.Instance.Write(d);
            }
        }

        /// <summary>
        /// 退出时自动保存：由 SaveSystem.OnApplicationQuit 直接调用（单一入口，无回调顺序依赖）。
        /// </summary>
        public void CaptureForQuit()
        {
            var p = PlayerController.Instance;
            if (p == null || SaveSystem.Instance == null) return;
            SaveSystem.Instance.PendingData = Capture(p);
        }

        /// <summary>从存档恢复位置 / 朝向 / HP / 装备。场景切换后调用。</summary>
        public void Apply(SaveData d)
        {
            if (d == null) return;
            var p = PlayerController.Instance;
            if (p == null)
            {
                Debug.LogWarning("[SaveApplier] 场景中无 PlayerController，无法应用存档。");
                return;
            }
            if (d.pos != null && d.pos.Length >= 3)
                p.Teleport(new Vector3(d.pos[0], d.pos[1], d.pos[2]), d.rotY);
            // 相机 yaw 同步，避免恢复视角瞬间甩头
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

        void OnApplicationQuit()
        {
            // 单一保存入口在 SaveSystem.OnApplicationQuit（反射调用 CaptureForQuit），
            // 这里不再自行捕获，彻底消除退出时两个 OnApplicationQuit 的执行顺序竞态。
        }

        static SaveData Capture(PlayerController p)
        {
            var d = new SaveData
            {
                pos = new[]
                {
                    p.transform.position.x,
                    p.transform.position.y,
                    p.transform.position.z
                },
                rotY = p.transform.eulerAngles.y,
                hp = GameState.Instance != null ? GameState.Instance.PlayerHP : 100
            };
            var em = p.GetComponent<EquipmentManager>();
            if (em != null && em.Current != null && em.Current.Count > 0)
            {
                var slots = new List<string>();
                var ids = new List<string>();
                foreach (var kv in em.Current)
                {
                    slots.Add(kv.Key);
                    ids.Add(kv.Value);
                }
                d.equipSlots = slots.ToArray();
                d.equipIds = ids.ToArray();
            }
            return d;
        }
    }
}

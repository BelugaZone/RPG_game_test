using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    /// <summary>
    /// JsonUtility 不能直接序列化 Dictionary&lt;string,string&gt;，
    /// 装备信息拆成两个平行数组：equipSlots[i] 对应 equipIds[i]。
    /// </summary>
    [System.Serializable]
    public class SaveData
    {
        public float[] pos = new float[3];
        public float rotY;
        public string[] equipSlots = new string[0];
        public string[] equipIds = new string[0];
        public int hp;
        public string scene;
    }

    /// <summary>
    /// 存档数据容器（纯数据，不依赖 RPG.Player，避免 Core → Player 程序集成环）。
    /// 实际的保存/恢复逻辑在 RPG.Player.SaveApplier 中。
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        const string KEY = "RPG_Save";

        /// <summary>由 SaveApplier 在保存前写入当前数据；为 null 表示本运行期未捕获过。</summary>
        public SaveData PendingData { get; set; }

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public bool HasSave() => PlayerPrefs.HasKey(KEY);

        public void Write(SaveData d)
        {
            if (d == null) return;
            PlayerPrefs.SetString(KEY, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        public SaveData Load()
        {
            if (!HasSave()) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KEY));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SaveSystem] 存档解析失败: " + e.Message);
                return null;
            }
        }

        /// <summary>清空存档（供"新游戏"使用）。</summary>
        public void Clear()
        {
            PlayerPrefs.DeleteKey(KEY);
            PlayerPrefs.Save();
        }

        void OnApplicationQuit()
        {
            // 单一保存入口：先让 SaveApplier 捕获玩家数据（反射，Player 程序集），再统一写盘。
            // 不再依赖"SaveApplier.OnApplicationQuit 先于本回调执行"的事件顺序。
            var t = System.Type.GetType("RPG.Player.SaveApplier, RPG.Player");
            if (t != null)
            {
                var inst = t.GetProperty("Instance",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
                if (inst != null)
                    t.GetMethod("CaptureForQuit",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                        ?.Invoke(inst, null);
            }
            else
            {
                Debug.LogWarning("[SaveSystem] 反射找不到 RPG.Player.SaveApplier，退出自动保存跳过捕获。");
            }

            if (PendingData == null) return;
            PendingData.scene = SceneManager.GetActiveScene().name;
            Write(PendingData);
        }
    }
}

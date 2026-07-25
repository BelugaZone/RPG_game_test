using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    [System.Serializable]
    public class SaveData
    {
        public float[] pos = new float[3];
        public float rotY;
        public string[] equipSlots = new string[0];
        public string[] equipIds = new string[0];
        public int hp;
        public string scene;
        public string saveTime;
    }

    [System.Serializable]
    public class SaveMeta
    {
        public string[] time = new string[3];
        public string[] scene = new string[3];
        public bool[] exists = new bool[3];
    }

    /// <summary>3 槽位存档（PlayerPrefs）。槽位编号 1..3。</summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        const int SlotCount = 3;
        const string MetaKey = "RPG_SaveMeta";

        static string SlotKey(int slot) => "RPG_Save_" + slot;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        bool ValidSlot(int slot) => slot >= 1 && slot <= SlotCount;

        public bool HasSlot(int slot) => ValidSlot(slot) && PlayerPrefs.HasKey(SlotKey(slot));

        public SaveData LoadSlot(int slot)
        {
            if (!HasSlot(slot)) return null;
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SlotKey(slot))); }
            catch (System.Exception e) { Debug.LogWarning("[SaveSystem] 槽" + slot + "解析失败: " + e.Message); return null; }
        }

        public void WriteSlot(int slot, SaveData d)
        {
            if (!ValidSlot(slot) || d == null) return;
            PlayerPrefs.SetString(SlotKey(slot), JsonUtility.ToJson(d));
            PlayerPrefs.Save();
            WriteMeta(slot, d);
        }

        public void ClearSlot(int slot)
        {
            if (!ValidSlot(slot)) return;
            PlayerPrefs.DeleteKey(SlotKey(slot));
            PlayerPrefs.Save();
            WriteMeta(slot, null);
        }

        public void ClearAll()
        {
            for (int i = 1; i <= SlotCount; i++) { PlayerPrefs.DeleteKey(SlotKey(i)); }
            PlayerPrefs.DeleteKey(MetaKey);
            PlayerPrefs.Save();
        }

        /// <summary>读取三槽元信息（时间/场景/是否存在）。</summary>
        public SaveMeta GetMeta()
        {
            var meta = LoadMeta();
            // 以实际 key 存在性为准，校正 exists
            for (int i = 0; i < SlotCount; i++)
                meta.exists[i] = PlayerPrefs.HasKey(SlotKey(i + 1));
            return meta;
        }

        SaveMeta LoadMeta()
        {
            if (!PlayerPrefs.HasKey(MetaKey)) return new SaveMeta();
            try { return JsonUtility.FromJson<SaveMeta>(PlayerPrefs.GetString(MetaKey)); }
            catch { return new SaveMeta(); }
        }

        void WriteMeta(int slot, SaveData d)
        {
            var meta = LoadMeta();
            int i = slot - 1;
            if (d != null)
            {
                meta.time[i] = d.saveTime ?? "";
                meta.scene[i] = d.scene ?? "";
                meta.exists[i] = true;
            }
            else
            {
                meta.time[i] = "";
                meta.scene[i] = "";
                meta.exists[i] = false;
            }
            PlayerPrefs.SetString(MetaKey, JsonUtility.ToJson(meta));
            PlayerPrefs.Save();
        }
    }
}

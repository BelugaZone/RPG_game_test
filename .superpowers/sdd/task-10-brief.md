## Task 10: 存档系统（PlayerPrefs JSON）

**Files:**
- Create: `Assets/RPG/Scripts/Core/SaveSystem.cs`

**Interfaces:**
- Consumes: `PlayerController.Teleport`（Task 2）、`EquipmentManager.Current`（Task 7）
- Produces: `SaveSystem.Save()/Load()/HasSave()`

- [ ] **Step 1: SaveSystem**

```csharp
using UnityEngine;
using RPG.Player;
namespace RPG.Core
{
    [System.Serializable]
    public class SaveData
    {
        public float[] pos = new float[3];
        public float rotY;
        public System.Collections.Generic.Dictionary<string, string> equipped;
        public int hp;
        public string scene;
    }

    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance;
        const string KEY = "RPG_Save";
        void Awake() { Instance = this; }

        public bool HasSave() => PlayerPrefs.HasKey(KEY);

        public void Save(string scene)
        {
            var p = PlayerController.Instance;
            var d = new SaveData
            {
                pos = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z },
                rotY = p.transform.eulerAngles.y,
                equipped = p.GetComponent<EquipmentManager>().Current,
                hp = GameState.Instance.PlayerHP,
                scene = scene
            };
            PlayerPrefs.SetString(KEY, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        public SaveData Load()
        {
            if (!HasSave()) return null;
            return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KEY));
        }

        public void Apply(SaveData d)
        {
            var p = PlayerController.Instance;
            p.Teleport(new Vector3(d.pos[0], d.pos[1], d.pos[2]), d.rotY);
            GameState.Instance.PlayerHP = d.hp;
            var em = p.GetComponent<EquipmentManager>();
            foreach (var kv in d.equipped)
            {
                var def = System.Array.Find(em.AllDefs, x => x.ItemId == kv.Value);
                if (def != null) em.Equip(def);
            }
        }

        void OnApplicationQuit() => Save(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}
```

注意：`JsonUtility` 不直接序列化 Dictionary，改为存两个平行数组 `equipSlots[]`/`equipIds[]`。实现时调整 SaveData 结构。

- [ ] **Step 2: 接入 Bootstrap + 主菜单"继续游戏"**

`Systems` 物体加 `SaveSystem`。主菜单（Task 12）"继续游戏"按钮调 `SceneLoader.Instance.LoadScene(SaveSystem.Instance.Load().scene)` 后 `Apply`。

- [ ] **Step 3: 验证**

Play：换装+移动位置后退出 Play，再进 Play 点"继续游戏"恢复位置与配件。

---


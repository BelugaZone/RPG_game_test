## Task 11: SceneLoader + Loading 进度条 + Forest 场景

**Files:**
- Create: `Assets/RPG/Scripts/Core/SceneLoader.cs`
- Create: `Assets/RPG/Scripts/UI/LoadingPanel.cs`
- Create: `Assets/RPG/Scenes/Forest.unity`

**Interfaces:**
- Produces: `SceneLoader.Instance.LoadScene(string scene, string spawnPoint)`

- [ ] **Step 1: SceneLoader**

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
namespace RPG.Core
{
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance;
        void Awake() { Instance = this; }

        public void LoadScene(string scene, string spawnPoint = "SpawnPoint")
        {
            SaveSystem.Instance?.Save(SceneManager.GetActiveScene().name);
            StartCoroutine(LoadRoutine(scene, spawnPoint));
        }

        IEnumerator LoadRoutine(string scene, string spawnPoint)
        {
            InputRouter.Instance.PushContext(InputContext.Loading);
            var panel = FindObjectOfType<RPG.UI.LoadingPanel>(true);
            panel.Show();
            yield return null;

            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                panel.SetProgress(op.progress / 0.9f);
                yield return null;
            }
            panel.SetProgress(1f);
            op.allowSceneActivation = true;
            yield return null;

            var spawn = GameObject.Find(spawnPoint);
            if (spawn != null && Player.PlayerController.Instance != null)
                Player.PlayerController.Instance.Teleport(spawn.transform.position, spawn.transform.eulerAngles.y);

            panel.Hide();
            InputRouter.Instance.PopContext();
        }
    }
}
```

- [ ] **Step 2: LoadingPanel**

```csharp
using UnityEngine;
using UnityEngine.UI;
namespace RPG.UI
{
    public class LoadingPanel : UIPanel
    {
        public Image ProgressFill;
        public void SetProgress(float v) => ProgressFill.fillAmount = v;
    }
}
```

- [ ] **Step 3: 建 Forest 场景 + Build Settings**

unity-mcp：`manage_scene action=create scene_name=Forest`（地面+几棵树+回 Main 的 Teleporter+SpawnPoint 空物体）；`manage_build action=scenes` 把 Main/Forest 都加入 Build Settings。

- [ ] **Step 4: 验证**

Play 主场景按 F 传送点 → Loading 进度条走满 → 进入 Forest 出生在 SpawnPoint → 再按 F 回 Main。

---


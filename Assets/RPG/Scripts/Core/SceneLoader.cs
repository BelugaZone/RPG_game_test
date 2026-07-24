using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    /// <summary>
    /// 异步场景加载 + Loading 进度条 + 出生点传送 + 存档集成。
    /// 挂在常驻 Systems 物体上（由 Bootstrap 创建）。
    /// RPG.Core 不引用 RPG.UI / RPG.Player（避免程序集成环），
    /// 进度条与玩家传送通过反射桥接。
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        /// <summary>
        /// 主菜单"继续游戏"流程置 true：场景加载完成后应用 SaveSystem 中的存档并复位。
        /// </summary>
        public static bool PendingLoadSave;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public void LoadScene(string scene, string spawnPoint = "SpawnPoint")
        {
            SaveApplierBridge("Save", SceneManager.GetActiveScene().name);
            StartCoroutine(LoadRoutine(scene, spawnPoint));
        }

        IEnumerator LoadRoutine(string scene, string spawnPoint)
        {
            if (InputRouter.Instance != null)
                InputRouter.Instance.PushContext(InputContext.Loading);

            object panel = FindLoadingPanel();
            PanelCall(panel, "Show", null);
            PanelSetProgress(panel, 0f);
            yield return null;

            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                PanelSetProgress(panel, op.progress / 0.9f);
                yield return null;
            }
            PanelSetProgress(panel, 1f);
            op.allowSceneActivation = true;
            yield return null;
            yield return null; // 等新场景 Awake/Start

            if (PendingLoadSave)
            {
                PendingLoadSave = false;
                if (SaveSystem.Instance != null && SaveSystem.Instance.HasSave())
                {
                    var d = SaveSystem.Instance.Load();
                    SaveApplierBridge("Apply", d);
                }
            }
            else
            {
                var spawn = GameObject.Find(spawnPoint);
                if (spawn != null)
                    PlayerTeleport(spawn.transform.position, spawn.transform.eulerAngles.y);
            }

            PanelCall(panel, "Hide", null);
            if (InputRouter.Instance != null)
                InputRouter.Instance.PopContext();
        }

        static object FindLoadingPanel()
        {
            var t = System.Type.GetType("RPG.UI.LoadingPanel, RPG.UI");
            if (t == null) return null;
            return Resources.FindObjectsOfTypeAll(t) is { } all
                ? System.Array.Find(all, o => o is Component c && c.gameObject.scene.IsValid())
                : null;
        }

        static void PanelCall(object panel, string method, object arg)
        {
            if (panel == null) return;
            var m = panel.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
            m?.Invoke(panel, arg == null ? null : new[] { arg });
        }

        static void PanelSetProgress(object panel, float v)
        {
            if (panel == null) return;
            var m = panel.GetType().GetMethod("SetProgress", BindingFlags.Public | BindingFlags.Instance);
            m?.Invoke(panel, new object[] { v });
        }

        static void PlayerTeleport(Vector3 pos, float yaw)
        {
            var t = System.Type.GetType("RPG.Player.PlayerController, RPG.Player");
            if (t == null) return;
            var inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (inst == null) return;
            t.GetMethod("Teleport", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(inst, new object[] { pos, yaw });
        }

        static void SaveApplierBridge(string method, object arg)
        {
            var t = System.Type.GetType("RPG.Player.SaveApplier, RPG.Player");
            if (t == null)
            {
                Debug.LogWarning("[SceneLoader] 反射找不到 RPG.Player.SaveApplier，跳过 " + method + "。");
                return;
            }
            var inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (inst == null)
            {
                Debug.LogWarning("[SceneLoader] SaveApplier.Instance 为 null，跳过 " + method + "。");
                return;
            }
            t.GetMethod(method, BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(inst, new[] { arg });
        }
    }
}

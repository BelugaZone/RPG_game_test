using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    /// <summary>异步场景加载 + Loading 进度条 + 出生点传送 + 槽位存档应用。</summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        /// <summary>-1=走 SpawnPoint；>=0=加载该槽位存档。</summary>
        public static int PendingLoadSlot = -1;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public void LoadScene(string scene, string spawnPoint = "SpawnPoint")
        {
            StartCoroutine(LoadRoutine(scene, spawnPoint));
        }

        /// <summary>加载指定槽位存档：读槽位 scene，加载后应用。</summary>
        public void LoadFromSlot(int slot)
        {
            if (SaveSystem.Instance == null) return;
            var d = SaveSystem.Instance.LoadSlot(slot);
            if (d == null || string.IsNullOrEmpty(d.scene))
            {
                Debug.LogWarning("[SceneLoader] 槽" + slot + "无有效存档或场景名。");
                return;
            }
            PendingLoadSlot = slot;
            StartCoroutine(LoadRoutine(d.scene, "SpawnPoint"));
        }

        IEnumerator LoadRoutine(string scene, string spawnPoint)
        {
            // 排空残留面板+UI上下文（Core 不能引用 RPG.UI，走反射桥接）
            var uiMgrType = System.Type.GetType("RPG.UI.UIManager, RPG.UI");
            if (uiMgrType != null)
            {
                var instProp = uiMgrType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                var ui = instProp?.GetValue(null);
                if (ui != null)
                    uiMgrType.GetMethod("CloseAllPanels", BindingFlags.Public | BindingFlags.Instance)?.Invoke(ui, null);
            }

            if (InputRouter.Instance != null)
                InputRouter.Instance.PushContext(InputContext.Loading);

            // 跨场景（非槽位）转移：场景卸载前抓取当前玩家装备/HP/位置到内存，
            // 加载后 ApplyPending 应用到新玩家。槽位读档走 Apply(slot data)，不使用此路径。
            if (PendingLoadSlot < 0)
                SaveApplierBridgeNoArg("CaptureCurrent");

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
            yield return null;

            if (PendingLoadSlot >= 0)
            {
                int slot = PendingLoadSlot;
                PendingLoadSlot = -1;
                if (SaveSystem.Instance != null)
                {
                    var d = SaveSystem.Instance.LoadSlot(slot);
                    SaveApplierBridge("Apply", d);
                }
            }
            else
            {
                // 跨场景转移：把离开场景时抓取的装备/HP 应用到新玩家。
                // 实际装备恢复由新玩家 EquipmentManager.Start 消费 SaveApplier 的待恢复数据完成；
                // 此处 ApplyPending 仅作兜底（新玩家无 EquipmentManager 时）。
                SaveApplierBridgeNoArg("ApplyPending");
                // 若没有抓取到状态（如首次进入），退回出生点。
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
            if (panel == null || (panel is UnityEngine.Object uo && uo == null)) return;
            var m = panel.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
            m?.Invoke(panel, arg == null ? null : new[] { arg });
        }

        static void PanelSetProgress(object panel, float v)
        {
            if (panel == null || (panel is UnityEngine.Object uo && uo == null)) return;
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
            if (t == null) { Debug.LogWarning("[SceneLoader] 反射找不到 SaveApplier，跳过 " + method + "。"); return; }
            var inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (inst == null) { Debug.LogWarning("[SceneLoader] SaveApplier.Instance 为 null，跳过 " + method + "。"); return; }
            t.GetMethod(method, BindingFlags.Public | BindingFlags.Instance)?.Invoke(inst, new[] { arg });
        }

        /// <summary>无参反射桥接：调用 SaveApplier 的 CaptureCurrent / ApplyPending。</summary>
        static void SaveApplierBridgeNoArg(string method)
        {
            var t = System.Type.GetType("RPG.Player.SaveApplier, RPG.Player");
            if (t == null) { Debug.LogWarning("[SceneLoader] 反射找不到 SaveApplier，跳过 " + method + "。"); return; }
            var inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (inst == null) { Debug.LogWarning("[SceneLoader] SaveApplier.Instance 为 null，跳过 " + method + "。"); return; }
            t.GetMethod(method, BindingFlags.Public | BindingFlags.Instance)?.Invoke(inst, null);
        }
    }
}

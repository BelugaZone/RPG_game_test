using UnityEngine;
namespace RPG.Core
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (GameState.Instance == null)
            {
                var go = new GameObject("Systems");
                go.AddComponent<GameState>();
                go.AddComponent<InputRouter>();
                go.AddComponent<SaveSystem>();
                go.AddComponent<SceneLoader>();
                // SaveApplier 在 RPG.Player 程序集，Core 不能直接引用，用反射挂上。
                var t = System.Type.GetType("RPG.Player.SaveApplier, RPG.Player");
                if (t != null)
                {
                    var m = t.GetMethod("CreateOnSystems", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    m?.Invoke(null, null);
                }
                else
                {
                    Debug.LogWarning("[Bootstrap] 反射找不到 RPG.Player.SaveApplier，存档恢复功能将不可用。");
                }
                // 持久 UI 预制体（RPG.Core 不引用 RPG.UI；经 Resources.Load<GameObject> + GUID 运行时解析）
                var uiPrefab = UnityEngine.Resources.Load<GameObject>("UISystem");
                if (uiPrefab != null)
                {
                    var ui = UnityEngine.Object.Instantiate(uiPrefab);
                    ui.name = "UISystem";
                    UnityEngine.Object.DontDestroyOnLoad(ui);
                }
                else
                {
                    Debug.LogWarning("[Bootstrap] Resources/UISystem 预制体缺失，UI 不可用。");
                }
            }
        }
    }
}

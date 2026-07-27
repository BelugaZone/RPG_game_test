using UnityEngine;
using UnityEngine.UI;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>主菜单：新游戏/继续游戏(选槽)/退出。继续走槽位选择。</summary>
    public class MainMenuPanel : UIPanel
    {
        public Button ContinueButton;
        public Button QuitButton;

        void Start()
        {
            Show();
            if (InputRouter.Instance != null)
                InputRouter.Instance.PushContext(InputContext.UI);

            if (ContinueButton != null)
            {
                bool any = false;
                if (SaveSystem.Instance != null)
                {
                    var meta = SaveSystem.Instance.GetMeta();
                    any = meta.exists[0] || meta.exists[1] || meta.exists[2];
                }
                ContinueButton.interactable = any;
            }

            if (QuitButton != null)
            {
                QuitButton.onClick.AddListener(OnQuit);
            }
        }

        void OnDestroy()
        {
            if (InputRouter.Instance != null)
                InputRouter.Instance.PopContext();
        }

        public void OnNewGame()
        {
            // 新游戏不清档；走 SpawnPoint
            SceneLoader.PendingLoadSlot = -1;
            SceneLoader.Instance.LoadScene("Main");
        }

        public void OnContinue()
        {
            if (SaveSlotPanel.Instance == null) return;
            UIManager.Instance.OpenPanel(SaveSlotPanel.Instance);
            SaveSlotPanel.Instance.OpenLoad();
        }

        public void OnQuit()
        {
#if UNITY_EDITOR
            // Stop play mode when running in the Unity editor
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

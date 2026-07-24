using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.UI
{
    /// <summary>
    /// 主菜单面板：开始新游戏 / 继续游戏 / 退出。
    /// 挂在 MainMenu 场景 Canvas 下，按钮 OnClick 直接绑定三个公开方法。
    /// </summary>
    public class MainMenuPanel : UIPanel
    {
        public Button ContinueButton;

        void Start()
        {
            Show();
            // 主菜单是 UI 场景：推入 UI 上下文，解锁光标（否则 InputRouter 默认锁定在屏幕中央）
            if (InputRouter.Instance != null)
                InputRouter.Instance.PushContext(InputContext.UI);
            // 无存档时"继续游戏"置灰
            if (ContinueButton != null)
                ContinueButton.interactable = SaveSystem.Instance != null && SaveSystem.Instance.HasSave();
        }

        void OnDestroy()
        {
            // 离开主菜单时恢复 Gameplay 上下文（进入 Main/Forest 后光标应重新锁定）
            if (InputRouter.Instance != null)
                InputRouter.Instance.PopContext();
        }

        public void OnNewGame()
        {
            SceneLoader.PendingLoadSave = false;
            // 防旧档污染：新游戏清掉旧存档
            if (SaveSystem.Instance != null) SaveSystem.Instance.Clear();
            SceneLoader.Instance.LoadScene("Main");
        }

        public void OnContinue()
        {
            var d = SaveSystem.Instance.Load();
            if (d != null)
            {
                SceneLoader.PendingLoadSave = true;
                SceneLoader.Instance.LoadScene(d.scene);
            }
        }

        public void OnQuit() => Application.Quit();
    }
}

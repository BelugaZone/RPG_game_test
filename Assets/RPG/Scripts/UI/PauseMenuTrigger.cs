using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>监听 ESC：Gameplay 时打开暂停菜单；暂停菜单为栈顶时关闭。</summary>
    public class PauseMenuTrigger : MonoBehaviour
    {
        public PauseMenuPanel PausePanel;

        void Update()
        {
            if (InputRouter.Instance == null || PausePanel == null) return;
            if (!InputRouter.Instance.EscapePressed) return;

            if (InputRouter.Instance.Current == InputContext.Gameplay)
            {
                Time.timeScale = 0f;
                UIManager.Instance.OpenPanel(PausePanel);
            }
            else if (InputRouter.Instance.Current == InputContext.UI
                     && UIManager.Instance.Current == PausePanel)
            {
                Time.timeScale = 1f;
                UIManager.Instance.ClosePanel();
            }
        }
    }
}

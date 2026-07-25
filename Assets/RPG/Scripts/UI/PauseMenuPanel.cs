using UnityEngine;
using UnityEngine.UI;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>ESC 暂停菜单：继续/存档/加载/返回主菜单。打开时冻结世界。</summary>
    public class PauseMenuPanel : UIPanel
    {
        public SaveSlotPanel SaveSlots;

        public void OnContinue()
        {
            Time.timeScale = 1f;
            UIManager.Instance.ClosePanel();
        }

        public void OnSave()
        {
            if (SaveSlots == null) return;
            UIManager.Instance.OpenPanel(SaveSlots);
            SaveSlots.OpenSave();
        }

        public void OnLoad()
        {
            if (SaveSlots == null) return;
            UIManager.Instance.OpenPanel(SaveSlots);
            SaveSlots.OpenLoad();
        }

        public void OnReturnToMenu()
        {
            Time.timeScale = 1f;
            UIManager.Instance.ClosePanel();
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("MainMenu");
        }
    }
}

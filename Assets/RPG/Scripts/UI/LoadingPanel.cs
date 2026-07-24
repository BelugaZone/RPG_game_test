using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI
{
    /// <summary>场景加载进度面板。ProgressFill 使用 Image.type = Filled。</summary>
    public class LoadingPanel : UIPanel
    {
        public Image ProgressFill;

        public void SetProgress(float v)
        {
            if (ProgressFill != null) ProgressFill.fillAmount = Mathf.Clamp01(v);
        }
    }
}

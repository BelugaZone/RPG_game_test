using UnityEngine;
using System.Collections;
namespace RPG.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIPanel : MonoBehaviour
    {
        protected CanvasGroup Cg;
        public bool IsOpen { get; private set; }
        protected virtual void Awake() { Cg = GetComponent<CanvasGroup>(); SetClosedImmediate(); }
        public void Show() { StopAllCoroutines(); StartCoroutine(Fade(1f, true)); }
        public void Hide() { StopAllCoroutines(); StartCoroutine(Fade(0f, false)); }

        /// <summary>立即把面板置为关闭状态（无淡入淡出）。用于初始隐藏/复用旧面板。</summary>
        public void SetClosedImmediate()
        {
            StopAllCoroutines();
            if (Cg == null) Cg = GetComponent<CanvasGroup>();
            IsOpen = false;
            Cg.alpha = 0f;
            Cg.interactable = false;
            Cg.blocksRaycasts = false;
        }
        IEnumerator Fade(float target, bool open)
        {
            if (Cg == null) Cg = GetComponent<CanvasGroup>(); // edit-mode safety: Awake doesn't run in EditMode tests
            IsOpen = open;
            if (open) { Cg.interactable = true; Cg.blocksRaycasts = true; }
            float start = Cg.alpha, t = 0;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                Cg.alpha = Mathf.Lerp(start, target, t / 0.2f);
                yield return null;
            }
            Cg.alpha = target;
            if (!open) { Cg.interactable = false; Cg.blocksRaycasts = false; }
        }
    }
}

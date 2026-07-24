## Task 5: UIPanel 基类 + UIManager + HUD

**Files:**
- Create: `Assets/RPG/Scripts/UI/UIPanel.cs`
- Create: `Assets/RPG/Scripts/UI/UIManager.cs`
- Create: `Assets/RPG/Scripts/UI/HUDPanel.cs`
- Create: `Assets/RPG/Scripts/UI/ItemPickedUp.cs`（事件体）

**Interfaces:**
- Consumes: `EventBus`, `InputRouter`, `InteractHintChanged`（Task 4）
- Produces:
  - `UIPanel.Show()/Hide()`（协程淡入淡出）
  - `UIManager.Instance.OpenPanel(UIPanel)/ClosePanel()`
  - 事件 `RPG.UI.ItemPickedUp { public string ItemId; }`

- [ ] **Step 1: UIPanel 基类（0.2s 协程淡入淡出）**

```csharp
using UnityEngine;
using System.Collections;
namespace RPG.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIPanel : MonoBehaviour
    {
        protected CanvasGroup Cg;
        public bool IsOpen { get; private set; }
        protected virtual void Awake() { Cg = GetComponent<CanvasGroup>(); Cg.alpha = 0; Cg.interactable = false; Cg.blocksRaycasts = false; }
        public void Show() { StopAllCoroutines(); StartCoroutine(Fade(1f, true)); }
        public void Hide() { StopAllCoroutines(); StartCoroutine(Fade(0f, false)); }
        IEnumerator Fade(float target, bool open)
        {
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
```

- [ ] **Step 2: UIManager（单例 + 面板调度）**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        public UIPanel[] Panels;
        UIPanel _current;
        void Awake() { Instance = this; }
        public void OpenPanel(UIPanel p)
        {
            if (_current != null) _current.Hide();
            _current = p;
            p.Show();
            InputRouter.Instance.PushContext(InputContext.UI);
        }
        public void ClosePanel()
        {
            if (_current == null) return;
            _current.Hide();
            _current = null;
            InputRouter.Instance.PopContext();
        }
        public bool HasOpenPanel => _current != null;
    }
}
```

- [ ] **Step 3: HUDPanel + ItemPickedUp 事件**

```csharp
// ItemPickedUp.cs
namespace RPG.UI { public struct ItemPickedUp { public string ItemId; } }
```

```csharp
// HUDPanel.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Interaction;
namespace RPG.UI
{
    public class HUDPanel : MonoBehaviour
    {
        public Image HealthFill;
        public TMP_Text PlayerName;
        public TMP_Text HintText;
        void Start()
        {
            PlayerName.text = "旅行者";
            EventBus.Subscribe<InteractHintChanged>(OnHint);
            UpdateHealth();
        }
        void OnDestroy() { EventBus.Unsubscribe<InteractHintChanged>(OnHint); }
        void OnHint(InteractHintChanged e) { HintText.text = e.Hint; }
        public void UpdateHealth() { HealthFill.fillAmount = (float)GameState.Instance.PlayerHP / GameState.Instance.PlayerMaxHP; }
    }
}
```

- [ ] **Step 4: 装配 Canvas + HUD**

unity-mcp `manage_ui`：
1. 场景建 Canvas（Overlay, Scaler 1920×1080）+ EventSystem
2. Canvas 下建 HUD 物体：左上血条背景+fill Image、TMP 名字、右上灰色 RawImage（Minimap 占位）、底部居中 TMP 提示文本
3. 挂 HUDPanel 并拖拽引用
4. Canvas 下建 UIManager 物体挂 UIManager

- [ ] **Step 5: 验证**

Play：血条满值、名字显示、走近宝箱底部出"按 F 开启宝箱"，离开消失。

---


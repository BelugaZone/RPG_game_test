## Task 9: 对话系统（NPC + 逐字 + 翻页）

**Files:**
- Create: `Assets/RPG/Scripts/Data/DialogueAsset.cs`
- Create: `Assets/RPG/Scripts/Interaction/NPCDialogue.cs`
- Create: `Assets/RPG/Scripts/UI/DialoguePanel.cs`

**Interfaces:**
- Consumes: `IInteractable`（Task 4）、`UIPanel`（Task 5）
- Produces: `DialogueAsset { string[] Lines; }`

- [ ] **Step 1: DialogueAsset（SO）**

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Dialogue")]
    public class DialogueAsset : ScriptableObject
    {
        [TextArea] public string[] Lines;
    }
}
```

- [ ] **Step 2: NPCDialogue**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class NPCDialogue : MonoBehaviour, IInteractable
    {
        public RPG.Data.DialogueAsset Dialogue;
        public string GetHint() => "按 F 对话";
        public void Interact()
        {
            InputRouter.Instance.PushContext(InputContext.Dialogue);
            RPG.UI.DialoguePanel.Instance.StartDialogue(Dialogue);
        }
    }
}
```

- [ ] **Step 3: DialoguePanel（逐字协程 + 翻页）**

```csharp
using UnityEngine;
using TMPro;
using System.Collections;
using RPG.Core;
namespace RPG.UI
{
    public class DialoguePanel : UIPanel
    {
        public static DialoguePanel Instance;
        public TMP_Text Text;
        RPG.Data.DialogueAsset _dlg;
        int _idx;
        Coroutine _typing;
        protected override void Awake() { base.Awake(); Instance = this; }

        public void StartDialogue(RPG.Data.DialogueAsset dlg)
        {
            _dlg = dlg; _idx = 0;
            UIManager.Instance.OpenPanel(this);
            TypeLine();
        }

        void Update()
        {
            if (!IsOpen) return;
            if (InputRouter.Instance.InteractPressed || Input.GetMouseButtonDown(0)) Next();
            if (InputRouter.Instance.EscapePressed) End();
        }

        void TypeLine()
        {
            if (_typing != null) StopCoroutine(_typing);
            _typing = StartCoroutine(TypeText(_dlg.Lines[_idx]));
        }
        IEnumerator TypeText(string line)
        {
            Text.text = "";
            foreach (var c in line) { Text.text += c; yield return new WaitForSeconds(0.05f); }
        }
        void Next()
        {
            _idx++;
            if (_idx >= _dlg.Lines.Length) End();
            else TypeLine();
        }
        void End()
        {
            UIManager.Instance.ClosePanel();
            InputRouter.Instance.PopContext();
        }
    }
}
```

- [ ] **Step 4: 装配 NPC + 对话 UI**

unity-mcp：场景放 `BRB_worker.prefab`（Tag=NPC, Layer 默认, 挂 NPCDialogue+CapsuleCollider+空 Animator 播 idle）；Canvas 下建 DialoguePanel（半透明底+TMP 文本）；建 DialogueAsset（3 行示例文本）拖给 NPC。

- [ ] **Step 5: 验证**

Play 走近 NPC 按 F 对话逐字出、F 翻页、播完自动关闭恢复操控。

---


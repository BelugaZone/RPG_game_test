using UnityEngine;
using TMPro;
using System.Collections;
using RPG.Core;
using RPG.UIMessages;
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

        void OnEnable() { EventBus.Subscribe<DialogueRequested>(OnDialogueRequested); }
        void OnDisable() { EventBus.Unsubscribe<DialogueRequested>(OnDialogueRequested); }

        void OnDialogueRequested(DialogueRequested req) { StartDialogue(req.Dialogue); }

        public void StartDialogue(RPG.Data.DialogueAsset dlg)
        {
            if (dlg == null || dlg.Lines == null || dlg.Lines.Length == 0)
            {
                // 空资产防护：正常路径下 NPCDialogue.Interact 已拦截，不会走到这里；
                // 本分支仅作双保险，不做 Pop（配平原则：谁 Push 谁 Pop，未 Push 不 Pop）。
                return;
            }
            _dlg = dlg; _idx = 0;
            UIManager.Instance.OpenPanel(this);
            TypeLine();
        }

        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (!IsOpen) return;
            if (InputRouter.Instance.EscapePressed) { End(); return; }
            if (InputRouter.Instance.InteractPressed || Input.GetMouseButtonDown(0)) Next();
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

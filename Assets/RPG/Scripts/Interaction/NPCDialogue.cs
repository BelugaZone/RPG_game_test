using UnityEngine;
using RPG.Core;
using RPG.UIMessages;
namespace RPG.Interaction
{
    public class NPCDialogue : MonoBehaviour, IInteractable
    {
        public RPG.Data.DialogueAsset Dialogue;
        public string GetHint() => "按 F 对话";
        public void Interact()
        {
            if (Dialogue == null || Dialogue.Lines == null || Dialogue.Lines.Length == 0)
            {
                Debug.LogWarning($"[NPCDialogue] {name} 的对话资产为空，忽略交互。", this);
                return;
            }
            InputRouter.Instance.PushContext(InputContext.Dialogue);
            EventBus.Publish(new DialogueRequested { Dialogue = Dialogue });
        }
    }
}

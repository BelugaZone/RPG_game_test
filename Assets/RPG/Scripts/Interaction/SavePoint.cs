using UnityEngine;
using RPG.Core;
using RPG.UIMessages;
namespace RPG.Interaction
{
    /// <summary>存档点：靠近按 F 发 SavePointTriggered 事件，由 UI 侧打开存档面板。</summary>
    public class SavePoint : MonoBehaviour, IInteractable
    {
        public string GetHint() => "按 F 存档";
        public void Interact()
        {
            EventBus.Publish(new InteractHintChanged { Hint = "" });
            EventBus.Publish(new SavePointTriggered());
        }
    }
}

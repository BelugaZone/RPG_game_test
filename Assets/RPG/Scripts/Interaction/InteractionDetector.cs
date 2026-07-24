using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class InteractionDetector : MonoBehaviour
    {
        IInteractable _current;
        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Interactable")) return;
            _current = other.GetComponent<IInteractable>();
            EventBus.Publish(new InteractHintChanged { Hint = _current?.GetHint() ?? "" });
        }
        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Interactable")) return;
            _current = null;
            EventBus.Publish(new InteractHintChanged { Hint = "" });
        }
        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (_current != null && InputRouter.Instance.InteractPressed)
            {
                _current.Interact();
                EventBus.Publish(new InteractHintChanged { Hint = _current.GetHint() ?? "" });
            }
        }
    }
}

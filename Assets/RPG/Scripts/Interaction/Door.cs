using UnityEngine;
namespace RPG.Interaction
{
    public class Door : MonoBehaviour, IInteractable
    {
        public AudioClip OpenSound;
        bool _open;
        public string GetHint() => _open ? "" : "按 F 开门";
        public void Interact()
        {
            if (_open) return;
            _open = true;
            transform.Rotate(0, 90, 0);
            if (OpenSound != null) AudioSource.PlayClipAtPoint(OpenSound, transform.position);
        }
    }
}

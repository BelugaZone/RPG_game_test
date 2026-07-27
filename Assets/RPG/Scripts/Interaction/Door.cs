using UnityEngine;
namespace RPG.Interaction
{
    public class Door : MonoBehaviour, IInteractable
    {
        public AudioClip OpenSound;
        // No explicit Pivot; pivot calculated from door's left edge
        bool _open;
        private Vector3 _initialPos;
        private Quaternion _initialRot;

        void Awake()
        {
            _initialPos = transform.position;
            _initialRot = transform.rotation;
        }
        public string GetHint() => _open ? "按 F 关门" : "按 F 开门";
        public void Interact()
        {
            // Compute left edge pivot based on door width
            Vector3 pivotPos = transform.position + Vector3.left * (transform.localScale.x * 0.5f);
            if (_open)
            {
                // Close the door by resetting to original transform
                _open = false;
                transform.position = _initialPos;
                transform.rotation = _initialRot;
                return;
            }
            // Open the door
            _open = true;
            transform.RotateAround(pivotPos, Vector3.up, 90f);
            if (OpenSound != null) AudioSource.PlayClipAtPoint(OpenSound, transform.position);
        }
    }
}

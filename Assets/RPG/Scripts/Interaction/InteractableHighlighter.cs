using UnityEngine;
namespace RPG.Interaction
{
    // Optional: tints the renderer of an interactable while the player is in range.
    public class InteractableHighlighter : MonoBehaviour
    {
        public Color HighlightColor = Color.yellow;
        Renderer _renderer;
        Color _original;
        void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null) _original = _renderer.material.color;
        }
        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (_renderer != null) _renderer.material.color = HighlightColor;
        }
        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (_renderer != null) _renderer.material.color = _original;
        }
    }
}

using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class Chest : MonoBehaviour, IInteractable
    {
        public AudioClip OpenSound;
        public string ItemId = "potion";
        bool _opened;
        Animator _anim;
        void Awake() { _anim = GetComponent<Animator>(); }
        public string GetHint() => _opened ? "" : "按 F 开启宝箱";
        public void Interact()
        {
            if (_opened) return;
            _opened = true;
            if (_anim != null) _anim.SetTrigger("Open");
            if (OpenSound != null) AudioSource.PlayClipAtPoint(OpenSound, transform.position);
            EventBus.Publish(new RPG.UI.ItemPickedUp { ItemId = ItemId });
        }
    }
}

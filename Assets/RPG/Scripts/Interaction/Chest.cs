using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class Chest : MonoBehaviour, IInteractable
    {
        public AudioClip OpenSound;
        public string[] ItemIds = { "potion", "potion", "potion" };
        bool _opened;
        Animator _anim;
        void Awake() { _anim = GetComponent<Animator>(); }
        public string GetHint() => _opened ? "按 F 打开箱子" : "按 F 开启宝箱";
        public void Interact()
        {
            if (!_opened)
            {
                _opened = true;
                if (_anim != null) _anim.SetTrigger("Open");
                if (OpenSound != null) AudioSource.PlayClipAtPoint(OpenSound, transform.position);
            }
            // 反射调 ChestPanel.Instance.Open(this)，避免 Interaction→UI 引用环
            var t = System.Type.GetType("RPG.UI.ChestPanel, RPG.UI");
            if (t != null)
            {
                var inst = t.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
                t.GetMethod("Open", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.Invoke(inst, new object[] { this });
            }
        }
    }
}

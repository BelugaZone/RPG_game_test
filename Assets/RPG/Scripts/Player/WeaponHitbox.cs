using UnityEngine;
namespace RPG.Player
{
    public class WeaponHitbox : MonoBehaviour
    {
        public BoxCollider HitBox;
        public int Damage = 25;
        MeleeAttack _owner;
        void Awake()
        {
            HitBox.enabled = false;
            _owner = GetComponentInParent<MeleeAttack>();
            if (_owner == null)
                Debug.LogError("WeaponHitbox: no MeleeAttack found in parents; hits will be ignored.", this);
        }
        public void EnableHitbox() => HitBox.enabled = true;   // 动画事件调用
        public void DisableHitbox() => HitBox.enabled = false; // 动画事件调用
        void OnTriggerEnter(Collider other)
        {
            if (_owner == null) return;
            if (other.CompareTag("Enemy"))
            {
                var hp = other.GetComponentInParent<RPG.Gameplay.Health>();
                if (hp != null) hp.TakeDamage(Damage);
                _owner.OnHitLanded(other.ClosestPoint(transform.position));
                return;
            }
            if (other.CompareTag("Interactable") || other.CompareTag("NPC"))
                _owner.OnHitLanded(other.ClosestPoint(transform.position));
        }
    }
}

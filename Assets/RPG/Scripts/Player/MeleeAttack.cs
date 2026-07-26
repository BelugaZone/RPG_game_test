using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    public class MeleeAttack : MonoBehaviour
    {
        public AudioClip HitSound;
        PlayerAnimatorDriver _anim;
        CameraFollow _cam;
        void Awake()
        {
            _anim = GetComponent<PlayerAnimatorDriver>();
            if (Camera.main != null)
                _cam = Camera.main.GetComponent<CameraFollow>();
            if (_cam == null)
                Debug.LogWarning("MeleeAttack: CameraFollow not found on Camera.main; camera shake disabled.", this);
        }
        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (InputRouter.Instance.AttackPressed)
            {
                // 如果装备了双手武器（如弓箭），则不触发近战攻击
                bool hasBow = false;
                if (EquipmentManager.Instance != null && EquipmentManager.Instance.Current.TryGetValue("Weapon", out string weaponId))
                {
                    var def = EquipmentManager.Instance.FindDef(weaponId) as RPG.Data.EquipmentDef;
                    if (def != null && def.IsTwoHanded) hasBow = true;
                }
                
                if (!hasBow)
                {
                    _anim.TriggerAttack();
                }
            }
        }
        public void OnHitLanded(Vector3 point)
        {
            if (HitSound != null) AudioSource.PlayClipAtPoint(HitSound, point);
            if (_cam != null) _cam.Shake(0.1f, 0.05f);
        }

        // 动画事件（EnableHitbox/DisableHitbox）只会派发到 Animator 所在物体，
        // 而 WeaponHitbox 挂在装备的武器上（骨骼子节点），需要在此中继转发。
        WeaponHitbox Hitbox
        {
            get
            {
                var hitboxes = GetComponentsInChildren<WeaponHitbox>(false);
                if (hitboxes.Length == 0) return null;
                foreach(var h in hitboxes) {
                    if (h.gameObject.name != "Hitbox") return h;
                }
                return hitboxes[0];
            }
        }
        public void EnableHitbox() { if (Hitbox != null) Hitbox.EnableHitbox(); }
        public void DisableHitbox() { if (Hitbox != null) Hitbox.DisableHitbox(); }
    }
}

using UnityEngine;
using RPG.Core;
using RPG.Data;

namespace RPG.Player
{
    public class BowAttack : MonoBehaviour
    {
        public ArrowProjectile ArrowPrefab;
        public Transform ArrowSpawnPoint; 
        
        PlayerAnimatorDriver _anim;
        bool _isCharging;
        
        void Awake()
        {
            _anim = GetComponent<PlayerAnimatorDriver>();
        }
        
        void Update()
        {
            if (InputRouter.Instance == null || EquipmentManager.Instance == null) return;
            
            // Check if holding a two-handed weapon (Bow)
            bool hasBow = false;
            if (EquipmentManager.Instance.Current.TryGetValue("Weapon", out string weaponId))
            {
                var def = EquipmentManager.Instance.FindDef(weaponId) as EquipmentDef;
                if (def != null && def.IsTwoHanded) hasBow = true;
            }
            
            if (!hasBow) 
            {
                if (_isCharging) 
                {
                    _isCharging = false;
                    _anim.SetBowCharging(false);
                }
                CancelInvoke(nameof(Shoot));
                return;
            }

            // Charge & Fire Logic
            if (InputRouter.Instance.AttackHeld && !_isCharging)
            {
                _isCharging = true;
                CancelInvoke(nameof(Shoot));
                _anim.SetBowCharging(true);
            }
            else if (InputRouter.Instance.AttackReleased && _isCharging)
            {
                _isCharging = false;
                _anim.SetBowCharging(false);
                _anim.TriggerShootBow();
                Invoke(nameof(Shoot), 0.5f);
            }
        }
        
        void Shoot()
        {
            if (ArrowPrefab == null) return;
            Vector3 pos = ArrowSpawnPoint != null ? ArrowSpawnPoint.position : transform.position + Vector3.up * 1.5f;
            Quaternion rot = ArrowSpawnPoint != null ? ArrowSpawnPoint.rotation : transform.rotation;
            Instantiate(ArrowPrefab, pos, rot);
        }
    }
}

# Bow and Arrow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement a bow and arrow combat mechanic that correctly handles two-handed equipment exclusivity, upper-body animation blending while moving, and projectile firing.

**Architecture:** 
1. `EquipmentDef` adds a `IsTwoHanded` flag. `InventoryPanel` handles unequipping conflicting gear (shield vs two-handed weapon) and returning it to the `InventoryModel`.
2. `InputRouter` is extended to expose `AttackHeld` and `AttackReleased` states.
3. `PlayerAnimatorDriver` exposes a boolean for `BowCharging` and triggers for shooting.
4. `BowAttack` component listens to input, manages charging state, instantiates the arrow, and delegates damage to an `ArrowProjectile` script.

**Tech Stack:** Unity C#, Unity Animator

## Global Constraints
- **Animation Constraint**: 蓄力时保持正常移动速度，不减速。
- **Ammo Constraint**: 箭矢为无限使用，不消耗背包物品。

---

### Task 1: Equipment Exclusivity Logic

**Files:**
- Modify: `Assets/RPG/Scripts/Data/EquipmentDef.cs`
- Modify: `Assets/RPG/Scripts/UI/InventoryPanel.cs`

**Interfaces:**
- Consumes: N/A
- Produces: `EquipmentDef.IsTwoHanded`

- [ ] **Step 1: Extend EquipmentDef**

Modify `Assets/RPG/Scripts/Data/EquipmentDef.cs` to add `IsTwoHanded`:
```csharp
    public class EquipmentDef : ItemDef
    {
        public string Slot;      // "Weapon" | "Shield"
        public string MeshName;  // 角色内置网格子物体名
        public bool IsTwoHanded; // 是否为双手武器（互斥盾牌）
    }
```

- [ ] **Step 2: Enforce Exclusivity in InventoryPanel**

Modify `Assets/RPG/Scripts/UI/InventoryPanel.cs`'s `DropOnto` method to handle `IsTwoHanded`:
```csharp
            if (src.Kind == SlotKind.Backpack && dst.Kind == SlotKind.Equip)
            {
                var eq = src.Item as EquipmentDef;
                if (eq == null || eq.Slot != dst.EquipKey) return;           // 类型不符 → 拒绝
                model.Remove(eq);

                // --- Two-Handed Exclusivity ---
                if (eq.Slot == "Weapon" && eq.IsTwoHanded)
                {
                    if (em.Current.TryGetValue("Shield", out var shieldId))
                    {
                        var shieldDef = em.FindDef(shieldId);
                        if (shieldDef != null) model.Add(shieldDef);
                        em.Unequip("Shield");
                    }
                }
                else if (eq.Slot == "Shield")
                {
                    if (em.Current.TryGetValue("Weapon", out var weaponId))
                    {
                        var weaponDef = em.FindDef(weaponId) as EquipmentDef;
                        if (weaponDef != null && weaponDef.IsTwoHanded)
                        {
                            model.Add(weaponDef);
                            em.Unequip("Weapon");
                        }
                    }
                }
                // ------------------------------

                if (em.Current.TryGetValue(dst.EquipKey, out var oldId))
                {
                    var oldDef = em.FindDef(oldId);
                    if (oldDef != null) model.Add(oldDef);
                }
                em.Equip(eq);
            }
```

### Task 2: Input and Animation Driver Support

**Files:**
- Modify: `Assets/RPG/Scripts/Core/InputRouter.cs`
- Modify: `Assets/RPG/Scripts/Player/PlayerAnimatorDriver.cs`

**Interfaces:**
- Consumes: N/A
- Produces: `InputRouter.AttackHeld`, `InputRouter.AttackReleased`, `PlayerAnimatorDriver.SetBowCharging(bool)`, `PlayerAnimatorDriver.TriggerShootBow()`

- [ ] **Step 1: Expand InputRouter for Hold/Release**

Modify `Assets/RPG/Scripts/Core/InputRouter.cs`:
Add properties:
```csharp
        public bool AttackHeld { get; private set; }
        public bool AttackReleased { get; private set; }
```
Update in `Update()`:
```csharp
            AttackPressed = g && Input.GetMouseButtonDown(0);
            AttackHeld = g && Input.GetMouseButton(0);
            AttackReleased = g && Input.GetMouseButtonUp(0);
```

- [ ] **Step 2: Expand PlayerAnimatorDriver**

Modify `Assets/RPG/Scripts/Player/PlayerAnimatorDriver.cs` to add `SetBowCharging` and `TriggerShootBow`:
```csharp
        public void SetBowCharging(bool charging)
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetBool("BowCharging", charging);
        }
        public void TriggerShootBow()
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetTrigger("ShootBow");
        }
```

### Task 3: Arrow Projectile Implementation

**Files:**
- Create: `Assets/RPG/Scripts/Player/ArrowProjectile.cs`

**Interfaces:**
- Consumes: N/A
- Produces: `ArrowProjectile` component.

- [ ] **Step 1: Create ArrowProjectile.cs**

```csharp
using UnityEngine;
namespace RPG.Player
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ArrowProjectile : MonoBehaviour
    {
        public float Speed = 20f;
        public float Damage = 10f;
        public float Lifetime = 5f;
        public GameObject HitVfxPrefab;
        
        Rigidbody _rb;
        
        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false; 
            GetComponent<Collider>().isTrigger = true;
            Destroy(gameObject, Lifetime);
        }
        
        void FixedUpdate()
        {
            _rb.MovePosition(transform.position + transform.forward * Speed * Time.fixedDeltaTime);
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) return; // Ignore shooter
            
            other.SendMessage("TakeDamage", Damage, SendMessageOptions.DontRequireReceiver);
            
            if (HitVfxPrefab != null)
            {
                Instantiate(HitVfxPrefab, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }
    }
}
```

### Task 4: Bow Attack Controller

**Files:**
- Create: `Assets/RPG/Scripts/Player/BowAttack.cs`

**Interfaces:**
- Consumes: `InputRouter`, `PlayerAnimatorDriver`, `EquipmentManager`
- Produces: `BowAttack` component.

- [ ] **Step 1: Create BowAttack.cs**

```csharp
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
                return;
            }

            // Charge & Fire Logic
            if (InputRouter.Instance.AttackHeld && !_isCharging)
            {
                _isCharging = true;
                _anim.SetBowCharging(true);
            }
            else if (InputRouter.Instance.AttackReleased && _isCharging)
            {
                _isCharging = false;
                _anim.SetBowCharging(false);
                _anim.TriggerShootBow();
                Shoot();
            }
        }
        
        void Shoot()
        {
            if (ArrowPrefab == null) return;
            Vector3 pos = ArrowSpawnPoint != null ? ArrowSpawnPoint.position : transform.position + Vector3.up;
            Quaternion rot = ArrowSpawnPoint != null ? ArrowSpawnPoint.rotation : transform.rotation;
            Instantiate(ArrowPrefab, pos, rot);
        }
    }
}
```

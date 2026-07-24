## Task 8: 近战攻击 + WeaponHitbox + 打击感

**Files:**
- Create: `Assets/RPG/Scripts/Player/MeleeAttack.cs`
- Create: `Assets/RPG/Scripts/Player/WeaponHitbox.cs`

**Interfaces:**
- Consumes: `PlayerAnimatorDriver.TriggerAttack`（Task 2）、`CameraFollow.Shake`（Task 2）
- Produces: `WeaponHitbox.EnableHitbox()/DisableHitbox()`（动画事件调用）

- [ ] **Step 1: MeleeAttack**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    public class MeleeAttack : MonoBehaviour
    {
        public AudioClip HitSound;
        PlayerAnimatorDriver _anim;
        CameraFollow _cam;
        void Awake() { _anim = GetComponent<PlayerAnimatorDriver>(); _cam = Camera.main.GetComponent<CameraFollow>(); }
        void Update()
        {
            if (InputRouter.Instance.AttackPressed) _anim.TriggerAttack();
        }
        public void OnHitLanded(Vector3 point)
        {
            if (HitSound != null) AudioSource.PlayClipAtPoint(HitSound, point);
            _cam.Shake(0.1f, 0.05f);
        }
    }
}
```

- [ ] **Step 2: WeaponHitbox（碰撞体开关）**

```csharp
using UnityEngine;
namespace RPG.Player
{
    public class WeaponHitbox : MonoBehaviour
    {
        public BoxCollider HitBox;
        MeleeAttack _owner;
        void Awake() { HitBox.enabled = false; _owner = GetComponentInParent<MeleeAttack>(); }
        public void EnableHitbox() => HitBox.enabled = true;   // 动画事件调用
        public void DisableHitbox() => HitBox.enabled = false; // 动画事件调用
        void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Interactable") || other.CompareTag("NPC"))
                _owner.OnHitLanded(other.ClosestPoint(transform.position));
        }
    }
}
```

- [ ] **Step 3: 装配 + 动画事件**

unity-mcp：武器配件 prefab（axe_A）上挂 BoxCollider(isTrigger)+WeaponHitbox；用 `manage_animation action=clip_add_event` 在 `BRB_infantry_07_attack_A` 挥砍帧（约 0.4s 开、0.6s 关）加 AnimationEvent 调 `EnableHitbox`/`DisableHitbox`。

- [ ] **Step 4: 验证**

Play：左键挥砍、砍中宝箱/NPC 时出声+相机微震，无红色报错。

---


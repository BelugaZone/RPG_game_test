## Task 4: 场景搭建 + 可交互物件三件套

**Files:**
- Create: `Assets/RPG/Scripts/Interaction/IInteractable.cs`
- Create: `Assets/RPG/Scripts/Interaction/Chest.cs`
- Create: `Assets/RPG/Scripts/Interaction/Door.cs`
- Create: `Assets/RPG/Scripts/Interaction/Teleporter.cs`
- Create: `Assets/RPG/Scripts/Interaction/InteractableHighlighter.cs`

**Interfaces:**
- Produces:
  - `IInteractable { void Interact(); string GetHint(); }`
  - 事件 `RPG.Interaction.InteractHintChanged { public string Hint; }`（HUD 订阅）
  - `Teleporter.TargetScene`（string）、`Teleporter.TargetSpawnPoint`（string）

- [ ] **Step 1: 写 IInteractable + InteractHintChanged**

```csharp
namespace RPG.Interaction
{
    public interface IInteractable
    {
        void Interact();
        string GetHint();
    }
    public struct InteractHintChanged { public string Hint; }
}
```

- [ ] **Step 2: 写 Chest / Door / Teleporter**

```csharp
// Chest.cs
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
```

```csharp
// Door.cs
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
```

```csharp
// Teleporter.cs
using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class Teleporter : MonoBehaviour, IInteractable
    {
        public string TargetScene = "Forest";
        public string TargetSpawnPoint = "SpawnPoint";
        public string GetHint() => "按 F 前往 " + TargetScene;
        public void Interact() => SceneLoader.Instance.LoadScene(TargetScene, TargetSpawnPoint);
    }
}
```

- [ ] **Step 3: 交互检测（玩家触发区）**

unity-mcp：Player 加 SphereCollider(isTrigger, radius 2) 放 Interactable 检测；挂 `InteractionDetector`：

```csharp
// InteractionDetector.cs（放 Scripts/Interaction）
using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class InteractionDetector : MonoBehaviour
    {
        IInteractable _current;
        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Interactable")) return;
            _current = other.GetComponent<IInteractable>();
            EventBus.Publish(new InteractHintChanged { Hint = _current?.GetHint() ?? "" });
        }
        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Interactable")) return;
            _current = null;
            EventBus.Publish(new InteractHintChanged { Hint = "" });
        }
        void Update()
        {
            if (_current != null && InputRouter.Instance.InteractPressed)
            {
                _current.Interact();
                EventBus.Publish(new InteractHintChanged { Hint = _current.GetHint() ?? "" });
            }
        }
    }
}
```

- [ ] **Step 4: 场景摆交互物**

unity-mcp：场景放宝箱（Cube+Animator 占位或现成模型，Layer=Interactable, Tag=Interactable, 挂 Chest+盒碰撞）、门（Cube, 挂 Door）、传送点（发光 Cylinder, 挂 Teleporter）。音频拖 `Drs_Chest_Open_01` / `Drs_MetalDoor_Open_01`。

- [ ] **Step 5: 验证**

Play 走近宝箱 HUD 出提示，按 F 播动画+音效+发事件。

---


# RPG 作业项目 实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在 `E:\Unity2022\New Unity Project`（URP, Unity 2022）实现作业要求的全部必做内容（可交互物件/3C/UI系统）与全部 4 项加分内容（近战攻击/存档/对话/场景切换），全部编辑器装配工作由 Claude 通过 unity-mcp 自动化完成。

**Architecture:** 分层模块（Core/Gameplay/Presentation）+ 静态泛型 EventBus + InputRouter 上下文栈，沿用旧版 Input Manager（`activeInputHandler: 0`）零环境改动，CharacterController 做 3C，原神式第三人称操作。

**Tech Stack:** Unity 2022 + URP 13.1.8 + 旧版 Input Manager + TextMeshPro + unity-mcp（CoplayDev，用于编辑器自动化）。

**设计文档:** `docs/superpowers/specs/2026-07-23-rpg-architecture-design.md`

## Global Constraints

- **Console 红色报错零容忍**：每个任务完成后 Play 模式验证，无 Error 才算完成。
- 输入栈固定旧版 Input Manager，禁止引入 Input System 包。
- 面板过渡禁止裸 `SetActive(true/false)` 无动画，必须经 `UIPanel` 基类淡入淡出。
- 所有自产内容放 `Assets/RPG/` 下，第三方资产原位引用不搬动。
- Layer 固定：`Player=8`、`Interactable=9`、`Environment=10`；Tag 固定：`Player`、`Interactable`、`NPC`。
- 角色模型用 `Assets/Assets/Art/Character/Prefabs/BRB_light_infantry_A.prefab`，动画用 `Assets/Assets/Art/Character/animation/Infantry/` 下 FBX；NPC 用 `BRB_worker.prefab` + `animation/Worker/`。
- 音效固定用 `Assets/Assets/Others/Small Sound Kit/` 下 wav（路径见各任务），禁止新下载音效。
- 版本控制：工程非 git 仓库，每个任务完成后用 unity-mcp 保存场景 + 记录完成清单，不执行 git commit。

## 资产路径速查（各任务引用）

| 用途 | 路径 |
|---|---|
| 玩家预制体 | `Assets/Assets/Art/Character/Prefabs/BRB_light_infantry_A.prefab` |
| NPC 预制体 | `Assets/Assets/Art/Character/Prefabs/BRB_worker.prefab` |
| 玩家动画 | `Assets/Assets/Art/Character/animation/Infantry/BRB_infantry_{01_idle,02_walk,03_run,05_combat_idle,07_attack_A}.FBX` |
| NPC 动画 | `Assets/Assets/Art/Character/animation/Worker/BRB_worker_01_idle.FBX` |
| 武器-斧 | `Assets/Assets/Others/Toon_RTS/Barbarians/models/extra models/Equipment/BRB_weapon_axe_A.FBX` |
| 武器-剑 | `Assets/Assets/Others/Toon_RTS/Barbarians/models/extra models/Equipment/BRB_weapon_sword_A.FBX` |
| 盾牌 | `Assets/Assets/Others/Toon_RTS/Barbarians/models/extra models/Equipment/BRB_Shield_{A,B}.FBX` |
| 宝箱开音 | `Assets/Assets/Others/Small Sound Kit/Doors/Drs_Chest_Open_01.wav` |
| 门开音 | `Assets/Assets/Others/Small Sound Kit/Doors/Drs_MetalDoor_Open_01.wav` |
| 打击音 | `Assets/Assets/Others/Small Sound Kit/Magic/Mgc_Electric_Impact_01.wav` |
| 环境音 | `Assets/Assets/Others/Small Sound Kit/Ambience/Amb_Forest_01.wav` |
| 场景植被 | `Assets/Assets/Art/Scene/`（Ground/Tree/Rock/Bush 等 prefab） |

---

## Task 0: 工程初始化（目录/Layer/Tag/自举引导程序）

**Files:**
- Create: `Assets/RPG/Scripts/Core/Bootstrap.cs`
- Create: `Assets/RPG/Scripts/Core/EventBus.cs`
- Create: `Assets/RPG/Scripts/Core/GameState.cs`
- Modify: `ProjectSettings/TagManager.asset`（经 unity-mcp 编辑器 API，不直接改 YAML）

**Interfaces:**
- Produces:
  - `EventBus.Subscribe<T>(System.Action<T>)`, `EventBus.Unsubscribe<T>(System.Action<T>)`, `EventBus.Publish<T>(T payload)`
  - `GameState.Instance`（单例，挂载于常驻 `Systems` 物体）

- [ ] **Step 1: 建目录结构**

unity-mcp `manage_asset action=create_folder` 依次创建：
`Assets/RPG`、`Assets/RPG/Scenes`、`Assets/RPG/Scripts`、`Assets/RPG/Scripts/Core`、`Assets/RPG/Scripts/Player`、`Assets/RPG/Scripts/Interaction`、`Assets/RPG/Scripts/UI`、`Assets/RPG/Scripts/Data`、`Assets/RPG/Prefabs`、`Assets/RPG/Prefabs/UI`、`Assets/RPG/Materials`、`Assets/RPG/Audio`、`Assets/RPG/Settings`、`Assets/RPG/Animations`

- [ ] **Step 2: 配置 Tag 与 Layer**

unity-mcp `manage_editor action=add_tag` 加 `Interactable`、`NPC`（`Player`/`MainCamera` 内置已有）。
unity-mcp `manage_editor action=add_layer` 加 `Player`(8)、`Interactable`(9)、`Environment`(10)。
验证：`manage_editor action=telemetry_ping` 或读 TagManager 确认 3 个 layer 就位。

- [ ] **Step 3: 写 EventBus（静态泛型事件）**

```csharp
using System;
using System.Collections.Generic;

namespace RPG.Core
{
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            var t = typeof(T);
            _handlers.TryGetValue(t, out var d);
            _handlers[t] = (Action<T>)d + handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var t = typeof(T);
            if (!_handlers.TryGetValue(t, out var d)) return;
            var nd = (Action<T>)d - handler;
            if (nd == null) _handlers.Remove(t); else _handlers[t] = nd;
        }

        public static void Publish<T>(T payload)
        {
            if (_handlers.TryGetValue(typeof(T), out var d))
                ((Action<T>)d)?.Invoke(payload);
        }
    }
}
```

- [ ] **Step 4: 写 GameState + Bootstrap（常驻单例）**

```csharp
// GameState.cs
using UnityEngine;
namespace RPG.Core
{
    public enum InputContext { Gameplay, UI, Dialogue, Loading }
    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }
        public int PlayerHP = 100;
        public int PlayerMaxHP = 100;
        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}
```

```csharp
// Bootstrap.cs
using UnityEngine;
namespace RPG.Core
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (GameState.Instance == null)
            {
                var go = new GameObject("Systems");
                go.AddComponent<GameState>();
            }
        }
    }
}
```

- [ ] **Step 5: 验证**

unity-mcp `refresh_unity`（编译）→ `read_console count=20` 确认无红色报错 → `manage_editor action=play` 进 Play 模式 1s 后 `stop`，确认 Hierarchy 出现常驻 `Systems` 物体。

---

## Task 1: InputRouter（上下文栈 + 旧版输入封装）

**Files:**
- Create: `Assets/RPG/Scripts/Core/InputRouter.cs`

**Interfaces:**
- Consumes: `GameState`, `InputContext`（Task 0）
- Produces:
  - `InputRouter.Instance`
  - `InputRouter.PushContext(InputContext)` / `PopContext()`
  - `InputRouter.Current` 当前上下文
  - 属性（仅 Gameplay 上下文有值，否则为零）：`Vector2 MoveAxis`、`Vector2 LookAxis`、`bool JumpPressed`、`bool AttackPressed`、`bool SprintHeld`、`bool DashPressed`、`float ZoomDelta`、`bool AltFreeCursor`
  - UI 快捷键（任何上下文有效）：`bool InventoryPressed`、`bool EquipmentPressed`、`bool EscapePressed`、`bool InteractPressed`

- [ ] **Step 1: 写 InputRouter**

```csharp
using UnityEngine;
using System.Collections.Generic;
namespace RPG.Core
{
    public class InputRouter : MonoBehaviour
    {
        public static InputRouter Instance { get; private set; }
        readonly Stack<InputContext> _stack = new Stack<InputContext>();
        public InputContext Current => _stack.Count > 0 ? _stack.Peek() : InputContext.Gameplay;

        public Vector2 MoveAxis { get; private set; }
        public Vector2 LookAxis { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool DashPressed { get; private set; }
        public float ZoomDelta { get; private set; }
        public bool AltFreeCursor { get; private set; }
        public bool InventoryPressed { get; private set; }
        public bool EquipmentPressed { get; private set; }
        public bool EscapePressed { get; private set; }
        public bool InteractPressed { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _stack.Push(InputContext.Gameplay);
        }

        public void PushContext(InputContext ctx)
        {
            _stack.Push(ctx);
            ApplyCursor();
        }
        public void PopContext()
        {
            if (_stack.Count > 1) _stack.Pop();
            ApplyCursor();
        }

        void ApplyCursor()
        {
            bool gameplay = Current == InputContext.Gameplay && !AltFreeCursor;
            Cursor.lockState = gameplay ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gameplay;
        }

        void Update()
        {
            bool g = Current == InputContext.Gameplay;
            MoveAxis = g ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
            LookAxis = g && !AltFreeCursor ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) : Vector2.zero;
            JumpPressed = g && Input.GetKeyDown(KeyCode.Space);
            AttackPressed = g && Input.GetMouseButtonDown(0);
            SprintHeld = g && (Input.GetKey(KeyCode.LeftShift) || Input.GetMouseButton(1));
            DashPressed = g && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetMouseButtonDown(1));
            ZoomDelta = g ? Input.GetAxis("Mouse ScrollWheel") : 0f;
            AltFreeCursor = g && Input.GetKey(KeyCode.LeftAlt);
            if (g && AltFreeCursor) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (g) ApplyCursor();

            InventoryPressed = Input.GetKeyDown(KeyCode.B);
            EquipmentPressed = Input.GetKeyDown(KeyCode.C);
            EscapePressed = Input.GetKeyDown(KeyCode.Escape);
            InteractPressed = (g || Current == InputContext.Dialogue) && Input.GetKeyDown(KeyCode.F);
        }
    }
}
```

- [ ] **Step 2: 接入 Bootstrap**

`Bootstrap.Init()` 里 `Systems` 物体追加 `go.AddComponent<InputRouter>();`

- [ ] **Step 3: 验证**

`refresh_unity` → `read_console` 无红色 → Play 模式按 WASD 在 Console 观察无异常、按 Alt 光标出现/消失。

---

## Task 2: PlayerController + CameraFollow（3C + 原神相机）

**Files:**
- Create: `Assets/RPG/Scripts/Player/PlayerController.cs`
- Create: `Assets/RPG/Scripts/Player/CameraFollow.cs`
- Create: `Assets/RPG/Scripts/Player/PlayerAnimatorDriver.cs`

**Interfaces:**
- Consumes: `InputRouter`（Task 1）
- Produces:
  - `PlayerController.Instance`、`PlayerController.Teleport(Vector3 pos, float yaw)`（存档读档用）
  - `CameraFollow.Shake(float duration, float magnitude)`（打击感用）

- [ ] **Step 1: 写 PlayerController（CharacterController 3C）**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }
        public float WalkSpeed = 2f, RunSpeed = 5f, DashSpeed = 12.5f;
        public float JumpHeight = 1.2f, Gravity = -20f;
        public float DashDuration = 0.3f, DashCooldown = 0.8f;
        public float TurnSpeed = 12f;

        CharacterController _cc;
        Transform _cam;
        float _vy;
        float _dashTimer, _dashCd;
        Vector3 _dashDir;
        PlayerAnimatorDriver _anim;

        void Awake() { Instance = this; _cc = GetComponent<CharacterController>(); _anim = GetComponent<PlayerAnimatorDriver>(); }
        void Start() { _cam = Camera.main.transform; _cc.slopeLimit = 45f; _cc.stepOffset = 0.4f; }

        public void Teleport(Vector3 pos, float yaw)
        {
            _cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            _cc.enabled = true;
        }

        void Update()
        {
            var input = InputRouter.Instance;
            Vector2 mv = input.MoveAxis;
            Vector3 dir = Quaternion.Euler(0, _cam.eulerAngles.y, 0) * new Vector3(mv.x, 0, mv.y);
            dir = Vector3.ClampMagnitude(dir, 1f);

            _dashCd -= Time.deltaTime;
            if (input.DashPressed && _dashCd <= 0f && dir.sqrMagnitude > 0.01f)
            { _dashTimer = DashDuration; _dashCd = DashDuration + DashCooldown; _dashDir = dir.normalized; }

            float speed;
            Vector3 moveDir;
            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.deltaTime;
                speed = DashSpeed; moveDir = _dashDir;
                _anim.SetDash(true);
            }
            else
            {
                speed = input.SprintHeld ? RunSpeed : WalkSpeed;
                moveDir = dir;
                _anim.SetDash(false);
            }

            if (moveDir.sqrMagnitude > 0.001f)
            {
                var targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, TurnSpeed * Time.deltaTime);
            }

            if (_cc.isGrounded)
            {
                _vy = -2f;
                if (input.JumpPressed) { _vy = Mathf.Sqrt(2f * -Gravity * JumpHeight); _anim.TriggerJump(); }
            }
            else _vy += Gravity * Time.deltaTime;

            Vector3 vel = moveDir * speed + Vector3.up * _vy;
            _cc.Move(vel * Time.deltaTime);

            float planar = new Vector2(mv.x, mv.y).magnitude * (input.SprintHeld ? 1f : 0.5f);
            _anim.SetSpeed(planar);
            _anim.SetGrounded(_cc.isGrounded);
        }
    }
}
```

- [ ] **Step 2: 写 CameraFollow（原神式第三人称 + 防穿墙 + 震屏）**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform Target;
        public Vector3 PivotOffset = new Vector3(0, 1.6f, 0);
        public float Sensitivity = 3f;
        public float MinPitch = -30f, MaxPitch = 60f;
        public float Distance = 4f, MinDist = 2f, MaxDist = 6f;
        public float ZoomStep = 0.5f;
        public float CollisionRadius = 0.25f;
        public LayerMask CollisionMask;

        float _yaw, _pitch;
        float _shakeT, _shakeMag;

        public void Shake(float duration, float magnitude) { _shakeT = duration; _shakeMag = magnitude; }

        void LateUpdate()
        {
            if (Target == null) return;
            var input = InputRouter.Instance;
            Vector2 look = input.LookAxis;
            _yaw += look.x * Sensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * Sensitivity, MinPitch, MaxPitch);
            Distance = Mathf.Clamp(Distance - input.ZoomDelta * ZoomStep * 10f, MinDist, MaxDist);

            Vector3 pivot = Target.position + PivotOffset;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0);
            Vector3 wantDir = rot * Vector3.back;
            float dist = Distance;
            if (Physics.SphereCast(pivot, CollisionRadius, wantDir, out RaycastHit hit, Distance, CollisionMask))
                dist = hit.distance - 0.1f;

            Vector3 shake = Vector3.zero;
            if (_shakeT > 0f)
            {
                _shakeT -= Time.deltaTime;
                shake = Random.insideUnitSphere * _shakeMag * (_shakeT > 0 ? 1 : 0);
            }
            transform.position = pivot + wantDir * dist + shake;
            transform.rotation = rot;
        }
    }
}
```

- [ ] **Step 3: 写 PlayerAnimatorDriver（参数封装）**

```csharp
using UnityEngine;
namespace RPG.Player
{
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimatorDriver : MonoBehaviour
    {
        Animator _a;
        void Awake() { _a = GetComponent<Animator>(); }
        public void SetSpeed(float v) => _a.SetFloat("Speed", v, 0.1f, Time.deltaTime);
        public void SetGrounded(bool g) => _a.SetBool("Grounded", g);
        public void TriggerJump() => _a.SetTrigger("Jump");
        public void TriggerAttack() => _a.SetTrigger("Attack");
        public void SetDash(bool d) => _a.speed = d ? 1.6f : 1f;
    }
}
```

- [ ] **Step 4: 装配场景验证物**

unity-mcp：
1. `manage_scene action=create scene_name=Main` 存到 `Assets/RPG/Scenes/Main.unity`
2. 场景放一个 Plane（改名 Ground，Layer=Environment）
3. 实例化 `BRB_light_infantry_A.prefab` 为 Player，挂 `CharacterController`（height 1.8, radius 0.35, center y 0.9）、`PlayerController`、`PlayerAnimatorDriver`
4. 主相机挂 `CameraFollow`，Target=Player，CollisionMask=Environment
5. 暂用空 AnimatorController（Task 3 补齐）
6. Play：WASD 走/跑、Space 跳、Shift 点按冲刺、Alt 放光标、相机不穿 Ground

---

## Task 3: PlayerAnimator 状态机（含无跳跃动画降级）

**Files:**
- Create: `Assets/RPG/Animations/PlayerAnimator.controller`

**Interfaces:**
- Consumes: `PlayerAnimatorDriver`（Task 2）
- Produces: Animator 参数 `Speed(float)`、`Grounded(bool)`、`Jump(trigger)`、`Attack(trigger)`

- [ ] **Step 1: 用 unity-mcp 脚本化建 AnimatorController**

经 `manage_animation action=controller_create controller_path=Assets/RPG/Animations/PlayerAnimator.controller`，然后 `controller_add_state` / `controller_add_parameter` / `controller_add_transition`：
- 参数：`Speed(float)`、`Grounded(bool)`、`Jump(trigger)`、`Attack(trigger)`
- 状态：
  - `Locomotion`（Blend Tree 1D by Speed：threshold 0=idle clip, 0.5=walk, 1=run；clip 取自 Infantry FBX 子资产）
  - `Airborne`（clip=`BRB_infantry_05_combat_idle`，Speed multiplier 0.3）
  - `Attack`（clip=`BRB_infantry_07_attack_A`）
- 过渡：
  - AnyState→Airborne：条件 Jump(trigger)，transitionDuration 0.1
  - Airborne→Locomotion：条件 Grounded=true，duration 0.1
  - Locomotion→Airborne：条件 Grounded=false，duration 0.1
  - AnyState→Attack：条件 Attack(trigger)，duration 0.05
  - Attack→Locomotion：hasExitTime=true, exitTime 0.95, duration 0.15

- [ ] **Step 2: 绑定到 Player**

`manage_components action=set_property` 给 Player 的 Animator 设 controller = `Assets/RPG/Animations/PlayerAnimator.controller`

- [ ] **Step 3: 验证**

Play：待机→走→跑平滑过渡无穿帧、Space 起跳进入 Airborne 落地回 Locomotion、Shift 冲刺动画加速 1.6 倍。

---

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

## Task 5: UIPanel 基类 + UIManager + HUD

**Files:**
- Create: `Assets/RPG/Scripts/UI/UIPanel.cs`
- Create: `Assets/RPG/Scripts/UI/UIManager.cs`
- Create: `Assets/RPG/Scripts/UI/HUDPanel.cs`
- Create: `Assets/RPG/Scripts/UI/ItemPickedUp.cs`（事件体）

**Interfaces:**
- Consumes: `EventBus`, `InputRouter`, `InteractHintChanged`（Task 4）
- Produces:
  - `UIPanel.Show()/Hide()`（协程淡入淡出）
  - `UIManager.Instance.OpenPanel(UIPanel)/ClosePanel()`
  - 事件 `RPG.UI.ItemPickedUp { public string ItemId; }`

- [ ] **Step 1: UIPanel 基类（0.2s 协程淡入淡出）**

```csharp
using UnityEngine;
using System.Collections;
namespace RPG.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIPanel : MonoBehaviour
    {
        protected CanvasGroup Cg;
        public bool IsOpen { get; private set; }
        protected virtual void Awake() { Cg = GetComponent<CanvasGroup>(); Cg.alpha = 0; Cg.interactable = false; Cg.blocksRaycasts = false; }
        public void Show() { StopAllCoroutines(); StartCoroutine(Fade(1f, true)); }
        public void Hide() { StopAllCoroutines(); StartCoroutine(Fade(0f, false)); }
        IEnumerator Fade(float target, bool open)
        {
            IsOpen = open;
            if (open) { Cg.interactable = true; Cg.blocksRaycasts = true; }
            float start = Cg.alpha, t = 0;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                Cg.alpha = Mathf.Lerp(start, target, t / 0.2f);
                yield return null;
            }
            Cg.alpha = target;
            if (!open) { Cg.interactable = false; Cg.blocksRaycasts = false; }
        }
    }
}
```

- [ ] **Step 2: UIManager（单例 + 面板调度）**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        public UIPanel[] Panels;
        UIPanel _current;
        void Awake() { Instance = this; }
        public void OpenPanel(UIPanel p)
        {
            if (_current != null) _current.Hide();
            _current = p;
            p.Show();
            InputRouter.Instance.PushContext(InputContext.UI);
        }
        public void ClosePanel()
        {
            if (_current == null) return;
            _current.Hide();
            _current = null;
            InputRouter.Instance.PopContext();
        }
        public bool HasOpenPanel => _current != null;
    }
}
```

- [ ] **Step 3: HUDPanel + ItemPickedUp 事件**

```csharp
// ItemPickedUp.cs
namespace RPG.UI { public struct ItemPickedUp { public string ItemId; } }
```

```csharp
// HUDPanel.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Interaction;
namespace RPG.UI
{
    public class HUDPanel : MonoBehaviour
    {
        public Image HealthFill;
        public TMP_Text PlayerName;
        public TMP_Text HintText;
        void Start()
        {
            PlayerName.text = "旅行者";
            EventBus.Subscribe<InteractHintChanged>(OnHint);
            UpdateHealth();
        }
        void OnDestroy() { EventBus.Unsubscribe<InteractHintChanged>(OnHint); }
        void OnHint(InteractHintChanged e) { HintText.text = e.Hint; }
        public void UpdateHealth() { HealthFill.fillAmount = (float)GameState.Instance.PlayerHP / GameState.Instance.PlayerMaxHP; }
    }
}
```

- [ ] **Step 4: 装配 Canvas + HUD**

unity-mcp `manage_ui`：
1. 场景建 Canvas（Overlay, Scaler 1920×1080）+ EventSystem
2. Canvas 下建 HUD 物体：左上血条背景+fill Image、TMP 名字、右上灰色 RawImage（Minimap 占位）、底部居中 TMP 提示文本
3. 挂 HUDPanel 并拖拽引用
4. Canvas 下建 UIManager 物体挂 UIManager

- [ ] **Step 5: 验证**

Play：血条满值、名字显示、走近宝箱底部出"按 F 开启宝箱"，离开消失。

---

## Task 6: 背包 + Tooltip

**Files:**
- Create: `Assets/RPG/Scripts/Data/ItemDef.cs`
- Create: `Assets/RPG/Scripts/UI/InventoryModel.cs`
- Create: `Assets/RPG/Scripts/UI/InventoryPanel.cs`
- Create: `Assets/RPG/Scripts/UI/InventorySlot.cs`
- Create: `Assets/RPG/Scripts/UI/Tooltip.cs`

**Interfaces:**
- Consumes: `UIPanel`, `UIManager`, `ItemPickedUp`, `InputRouter`
- Produces: `InventoryModel.Add(ItemDef)`、`InventoryModel.Items`（存档用）

- [ ] **Step 1: ItemDef（ScriptableObject）**

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Item")]
    public class ItemDef : ScriptableObject
    {
        public string ItemId;
        public string DisplayName;
        [TextArea] public string Description;
        public Sprite Icon;
    }
}
```

- [ ] **Step 2: InventoryModel + 订阅拾取**

```csharp
using System.Collections.Generic;
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class InventoryModel : MonoBehaviour
    {
        public List<RPG.Data.ItemDef> Items = new List<RPG.Data.ItemDef>();
        public RPG.Data.ItemDef[] AllItemDefs; // 编辑器里拖入 potion 等
        void Start() => EventBus.Subscribe<ItemPickedUp>(OnPick);
        void OnDestroy() => EventBus.Unsubscribe<ItemPickedUp>(OnPick);
        void OnPick(ItemPickedUp e)
        {
            var def = System.Array.Find(AllItemDefs, d => d.ItemId == e.ItemId);
            if (def != null) { Items.Add(def); EventBus.Publish(new InventoryChanged()); }
        }
    }
    public struct InventoryChanged { }
}
```

- [ ] **Step 3: InventorySlot + Tooltip**

```csharp
// InventorySlot.cs
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace RPG.UI
{
    public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image Icon;
        public RPG.Data.ItemDef Item;
        public void OnPointerEnter(PointerEventData e) { if (Item != null) Tooltip.Instance.Show(Item); }
        public void OnPointerExit(PointerEventData e) { Tooltip.Instance.Hide(); }
    }
}
```

```csharp
// Tooltip.cs
using UnityEngine;
using TMPro;
namespace RPG.UI
{
    public class Tooltip : MonoBehaviour
    {
        public static Tooltip Instance;
        public TMP_Text NameText, DescText;
        CanvasGroup _cg;
        void Awake() { Instance = this; _cg = GetComponent<CanvasGroup>(); _cg.alpha = 0; }
        public void Show(RPG.Data.ItemDef item)
        {
            NameText.text = item.DisplayName; DescText.text = item.Description; _cg.alpha = 1;
        }
        public void Hide() => _cg.alpha = 0;
        void Update() { if (_cg.alpha > 0) transform.position = Input.mousePosition + new Vector3(16, -16, 0); }
    }
}
```

- [ ] **Step 4: InventoryPanel**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class InventoryPanel : UIPanel
    {
        public InventorySlot[] Slots;
        public InventoryModel Model;
        void Start() { EventBus.Subscribe<InventoryChanged>(_ => Refresh()); Refresh(); }
        void Update()
        {
            if (InputRouter.Instance.InventoryPressed)
            {
                if (IsOpen) UIManager.Instance.ClosePanel();
                else if (!UIManager.Instance.HasOpenPanel) UIManager.Instance.OpenPanel(this);
            }
        }
        void Refresh()
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                var item = i < Model.Items.Count ? Model.Items[i] : null;
                Slots[i].Item = item;
                Slots[i].Icon.sprite = item != null ? item.Icon : null;
                Slots[i].Icon.enabled = item != null;
            }
        }
    }
}
```

- [ ] **Step 5: 装配背包 UI**

unity-mcp：Canvas 下建 InventoryPanel 物体（CanvasGroup + UIPanel 继承）含 4 个槽位 Image+Icon，建 Tooltip 物体（半透明背景+两行 TMP），创建 2 个 ItemDef 资产（potion/sword）拖入 InventoryModel.AllItemDefs。

- [ ] **Step 6: 验证**

Play：按 B 背包淡入、角色停走、悬停槽位出 Tooltip、按 B/Esc 淡出恢复操控；开箱后物品进背包。

---

## Task 7: 换装面板 + EquipmentManager 配件挂点

**Files:**
- Create: `Assets/RPG/Scripts/Data/EquipmentDef.cs`
- Create: `Assets/RPG/Scripts/Player/EquipmentManager.cs`
- Create: `Assets/RPG/Scripts/UI/EquipmentPanel.cs`

**Interfaces:**
- Produces:
  - `EquipmentManager.Equip(EquipmentDef)`、`EquipmentManager.Current`（`Dictionary<string,string>` slot→itemId，存档用）
  - `EquipmentDef { string ItemId; string Slot; GameObject ModelPrefab; string BoneName; }`

- [ ] **Step 1: EquipmentDef（SO）**

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Equipment")]
    public class EquipmentDef : ScriptableObject
    {
        public string ItemId;
        public string Slot;      // "Weapon" | "Shield"
        public GameObject ModelPrefab;
        public string BoneName;  // 挂点骨骼名
    }
}
```

- [ ] **Step 2: EquipmentManager（骨骼挂点实例化）**

```csharp
using System.Collections.Generic;
using UnityEngine;
namespace RPG.Player
{
    public class EquipmentManager : MonoBehaviour
    {
        public Dictionary<string, string> Current = new Dictionary<string, string>();
        readonly Dictionary<string, GameObject> _instances = new Dictionary<string, GameObject>();
        public RPG.Data.EquipmentDef[] AllDefs;

        public void Equip(RPG.Data.EquipmentDef def)
        {
            if (_instances.TryGetValue(def.Slot, out var old)) Destroy(old);
            var bone = FindBone(transform, def.BoneName);
            if (bone == null) { Debug.LogWarning("Bone not found: " + def.BoneName); return; }
            var inst = Instantiate(def.ModelPrefab, bone);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            _instances[def.Slot] = inst;
            Current[def.Slot] = def.ItemId;
        }

        Transform FindBone(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root) { var r = FindBone(c, name); if (r != null) return r; }
            return null;
        }
    }
}
```

- [ ] **Step 3: EquipmentPanel（半透明实时预览）**

```csharp
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;
namespace RPG.UI
{
    public class EquipmentPanel : UIPanel
    {
        public RPG.Player.EquipmentManager Manager;
        public Transform GridRoot;
        public GameObject SlotButtonPrefab;
        void Start() => BuildGrid();
        void Update()
        {
            if (InputRouter.Instance.EquipmentPressed)
            {
                if (IsOpen) UIManager.Instance.ClosePanel();
                else if (!UIManager.Instance.HasOpenPanel) UIManager.Instance.OpenPanel(this);
            }
        }
        void BuildGrid()
        {
            foreach (var def in Manager.AllDefs)
            {
                var go = Instantiate(SlotButtonPrefab, GridRoot);
                go.GetComponentInChildren<TMPro.TMP_Text>().text = def.ItemId;
                var d = def;
                go.GetComponent<Button>().onClick.AddListener(() => Manager.Equip(d));
            }
        }
    }
}
```

- [ ] **Step 4: 探骨骼名 + 建 EquipmentDef 资产**

unity-mcp `find_gameobjects`/`read_resource` 查 Player 骨骼层级，确认手/臂骨骼名（如 `hand.R`/`Hand_R`/`RightHand`）。建 4 个 EquipmentDef：axe_A（Weapon）、sword_A（Weapon）、shield_A（Shield）、shield_B（Shield），BoneName 填实际骨骼。

- [ ] **Step 5: 验证**

Play：按 C 换装面板淡入且半透明能看到角色，点 axe_A 角色手上即时出现斧头，再点 sword_A 替换为剑。

---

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

## Task 9: 对话系统（NPC + 逐字 + 翻页）

**Files:**
- Create: `Assets/RPG/Scripts/Data/DialogueAsset.cs`
- Create: `Assets/RPG/Scripts/Interaction/NPCDialogue.cs`
- Create: `Assets/RPG/Scripts/UI/DialoguePanel.cs`

**Interfaces:**
- Consumes: `IInteractable`（Task 4）、`UIPanel`（Task 5）
- Produces: `DialogueAsset { string[] Lines; }`

- [ ] **Step 1: DialogueAsset（SO）**

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Dialogue")]
    public class DialogueAsset : ScriptableObject
    {
        [TextArea] public string[] Lines;
    }
}
```

- [ ] **Step 2: NPCDialogue**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class NPCDialogue : MonoBehaviour, IInteractable
    {
        public RPG.Data.DialogueAsset Dialogue;
        public string GetHint() => "按 F 对话";
        public void Interact()
        {
            InputRouter.Instance.PushContext(InputContext.Dialogue);
            RPG.UI.DialoguePanel.Instance.StartDialogue(Dialogue);
        }
    }
}
```

- [ ] **Step 3: DialoguePanel（逐字协程 + 翻页）**

```csharp
using UnityEngine;
using TMPro;
using System.Collections;
using RPG.Core;
namespace RPG.UI
{
    public class DialoguePanel : UIPanel
    {
        public static DialoguePanel Instance;
        public TMP_Text Text;
        RPG.Data.DialogueAsset _dlg;
        int _idx;
        Coroutine _typing;
        protected override void Awake() { base.Awake(); Instance = this; }

        public void StartDialogue(RPG.Data.DialogueAsset dlg)
        {
            _dlg = dlg; _idx = 0;
            UIManager.Instance.OpenPanel(this);
            TypeLine();
        }

        void Update()
        {
            if (!IsOpen) return;
            if (InputRouter.Instance.InteractPressed || Input.GetMouseButtonDown(0)) Next();
            if (InputRouter.Instance.EscapePressed) End();
        }

        void TypeLine()
        {
            if (_typing != null) StopCoroutine(_typing);
            _typing = StartCoroutine(TypeText(_dlg.Lines[_idx]));
        }
        IEnumerator TypeText(string line)
        {
            Text.text = "";
            foreach (var c in line) { Text.text += c; yield return new WaitForSeconds(0.05f); }
        }
        void Next()
        {
            _idx++;
            if (_idx >= _dlg.Lines.Length) End();
            else TypeLine();
        }
        void End()
        {
            UIManager.Instance.ClosePanel();
            InputRouter.Instance.PopContext();
        }
    }
}
```

- [ ] **Step 4: 装配 NPC + 对话 UI**

unity-mcp：场景放 `BRB_worker.prefab`（Tag=NPC, Layer 默认, 挂 NPCDialogue+CapsuleCollider+空 Animator 播 idle）；Canvas 下建 DialoguePanel（半透明底+TMP 文本）；建 DialogueAsset（3 行示例文本）拖给 NPC。

- [ ] **Step 5: 验证**

Play 走近 NPC 按 F 对话逐字出、F 翻页、播完自动关闭恢复操控。

---

## Task 10: 存档系统（PlayerPrefs JSON）

**Files:**
- Create: `Assets/RPG/Scripts/Core/SaveSystem.cs`

**Interfaces:**
- Consumes: `PlayerController.Teleport`（Task 2）、`EquipmentManager.Current`（Task 7）
- Produces: `SaveSystem.Save()/Load()/HasSave()`

- [ ] **Step 1: SaveSystem**

```csharp
using UnityEngine;
using RPG.Player;
namespace RPG.Core
{
    [System.Serializable]
    public class SaveData
    {
        public float[] pos = new float[3];
        public float rotY;
        public System.Collections.Generic.Dictionary<string, string> equipped;
        public int hp;
        public string scene;
    }

    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance;
        const string KEY = "RPG_Save";
        void Awake() { Instance = this; }

        public bool HasSave() => PlayerPrefs.HasKey(KEY);

        public void Save(string scene)
        {
            var p = PlayerController.Instance;
            var d = new SaveData
            {
                pos = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z },
                rotY = p.transform.eulerAngles.y,
                equipped = p.GetComponent<EquipmentManager>().Current,
                hp = GameState.Instance.PlayerHP,
                scene = scene
            };
            PlayerPrefs.SetString(KEY, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        public SaveData Load()
        {
            if (!HasSave()) return null;
            return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KEY));
        }

        public void Apply(SaveData d)
        {
            var p = PlayerController.Instance;
            p.Teleport(new Vector3(d.pos[0], d.pos[1], d.pos[2]), d.rotY);
            GameState.Instance.PlayerHP = d.hp;
            var em = p.GetComponent<EquipmentManager>();
            foreach (var kv in d.equipped)
            {
                var def = System.Array.Find(em.AllDefs, x => x.ItemId == kv.Value);
                if (def != null) em.Equip(def);
            }
        }

        void OnApplicationQuit() => Save(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}
```

注意：`JsonUtility` 不直接序列化 Dictionary，改为存两个平行数组 `equipSlots[]`/`equipIds[]`。实现时调整 SaveData 结构。

- [ ] **Step 2: 接入 Bootstrap + 主菜单"继续游戏"**

`Systems` 物体加 `SaveSystem`。主菜单（Task 12）"继续游戏"按钮调 `SceneLoader.Instance.LoadScene(SaveSystem.Instance.Load().scene)` 后 `Apply`。

- [ ] **Step 3: 验证**

Play：换装+移动位置后退出 Play，再进 Play 点"继续游戏"恢复位置与配件。

---

## Task 11: SceneLoader + Loading 进度条 + Forest 场景

**Files:**
- Create: `Assets/RPG/Scripts/Core/SceneLoader.cs`
- Create: `Assets/RPG/Scripts/UI/LoadingPanel.cs`
- Create: `Assets/RPG/Scenes/Forest.unity`

**Interfaces:**
- Produces: `SceneLoader.Instance.LoadScene(string scene, string spawnPoint)`

- [ ] **Step 1: SceneLoader**

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
namespace RPG.Core
{
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance;
        void Awake() { Instance = this; }

        public void LoadScene(string scene, string spawnPoint = "SpawnPoint")
        {
            SaveSystem.Instance?.Save(SceneManager.GetActiveScene().name);
            StartCoroutine(LoadRoutine(scene, spawnPoint));
        }

        IEnumerator LoadRoutine(string scene, string spawnPoint)
        {
            InputRouter.Instance.PushContext(InputContext.Loading);
            var panel = FindObjectOfType<RPG.UI.LoadingPanel>(true);
            panel.Show();
            yield return null;

            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                panel.SetProgress(op.progress / 0.9f);
                yield return null;
            }
            panel.SetProgress(1f);
            op.allowSceneActivation = true;
            yield return null;

            var spawn = GameObject.Find(spawnPoint);
            if (spawn != null && Player.PlayerController.Instance != null)
                Player.PlayerController.Instance.Teleport(spawn.transform.position, spawn.transform.eulerAngles.y);

            panel.Hide();
            InputRouter.Instance.PopContext();
        }
    }
}
```

- [ ] **Step 2: LoadingPanel**

```csharp
using UnityEngine;
using UnityEngine.UI;
namespace RPG.UI
{
    public class LoadingPanel : UIPanel
    {
        public Image ProgressFill;
        public void SetProgress(float v) => ProgressFill.fillAmount = v;
    }
}
```

- [ ] **Step 3: 建 Forest 场景 + Build Settings**

unity-mcp：`manage_scene action=create scene_name=Forest`（地面+几棵树+回 Main 的 Teleporter+SpawnPoint 空物体）；`manage_build action=scenes` 把 Main/Forest 都加入 Build Settings。

- [ ] **Step 4: 验证**

Play 主场景按 F 传送点 → Loading 进度条走满 → 进入 Forest 出生在 SpawnPoint → 再按 F 回 Main。

---

## Task 12: 主菜单 + 全流程联调 + Build 验证

**Files:**
- Create: `Assets/RPG/Scripts/UI/MainMenuPanel.cs`

**Interfaces:**
- Consumes: `SceneLoader`, `SaveSystem`

- [ ] **Step 1: MainMenuPanel（开始新游戏 / 继续游戏 / 退出）**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class MainMenuPanel : UIPanel
    {
        public void OnNewGame() => SceneLoader.Instance.LoadScene("Main");
        public void OnContinue()
        {
            var d = SaveSystem.Instance.Load();
            if (d != null) SceneLoader.Instance.LoadScene(d.scene);
        }
        public void OnQuit() => Application.Quit();
    }
}
```

- [ ] **Step 2: 全场景终审**

unity-mcp 逐项 Play 验证 10 条要求清单：
1. 可交互物件触发 ✓ 2. Layer/Tag 分类 ✓ 3. 目录结构 ✓ 4. 移动/跳跃/冲刺 ✓ 5. 三动画状态过渡 ✓ 6. 斜坡台阶 ✓ 7. 相机跟随+俯仰限制+不穿墙 ✓ 8. HUD/背包/换装 ✓ 9. 输入互斥 ✓ 10. 面板过渡动画 ✓
加分：攻击 ✓ 存档 ✓ 对话 ✓ 场景切换 ✓

- [ ] **Step 3: Build 验证**

`manage_build action=build target=windows64 output_path=Builds/RPG.exe`，跑 exe 确认无 Console 红色、全功能正常。

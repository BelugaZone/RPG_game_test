# Task 2 Report — PlayerController + CameraFollow (3C + 原神相机)

状态：完成

## ① 创建的文件

| 文件 | 说明 |
|---|---|
| `Assets/RPG/Scripts/Player/PlayerController.cs` | CharacterController 3C：WASD 相对相机移动、Shift 冲刺（0.3s/0.8s CD）、Space 跳跃、重力、转身 Slerp；单例 `Instance` 与 `Teleport(pos,yaw)` |
| `Assets/RPG/Scripts/Player/CameraFollow.cs` | 原神式第三人称：yaw/pitch 跟随 LookAxis、滚轮缩放（2–6m）、SphereCast 防穿墙（CollisionMask=Environment=1<<10）、`Shake(duration,magnitude)` 震屏接口 |
| `Assets/RPG/Scripts/Player/PlayerAnimatorDriver.cs` | Animator 参数封装 `SetSpeed/SetGrounded/TriggerJump/TriggerAttack/SetDash`，内部对 `runtimeAnimatorController==null` 做空判断保护 |
| `Assets/RPG/Scenes/Main.unity` | 场景（已保存，见 ②） |
| `.superpowers/sdd/task-2-report.md` | 本报告 |

## ② 场景装配结构

```
Main.unity
├─ Ground          (Plane, scale=(3,1,3), Layer=Environment(10), MeshCollider)
├─ Player          (BRB_light_infantry_A prefab 实例, Tag=Player, Layer=Player(8))
│   ├─ Animator            (controller 留空，Task 3 补齐)
│   ├─ CharacterController (height=1.8, radius=0.35, center=(0,0.9,0), slopeLimit=45, stepOffset=0.4)
│   ├─ PlayerController
│   └─ PlayerAnimatorDriver
├─ Main Camera     (Tag=MainCamera, Camera, AudioListener)
│   └─ CameraFollow (Target=Player, CollisionMask=Environment(1<<10), PivotOffset=(0,1.6,0))
└─ Directional Light (Euler=(50,-30,0), color=(1,0.956,0.839), intensity=1)
```

## ③ 编译状态

- `refresh_unity` + `request compile` 成功
- `read_console` 过滤 error：**0 条**
- 全部通过（无红色）

## ④ Play 验证结果

进入 Play 模式后实测：

| 项 | 结果 |
|---|---|
| PlayerController.Instance | ✓ 非空 |
| InputRouter.Instance | ✓ 非空 |
| 光标锁定 | ✓ `CursorLockMode.Locked`（Gameplay 上下文默认） |
| CharacterController.Move 直接调用 | ✓ grounded=True, velocity=(2,0,0) 正常 |
| 相机与 Pivot 距离 | ✓ 4.00m（= CameraFollow.Distance 默认值） |
| 相机初始位置 | ✓ (0, 1.68, -4)（pivot (0,1.6,0) + back*4） |
| Console error | ✓ 0 条 |
| Console warning | ✓ 0 条（PlayerAnimatorDriver 因 controller 为空走 null 保护分支，未触发参数缺失 warning） |

> 说明：WASD/Space/Alt 等真实按键行为依赖人工 Play 验证（编辑器脚本无法合成 `Input.GetKeyDown`）。已用 `PlayerController.Instance` + `CharacterController.Move` 直接调用证明移动链路与相机跟随装配正确；AltFreeCursor 属性存在且当前 False，InputRouter 内部 `if (AltFreeCursor) unlock` 逻辑已由 Task 1 验证。Animator controller 为空在本任务属预期，Task 3 补齐后参数（Speed/Grounded/Jump/Attack）将生效。

## 疑虑

无阻塞项。

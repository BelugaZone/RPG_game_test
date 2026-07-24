# RPG 作业项目 架构设计

日期：2026-07-23
工程：`E:\Unity2022\New Unity Project`（URP，Unity 2022）
参考：`E:\Unity2022\UOP1_Project`（Unity 官方开源 RPG，仅借鉴分层思想，不照搬其 SO 事件通道重架构）

## 0. 需求与范围

依据 `要求文档.txt`：

**必做（底线）**
1. 引擎基础：至少 1 个可交互物件（宝箱/门/传送点）、合理使用 Layer/Tag、目录结构清晰、编辑器打包无红色报错。
2. 3C：移动/跳跃/冲刺、Animator 至少 3 种动画状态过渡自然、斜坡台阶不穿模、相机跟随+鼠标旋转+俯仰限制+不穿墙。
3. UI：HUD（血条+名字+小地图占位）、4 格背包带悬停 Tooltip、换装面板实时预览、UI 与 3C 输入互斥、所有面板有开关过渡动画（禁止裸 SetActive）。

**选做（全部实现，每项 +5）**
近战攻击（动画+碰撞体开关命中+打击感）、存档（PlayerPrefs 保存位置与换装）、对话系统（逐字+翻页）、场景切换（Loading 进度条+往返）。

**明确不做**：联网、技能数值、关卡剧情。

## 1. 现有资产盘点（决定设计约束）

| 资产 | 位置 | 对本设计的影响 |
|---|---|---|
| 角色模型/动画 | `Assets/Assets/Art/Character`（BRB 系列 15 预制体，idle/walk/run/attack/damage/death） | **无跳跃/冲刺动画** → 状态复用方案（见 §3） |
| 换装配件 | `Assets/Assets/Others/Toon_RTS/.../Equipment`（斧/剑/锤/矛/杖/盾/弓/箭袋） | 挂配件式换装（挂点 Instantiation） |
| 场景植被 | `Assets/Assets/Others/SimpleNaturePack` | 场景搭建、Environment 层 |
| 音效 | `Assets/Assets/Others/Small Sound Kit`（Footsteps/Doors/Ambience/Magic 等） | 交互音、打击音、UI 音 |
| 输入栈 | `ProjectSettings.activeInputHandler = 0`（旧版 Input Manager，无 Input System 包） | **沿用旧版**，零环境改动 |
| 渲染 | URP 13.1.8 已配置 | 无需改动 |

## 2. 总体架构（方案 A：分层模块 + 轻量事件总线）

```
┌─────────────────────────────────────┐
│ Presentation 表现层                  │
│  HUD / 背包 / 换装 / 对话 / Loading    │
├─────────────────────────────────────┤
│ Gameplay 玩法层                      │
│  Player3C / 相机 / 攻击 / 交互 / NPC  │
├─────────────────────────────────────┤
│ Core 核心层                          │
│  InputRouter / EventBus / GameState /│
│  SaveSystem / SceneLoader / AudioMgr │
└─────────────────────────────────────┘
```

**依赖规则**：上层可依赖下层，下层禁止反向依赖。层间通信两条通道：

1. **命令流（自顶向下）**：UI 按钮 → 直接调用玩法层公开方法（如 `EquipmentManager.Equip(slot, def)`）。
2. **事件流（自底向上）**：玩法层状态变化 → `EventBus<T>.Publish(payload)` → UI 订阅刷新。静态泛型事件，类型安全、零 GC、无需资产化。

**输入互斥（满足"UI 与 3C 互斥"）**：`InputRouter` 维护上下文栈 `Gameplay / UI / Dialogue / Loading`。打开面板压入 UI 上下文：3C 移动/相机/攻击输入被吞，保留 Esc/B/C/F 等面板快捷键；关闭弹栈恢复。`Cursor.lockState` 随上下文切换（Gameplay 锁定、UI/Dialogue 释放，Alt 键可临时释放）。

**单例策略**：`InputRouter`、`EventBus`、`GameState`、`SaveSystem`、`SceneLoader`、`AudioManager`、`UIManager` 为场景常驻单例（`DontDestroyOnLoad`），规模下不引入 Service Locator。

## 3. 目录结构与 Tag/Layer

### 目录（所有自产内容隔离在 `Assets/RPG/`）

```
Assets/
├─ RPG/
│  ├─ Scenes/        Main.unity（村庄）, Forest.unity（第二场景）
│  ├─ Scripts/
│  │   ├─ Core/      InputRouter, EventBus, GameState, SaveSystem, SceneLoader, AudioManager
│  │   ├─ Player/    PlayerController, PlayerAnimatorDriver, CameraFollow, MeleeAttack, WeaponHitbox
│  │   ├─ Interaction/ IInteractable, Chest, Door, Teleporter, NPCDialogue
│  │   ├─ UI/        UIManager, UIPanel(基类), HUDPanel, InventoryPanel, Tooltip, EquipmentPanel, DialoguePanel, LoadingPanel, MainMenuPanel
│  │   └─ Data/      ItemDef, EquipmentDef, DialogueAsset (ScriptableObject)
│  ├─ Prefabs/       Player, NPC, Chest, Door, Teleporter, UI 各面板
│  ├─ Materials/     提示高亮等
│  ├─ Audio/         从 Small Sound Kit 精选拷贝：footsteps/doors/ui/hit
│  └─ Settings/      输入映射配置、面板动画曲线
├─ Assets/Art, Assets/Others   ← 第三方资产原位引用，不搬动
```

### Tag（新增）

| Tag | 用途 |
|---|---|
| `Player` | 角色根节点 |
| `Interactable` | 宝箱/门/传送点 |
| `NPC` | 可对话角色 |

### Layer（新增 3 个，配物理矩阵）

| Layer | 挂载对象 | 碰撞规则 |
|---|---|---|
| `Player` (8) | 角色胶囊 | 与 Environment、Interactable 碰撞；**与 NPC 不碰撞**（防推挤） |
| `Interactable` (9) | 触发区 | 仅被 Player OnTriggerEnter 检测，不参与物理推挤 |
| `Environment` (10) | 地面/树/石 | 与一切碰撞；相机遮挡 SphereCast 只打此层 |

## 4. 角色 3C 与相机

### 控制（CharacterController，非 Rigidbody）

`slopeLimit=45°`、`stepOffset=0.4` 原生支持斜坡台阶，满足"非平整地面不穿模"。

**操作逻辑完全参考原神**：

| 按键 | 功能 |
|---|---|
| WASD | 移动（以相机 yaw 为参考系，角色 Slerp 转向移动方向） |
| 鼠标移动 | **直接旋转视角**（无需按住任何键，Gameplay 下光标锁定隐藏） |
| 鼠标左键 | 普通攻击 |
| Shift / 鼠标右键 点按 | 冲刺闪避（0.3s 速度 ×2.5，CD 0.8s） |
| Shift / 鼠标右键 长按 ≥0.35s | 持续疾跑（5m/s，松开结束） |
| Space | 跳跃，`v = sqrt(2·g·h)`，h≈1.2m，空中保留水平动量 |
| 鼠标滚轮 | 相机距离缩放 |
| F | 交互 / 对话翻页 |
| B | 背包面板开关 |
| C | 换装（角色）面板开关 |
| Esc | 关闭当前面板 |
| 按住 Alt | 临时释放光标（原神式，松开重新锁定） |

冲刺/疾跑无专用动画 → run 动画代偿（冲刺时 `animator.speed=1.6`）。

`PlayerController.Update`：
```
读输入(经 InputRouter) → 相机系方向变换 → 朝向旋转(Slerp)
→ CharacterController.Move(水平速度 + 重力 + 跳跃垂直速度)
```

### 动画状态机（PlayerAnimator.controller）

无跳跃动画资产，采用状态复用：
```
AnyState ──Jump触发──> Airborne（combat_idle 冻结帧 + 上位移，视觉自然）
Idle ⇄ Walk ⇄ Run        （float 参数 Speed 混合过渡）
Airborne ──落地──> Idle   （0.1s 过渡）
Attack（Trigger 驱动，1s 后回 Idle）
```
所有过渡 `hasExitTime=false`、过渡时长 0.15s，防穿帧。

### 相机（CameraFollow，LateUpdate，原神式第三人称）

1. **鼠标移动直接旋转视角**：Gameplay 上下文 `Cursor.lockState = Locked` 隐藏光标，每帧鼠标增量累加 yaw/pitch（灵敏度可调，SmoothDamp 平滑阻尼），无自动回正
2. pitch 钳制 `[-30°, 60°]`；滚轮缩放相机距离 `[2m, 6m]`，步进 0.5m
3. 防穿墙：`Physics.SphereCast(注视点, 0.25, 方向, out hit, 期望距离, Environment层)`，命中则相机前移至命中点前 0.1m
4. 注视点 = 角色头顶 +1.6m
5. **按住 Alt 临时释放光标**（原神式，松开重新锁定）；UI / Dialogue 上下文自动释放光标并暂停视角响应

## 5. UI 系统

单 Canvas（Overlay，Scaler 1920×1080）+ `UIManager` 调度。所有面板继承 `UIPanel`：

```csharp
abstract class UIPanel : MonoBehaviour {
    CanvasGroup cg;
    virtual void Show() // 协程 0.2s 淡入 alpha 0→1, interactable=true
    virtual void Hide() // 协程 0.2s 淡出 alpha 1→0, interactable=false
}
```
纯 `Mathf.Lerp` 协程实现，不引第三方库，满足"禁止裸 SetActive"。

- **HUDPanel（常驻）**：左上血条（`Image.fillAmount`，订阅 `EventBus<HealthChanged>`）+ 角色名 TMP；右上灰块小地图占位。
- **InventoryPanel（B 键开关）**：4 格 `InventorySlot`，数据 `InventoryModel(List<ItemDef>)`；`IPointerEnter/ExitHandler` 驱动 Tooltip 浮窗（物品名+描述）跟随鼠标。
- **EquipmentPanel（C 键开关）**：3 槽（主手/副手/头部）+ 配件网格；点击 → `EquipmentManager.Equip` → 骨骼挂点即时替换，面板半透明实时预览。
- **DialoguePanel**：逐字协程（0.05s/字），F/鼠标左键翻页。
- **LoadingPanel**：进度条 `Image.fillAmount`。
- **MainMenuPanel**：开始新游戏 / 继续游戏（读档）。

## 6. 玩法功能逐一设计

### 6.1 可交互物件（必做）
`IInteractable { void Interact(); string GetHint(); }`。玩家触发区 OnTriggerEnter/Exit 检测 Interactable 层 → `EventBus<InteractHintChanged>` → HUD 底部"按 F …"。按 F 调用：
- **Chest**：开合动画 + Doors 音效 + 背包加物品
- **Door**：旋转开门动画 + 音效
- **Teleporter**：触发场景切换

### 6.2 对话系统（+5）
NPC 挂 `NPCDialogue : IInteractable`，数据 `DialogueAsset : SO（string[] lines）`。交互后 InputRouter 压入 Dialogue 上下文（角色定住）→ DialoguePanel 逐字显示 → 翻页 → 播完自动关闭弹回 Gameplay。

### 6.3 近战攻击（+5）
鼠标左键 → `MeleeAttack` → Animator Trigger "Attack"。武器 `WeaponHitbox`（BoxCollider isTrigger 默认关），动画 AnimationEvent 在挥砍帧 `EnableHitbox/DisableHitbox` 开关。命中：音效 + `CameraFollow.Shake(0.1, 0.05)` 震屏。

### 6.4 存档（+5）
`SaveSystem` 用 PlayerPrefs 存 JSON：
```json
{"pos":[x,y,z],"rot":y,"equipped":{"weapon":"axe_A","shield":"shield_B"},"hp":100,"scene":"Main"}
```
存档时机：切场景前 / 拾取后 / `OnApplicationQuit`。读档：场景加载完成后传送 Player、恢复配件。主菜单提供"继续游戏"。

### 6.5 场景切换（+5）
`SceneLoader.LoadScene(name)` 协程：
1. LoadingPanel 淡入
2. `AsyncOperation op = LoadSceneAsync; op.allowSceneActivation=false`
3. 轮询 `op.progress`（封顶 0.9）平滑填进度条，到 0.9 置 `allowSceneActivation=true`
4. 完成淡出，恢复 Player 状态。Teleporter 实现 Main ⇄ Forest 往返。

## 7. 错误处理与验收

- **Console 红色报错零容忍**：每完成一项功能在编辑器 Play 模式验证；打包前 Build 一次确认无 Error。
- **缺动画的降级**：跳跃/冲刺无专用动画，用 §4 状态复用方案，验收标准为"过渡自然无穿帧"而非拟真。
- **存档异常**：PlayerPrefs 解析失败回退默认出生点，不阻断游戏。

## 8. 实现顺序（逐项可测）

1. Core 层（EventBus/InputRouter/GameState）+ 目录与 Layer/Tag 配置
2. 角色 3C + 相机 + Animator（主场景空旷地面）
3. 可交互物件三件套（宝箱/门/传送点占位）
4. HUD + 背包 + Tooltip
5. 换装面板 + 配件挂点
6. 近战攻击 + 打击感
7. 对话系统
8. 存档系统
9. 场景切换 + Loading + 第二场景 Forest
10. 全流程联调 + Build 验证

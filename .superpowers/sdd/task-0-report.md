# Task 0 工程初始化 — 完成报告

日期：2026-07-23
执行者：rpg-core-builder（Core 层）
状态：DONE

## 1. 目录清单

经 unity-mcp `manage_asset action=create_folder` 创建（全部成功，含 GUID）：

| 路径 | GUID |
|---|---|
| Assets/RPG | f33e9e4862a398f4eb55a1659b0c88d9 |
| Assets/RPG/Scenes | ada0e897b1e17ef44ab8b61c1e7da3cb |
| Assets/RPG/Scripts | 880b9d677486f404393bfc3b0f4c1332 |
| Assets/RPG/Scripts/Core | 88e7905776e250f458b478c59d40813f |
| Assets/RPG/Scripts/Player | eabc182b2129faa44a6043c4d8bcfe52 |
| Assets/RPG/Scripts/Interaction | 0f97e0a59a6e1f0438c0d192bfa44836 |
| Assets/RPG/Scripts/UI | a277c8fb40f965846b11c57ce559036b |
| Assets/RPG/Scripts/Data | 8b3fff55a86f0ac488ca5c3f63ba23dd |
| Assets/RPG/Prefabs | 9442f09636cd5e648a367c1cd4712b52 |
| Assets/RPG/Prefabs/UI | 41f16c6b5d3d0f140bf871143cf7bf38 |
| Assets/RPG/Materials | 4f863f85a1989694293de2ec55b45f0f |
| Assets/RPG/Audio | 0dde52977ee02f0449527bdbc5579c7b |
| Assets/RPG/Settings | d26175ff2d2820449ae6bb5e56848eec |
| Assets/RPG/Animations | ea6b6e1ddab49254fb87ab7cab60d03c |

## 2. Tag / Layer 实际索引号

全部通过 `manage_editor` 写入 ProjectSettings（未手改 YAML）。

| 类型 | 名称 | 索引/状态 |
|---|---|---|
| Tag | Interactable | 已添加（内置 Tag 无索引，与计划一致） |
| Tag | NPC | 已添加 |
| Layer | Player | **8**（计划要求 8，一致） |
| Layer | Interactable | **9**（计划要求 9，一致） |
| Layer | Environment | **10**（计划要求 10，一致） |

## 3. 编译状态

- `refresh_unity` 完成，编译成功。
- `read_console count=20 types=[error]` → **0 条 Error**。
- 残留 Warning 均来自第三方示例 `Assets/Samples/Universal RP/13.1.8/.../KeepFrameFeature.cs`（URP 官方 sample 的 CS0618 弃用告警）及 MCP WebSocket 连接提示，与本次产出无关，未改动第三方资产。
- 未引入 Input System 包；沿用旧版 Input Manager（`activeInputHandler: 0`）零环境改动。

## 4. Play 验证结果

- `manage_editor action=play` 进入 Play 模式。
- `find_gameobjects by_name "Systems"` 在活动场景未命中 —— 符合预期：`GameState.Awake()` 里 `DontDestroyOnLoad(gameObject)` 把物体移入 `DontDestroyOnLoad` 伪场景，活动场景查询不可见。
- 用 `execute_code` 执行 `UnityEngine.Object.FindObjectOfType<RPG.Core.GameState>()` 确认：
  - 结果：`Systems | scene=DontDestroyOnLoad`
  - 常驻单例 `GameState.Instance` 已建立，挂载在名为 **Systems** 的常驻物体上。
- `manage_editor action=stop` 正常退出。
- 退出后再次 `read_console types=[error]` → **0 条**。
- 已 `manage_scene action=save` 保存场景（`Assets/Assets/Scenes/SimpleNature.unity`）。

## 5. 产出文件

- `Assets/RPG/Scripts/Core/EventBus.cs` — 静态泛型事件总线（Subscribe/Unsubscribe/Publish<T>）
- `Assets/RPG/Scripts/Core/GameState.cs` — `InputContext` 枚举 + `GameState` 常驻单例（PlayerHP/PlayerMaxHP）
- `Assets/RPG/Scripts/Core/Bootstrap.cs` — `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` 自动创建 Systems 物体

## 6. 给后续任务的接口

- `EventBus.Subscribe<T>(Action<T>)` / `EventBus.Unsubscribe<T>(Action<T>)` / `EventBus.Publish<T>(T)`
- `GameState.Instance`（单例，常驻 Systems 物体）
- `InputContext { Gameplay, UI, Dialogue, Loading }`（Task 1 InputRouter 直接消费）

## 疑虑

无。Task 0 全部验收点通过，Task 1（InputRouter）可立即开工 —— Bootstrap.Init() 里预留了追加组件的位置。

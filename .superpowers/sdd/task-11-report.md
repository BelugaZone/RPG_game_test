# Task 11 报告：SceneLoader 完整版 + Loading 进度条 + Forest 场景

## 状态：完成（编译 0 Error，运行期传送往返为人工回归项）

## 产物

| 文件 | 说明 |
|---|---|
| `Assets/RPG/Scripts/Core/SceneLoader.cs` | 完整协程版：PushContext(Loading) → 进度条 → LoadSceneAsync → 出生点传送/存档恢复 → Hide → PopContext |
| `Assets/RPG/Scripts/UI/LoadingPanel.cs` | 继承 UIPanel，`SetProgress(float)` 驱动 Image(Filled) |
| `Assets/RPG/Scripts/Core/Bootstrap.cs` | Init 追加 `go.AddComponent<SceneLoader>()`（Systems 常驻） |
| `Assets/RPG/Scenes/Forest.unity` | 新场景（见下） |
| `Assets/RPG/Prefabs/Player.prefab` | Player 包装 prefab（variant of 角色模型 prefab） |
| `Assets/RPG/Scenes/Main.unity` | Canvas 下新增 LoadingPanel；根节点新增 SpawnPoint(0,0.1,2) 供返程 |

## 关键设计决策

### 1. 程序集环规避（与需求代码的偏差）
需求示例代码中 SceneLoader 直接引用 `RPG.UI.LoadingPanel` 和 `RPG.Player.PlayerController`。但本项目 RPG.Core.asmdef references 为空，而 UI/Player 均引用 Core —— 直接引用会造成程序集环。实现改为**反射桥接**（与 Bootstrap 挂 SaveApplier 同风格）：`System.Type.GetType("RPG.UI.LoadingPanel, RPG.UI")` + `Resources.FindObjectsOfTypeAll`（过滤场景对象），Player 传送经 `PlayerController.Instance.Teleport` 反射调用。接口签名保持 `SceneLoader.Instance.LoadScene(string scene, string spawnPoint)` 不变，Teleporter 无需改动。

### 2. 存档集成
- `LoadScene` 开头调 `SaveApplier.Instance.Save(当前场景名)`（反射桥接；SaveSystem 只做 IO，符合本项目分工）。
- 新增 `public static bool SceneLoader.PendingLoadSave`：主菜单"继续游戏"置 true 后，场景加载完成改为 `SaveApplier.Apply(SaveSystem.Instance.Load())` 并复位（跳过 spawnPoint 传送）；false 时走正常 SpawnPoint 出生。为 Task 12 铺路。

### 3. LoadingPanel 常驻方案
选"每场景一份"：Main 与 Forest 的 Canvas 下各建 LoadingPanel（CanvasGroup 黑底 alpha 0.85 + 400x24 进度条 ProgressBg/ProgressFill，ProgressFill = Image type=Filled horizontal，绿）。SceneLoader 用 `FindObjectsOfTypeAll` + `scene.IsValid()` 过滤，自动命中当前场景那份，兼容 LoadingPanel 初始 inactive 的情况。未选 DontDestroyOnLoad 方案是因为 UI 层级依赖 Canvas，DDOL 需连带 Canvas 常驻，改动面更大。

### 4. Player 跨场景方案
选 (b) 场景各放一份：
- Main 的 Player 经一次性 Editor 脚本（DidReloadScripts → `PrefabUtility.SaveAsPrefabAsset`，用完即删）存为 `Assets/RPG/Prefabs/Player.prefab`（本身是角色模型 prefab 的 variant，保留全部组件与序列化配置）。
- Forest 场景放 Player prefab 实例 + Main Camera（挂 CameraFollow）+ Canvas(LoadingPanel) + EventSystem。
- Systems（GameState/InputRouter/SaveSystem/SaveApplier/SceneLoader）经 InputRouter.Awake 的 DontDestroyOnLoad 常驻，Bootstrap 有 `GameState.Instance == null` 防重，往返不会重复。
- 往返后 Main 重新加载出场景自带 Player/相机，Forest 那份随场景卸载，无重复。

### 5. Forest 场景内容
Ground（Plane 3x，Layer=Environment）、Tree_01~05（`Assets/Assets/Art/Scene/Tree_0X.prefab`）、SpawnPoint 空物体（exactly "SpawnPoint"，(0,0.1,0)）、Teleporter（Capsule，Tag/Layer=Interactable，TargetScene="Main"，TargetSpawnPoint="SpawnPoint"）、Ambience（AudioSource loop，Amb_Forest_01.wav，volume 0.5，加分项已做）。Main 侧补建了 SpawnPoint(0,0.1,2) 供返程出生。

### 6. Build Settings
Main(0)、Forest(1)，均 enabled。

## 验证结果
- `refresh_unity` 编译 0 Error；Console 无红色（仅既存 TMP 中文字形 fallback 警告）。
- Play Main 运行无新增 Error/Warning；退出 Play 无 NRE。
- 运行期未能模拟按键触发真实传送（MCP 无 execute_code，play 模式下禁改组件），以下项标注为**人工回归**：Main→Forest→Main 往返、进度条走满、SpawnPoint 出生位置、PendingLoadSave 恢复流程。

## Concerns
1. 传送往返/进度条/出生点未做运行期验证，需人工按 F 回归。
2. 反射桥接对重命名敏感（LoadingPanel/PlayerController.Teleport/SaveApplier.Save/Apply 改名会静默失效）——可接受，Core 层无环优先。
3. Forest 的 Canvas 只含 LoadingPanel（HUD/背包面板未复制，Forest 中 HUD 功能缺失属已知范围裁剪，HUDPanel 引用 UIManager 等一串依赖，复制成本高）。
4. 首次保存 prefab 时 SaveAsPrefabAsset 对 variant 报过一次"保存失败"但实际产物正确，已验证 prefab 文件可用并被 Forest 实例化。

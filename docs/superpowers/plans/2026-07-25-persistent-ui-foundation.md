# 跨场景持久化 UI 系统（地基）实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 把全部 Screen-Space UI 抽成 Bootstrap 实例化、DontDestroyOnLoad 的持久 `UISystem` 预制体，使 Main/Forest/MainMenu 共享同一份 UI，修复 UI 与 Main 场景绑死的缺陷。

**Architecture:** Bootstrap 在 `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` 阶段 `Resources.Load("UISystem")` 实例化预制体并 `DontDestroyOnLoad`，复用 `GameState.Instance == null` 作"首次创建"判据。UIManager/InventoryModel/SaveSlotPanel 加单例守卫；InventoryPanel 预览相机改 LateUpdate 懒重绑当前场景 Player；SceneLoader 场景切换前 CloseAllPanels。MainMenu 保留自带 Canvas+MainMenuPanel+Main Camera，引用持久 SaveSlotPanel.Instance。

**Tech Stack:** Unity 2022（URP）/ C# / TMP / Unity MCP（manage_scene, manage_gameobject, manage_prefabs, manage_asset, manage_components, execute_code, read_console）/ 现有 EventBus + UIManager 栈。

**Spec:** `docs/superpowers/specs/2026-07-25-persistent-ui-foundation-design.md`

## Global Constraints

- 命名空间沿用既有：RPG.Core / RPG.Data / RPG.UI / RPG.UIMessages / RPG.Interaction / RPG.Player / RPG.Gameplay。
- asmdef 不新增引用：RPG.Core 不引用 RPG.UI（Bootstrap 用 `Resources.Load<GameObject>` 加载预制体，不触碰 RPG.UI 类型，MonoBehaviour 经 GUID 运行时解析）。RPG.UI 已引用 RPG.Interaction（ChestPanel 子项目 2 用，本计划不涉及）。
- 既有 EventBus 事件不变：DialogueRequested / SavePointTriggered / InteractHintChanged / HealthChanged / ItemPickedUp / InventoryChanged / EquipmentChanged。
- 命名/文案沿用既有中文风格（"按 F 开启宝箱" / "已保存到槽位 N" 等）。
- Console 0 红色为硬验收线。
- 提交信息末尾附 `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`。

---

## File Structure

| 文件 | 责任 | 改动 |
|---|---|---|
| `Core/Bootstrap.cs` | 持久系统创建 | 加 UISystem 预制体实例化 |
| `UI/UIManager.cs` | 面板栈管理 | 加单例守卫 |
| `UI/InventoryModel.cs` | 物品注册表+背包 | 加单例守卫 |
| `UI/SaveSlotPanel.cs` | 存档槽 UI | 加 Instance 单例（供跨场景访问） |
| `UI/MainMenuPanel.cs` | 主菜单标题 | OnContinue 用 SaveSlotPanel.Instance 替代序列化引用 |
| `UI/InventoryPanel.cs` | 背包面板 | SetupPreview→TryBindPreview 懒重绑 |
| `Core/SceneLoader.cs` | 场景加载 | LoadRoutine 开头 CloseAllPanels |
| `Resources/UISystem.prefab` | 持久 UI 根 | 新增（从 Main 剪切组装） |
| `Scenes/Main.unity` | 主场景 | 移除 UIManager/Canvas/EventSystem/全部面板 |
| `Scenes/Forest.unity` | 森林场景 | 移除 Canvas/EventSystem |
| `Scenes/MainMenu.unity` | 主菜单场景 | 移除 UIManager/EventSystem/SaveSlotPanel/ConfirmDialog（保留 Canvas+MainMenuPanel+Main Camera） |

---

### Task 1: InventoryModel 单例守卫

**Files:**
- Modify: `Assets/RPG/Scripts/UI/InventoryModel.cs`

**Interfaces:**
- Produces: `public static InventoryModel Instance { get; private set; }`（在 `Start` 设置，`OnDestroy` 清空）。后续任务（ChestPanel 子项目 2）经 `InventoryModel.Instance.FindById` 访问注册表。

- [ ] **Step 1: 修改 InventoryModel.cs 加 Instance**

替换 `void Start()` 与 `OnDestroy`（保持订阅/StartingItems 逻辑）：

```csharp
public static InventoryModel Instance { get; private set; }

void Start()
{
    if (Instance != null) { Destroy(gameObject); return; }
    Instance = this;
    EventBus.Subscribe<ItemPickedUp>(OnPick);
    if (StartingItems != null)
    {
        foreach (var def in StartingItems)
        {
            if (def != null && !Items.Contains(def))
                Items.Add(def);
        }
        if (Items.Count > 0)
            EventBus.Publish(new InventoryChanged());
    }
}
void OnDestroy() { if (Instance == this) Instance = null; EventBus.Unsubscribe<ItemPickedUp>(OnPick); }
```

注意：`Instance` 在 `Start` 设置（非 Awake），因 InventoryPanel 也在 `Start` 建（BuildAll 订阅），顺序由 Unity 决定——若后续脚本在 Awake 期访问会拿不到，本计划无此类访问。`Destroy(gameObject)` 守卫防 Bootstrap 重复创建（GameState.Instance 判据已防，双保险）。

- [ ] **Step 2: 编译并检查 Console**

Run (Unity MCP): `refresh_unity` (compile=request, wait_for_ready=true) → `read_console` (types=["error"], count="20")
Expected: 0 红色错误。

- [ ] **Step 3: Play 冒烟（背包仍工作）**

Run: `manage_editor` (action=play) → 等 2s → `read_console` (types=["error"])
Run: `manage_editor` (action=stop)
Expected: 0 红色；B 键开背包（人工/逻辑无 NRE）。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/InventoryModel.cs
git commit -m "refactor(ui): InventoryModel singleton guard for cross-scene persistence

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 2: SaveSlotPanel 单例 + MainMenuPanel 改用 Instance

**Files:**
- Modify: `Assets/RPG/Scripts/UI/SaveSlotPanel.cs`
- Modify: `Assets/RPG/Scripts/UI/MainMenuPanel.cs`

**Interfaces:**
- Produces: `public static SaveSlotPanel Instance`（Awake 设置，仿 DialoguePanel）。`MainMenuPanel.OnContinue` 经 `SaveSlotPanel.Instance` 访问持久槽位面板。

- [ ] **Step 1: SaveSlotPanel 加 Instance**

在 `SaveSlotPanel` 类内加（与 DialoguePanel 同模式）：

```csharp
public static SaveSlotPanel Instance;

protected override void Awake() { base.Awake(); Instance = this; }
void OnDestroy() { if (Instance == this) Instance = null; }
```

注意：`UIPanel.Awake` 是 `protected virtual`（已有 `override` 模式见 DialoguePanel）。`base.Awake()` 已设 CanvasGroup。

- [ ] **Step 2: MainMenuPanel 改用 Instance**

`MainMenuPanel` 当前有 `public SaveSlotPanel SaveSlots;` 字段，`OnContinue` 用之。改为去掉字段、用 Instance：

```csharp
// 删除字段: public SaveSlotPanel SaveSlots;
public void OnContinue()
{
    if (SaveSlotPanel.Instance == null) return;
    UIManager.Instance.OpenPanel(SaveSlotPanel.Instance);
    SaveSlotPanel.Instance.OpenLoad();
}
```

- [ ] **Step 3: 编译 + Console 0 红**

Run: `refresh_unity` (compile=request) → `read_console` (types=["error"])
Expected: 0 红色。MainMenu 场景的 MainMenuPanel 上的 `SaveSlots` 序列化引用会变 missing（字段已删）——后续 Task 11 清理 MainMenu 场景时移除该 missing 引用（删字段后 Unity 自动丢弃）。

- [ ] **Step 4: Play MainMenu 冒烟**

Run: `manage_scene` (action=load, scenePath="Assets/RPG/Scenes/MainMenu.unity") → `manage_editor` (play) → 2s → `read_console` (error) → stop
Expected: 标题显示，点"继续游戏"若存档存在则打开槽位面板（逻辑层；视觉人工）。0 红色。
（注：此时 SaveSlotPanel 仍在 MainMenu 场景里，Instance 由场景实例设。Task 8 后才迁入预制体。）

- [ ] **Step 5: 提交**

```bash
git add Assets/RPG/Scripts/UI/SaveSlotPanel.cs Assets/RPG/Scripts/UI/MainMenuPanel.cs
git commit -m "refactor(ui): SaveSlotPanel singleton, MainMenuPanel uses Instance

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 3: InventoryPanel 预览相机懒重绑

**Files:**
- Modify: `Assets/RPG/Scripts/UI/InventoryPanel.cs`

**Interfaces:**
- Consumes: `PlayerController.Instance`（场景层 Player，跨场景不同实例）
- Produces: `TryBindPreview()` 在 `LateUpdate` 懒绑当前场景 Player；`_playerModel` 失效（场景卸载）后自动重绑。

- [ ] **Step 1: 重命名 SetupPreview→TryBindPreview 并改调用点**

将 `SetupPreview()` 整体重命名为 `TryBindPreview()`，方法体不变（仍含 PreviewLayer 解析、RT 创建、预览相机创建、`_previewLayer`/`_restoreLayer` 赋值），但在开头加早退：

```csharp
void TryBindPreview()
{
    if (PreviewImage == null) return;
    var pc = PlayerController.Instance;          // 改：用 Instance 而非局部变量缓存后立即用
    if (pc == null) return;                      // 持久层创建时无玩家，早退
    if (_playerModel != null) return;            // 已绑
    _playerModel = pc.transform;

    int layer = -1;
    for (int i = 0; i < 32; i++)
        if (LayerMask.LayerToName(i) == "Preview") { layer = i; break; }
    if (layer < 0) { Debug.LogWarning("[InventoryPanel] 缺少 'Preview' Layer，模型预览禁用。", this); PreviewImage.enabled = false; return; }

    _previewRT = new RenderTexture(512, 512, 16) { antiAliasing = 4 };
    PreviewImage.texture = _previewRT;

    var camGo = new GameObject("InventoryPreviewCamera");
    camGo.hideFlags = HideFlags.HideAndDontSave;
    _previewCam = camGo.AddComponent<Camera>();
    _previewCam.clearFlags = CameraClearFlags.SolidColor;
    _previewCam.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 0f);
    _previewCam.fieldOfView = PreviewFov;
    _previewCam.cullingMask = 1 << layer;
    _previewCam.targetTexture = _previewRT;
    _previewCam.enabled = false;

    _previewLayer = layer;
    _restoreLayer = pc.gameObject.layer;
}
```

- [ ] **Step 2: 改 Start 调用与 LateUpdate 懒绑**

`Start()` 中 `BuildAll()` 内的 `SetupPreview()` 调用改为不主动绑（删除该调用，或保留方法名调用但 TryBindPreview 早退到 LateUpdate）。`LateUpdate` 改为：

```csharp
void LateUpdate()
{
    if (!IsOpen) return;
    if (_playerModel == null) TryBindPreview();          // 懒绑/重绑
    if (_previewCam == null || _playerModel == null) return;
    Vector3 target = _playerModel.position + Vector3.up * PreviewOffset.y;
    _previewCam.transform.position = target + _playerModel.forward * PreviewOffset.z;
    _previewCam.transform.LookAt(target);
    _previewCam.Render();
}
```

`BuildAll()` 末尾的 `SetupPreview();` 调用删除（改由 LateUpdate 懒绑）。

- [ ] **Step 3: 编译 + Play 验证预览（Main 场景）**

Run: `refresh_unity` (compile=request) → `manage_scene` (load Main) → `manage_editor` (play) → 2s → `read_console` (error) → stop
Expected: 0 红色。开背包（B）预览相机绑定 Main 的 Player（逻辑层验证：`execute_code` 读 `_playerModel != null`，见下）。

验证代码（execute_code, action=execute）：
```csharp
var p = UnityEngine.GameObject.Find("InventoryPanel");
var ip = p.GetComponent<RPG.UI.InventoryPanelPanel();
// 反射读 _playerModel 私有字段
var f = typeof(RPG.UI.InventoryPanel).GetField("_playerModel", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
var t = f.GetValue(ip);
UnityEngine.Debug.Log("[VERIFY] _playerModel=" + (t==null?"null":((UnityEngine.Transform)t).gameObject.name));
return null;
```
Expected: `_playerModel=Player`（非 null）。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/InventoryPanel.cs
git commit -m "refactor(ui): InventoryPanel preview lazy rebind for cross-scene player

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 4: UIManager 单例守卫 + SceneLoader CloseAllPanels

**Files:**
- Modify: `Assets/RPG/Scripts/UI/UIManager.cs`
- Modify: `Assets/RPG/Scripts/Core/SceneLoader.cs`

**Interfaces:**
- Produces: `UIManager.Awake` 守卫（防重复 UIManager 组件覆盖 Instance）。`SceneLoader.LoadRoutine` 开头排空面板栈。

- [ ] **Step 1: UIManager 加守卫**

```csharp
void Awake()
{
    if (Instance != null) { Destroy(this); return; }   // 防重复：仅保留首个（持久实例）
    Instance = this;
}
```

注意 `Destroy(this)` 仅销毁组件，不销毁 GameObject（避免误伤同 GO 上的其它组件）。持久预制体是唯一 UIManager 宿主，此守卫为双保险。

- [ ] **Step 2: SceneLoader.LoadRoutine 开头 CloseAllPanels**

```csharp
IEnumerator LoadRoutine(string scene, string spawnPoint)
{
    if (UIManager.Instance != null) UIManager.Instance.CloseAllPanels();   // 新增：排空残留面板+UI上下文
    if (InputRouter.Instance != null)
        InputRouter.Instance.PushContext(InputContext.Loading);
    // ... 既有逻辑不变
```

`UIManager` 命名空间 `RPG.UI`；`SceneLoader` 在 `RPG.Core`。Core 不引用 RPG.UI → 用反射调，或保留既有 `CloseAllPanels` 通过 `UIManager.Instance`？Core 不能直接引用 RPG.UI 类型。用反射：

```csharp
// 在 LoadRoutine 开头
var uiMgrType = System.Type.GetType("RPG.UI.UIManager, RPG.UI");
if (uiMgrType != null)
{
    var instProp = uiMgrType.GetProperty("Instance", System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
    var ui = instProp?.GetValue(null);
    uiMgrType.GetMethod("CloseAllPanels")?.Invoke(ui, null);
}
```

（与既有 SceneLoader 反射桥接 SaveApplierBridge/FindLoadingPanel 风格一致。）

- [ ] **Step 3: 编译 + Play 验证跨场景面板排空**

Run: `refresh_unity` (compile=request) → `read_console` (error)
Expected: 0 红色。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/UIManager.cs Assets/RPG/Scripts/Core/SceneLoader.cs
git commit -m "refactor(core): UIManager guard + SceneLoader CloseAllPanels before load

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 5: Bootstrap 实例化 UISystem 预制体

**Files:**
- Modify: `Assets/RPG/Scripts/Core/Bootstrap.cs`

**Interfaces:**
- Produces: Bootstrap 创建持久 `UISystem` GameObject（DontDestroyOnLoad）。依赖 `Assets/Resources/UISystem.prefab` 存在（Task 6 创建；本任务先写代码，Task 6 后联调）。

- [ ] **Step 1: 修改 Bootstrap.Init 加 UI 预制体加载**

在 `if (GameState.Instance == null)` 块末尾、反射 SaveApplier 之后加：

```csharp
// 持久 UI 预制体（RPG.Core 不引用 RPG.UI；经 Resources.Load<GameObject> + GUID 运行时解析）
var uiPrefab = UnityEngine.Resources.Load<GameObject>("UISystem");
if (uiPrefab != null)
{
    var ui = UnityEngine.Object.Instantiate(uiPrefab);
    ui.name = "UISystem";
    UnityEngine.Object.DontDestroyOnLoad(ui);
}
else
{
    Debug.LogWarning("[Bootstrap] Resources/UISystem 预制体缺失，UI 不可用。");
}
```

- [ ] **Step 2: 编译（预制体尚不存在，运行会警告）**

Run: `refresh_unity` (compile=request) → `read_console` (error)
Expected: 0 红色（编译错误）。运行期警告在 Task 6 预制体创建后消失。

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Core/Bootstrap.cs
git commit -m "feat(core): Bootstrap instantiates persistent UISystem prefab

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 6: 组装 UISystem.prefab（从 Main 场景剪切）

**Files:**
- Create: `Assets/Resources/UISystem.prefab`

**Interfaces:**
- Produces: 持久 UI 预制体，根 `UISystem`，含 UIManager+Canvas+EventSystem+InventoryModel+HUD+InventoryPanel+EquipmentPanel+PauseMenuPanel+PauseMenuTrigger+DialoguePanel+Tooltip+DragGhost+LoadingPanel+SaveSlotPanel+ConfirmDialog。

- [ ] **Step 1: 创建 Resources 目录与空预制体根**

Run (MCP `manage_gameobject` 或 `execute_code`): 在 Main 场景创建临时空 GameObject `__UISystemRoot`，挂 Canvas(ScreenSpaceOverlay+CanvasScaler 1920×1080+GraphicRaycaster)。把 Main 场景现有 Canvas 的组件配置复制过去（ScreenSpaceOverlay/ScaleWithScreenSize/1920×1080/match 0）。

- [ ] **Step 2: 把 Main 的 UI 对象 reparent 到 __UISystemRoot**

把以下 Main 场景对象（及其全部子物体）设为 `__UISystemRoot` 子物体：
- `UIManager`（GameObject 206054005，含 InventoryModel + UIManager 组件 + StartingItems + AllItemDefs 数组）
- `Tooltip`
- `PauseMenuPanel`（含 PauseMenuTrigger 若挂在同 GO；否则单独迁 PauseMenuTrigger）
- `InventoryPanel`
- `HUD`
- `EquipmentPanel`
- `DragGhost`
- `DialoguePanel`
- `SaveSlotPanel`（含其 ConfirmDialog 子物体 + Slots + StatusText 等）
- `LoadingPanel`
- `EventSystem`

保留所有内部序列化引用（面板间、PauseMenuTrigger→PausePanel、PauseMenuPanel.SaveSlots→SaveSlotPanel、SaveSlotPanel.ConfirmDialog 等）。

- [ ] **Step 3: 保存为预制体到 Resources**

Run (MCP `manage_prefabs` action=create_from_gameobject, target="__UISystemRoot", prefab_path="Assets/Resources/UISystem.prefab")
确认预制体生成。

- [ ] **Step 4: 从 Main 场景删除已迁对象**

删除 Main 场景中的 `Canvas`、`EventSystem` 及其下已迁子物体（它们现在挂在预制体根下，原场景对象删除）。
Run: `manage_scene` (save Main)

- [ ] **Step 5: 验证预制体完整（execute_code 反射检查）**

```csharp
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Resources/UISystem.prefab");
var names = new System.Collections.Generic.List<string>();
foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
    names.Add(t.gameObject.name);
UnityEngine.Debug.Log("[VERIFY] UISystem prefab children: " + string.Join(", ", names));
// 检查关键组件
bool hasUI = prefab.GetComponentInChildren<RPG.UI.UIManager>() != null;
bool hasInv = prefab.GetComponentInChildren<RPG.UI.InventoryModel>() != null;
bool hasES = prefab.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>() != null;
UnityEngine.Debug.Log("[VERIFY] UIManager=" + hasUI + " InventoryModel=" + hasInv + " EventSystem=" + hasES);
return null;
```
Expected: children 含 UIManager/Tooltip/PauseMenuPanel/InventoryPanel/HUD/EquipmentPanel/DragGhost/DialoguePanel/SaveSlotPanel/LoadingPanel/EventSystem；三个 bool 皆 true。

- [ ] **Step 6: Play 联调（Bootstrap 加载预制体）**

Run: `manage_editor` (play) → 3s → `read_console` (error) → stop
Expected: 0 红色；场景中 Bootstrap 创建 `UISystem` DontDestroyOnLoad 实例（`execute_code` 查 `UnityEngine.Object.FindObjectOfType<RPG.UI.UIManager>() != null` 且其 transform.parent 名为 "UISystem"）。

- [ ] **Step 7: 提交**

```bash
git add Assets/Resources/UISystem.prefab Assets/Resources/UISystem.prefab.meta Assets/RPG/Scenes/Main.unity
git commit -m "feat(ui): assemble persistent UISystem prefab from Main scene

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 7: 清理 Forest 场景

**Files:**
- Modify: `Assets/RPG/Scenes/Forest.unity`

**Interfaces:** 无新接口。Forest 依赖持久 UISystem（Bootstrap 创建）提供 Canvas/EventSystem/LoadingPanel。

- [ ] **Step 1: 加载 Forest**

Run: `manage_scene` (load Forest)

- [ ] **Step 2: 删除 Canvas 与 EventSystem**

Forest 当前 `Canvas`（fileID 1245419222，仅含 LoadingPanel 子物体）与 `EventSystem`（1069）删除。LoadingPanel 已在持久预制体。
Run: `manage_scene` (save Forest)

- [ ] **Step 3: Play 验证 Forest 有持久 UI**

Run: `manage_editor` (play) → 3s → `execute_code`：
```csharp
var ui = UnityEngine.Object.FindObjectOfType<RPG.UI.UIManager>();
var es = UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
UnityEngine.Debug.Log("[VERIFY] Forest UIManager=" + (ui!=null) + " EventSystem=" + (es!=null));
return null;
```
→ `read_console` (error) → stop
Expected: UIManager=true（来自持久 UISystem，DontDestroyOnLoad）；EventSystem=true；0 红色。
验收关键：Forest 中按 B/Esc（逻辑层 InputRouter.InventoryPressed/EscapePressed 为 true，面板 Instance 存在）→ 可用。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scenes/Forest.unity
git commit -m "refactor(scene): Forest drops local Canvas/EventSystem (persistent UISystem)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 8: 清理 MainMenu 场景

**Files:**
- Modify: `Assets/RPG/Scenes/MainMenu.unity`

**Interfaces:** 无新接口。MainMenu 保留 Canvas+MainMenuPanel+Main Camera，引用持久 SaveSlotPanel.Instance。

- [ ] **Step 1: 加载 MainMenu**

Run: `manage_scene` (load MainMenu)

- [ ] **Step 2: 删除 UIManager、EventSystem、SaveSlotPanel、ConfirmDialog**

删除 MainMenu 的：
- `UIManager`（GameObject 1973867929）
- `EventSystem`（2274）
- `SaveSlotPanel`（1400）及其子结构
- `ConfirmDialog`（1217，若它是 SaveSlotPanel 之外独立 GO）

保留 `Canvas`（1297）+ `MainMenuPanel`（1019）+ `Main Camera`（2022）。
注意：MainMenuPanel 上的 `SaveSlots` 字段在 Task 2 已删，无 missing 引用。

- [ ] **Step 3: 保存 + Play 验证**

Run: `manage_scene` (save MainMenu) → `manage_editor` (play) → 3s → `read_console` (error) → stop
Expected: 0 红色。Bootstrap 创建持久 UISystem（含 SaveSlotPanel.Instance + UIManager.Instance + EventSystem）。MainMenu 的 Canvas+MainMenuPanel 渲染标题。"继续游戏"→ `SaveSlotPanel.Instance`（持久）打开槽位面板。
验证（execute_code）：
```csharp
var ssp = RPG.UI.SaveSlotPanel.Instance;
var ui = RPG.UI.UIManager.Instance;
UnityEngine.Debug.Log("[VERIFY] MainMenu SaveSlotPanel.Instance=" + (ssp!=null) + " UIManager.Instance=" + (ui!=null));
return null;
```
Expected: 两者非 null（来自持久 UISystem）。

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scenes/MainMenu.unity
git commit -m "refactor(scene): MainMenu drops UIManager/EventSystem/SaveSlot (persistent)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 9: 跨场景验收（Play 端到端）

**Files:** 无（验收任务）

- [ ] **Step 1: Main 场景完整 Play 验证**

Run: `manage_scene` (load Main) → `manage_editor` (play) → 验证：
1. `execute_code`: `UIManager.Instance != null && InventoryModel.Instance != null && EventSystem present` → true
2. B/C/Esc/F（近宝箱）逻辑层可用（InputRouter flags + Instance 非 null）
3. `read_console` (error) → 0 红色
→ stop

- [ ] **Step 2: 跨场景保留（Main→Forest）**

Play Main → `execute_code` 给背包加一个物品（`RPG.UI.InventoryModel.Instance.Add(RPG.UI.InventoryModel.Instance.AllItemDefs[0])`）→ 记录 Items.Count → 通过 Teleporter 或 `execute_code` 调 `RPG.Core.SceneLoader.Instance.LoadScene("Forest")` → 等 Forest 加载 → `execute_code` 读 `InventoryModel.Instance.Items.Count`。
Expected: 跨场景后 Items.Count 不变（持久层保留）。
→ `read_console` (error) → 0 红色 → stop

- [ ] **Step 3: 跨场景面板无残留**

Play Main → `execute_code` 打开背包（`UIManager.Instance.OpenPanel(FindObjectOfType<InventoryPanel>())`）→ 触发 LoadScene Forest → 到 Forest 后 `execute_code` 读 `UIManager.Instance.HasOpenPanel`。
Expected: false（CloseAllPanels 已排空）。

- [ ] **Step 4: 预览相机跨场景重绑**

Play Main → 开背包（B）→ `execute_code` 读 `_playerModel`（反射，见 Task 3 Step 3）非 null → 传送 Forest → 再读 `_playerModel`。
Expected: 跨场景后非 null（重绑到 Forest Player）；0 NRE。

- [ ] **Step 5: MainMenu→继续游戏 回归**

Play MainMenu → 模拟点继续（`execute_code`: `RPG.UI.MainMenuPanel` 实例 OnContinue，或 `SaveSlotPanel.Instance` + `SceneLoader.LoadFromSlot`）→ 加载 Main → `execute_code` 验位置/HP/背包由 SaveApplier 恢复（逻辑层）。
Expected: 0 红色；UI 正常。

- [ ] **Step 6: EventSystem 唯一性**

每个场景 Play 时 `execute_code`：
```csharp
var all = UnityEngine.Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>();
UnityEngine.Debug.Log("[VERIFY] EventSystem count=" + all.Length);
return null;
```
Expected: count=1（仅持久层那个）。

- [ ] **Step 7: 提交验收记录**

```bash
git add --all
git commit -m "test(verify): persistent UI cross-scene acceptance (Main/Forest/MainMenu)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```
（若无文件变更，跳过提交，仅记录验收通过。）

---

## Self-Review

**1. Spec coverage:**
- 4.1 Bootstrap 实例化 → Task 5 ✓
- 4.2 InventoryModel 单例 → Task 1 ✓
- 4.3 预览懒重绑 → Task 3 ✓
- 4.4 EventSystem 唯一 → Task 6(预制体含)+7/8(场景删)+9Step6(验) ✓
- 4.5 CloseAllPanels → Task 4 ✓
- 4.6 PauseMenuTrigger 归属预制体 → Task 6 Step2 迁入 ✓
- 4.7 其它面板迁移 → Task 6 ✓
- 5.1 预制体组装 → Task 6 ✓
- 5.2 Main 清理 → Task 6 Step4 ✓
- 5.3 Forest 清理 → Task 7 ✓
- 5.4 MainMenu 清理 → Task 8 ✓
- 6 验收 8 条 → Task 9 ✓

**2. Placeholder scan:** 无 TBD/TODO；每个步骤含具体代码或具体 MCP 操作。Task 6 Step1/2 的 reparent 用 `manage_gameobject`/`execute_code`（具体对象 fileID 已标注）。

**3. Type consistency:**
- `InventoryModel.Instance`（Task 1）— 后续 Task 9 Step2 用 `RPG.UI.InventoryModel.Instance` ✓
- `SaveSlotPanel.Instance`（Task 2）— Task 8 Step3 用 `RPG.UI.SaveSlotPanel.Instance` ✓；MainMenuPanel.OnContinue（Task 2）用 `SaveSlotPanel.Instance` ✓
- `TryBindPreview`（Task 3）— LateUpdate 调 `_playerModel == null` 重绑 ✓
- `UIManager.Instance`（Task 4 守卫）— Bootstrap 间接经预制体实例化 ✓
- `SceneLoader.LoadRoutine` 反射调 `CloseAllPanels`（Task 4）— 与既有反射桥接风格一致 ✓

**4. 顺序依赖:** Task 1-5 是脚本改动（独立可编译）；Task 6 依赖 Task 5（Bootstrap 已能加载）+ Task 1-4（单例/懒绑已就位）；Task 7/8 依赖 Task 6（预制体存在）；Task 9 依赖全部。顺序合理。

无遗漏。计划完整。

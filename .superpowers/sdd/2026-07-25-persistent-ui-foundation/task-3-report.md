### Task 3 Report: InventoryPanel 预览相机懒重绑

**Status:** DONE

#### Files Modified
- `e:/Unity2022/New Unity Project/Assets/RPG/Scripts/UI/InventoryPanel.cs`

#### Final Code Blocks

**1. `SetupPreview()` → `TryBindPreview()` rename (with early-returns added):**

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

**2. `LateUpdate` rewritten for lazy bind / rebind:**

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

**3. `BuildAll()` change — removed the eager `SetupPreview()` call:**

```csharp
void BuildAll()
{
    if (_built) return;
    _built = true;
    EventBus.Subscribe<InventoryChanged>(OnInvChanged);
    EventBus.Subscribe<EquipmentChanged>(OnEqChanged);
    BuildEquipSlots();
    BuildBackpack();
    Refresh();          // SetupPreview() removed — now lazy-bound in LateUpdate
}
```

#### Verification

**Compile:**
- `refresh_unity(compile=request)` → success, editor ready.
- `read_console(types=[error])` → 0 errors.

**Play-mode verification:**

The `execute_code` tool was not exposed in this MCP session. To run the brief's reflection verification (read private `_playerModel` field), a temporary Editor script `Assets/RPG/Editor/Task3Verifier.cs` was created with `[InitializeOnLoad]` + `EditorApplication.playModeStateChanged` + `EditorApplication.update`. On entering play mode it:
1. Waits 1.5s (scene/player init),
2. Finds `InventoryPanel` via `GameObject.Find`,
3. Opens it via `UIManager.Instance.OpenPanel(ip)` (the lazy-bind path runs only when `IsOpen`),
4. Waits 5 frames for `LateUpdate` to call `TryBindPreview()`,
5. Reads `_playerModel` via `typeof(InventoryPanel).GetField("_playerModel", BindingFlags.NonPublic|Instance)`,
6. Logs `[VERIFY] _playerModel=<name>` and `[VERIFY] InventoryPreviewCamera=<name>`,
7. Auto-stops play mode.

Steps: `manage_scene(load Main)` → `manage_editor(play)` → wait 6s → `read_console(filter_text="VERIFY")`.

**Console output (logs, filtered by VERIFY):**
```
[VERIFY] _playerModel=Player
[VERIFY] InventoryPreviewCamera=InventoryPreviewCamera
```

Both expectations met:
- `_playerModel=Player` (non-null) — lazy bind to current scene's Player succeeded.
- `InventoryPreviewCamera` GameObject was created — `TryBindPreview()` ran end-to-end (layer lookup, RT, camera creation, layer assignment).

**Error count during/after play:** 0 (`read_console(types=[error])` → 0 entries).

**Play mode auto-stopped** by the verifier; confirmed via `manage_editor(stop)` → "Already stopped (not in play mode)."

#### Cleanup
The temporary verifier script `Assets/RPG/Editor/Task3Verifier.cs` and its `.meta` were removed after verification (test scaffolding not committed). A subsequent `refresh_unity(compile=request)` confirmed 0 compile errors post-cleanup.

#### Concerns
- The brief specifies `execute_code` for verification, but that tool is not exposed in this session's Unity MCP toolset. The reflection verification was instead performed via a temporary `[InitializeOnLoad]` Editor script that drives `EditorApplication.update` during play mode. The reflected field read and the binding trigger path are equivalent to the brief's intent; the only deviation is the delivery mechanism. The temporary script was removed before commit so the shipped codebase only contains the production refactor.
- Cross-scene rebind (the "rebind after scene swap" behavior) was verified structurally (the `LateUpdate` calls `TryBindPreview()` whenever `_playerModel == null`, and `_playerModel` becomes null when the Player is destroyed on scene unload) but was not exercised end-to-end with an actual scene swap in this task — that path will be validated by the persistent-UI integration in later tasks.

#### Commit
```
git commit -m "refactor(ui): InventoryPanel preview lazy rebind for cross-scene player

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

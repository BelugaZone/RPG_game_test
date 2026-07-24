# Task 12 Step 1 报告：主菜单 + 技术债清理

**状态**: complete

**测试摘要**: 编译 0 Error；Play MainMenu 3s 0 Error / 0 Warning；Play Main 3s 0 Error（仅 6 条 TMP 字体 fallback warning，既有，非本任务）；Build Settings 落盘核验通过（MainMenu 0 / Main 1 / Forest 2）。

**面板层级结构（MainMenu.unity）**:
```
Main Camera (Camera + AudioListener, z=-10, MainCamera tag)
EventSystem (EventSystem + StandaloneInputModule)
Canvas (Overlay, CanvasScaler 1920x1080 scale-with-screen, GraphicRaycaster)
└── MainMenuPanel (Transform + CanvasGroup + MainMenuPanel)
    ├── Title (RectTransform, TMP "RPG" 72pt, 居中, y=260)
    ├── NewGameButton (RectTransform 420x72 @y=80, Image+Button → OnNewGame)
    │   └── Text (TMP "New Game" 30pt)
    ├── ContinueButton (RectTransform 420x72 @y=-20, Image+Button → OnContinue; MainMenuPanel.ContinueButton 引用已接)
    │   └── Text (TMP "Continue" 30pt)
    └── QuitButton (RectTransform 420x72 @y=-120, Image+Button → OnQuit)
        └── Text (TMP "Quit" 30pt)
```
按钮 OnClick 全部持久化接线（m_Calls 非空）；MainMenuPanel.Start 里 Show() 淡入 0.2s，无存档时 ContinueButton.interactable=false。

**变更文件**:
- 新建 `Assets/RPG/Scripts/UI/MainMenuPanel.cs`（RPG.UI 程序集；OnNewGame 清档 + PendingLoadSave=false；OnContinue Load() 成功后 PendingLoadSave=true 再 LoadScene(d.scene)）
- 新建 `Assets/RPG/Scenes/MainMenu.unity`
- 修改 `Assets/RPG/Scripts/UI/InventoryPanel.cs` `EquipmentPanel.cs` `DialoguePanel.cs`：Update 首行 InputRouter.Instance null 防护
- 修改 `Assets/RPG/Scripts/Interaction/InteractionDetector.cs`：同上
- 修改 `Assets/RPG/Scripts/Player/MeleeAttack.cs`：同上
- 修改 `Assets/RPG/Scripts/Core/Bootstrap.cs`：Type.GetType 为 null 时 Debug.LogWarning
- 修改 `Assets/RPG/Scripts/Core/SaveSystem.cs`：OnApplicationQuit 内直接反射调 SaveApplier.CaptureForQuit()，消除事件顺序依赖；Type.GetType 为 null 时 LogWarning
- 修改 `Assets/RPG/Scripts/Player/SaveApplier.cs`：抽出 CaptureForQuit() 公开方法；自身 OnApplicationQuit 留空注释（单一入口在 SaveSystem）
- 修改 `Assets/RPG/Scripts/Core/SceneLoader.cs`：SaveApplierBridge 反射失败时 LogWarning
- 修改 `ProjectSettings/EditorBuildSettings.asset`：MainMenu 0 / Main 1 / Forest 2

**Concerns**:
1. **按钮点击与场景流转属运行期人工回归项**——onClick 持久化接线 YAML 结构正确（m_Calls 非空、target/method 正确），但点击进入 Main / 继续游戏恢复 / 退出需人工在 Play 中点验；本次自动化仅验证场景加载后 0 Error。
2. **"5 条 referenced script (Unknown) is missing" 未在当前工程复现**——对 Main/Forest 场景与全部 prefab 的 m_Script GUID 与 Assets+Library/PackageCache 全量 GUID 比对，无一缺失；Console 无 missing script 条目。推测 ledger 记录时（Task 10 之前）存在的旧组件已在后续任务中被场景重存冲掉。已如实标注，未做无效删除。
3. **TMP 默认字体无中文字形**（HUD "旅行者" 显示方框）为既有内容缺陷，与本任务无关，保留至终审统一处理。
4. **OnApplicationQuit 竞态修复引入新约束**：SaveApplier 自身 OnApplicationQuit 已留空，完全由 SaveSystem 驱动；若未来有人给 SaveApplier 另加退出逻辑，需注意单一入口原则。
5. **MainMenu 场景相机无 URP 附加数据**（UniversalAdditionalCameraData）：Overlay Canvas + 纯色背景不需要后处理，Main/Forest 场景的相机有完整 URP 数据，功能不受影响；若后续主菜单要加 3D 背景或后处理需补挂。

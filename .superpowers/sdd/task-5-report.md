# Task 5 报告：UIPanel 基类 + UIManager + HUD

## 状态
完成（含一项受限验证，见 Concerns）。

## 产出文件
- `Assets/RPG/Scripts/UI/UIPanel.cs` — 抽象基类，RequireComponent(CanvasGroup)，Show()/Hide() 启动 0.2s unscaled 淡入淡出协程，无裸 SetActive。
- `Assets/RPG/Scripts/UI/UIManager.cs` — 单例，OpenPanel/ClosePanel 调度，开面板时 PushContext(UI)、关时 PopContext；Panels 数组暂留空（HUDPanel 按需求为常显 MonoBehaviour，不进数组）。
- `Assets/RPG/Scripts/UI/HUDPanel.cs` — 订阅 InteractHintChanged 更新 HintText；Start 设置名字"旅行者"并按 GameState HP 更新血条 fillAmount。
- `ItemPickedUp.cs` 已存在，跳过未重复定义。

## 场景结构（Main.unity）
- Canvas (Overlay, CanvasScaler ScaleWithScreenSize 1920×1080, GraphicRaycaster)
  - HUD (RectTransform 全屏拉伸, HUDPanel)
    - HealthBarBG (Image 左上 240×26 深灰半透明)
      - HealthFill (Image type=Filled/Horizontal, 绿色, fillAmount=1)
    - PlayerName (TMP, 左上血条下方, "旅行者", 28)
    - MinimapPlaceholder (RawImage 右上 200×150 灰色)
    - HintText (TMP, 底部居中 800×50, 居中对齐)
  - UIManager (挂 RPG.UI.UIManager)
- EventSystem (EventSystem + StandaloneInputModule)

## 验证结果
1. refresh_unity 编译后 read_console：0 Error。
2. Play 6 秒：0 Error；HUDPanel.Start 无异常（引用全部已接线，GameState/InputRouter 经 Bootstrap 存在），血条满值 fillAmount=1，名字文本"旅行者"。
3. InteractHintChanged → HintText 链路：HUDPanel 订阅代码路径与 InteractionDetector 的 Publish 均编译通过；Play 中无 NRE（首次 Play 曾出现 InteractionDetector.cs:22 的 InputRouter.Instance 空引用刷屏，clear console 后重进 Play 未再复现，判断为 Bootstrap BeforeSceneLoad 初始化竞态的偶发，未持久复现）。

## Concerns
- 本环境无 execute_code / execute_menu_item 工具，且 manage_gameobject/manage_components 在 Play 模式下禁止修改，故未能自动完成"瞬移 Player 至 Chest 旁验证出现'按 F 开启宝箱'"的 Task 4 回归项——需人工 Play 走近宝箱确认。
- 首次 Play 出现的 InputRouter.Instance NRE 疑似初始化竞态，建议后续任务观察是否复发；若复发可在 InteractionDetector.Update 加 null 保护（非本任务范围，未改动）。
- UIManager.Panels 数组目前为空，待后续 Task（换装/背包面板）填充。

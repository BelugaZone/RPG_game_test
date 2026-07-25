using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using TMPro;
using RPG.UI;
using RPG.Interaction;

/// <summary>
/// 一次性场景搭建脚本（Task 9）：在 Main 场景构建 PauseMenuPanel / SaveSlotPanel / SavePoint 方块 / PauseMenuTrigger，
/// 并绑好按钮 OnClick。菜单 Retafter 确认无误后可删除本脚本。
/// 幂等：先删除已存在的同名物体再重建。
/// </summary>
public static class SaveSystemSceneWiring
{
    [MenuItem("RPG/Build Save Scene Wiring (Main)")]
    public static void Build()
    {
        // 找主 UI Canvas：根级、active、ScreenSpaceOverlay（避免误中 EnemyHealthBar 等同名子 Canvas）。
        Canvas canvas = null;
        foreach (var c in Object.FindObjectsOfType<Canvas>())
        {
            if (c.transform.parent == null && c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                canvas = c;
                break;
            }
        }
        if (canvas == null) { Debug.LogError("[Wiring] 未找到根级 ScreenSpaceOverlay Canvas"); return; }
        var canvasTr = canvas.transform;

        // ---- 清理旧物（含 inactive 残留，例如误挂在 EnemyHealthBar Canvas 下的同名面板）----
        foreach (var n in new[] { "PauseMenuPanel", "SaveSlotPanel", "SavePoint" })
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == n && go.scene.IsValid()) Object.DestroyImmediate(go);
            }
        }

        var dim = new Color(0, 0, 0, 0.6f);
        var panelBg = new Color(0.15f, 0.16f, 0.2f, 0.95f);
        var btnColor = new Color(0.25f, 0.27f, 0.34f, 1f);

        // ---- PauseMenuPanel ----
        var pmGo = new GameObject("PauseMenuPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(PauseMenuPanel));
        pmGo.transform.SetParent(canvasTr, false);
        StretchFull((RectTransform)pmGo.transform);
        var pmBg = FullScreen("BG", pmGo.transform);
        pmBg.GetComponent<Image>().color = dim;
        MakeText("Title", pmGo.transform, new Vector2(0, 160), new Vector2(400, 60), "暂停", 42);
        var btnContinue = MakeButton("BtnContinue", "继续游戏", pmGo.transform, new Vector2(0, 80), new Vector2(260, 54), btnColor);
        var btnSave = MakeButton("BtnSave", "存档", pmGo.transform, new Vector2(0, 16), new Vector2(260, 54), btnColor);
        var btnLoad = MakeButton("BtnLoad", "加载存档", pmGo.transform, new Vector2(0, -48), new Vector2(260, 54), btnColor);
        var btnReturn = MakeButton("BtnReturn", "返回主菜单", pmGo.transform, new Vector2(0, -112), new Vector2(260, 54), btnColor);
        var pm = pmGo.GetComponent<PauseMenuPanel>();
        HideCg(pmGo.GetComponent<CanvasGroup>());

        // ---- SaveSlotPanel ----
        var sspGo = new GameObject("SaveSlotPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(SaveSlotPanel));
        sspGo.transform.SetParent(canvasTr, false);
        StretchFull((RectTransform)sspGo.transform);
        var sspBg = FullScreen("BG", sspGo.transform);
        sspBg.GetComponent<Image>().color = dim;
        MakeText("Title", sspGo.transform, new Vector2(0, 200), new Vector2(400, 60), "存档", 42);

        var slotButtons = new Button[3];
        var slotLabels = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            var b = MakeButton("Slot_" + (i + 1), "", sspGo.transform, new Vector2(0, 110 - i * 90), new Vector2(420, 78), btnColor);
            slotButtons[i] = b;
            slotLabels[i] = b.GetComponentInChildren<TMP_Text>();
            slotLabels[i].fontSize = 22;
            slotLabels[i].alignment = TextAlignmentOptions.Left;
        }

        var cdGo = new GameObject("ConfirmDialog", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cdGo.transform.SetParent(sspGo.transform, false);
        var cdRt = (RectTransform)cdGo.transform;
        cdRt.anchorMin = new Vector2(0.5f, 0.5f); cdRt.anchorMax = new Vector2(0.5f, 0.5f);
        cdRt.pivot = new Vector2(0.5f, 0.5f); cdRt.anchoredPosition = Vector2.zero; cdRt.sizeDelta = new Vector2(420, 220);
        cdGo.GetComponent<Image>().color = panelBg;
        var cdText = MakeText("ConfirmText", cdGo.transform, new Vector2(0, 50), new Vector2(380, 50), "覆盖此存档？", 30);
        var cdYes = MakeButton("BtnYes", "确认", cdGo.transform, new Vector2(-90, -40), new Vector2(140, 50), btnColor);
        var cdNo = MakeButton("BtnNo", "取消", cdGo.transform, new Vector2(90, -40), new Vector2(140, 50), btnColor);
        cdGo.SetActive(false);

        var statusText = MakeText("StatusText", sspGo.transform, new Vector2(0, -190), new Vector2(400, 40), "", 26);
        var ssp = sspGo.GetComponent<SaveSlotPanel>();
        HideCg(sspGo.GetComponent<CanvasGroup>());

        // ---- SaveSlotPanel 字段 ----
        var so = new SerializedObject(ssp);
        var slotsProp = so.FindProperty("Slots");
        slotsProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            var e = slotsProp.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("Button").objectReferenceValue = slotButtons[i];
            e.FindPropertyRelative("Label").objectReferenceValue = slotLabels[i];
        }
        so.FindProperty("ConfirmDialog").objectReferenceValue = cdGo;
        so.FindProperty("ConfirmText").objectReferenceValue = cdText;
        so.FindProperty("ConfirmYes").objectReferenceValue = cdYes;
        so.FindProperty("ConfirmNo").objectReferenceValue = cdNo;
        so.FindProperty("StatusText").objectReferenceValue = statusText;
        so.ApplyModifiedProperties();

        // ---- PauseMenuPanel.SaveSlots ----
        var so2 = new SerializedObject(pm);
        so2.FindProperty("SaveSlots").objectReferenceValue = ssp;
        so2.ApplyModifiedProperties();

        // ---- OnClick 无参 ----
        UnityEventTools.AddPersistentListener(btnContinue.onClick, pm.OnContinue);
        UnityEventTools.AddPersistentListener(btnSave.onClick, pm.OnSave);
        UnityEventTools.AddPersistentListener(btnLoad.onClick, pm.OnLoad);
        UnityEventTools.AddPersistentListener(btnReturn.onClick, pm.OnReturnToMenu);
        UnityEventTools.AddPersistentListener(cdYes.onClick, ssp.OnConfirmYes);
        UnityEventTools.AddPersistentListener(cdNo.onClick, ssp.OnConfirmNo);

        // ---- OnSlotClicked(int) 带参持久监听 ----
        AddIntCall(slotButtons[0], ssp, "OnSlotClicked", 1);
        AddIntCall(slotButtons[1], ssp, "OnSlotClicked", 2);
        AddIntCall(slotButtons[2], ssp, "OnSlotClicked", 3);

        // ---- SavePoint 方块 ----
        var cubeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeGo.name = "SavePoint";
        cubeGo.transform.position = new Vector3(3f, 0.5f, 2f);
        cubeGo.tag = "Interactable";
        cubeGo.GetComponent<BoxCollider>().isTrigger = true;
        var matPath = "Assets/RPG/Materials/SavePointMat.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
        mat.color = new Color(1f, 0.85f, 0.2f, 1f);
        cubeGo.GetComponent<Renderer>().sharedMaterial = mat;
        cubeGo.AddComponent<SavePoint>();

        // ---- PauseMenuTrigger 挂 UIManager ----
        var umGo = GameObject.Find("UIManager");
        if (umGo == null) { Debug.LogError("[Wiring] 未找到 UIManager 物体"); return; }
        var trig = umGo.GetComponent<PauseMenuTrigger>();
        if (trig == null) trig = umGo.AddComponent<PauseMenuTrigger>();
        var so3 = new SerializedObject(trig);
        so3.FindProperty("PausePanel").objectReferenceValue = pm;
        so3.ApplyModifiedProperties();

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(umGo);
        AssetDatabase.SaveAssets();
        Debug.Log("[Wiring] 完成：PauseMenuPanel / SaveSlotPanel / SavePoint / PauseMenuTrigger 已构建并接线。");
    }

    [MenuItem("RPG/Build Save Slot Panel (MainMenu)")]
    public static void BuildMainMenu()
    {
        // 根级 Canvas（MainMenu 为 WorldSpace）
        Canvas canvas = null;
        foreach (var c in Object.FindObjectsOfType<Canvas>())
        {
            if (c.transform.parent == null && c.gameObject.scene.IsValid()) { canvas = c; break; }
        }
        if (canvas == null) { Debug.LogError("[Wiring/MM] 未找到根级 Canvas"); return; }
        var canvasTr = canvas.transform;

        // UIManager（MainMenu 场景需要，供 OnContinue 打开 SaveSlotPanel）
        var umGo = GameObject.Find("UIManager");
        if (umGo == null) { umGo = new GameObject("UIManager"); umGo.transform.SetParent(canvasTr, false); }
        if (umGo.GetComponent<UIManager>() == null) umGo.AddComponent<UIManager>();

        // 清理旧 SaveSlotPanel（含 inactive 残留）
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.name == "SaveSlotPanel" && go.scene.IsValid()) Object.DestroyImmediate(go);

        var dim = new Color(0, 0, 0, 0.6f);
        var panelBg = new Color(0.15f, 0.16f, 0.2f, 0.95f);
        var btnColor = new Color(0.25f, 0.27f, 0.34f, 1f);

        // SaveSlotPanel（结构与 Main 一致）
        var sspGo = new GameObject("SaveSlotPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(SaveSlotPanel));
        sspGo.transform.SetParent(canvasTr, false);
        StretchFull((RectTransform)sspGo.transform);
        var sspBg = FullScreen("BG", sspGo.transform);
        sspBg.GetComponent<Image>().color = dim;
        MakeText("Title", sspGo.transform, new Vector2(0, 200), new Vector2(400, 60), "存档", 42);
        var slotButtons = new Button[3];
        var slotLabels = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            var b = MakeButton("Slot_" + (i + 1), "", sspGo.transform, new Vector2(0, 110 - i * 90), new Vector2(420, 78), btnColor);
            slotButtons[i] = b;
            slotLabels[i] = b.GetComponentInChildren<TMP_Text>();
            slotLabels[i].fontSize = 22;
            slotLabels[i].alignment = TextAlignmentOptions.Left;
        }
        var cdGo = new GameObject("ConfirmDialog", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cdGo.transform.SetParent(sspGo.transform, false);
        var cdRt = (RectTransform)cdGo.transform;
        cdRt.anchorMin = new Vector2(0.5f, 0.5f); cdRt.anchorMax = new Vector2(0.5f, 0.5f);
        cdRt.pivot = new Vector2(0.5f, 0.5f); cdRt.anchoredPosition = Vector2.zero; cdRt.sizeDelta = new Vector2(420, 220);
        cdGo.GetComponent<Image>().color = panelBg;
        var cdText = MakeText("ConfirmText", cdGo.transform, new Vector2(0, 50), new Vector2(380, 50), "覆盖此存档？", 30);
        var cdYes = MakeButton("BtnYes", "确认", cdGo.transform, new Vector2(-90, -40), new Vector2(140, 50), btnColor);
        var cdNo = MakeButton("BtnNo", "取消", cdGo.transform, new Vector2(90, -40), new Vector2(140, 50), btnColor);
        cdGo.SetActive(false);
        var statusText = MakeText("StatusText", sspGo.transform, new Vector2(0, -190), new Vector2(400, 40), "", 26);
        var ssp = sspGo.GetComponent<SaveSlotPanel>();
        HideCg(sspGo.GetComponent<CanvasGroup>());

        var so = new SerializedObject(ssp);
        var slotsProp = so.FindProperty("Slots");
        slotsProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            var e = slotsProp.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("Button").objectReferenceValue = slotButtons[i];
            e.FindPropertyRelative("Label").objectReferenceValue = slotLabels[i];
        }
        so.FindProperty("ConfirmDialog").objectReferenceValue = cdGo;
        so.FindProperty("ConfirmText").objectReferenceValue = cdText;
        so.FindProperty("ConfirmYes").objectReferenceValue = cdYes;
        so.FindProperty("ConfirmNo").objectReferenceValue = cdNo;
        so.FindProperty("StatusText").objectReferenceValue = statusText;
        so.ApplyModifiedProperties();
        UnityEventTools.AddPersistentListener(cdYes.onClick, ssp.OnConfirmYes);
        UnityEventTools.AddPersistentListener(cdNo.onClick, ssp.OnConfirmNo);
        AddIntCall(slotButtons[0], ssp, "OnSlotClicked", 1);
        AddIntCall(slotButtons[1], ssp, "OnSlotClicked", 2);
        AddIntCall(slotButtons[2], ssp, "OnSlotClicked", 3);

        // MainMenuPanel.SaveSlots = ssp
        var mmp = GameObject.Find("MainMenuPanel");
        if (mmp == null) { Debug.LogError("[Wiring/MM] 未找到 MainMenuPanel"); return; }
        var mmpC = mmp.GetComponent<MainMenuPanel>();
        var so2 = new SerializedObject(mmpC);
        so2.FindProperty("SaveSlots").objectReferenceValue = ssp;
        so2.ApplyModifiedProperties();

        EditorUtility.SetDirty(canvas.gameObject);
        EditorUtility.SetDirty(umGo);
        AssetDatabase.SaveAssets();
        Debug.Log("[Wiring/MM] 完成：SaveSlotPanel + UIManager 已构建，MainMenuPanel.SaveSlots 已接线。");
    }

    static void AddIntCall(Button btn, Object target, string method, int intArg)
    {
        var bso = new SerializedObject(btn);
        var calls = bso.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
        int idx = calls.arraySize;
        calls.arraySize = idx + 1;
        var c = calls.GetArrayElementAtIndex(idx);
        c.FindPropertyRelative("m_Target").objectReferenceValue = target;
        c.FindPropertyRelative("m_MethodName").stringValue = method;
        c.FindPropertyRelative("m_Mode").enumValueIndex = 3; // PersistentListenerMode.Int (EventDefined=0,Object=1,Float=2,Int=3,String=4,Bool=5)
        c.FindPropertyRelative("m_Arguments.m_IntArgument").intValue = intArg;
        c.FindPropertyRelative("m_CallState").enumValueIndex = 1; // Persisted
        bso.ApplyModifiedProperties();
    }

    static Button MakeButton(string name, string label, Transform parent, Vector2 pos, Vector2 size, Color bg)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = bg;
        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        var trt = (RectTransform)txtGo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        trt.pivot = new Vector2(0.5f, 0.5f);
        var txt = txtGo.GetComponent<TextMeshProUGUI>();
        txt.text = label; txt.alignment = TextAlignmentOptions.Center; txt.color = Color.white; txt.fontSize = 28;
        return go.GetComponent<Button>();
    }

    static RectTransform FullScreen(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    static TMP_Text MakeText(string name, Transform parent, Vector2 pos, Vector2 size, string text, int fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.fontSize = fontSize;
        return t;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void HideCg(CanvasGroup cg)
    {
        cg.alpha = 0; cg.interactable = false; cg.blocksRaycasts = false;
    }
}

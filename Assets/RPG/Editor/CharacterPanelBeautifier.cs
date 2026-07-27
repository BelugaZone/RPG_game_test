using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace RPG.Editor
{
    /// <summary>
    /// 一键美化人物面板：为预览、装备、背包三个区域添加边界框和文字标签。
    /// </summary>
    public static class CharacterPanelBeautifier
    {
        const string PrefabPath = "Assets/Resources/UISystem.prefab";

        // ── 暗黑风配色 ──────────────────────────────────────────
        static readonly Color PanelBg        = new Color(0.06f, 0.07f, 0.10f, 0.95f);
        static readonly Color BorderDefault   = new Color(0.25f, 0.30f, 0.45f, 0.85f);
        static readonly Color PreviewBorder   = new Color(0.18f, 0.25f, 0.50f, 0.90f);
        static readonly Color EquipBorder     = new Color(0.50f, 0.30f, 0.08f, 0.88f);
        static readonly Color BackpackBorder  = new Color(0.10f, 0.28f, 0.18f, 0.88f);
        static readonly Color LabelPreview    = new Color(0.20f, 0.35f, 0.65f, 0.95f);
        static readonly Color LabelEquip      = new Color(0.55f, 0.32f, 0.08f, 0.95f);
        static readonly Color LabelBackpack   = new Color(0.10f, 0.35f, 0.22f, 0.95f);
        static readonly Color GoldText        = new Color(1.00f, 0.85f, 0.40f, 1.00f);
        static readonly Color WhiteText       = new Color(0.95f, 0.95f, 0.95f, 1.00f);
        static readonly Color TitleBg         = new Color(0.08f, 0.09f, 0.14f, 0.98f);
        // ────────────────────────────────────────────────────────

        [MenuItem("RPG/UI/Beautify Character Panel")]
        public static void Run()
        {
            var prefabGO = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefabGO == null) { Debug.LogError("[Beautifier] UISystem.prefab not found at: " + PrefabPath); return; }

            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (contents == null) { Debug.LogError("[Beautifier] Failed to load prefab contents."); return; }

            try
            {
                var invPanel = FindDeep(contents.transform, "InventoryPanel");
                if (invPanel == null) { Debug.LogError("[Beautifier] InventoryPanel not found in UISystem prefab."); return; }

                var preview      = FindDeep(invPanel, "Preview");
                var equipHeader  = FindDeep(invPanel, "EquipHeader");
                var equipRoot    = FindDeep(invPanel, "EquipSlotsRoot");
                var backpackRoot = FindDeep(invPanel, "SlotGridRoot");

                // ── 0. 总标题 ────────────────────────────────
                EnsureTitle(invPanel, "角色面板", TitleBg, GoldText);

                // ── 1. 角色预览区域 ──────────────────────────
                if (preview != null)
                {
                    // 外边框
                    EnsureBorderFrame(invPanel, "Border_Preview", preview.GetComponent<RectTransform>(),
                                      padL: -0.012f, padR: 0.012f, padB: -0.012f, padT: 0.055f,
                                      color: PreviewBorder);
                    // 区域标签
                    EnsureSectionLabel(invPanel, "Label_Preview", preview.GetComponent<RectTransform>(),
                                       "🧍 角色预览", LabelPreview, WhiteText,
                                       anchorMinY: 0f, anchorMaxY: 0.06f, fromTop: true);
                }

                // ── 2. 装备槽区域 ────────────────────────────
                if (equipRoot != null)
                {
                    EnsureBorderFrame(invPanel, "Border_Equipment", equipRoot.GetComponent<RectTransform>(),
                                      padL: -0.012f, padR: 0.012f, padB: -0.015f, padT: 0.065f,
                                      color: EquipBorder);
                    EnsureSectionLabel(invPanel, "Label_Equipment", equipRoot.GetComponent<RectTransform>(),
                                       "⚔  装 备 栏", LabelEquip, GoldText,
                                       anchorMinY: 0f, anchorMaxY: 0.06f, fromTop: true);
                }

                // ── 3. 背包区域 ──────────────────────────────
                if (backpackRoot != null)
                {
                    EnsureBorderFrame(invPanel, "Border_Backpack", backpackRoot.GetComponent<RectTransform>(),
                                      padL: -0.012f, padR: 0.012f, padB: -0.012f, padT: 0.065f,
                                      color: BackpackBorder);
                    EnsureSectionLabel(invPanel, "Label_Backpack", backpackRoot.GetComponent<RectTransform>(),
                                       "🎒  背    包", LabelBackpack, WhiteText,
                                       anchorMinY: 0f, anchorMaxY: 0.065f, fromTop: true);
                }

                // ── 4. 更新 EquipHeader 样式 ─────────────────
                if (equipHeader != null)
                {
                    var tmp = equipHeader.GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.fontSize    = 15f;
                        tmp.fontStyle   = FontStyles.Bold;
                        tmp.color       = new Color(0.85f, 0.80f, 0.65f, 1f);
                        tmp.alignment   = TextAlignmentOptions.Center;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                Debug.Log("[Beautifier] ✅ Character panel beautification complete. Prefab saved.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var found = FindDeep(c, name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>在 panel 下创建/刷新带 TMP 标题的顶栏。</summary>
        static void EnsureTitle(Transform panel, string titleText, Color bgColor, Color textColor)
        {
            RemoveChild(panel, "PanelTitle");
            var go = NewRect("PanelTitle", panel);
            SetAnchors(go, 0.00f, 0.935f, 1.00f, 1.00f);
            AddImage(go, bgColor);

            // 左侧金色竖线装饰
            var accent = NewRect("AccentLine", go.transform);
            SetAnchors(accent, 0.00f, 0.10f, 0.005f, 0.90f);
            AddImage(accent, new Color(1f, 0.75f, 0.25f, 1f));

            var textGo = NewRect("Title", go.transform);
            SetAnchors(textGo, 0.01f, 0.00f, 0.99f, 1.00f);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text      = titleText;
            tmp.fontSize  = 20f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color     = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>在 panel 下为指定 RectTransform 创建/刷新一个略大的边界框背景。</summary>
        static void EnsureBorderFrame(Transform panel, string goName, RectTransform target,
                                       float padL, float padR, float padB, float padT,
                                       Color color)
        {
            if (target == null) return;
            RemoveChild(panel, goName);

            var go = NewRect(goName, panel);
            // 放到 target 的前面（同层级，渲染在下方）
            go.transform.SetSiblingIndex(target.transform.GetSiblingIndex());

            SetAnchors(go,
                target.anchorMin.x + padL,
                target.anchorMin.y + padB,
                target.anchorMax.x + padR,
                target.anchorMax.y + padT);

            var img = AddImage(go, color);
            // 带圆角sprite时可用，这里使用纯色
        }

        /// <summary>在 panel 下为指定区域的顶部创建/刷新一个文字标签条。</summary>
        static void EnsureSectionLabel(Transform panel, string goName, RectTransform target,
                                        string labelText, Color bgColor, Color textColor,
                                        float anchorMinY, float anchorMaxY, bool fromTop)
        {
            if (target == null) return;
            RemoveChild(panel, goName);

            var go = NewRect(goName, panel);

            float topY    = target.anchorMax.y;
            float labelH  = anchorMaxY - anchorMinY; // height in normalized space

            SetAnchors(go,
                target.anchorMin.x,
                fromTop ? topY - labelH : target.anchorMin.y,
                target.anchorMax.x,
                fromTop ? topY : target.anchorMin.y + labelH);

            AddImage(go, bgColor);

            var textGo = NewRect("LabelText", go.transform);
            SetAnchors(textGo, 0f, 0f, 1f, 1f);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text      = labelText;
            tmp.fontSize  = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color     = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
        }

        // ── Ultra-tiny utilities ─────────────────────────────────────────────

        static void RemoveChild(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var c = parent.GetChild(i);
                if (c.name == name) Object.DestroyImmediate(c.gameObject);
            }
        }

        static GameObject NewRect(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        static void SetAnchors(GameObject go, float xMin, float yMin, float xMax, float yMax)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin    = new Vector2(xMin, yMin);
            rt.anchorMax    = new Vector2(xMax, yMax);
            rt.offsetMin    = Vector2.zero;
            rt.offsetMax    = Vector2.zero;
            rt.pivot        = new Vector2(0.5f, 0.5f);
        }

        static Image AddImage(GameObject go, Color color)
        {
            var img   = go.AddComponent<Image>();
            img.color = color;
            return img;
        }
    }
}

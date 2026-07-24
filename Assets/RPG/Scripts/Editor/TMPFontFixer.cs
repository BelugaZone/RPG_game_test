using UnityEngine;
using UnityEditor;
using TMPro;
using System.IO;

namespace RPG.EditorTools
{
    public static class TMPFontFixer
    {
        [MenuItem("RPG/Fix TMP Chinese Font")]
        public static void FixAll()
        {
            Debug.Log("[TMPFixer] Starting Chinese font fix...");

            // 1. Find source font file (simhei.ttf preferred; single-face .ttf)
            string fontPath = "Assets/RPG/Fonts/simhei.ttf";
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (sourceFont == null)
            {
                Debug.LogError("[TMPFixer] Cannot load " + fontPath);
                return;
            }
            Debug.Log("[TMPFixer] Loaded source font: " + sourceFont.name);

            // 2. Delete existing asset if present
            string savePath = "Assets/RPG/Fonts/ChineseSDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(savePath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(savePath);
                Debug.Log("[TMPFixer] Deleted existing font asset");
            }

            // 3. Create dynamic TMP Font Asset using public API
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont, 90, 9,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                4096, 4096,
                AtlasPopulationMode.Dynamic, true);

            if (fontAsset == null)
            {
                Debug.LogError("[TMPFixer] CreateFontAsset returned null");
                return;
            }

            AssetDatabase.CreateAsset(fontAsset, savePath);
            fontAsset.atlasTexture.name = "ChineseSDF Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "ChineseSDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            AssetDatabase.ImportAsset(savePath);
            AssetDatabase.SaveAssets();
            string newGuid = AssetDatabase.AssetPathToGUID(savePath);
            Debug.Log("[TMPFixer] Created font asset at " + savePath + " guid=" + newGuid);

            // 4. Pre-bake common characters via public TryAddCharacters
            PreBakeCommonChars(fontAsset);
            AssetDatabase.SaveAssets();

            // 5. Replace old LiberationSans GUID in all scene/prefab text components
            string oldGuid = "8f586378b4e144a9851e7b34d9b748ee";

            string[] sceneTargets = new string[]
            {
                "Assets/RPG/Scenes/Main.unity",
                "Assets/RPG/Scenes/Forest.unity",
                "Assets/RPG/Scenes/MainMenu.unity",
            };
            foreach (var t in sceneTargets)
            {
                if (!File.Exists(t)) { Debug.LogWarning("[TMPFixer] Missing " + t); continue; }
                string content = File.ReadAllText(t);
                int before = CountOccurrences(content, oldGuid);
                if (before > 0)
                {
                    File.WriteAllText(t, content.Replace(oldGuid, newGuid));
                    Debug.Log($"[TMPFixer] {t}: replaced {before} font refs");
                }
            }

            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/RPG/Prefabs" });
            foreach (var pg in prefabGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(pg);
                string content = File.ReadAllText(p);
                if (content.Contains(oldGuid))
                {
                    int before = CountOccurrences(content, oldGuid);
                    File.WriteAllText(p, content.Replace(oldGuid, newGuid));
                    Debug.Log($"[TMPFixer] {p}: replaced {before} font refs");
                }
            }

            // 6. Update TMP Settings default font asset
            string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (File.Exists(settingsPath))
            {
                string content = File.ReadAllText(settingsPath);
                if (content.Contains(oldGuid))
                {
                    File.WriteAllText(settingsPath, content.Replace(oldGuid, newGuid));
                    Debug.Log("[TMPFixer] TMP Settings.asset default font replaced");
                }
            }

            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
            Debug.Log("[TMPFixer] Done.");
        }

        static void PreBakeCommonChars(TMP_FontAsset fontAsset)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                // ASCII
                for (char c = (char)32; c <= (char)126; c++) sb.Append(c);
                // CJK punctuation
                sb.Append("。，、；：？！…—·「」『』《》【】（）［］｛｝");
                // Full-width ASCII
                for (uint u = 0xFF01; u <= 0xFF5E; u++) sb.Append((char)u);
                // Common simplified Chinese (approx 3000 in 0x4E00-0x5BFF)
                for (uint u = 0x4E00; u <= 0x5BFF; u++) sb.Append((char)u);

                string text = sb.ToString();
                bool ok = fontAsset.TryAddCharacters(text, out string missing);
                Debug.Log($"[TMPFixer] Pre-bake: TryAddCharacters ok={ok}, text.length={text.Length}, missing.length={(missing != null ? missing.Length : 0)}");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[TMPFixer] Pre-bake exception (non-fatal; dynamic atlas will add at runtime): " + ex.Message);
            }
        }

        static int CountOccurrences(string haystack, string needle)
        {
            int count = 0, idx = 0;
            while ((idx = haystack.IndexOf(needle, idx, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                idx += needle.Length;
            }
            return count;
        }
    }
}

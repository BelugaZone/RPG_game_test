using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using RPG.Data;

/// <summary>
/// 一键生成所有缺失的 Barbarian EquipmentDef 资产，并将它们注册到 Main 场景中的宝箱与系统列表。
/// 菜单：RPG → Generate Missing Equipment Assets
/// </summary>
public class GenerateEquipmentAssets : MonoBehaviour
{
    [MenuItem("RPG/Generate Missing Equipment Assets")]
    static void Run()
    {
        // ──── 1. 定义所有待创建的装备 ────
        // (id, displayName, slot, meshName, isTwoHanded)
        var defs = new (string id, string name, string slot, string mesh, bool twoHanded)[]
        {
            // ── 武器 ──
            ("axe_B",     "战斧 B",   "Weapon", "BRB_weapon_axe_B",   false),
            ("axe_C",     "战斧 C",   "Weapon", "BRB_weapon_axe_C",   false),
            ("sword_B",   "长剑 B",   "Weapon", "BRB_weapon_sword_B", false),
            ("dagger",    "匕首",     "Weapon", "BRB_weapon_Dagger",  false),
            ("hammer_A",  "战锤 A",   "Weapon", "BRB_weapon_hammer_A",false),
            ("hammer_B",  "战锤 B",   "Weapon", "BRB_weapon_hammer_B",false),
            ("spear",     "长矛",     "Weapon", "BRB_weapon_spear",   true),
            ("staff_A",   "法杖 A",   "Weapon", "BRB_weapon_staff_A", true),
            ("staff_B",   "法杖 B",   "Weapon", "BRB_weapon_staff_B", true),
            ("staff_C",   "法杖 C",   "Weapon", "BRB_weapon_staff_C", true),
            // ── 盾牌 ──
            ("shield_C",  "圆盾 C",   "Shield", "BRB_Shield_C",       false),
            ("shield_D",  "圆盾 D",   "Shield", "BRB_Shield_D",       false),
            // ── 箭袋 ──
            ("quiver",    "箭袋",     "Quiver", "BRB_Xtra_quiver",    false),
            // ── 头盔 ──
            ("head_A",    "头盔 A",   "Head",   "BRB_head_A",        false),
            ("head_B",    "头盔 B",   "Head",   "BRB_head_B",        false),
            ("head_C",    "头盔 C",   "Head",   "BRB_head_C",        false),
            // ── 身体盔甲 ──
            ("body_A",    "胸甲 A",   "Body",   "BRB_body_A",        false),
            ("body_B",    "胸甲 B",   "Body",   "BRB_body_B",        false),
            ("body_C",    "胸甲 C",   "Body",   "BRB_body_C",        false),
            // ── 腿部盔甲 ──
            ("legs_A",    "腿甲 A",   "Legs",   "BRB_legs_A",        false),
            ("legs_B",    "腿甲 B",   "Legs",   "BRB_legs_B",        false),
            // ── 手套 ──
            ("gloves_A",  "手套 A",   "Gloves", "BRB_gloves_A",      false),
            ("gloves_B",  "手套 B",   "Gloves", "BRB_gloves_B",      false),
            // ── 肩甲 ──
            ("shoulder_A","肩甲 A",   "Shoulders","BRB_shoulder_A", false),
            ("shoulder_B","肩甲 B",   "Shoulders","BRB_shoulder_B", false),
            // ── 配件 ──
            ("accessory_A","配件 A",  "Accessory","BRB_accessory_A", false),
            ("accessory_B","配件 B",  "Accessory","BRB_accessory_B", false),
        };


        // ──── 2. 使用 bow_01 的图标作为占位（有图标就用，没有也无所谓）────
        Sprite fallbackIcon = null;
        var bowAsset = AssetDatabase.LoadAssetAtPath<EquipmentDef>("Assets/RPG/Data/Items/Bow_01.asset");
        if (bowAsset != null) fallbackIcon = bowAsset.Icon;

        // ──── 3. 输出目录 ────
        string outDir = "Assets/RPG/Data/Items";
        if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

        // ──── 4. 逐个创建（已存在则跳过）────
        var createdGuids = new List<string>();
        foreach (var d in defs)
        {
            string path = $"{outDir}/{d.id}.asset";
            if (File.Exists(path))
            {
                Debug.Log($"[GenEquip] 已存在，跳过: {path}");
                createdGuids.Add(AssetDatabase.AssetPathToGUID(path));
                continue;
            }
            var eq = ScriptableObject.CreateInstance<EquipmentDef>();
            eq.ItemId       = d.id;
            eq.DisplayName  = d.name;
            eq.Description  = "";
            eq.Icon         = fallbackIcon;
            eq.Slot         = d.slot;
            eq.MeshName     = d.mesh;
            eq.IsTwoHanded  = d.twoHanded;
            AssetDatabase.CreateAsset(eq, path);
            string guid = AssetDatabase.AssetPathToGUID(path);
            createdGuids.Add(guid);
            Debug.Log($"[GenEquip] 已创建: {path}  GUID={guid}");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ──── 5. 将新资产注册到 Main.unity 场景 ────
        // 使用文本替换方式注入，避免打开/保存场景带来的副作用。
        string scenePath = Path.GetFullPath("Assets/RPG/Scenes/Main.unity");
        if (!File.Exists(scenePath))
        {
            Debug.LogError("[GenEquip] 未找到 Main.unity，请检查路径！");
            return;
        }

        string sceneText = File.ReadAllText(scenePath);

        // ── 5a. 注入 AllDefs（EquipmentManager）──
        sceneText = InjectGuidList(sceneText, "  AllDefs:", createdGuids, "AllDefs");

        // ── 5b. 注入 AllItemDefs（InventoryModel）──
        sceneText = InjectGuidList(sceneText, "  AllItemDefs:", createdGuids, "AllItemDefs");

        // ── 5c. 注入宝箱 ItemIds ──
        sceneText = InjectItemIds(sceneText, defs);

        File.WriteAllText(scenePath, sceneText);
        AssetDatabase.Refresh();
        Debug.Log("[GenEquip] ✅ 完成！请重新加载 Main.unity 场景以生效（File > Open Scene 或 重启 Unity）。");
    }

    static string InjectGuidList(string sceneText, string blockHeader, List<string> guids, string label)
    {
        int idx = sceneText.IndexOf(blockHeader);
        if (idx < 0)
        {
            Debug.LogWarning($"[GenEquip] Main.unity 中未找到 {blockHeader} 块，跳过注入。");
            return sceneText;
        }
        int blockStart = idx;
        int nextBlock = sceneText.IndexOf("\n  ---", blockStart + 1);
        if (nextBlock < 0) nextBlock = sceneText.IndexOf("\n--- ", blockStart + 1);
        string block = nextBlock > 0 ? sceneText.Substring(blockStart, nextBlock - blockStart)
                                     : sceneText.Substring(blockStart);

        var missing = new List<string>();
        foreach (var guid in guids)
            if (!block.Contains(guid)) missing.Add(guid);

        if (missing.Count == 0) return sceneText;

        var sb = new System.Text.StringBuilder();
        sb.Append(block.TrimEnd());
        foreach (var guid in missing)
            sb.Append($"\n  - {{fileID: 11400000, guid: {guid}, type: 2}}");
        string newBlock = sb + "\n";
        Debug.Log($"[GenEquip] 已向 {label} 注入 {missing.Count} 个装备。");
        return sceneText.Replace(block, newBlock);
    }

    static string InjectItemIds(string sceneText, (string id, string name, string slot, string mesh, bool twoHanded)[] defs)
    {
        int idx = sceneText.IndexOf("  ItemIds:");
        if (idx < 0)
        {
            Debug.LogWarning("[GenEquip] Main.unity 中未找到 ItemIds 块，跳过注入。");
            return sceneText;
        }
        int blockStart = idx;
        int nextBlock = sceneText.IndexOf("\n  ---", blockStart + 1);
        if (nextBlock < 0) nextBlock = sceneText.IndexOf("\n--- ", blockStart + 1);
        string block = nextBlock > 0 ? sceneText.Substring(blockStart, nextBlock - blockStart)
                                     : sceneText.Substring(blockStart);

        var missing = new List<string>();
        foreach (var d in defs)
            if (!block.Contains("- " + d.id + "\n") && !block.Contains("- " + d.id + "\r"))
                missing.Add(d.id);

        if (missing.Count == 0) return sceneText;

        var sb = new System.Text.StringBuilder();
        sb.Append(block.TrimEnd());
        foreach (var id in missing)
            sb.Append($"\n  - {id}");
        string newBlock = sb + "\n";
        Debug.Log($"[GenEquip] 已向宝箱 ItemIds 注入 {missing.Count} 个物品 ID。");
        return sceneText.Replace(block, newBlock);
    }
}

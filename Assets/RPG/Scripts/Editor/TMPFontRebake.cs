using UnityEngine;
using UnityEditor;
using TMPro;

namespace RPG.EditorTools
{
    public static class TMPFontRebake
    {
        [MenuItem("RPG/Rebake TMP Chinese Font Full CJK")]
        public static void Rebake()
        {
            string savePath = "Assets/RPG/Fonts/ChineseSDF.asset";
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(savePath);
            if (fontAsset == null)
            {
                Debug.LogError("[Rebake] Cannot load font at " + savePath);
                return;
            }

            // Build extended character set
            var sb = new System.Text.StringBuilder();
            // ASCII
            for (char c = (char)32; c <= (char)126; c++) sb.Append(c);
            // CJK punctuation
            sb.Append("。，、；：？！…—·「」『』《》【】（）［］｛｝");
            // Full-width ASCII
            for (uint u = 0xFF01; u <= 0xFF5E; u++) sb.Append((char)u);
            // Game text characters (ensure 旅行者 etc.)
            string gameText = "旅行者你好世界对话面板背包换装装备武器防具药剂任务提示名称描述属性力量敏捷智力生命值魔法攻击防御速度等级经验金币物品数量确认取消关闭打开保存加载游戏设置音效音量画质分辨率全屏窗口模式确定返回主菜单继续新开始退出关于帮助操作说明按键绑定成就排行榜商店购买出售交易NPC对话选项选择接受拒绝完成进行中失败胜利通关章节场景森林村庄城镇洞穴山脉河流湖泊草原沙漠雪地夜晚白天黄昏黎明天空气氛光影特效技能法术魔法咒语卷轴法杖剑盾盔甲头盔护腿靴子手套戒指项链护符宝石材料制作合成强化升级分解修理鉴定背包栏位快捷栏技能栏装备栏属性面板角色信息状态效果增益减益中毒燃烧冰冻眩晕沉默减速加速隐身无敌复活传送坐标方向地图标记任务追踪目标指引路标箭头指示警告错误成功失败提示确认取消是否继续";
            foreach (var c in gameText) sb.Append(c);
            // Common CJK ranges - cover 0x4E00-0x9FFF in chunks (dynamic atlas pages)
            // Bake 0x4E00-0x9FFF (20992 chars) - dynamic atlas will allocate pages as needed
            for (uint u = 0x4E00; u <= 0x9FFF; u++) sb.Append((char)u);

            string text = sb.ToString();
            bool ok = fontAsset.TryAddCharacters(text, out string missing);
            Debug.Log($"[Rebake] TryAddCharacters ok={ok} text.length={text.Length} missing.length={(missing != null ? missing.Length : 0)}");
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning("[Rebake] Missing (first 80): " + missing.Substring(0, System.Math.Min(80, missing.Length)));

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Rebake] Done.");
        }
    }
}

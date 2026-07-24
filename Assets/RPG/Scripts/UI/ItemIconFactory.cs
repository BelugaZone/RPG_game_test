using System.Collections.Generic;
using UnityEngine;
using RPG.Data;

namespace RPG.UI
{
    /// <summary>
    /// 运行时按 ItemId 生成并缓存 64×64 彩色符号 Sprite。
    /// ItemDef.Icon 非空时优先返回手动图标。
    /// </summary>
    public static class ItemIconFactory
    {
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        const int Size = 64;

        public static Sprite Get(ItemDef def)
        {
            if (def == null) return null;
            if (def.Icon != null) return def.Icon;
            if (string.IsNullOrEmpty(def.ItemId)) return null;
            if (_cache.TryGetValue(def.ItemId, out var s)) return s;
            s = Render(def);
            _cache[def.ItemId] = s;
            return s;
        }

        static Sprite Render(ItemDef def)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var (bg, fg) = PickColors(def);
            Fill(tex, bg);
            DrawSymbol(tex, def, fg);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        static (Color bg, Color fg) PickColors(ItemDef def)
        {
            if (def is EquipmentDef eq)
            {
                if (eq.Slot == "Weapon") return (new Color(0.25f, 0.35f, 0.55f), new Color(0.85f, 0.88f, 0.95f));
                if (eq.Slot == "Shield") return (new Color(0.45f, 0.30f, 0.18f), new Color(0.92f, 0.85f, 0.65f));
            }
            return (new Color(0.55f, 0.18f, 0.18f), new Color(0.95f, 0.85f, 0.70f));
        }

        static void DrawSymbol(Texture2D tex, ItemDef def, Color fg)
        {
            if (def is EquipmentDef eq)
            {
                if (eq.Slot == "Weapon")
                {
                    if (def.ItemId != null && def.ItemId.ToLower().Contains("axe")) DrawAxe(tex, fg);
                    else DrawSword(tex, fg);
                }
                else if (eq.Slot == "Shield") DrawShield(tex, fg);
                else DrawDot(tex, fg);
            }
            else DrawPotion(tex, fg);
        }

        // 坐标系：x 向右，y 向上（SetPixel 用左下原点，这里统一按数学坐标处理）
        static void Fill(Texture2D tex, Color c)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) tex.SetPixel(x, y, c);
        }
        static void Px(Texture2D tex, int x, int y, Color c)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;
            tex.SetPixel(x, y, c);
        }
        static void VLine(Texture2D tex, int x, int y0, int y1, Color c)
        { for (int y = y0; y <= y1; y++) Px(tex, x, y, c); }
        static void HLine(Texture2D tex, int y, int x0, int x1, Color c)
        { for (int x = x0; x <= x1; x++) Px(tex, x, y, c); }

        static void DrawSword(Texture2D tex, Color c)
        {
            // 竖刃
            VLine(tex, 32, 14, 50, c);
            // 横档
            HLine(tex, 26, 26, 38, c);
            // 柄
            VLine(tex, 32, 8, 14, c);
            // 柄头
            HLine(tex, 10, 28, 36, c);
        }
        static void DrawAxe(Texture2D tex, Color c)
        {
            // 柄
            VLine(tex, 28, 8, 52, c);
            // 斧头块
            for (int y = 38; y <= 50; y++)
                for (int x = 28; x <= 44; x++) Px(tex, x, y, c);
            // 斧刃收窄
            for (int y = 36; y <= 37; y++) HLine(tex, y, 28, 40, c);
        }
        static void DrawShield(Texture2D tex, Color c)
        {
            // 盾形：上宽下尖
            for (int y = 16; y <= 48; y++)
            {
                int half;
                if (y >= 40) half = 14 - (y - 40) * 2;       // 顶部稍窄
                else if (y >= 28) half = 14;                  // 中部最宽
                else half = 14 - (28 - y) * 1;                // 底部收尖
                half = Mathf.Max(2, half);
                HLine(tex, y, 32 - half, 32 + half, c);
            }
            // 中央十字纹饰
            VLine(tex, 32, 24, 42, new Color(0.2f, 0.15f, 0.1f));
            HLine(tex, 33, 24, 40, new Color(0.2f, 0.15f, 0.1f));
        }
        static void DrawPotion(Texture2D tex, Color c)
        {
            // 瓶颈
            VLine(tex, 30, 44, 52, c);
            VLine(tex, 34, 44, 52, c);
            HLine(tex, 52, 30, 34, c);
            // 瓶身
            for (int y = 18; y <= 44; y++)
            {
                int half = (y < 30) ? (y - 16) : (44 - y < 14 ? 14 : 14);
                half = Mathf.Max(4, half);
                HLine(tex, y, 32 - half, 32 + half, c);
            }
        }
        static void DrawDot(Texture2D tex, Color c)
        {
            for (int y = 24; y <= 40; y++)
                for (int x = 24; x <= 40; x++) Px(tex, x, y, c);
        }
    }
}

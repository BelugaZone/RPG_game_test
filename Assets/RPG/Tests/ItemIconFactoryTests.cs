using NUnit.Framework;
using UnityEngine;
using RPG.Data;
using RPG.UI;
namespace RPG.Tests
{
    public class ItemIconFactoryTests
    {
        [Test]
        public void Get_ReturnsNonNullSprite_ForWeapon()
        {
            var def = ScriptableObject.CreateInstance<EquipmentDef>();
            def.ItemId = "sword_A";
            var s = ItemIconFactory.Get(def);
            Assert.IsNotNull(s);
        }

        [Test]
        public void Get_CachesByItemId_SameInstance()
        {
            var a = ScriptableObject.CreateInstance<EquipmentDef>();
            a.ItemId = "axe_A"; a.Slot = "Weapon";
            var b = ScriptableObject.CreateInstance<EquipmentDef>();
            b.ItemId = "axe_A"; b.Slot = "Weapon";
            Assert.AreSame(ItemIconFactory.Get(a), ItemIconFactory.Get(b));
        }

        [Test]
        public void Get_PrefersManualIcon_WhenSet()
        {
            // 构造一个 1x1 测试 Sprite 作为手动 Icon
            var tex = new UnityEngine.Texture2D(1,1);
            tex.SetPixel(0,0, UnityEngine.Color.white);
            tex.Apply();
            var manual = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0,0,1,1), new UnityEngine.Vector2(0.5f,0.5f));
            var def = ScriptableObject.CreateInstance<EquipmentDef>();
            def.ItemId = "manual_icon_test";
            def.Icon = manual;
            Assert.AreSame(manual, ItemIconFactory.Get(def));
        }
    }
}

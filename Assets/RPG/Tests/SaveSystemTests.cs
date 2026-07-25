using NUnit.Framework;
using UnityEngine;
using RPG.Core;
namespace RPG.Tests
{
    public class SaveSystemTests
    {
        const int S1 = 1, S2 = 2, S3 = 3;

        [SetUp]
        public void ClearAllSlots()
        {
            // 用反射拿到静态 Instance 不现实（SaveSystem 是 MonoBehaviour），
            // 改为直接操作 PlayerPrefs key，与 SaveSystem 内部 key 一致来测公开 API。
            // 这里先清干净。
            PlayerPrefs.DeleteKey("RPG_Save_1");
            PlayerPrefs.DeleteKey("RPG_Save_2");
            PlayerPrefs.DeleteKey("RPG_Save_3");
            PlayerPrefs.DeleteKey("RPG_SaveMeta");
        }

        // SaveSystem 是 MonoBehaviour 单例；测试里 new GameObject 挂上。
        SaveSystem Make()
        {
            var go = new GameObject("savetest");
            return go.AddComponent<SaveSystem>();
        }

        [Test]
        public void EmptySlot_HasSlotFalse()
        {
            var s = Make();
            Assert.False(s.HasSlot(S1));
        }

        [Test]
        public void WriteSlot_ThenHasSlotTrue_AndLoadReturnsData()
        {
            var s = Make();
            var d = new SaveData { pos = new[] { 1f, 2f, 3f }, rotY = 42f, hp = 77, scene = "Main", saveTime = "2026-07-25 10:00" };
            s.WriteSlot(S2, d);
            Assert.True(s.HasSlot(S2));
            var loaded = s.LoadSlot(S2);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(42f, loaded.rotY);
            Assert.AreEqual(77, loaded.hp);
            Assert.AreEqual("Main", loaded.scene);
            Assert.AreEqual("2026-07-25 10:00", loaded.saveTime);
        }

        [Test]
        public void GetMeta_ReflectsWrittenSlots()
        {
            var s = Make();
            s.WriteSlot(S1, new SaveData { scene = "Main", saveTime = "T1" });
            s.WriteSlot(S3, new SaveData { scene = "Forest", saveTime = "T3" });
            var meta = s.GetMeta();
            Assert.True(meta.exists[0]);
            Assert.False(meta.exists[1]);
            Assert.True(meta.exists[2]);
            Assert.AreEqual("Main", meta.scene[0]);
            Assert.AreEqual("Forest", meta.scene[2]);
            Assert.AreEqual("T1", meta.time[0]);
        }

        [Test]
        public void ClearSlot_RemovesSlot()
        {
            var s = Make();
            s.WriteSlot(S1, new SaveData { scene = "Main", saveTime = "T" });
            s.ClearSlot(S1);
            Assert.False(s.HasSlot(S1));
            var meta = s.GetMeta();
            Assert.False(meta.exists[0]);
        }

        [Test]
        public void LoadSlot_Empty_ReturnsNull()
        {
            var s = Make();
            Assert.IsNull(s.LoadSlot(S1));
        }
    }
}

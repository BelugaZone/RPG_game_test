using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using RPG.UI;
namespace RPG.Tests
{
    public class UIManagerStackTests
    {
        UIManager _mgr;
        UIPanel MakePanel(string name)
        {
            var go = new GameObject(name);
            var cg = go.AddComponent<CanvasGroup>();
            go.AddComponent<Canvas>();
            go.AddComponent<GraphicRaycaster>();
            var img = go.AddComponent<Image>();
            var p = go.AddComponent<TestPanel>();
            return p;
        }

        [SetUp]
        public void Setup()
        {
            var go = new GameObject("UIManager");
            _mgr = go.AddComponent<UIManager>();
            // UIManager.Awake 设 Instance
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mgr.gameObject);
        }

        [Test]
        public void OpenPanel_PushesAndShows()
        {
            var p = MakePanel("A");
            _mgr.OpenPanel(p);
            Assert.AreSame(p, _mgr.Current);
            Assert.True(p.IsOpen);
        }

        [Test]
        public void OpenPanel_HidesLowerLayer()
        {
            var a = MakePanel("A");
            var b = MakePanel("B");
            _mgr.OpenPanel(a);
            _mgr.OpenPanel(b);
            Assert.AreSame(b, _mgr.Current);
            Assert.False(a.IsOpen);   // 下层被隐藏
            Assert.True(b.IsOpen);
        }

        [Test]
        public void ClosePanel_ReShowsLowerLayer()
        {
            var a = MakePanel("A");
            var b = MakePanel("B");
            _mgr.OpenPanel(a);
            _mgr.OpenPanel(b);
            _mgr.ClosePanel();        // 关 B
            Assert.AreSame(a, _mgr.Current);
            Assert.True(a.IsOpen);    // 下层重显
            Assert.False(b.IsOpen);
        }

        [Test]
        public void ClosePanel_EmptyStack_NoOp()
        {
            Assert.DoesNotThrow(() => _mgr.ClosePanel());
            Assert.IsNull(_mgr.Current);
        }

        // 最小 UIPanel 子类，绕过需要 CanvasGroup 已配置
        public class TestPanel : UIPanel { }
    }
}

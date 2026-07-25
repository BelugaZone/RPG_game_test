using System.Collections.Generic;
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>栈式面板管理：支持暂停菜单→槽位面板嵌套，关闭上层自动重显下层。</summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        readonly Stack<UIPanel> _stack = new Stack<UIPanel>();

        public UIPanel Current => _stack.Count > 0 ? _stack.Peek() : null;
        public bool HasOpenPanel => _stack.Count > 0;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }   // 防重复：仅保留首个（持久实例）
            Instance = this;
        }

        public void OpenPanel(UIPanel p)
        {
            if (p == null) return;
            if (Current != null) Current.Hide();
            _stack.Push(p);
            p.Show();
            InputRouter.Instance?.PushContext(InputContext.UI);
        }

        public void ClosePanel()
        {
            if (_stack.Count == 0) return;
            var top = _stack.Pop();
            top.Hide();
            InputRouter.Instance?.PopContext();
            if (_stack.Count > 0) Current.Show();
        }

        /// <summary>排空整个面板栈（含配对的 InputContext）。场景切换前调用，避免 InputRouter 残留 UI 上下文。</summary>
        public void CloseAllPanels()
        {
            while (_stack.Count > 0)
            {
                var top = _stack.Pop();
                top.Hide();
                InputRouter.Instance?.PopContext();
            }
        }
    }
}

using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        public UIPanel[] Panels;
        UIPanel _current;
        void Awake() { Instance = this; }
        public void OpenPanel(UIPanel p)
        {
            if (_current != null) _current.Hide();
            _current = p;
            p.Show();
            InputRouter.Instance.PushContext(InputContext.UI);
        }
        public void ClosePanel()
        {
            if (_current == null) return;
            _current.Hide();
            _current = null;
            InputRouter.Instance.PopContext();
        }
        public bool HasOpenPanel => _current != null;
    }
}

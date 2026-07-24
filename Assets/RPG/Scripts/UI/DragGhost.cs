using UnityEngine;
using UnityEngine.UI;
namespace RPG.UI
{
    /// <summary>拖拽时跟随鼠标的幽灵图标单例。RaycastTarget 必须为 false，避免挡住 OnDrop。</summary>
    public class DragGhost : MonoBehaviour
    {
        public static DragGhost Instance { get; private set; }
        Image _img;
        RectTransform _rt;

        void Awake()
        {
            Instance = this;
            _img = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            _rt = (RectTransform)transform;
            _img.raycastTarget = false;
            _img.color = new Color(1, 1, 1, 0);
            // 置于顶层
            _rt.SetAsLastSibling();
        }

        public void Show(Sprite s)
        {
            _img.sprite = s;
            _img.color = Color.white;
            _rt.position = Input.mousePosition;
        }

        public void SetPos(Vector2 p) => _rt.position = p;

        public void Hide() => _img.color = new Color(1, 1, 1, 0);
    }
}

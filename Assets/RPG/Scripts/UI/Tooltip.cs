using UnityEngine;
using TMPro;
namespace RPG.UI
{
    public class Tooltip : MonoBehaviour
    {
        public static Tooltip Instance;
        public TMP_Text NameText, DescText;
        CanvasGroup _cg;
        void Awake() { Instance = this; _cg = GetComponent<CanvasGroup>(); _cg.alpha = 0; }
        public void Show(RPG.Data.ItemDef item)
        {
            NameText.text = item.DisplayName; DescText.text = item.Description; _cg.alpha = 1;
        }
        public void Hide() => _cg.alpha = 0;
        void Update() { if (_cg.alpha > 0) transform.position = Input.mousePosition + new Vector3(16, -16, 0); }
    }
}

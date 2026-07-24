using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Item")]
    public class ItemDef : ScriptableObject
    {
        public string ItemId;
        public string DisplayName;
        [TextArea] public string Description;
        public Sprite Icon;
    }
}

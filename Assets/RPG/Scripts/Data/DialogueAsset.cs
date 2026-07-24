using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Dialogue")]
    public class DialogueAsset : ScriptableObject
    {
        [TextArea] public string[] Lines;
    }
}

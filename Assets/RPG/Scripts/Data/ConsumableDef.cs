using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Consumable")]
    public class ConsumableDef : ItemDef
    {
        [Min(0)] public int HealAmount = 50;
    }
}

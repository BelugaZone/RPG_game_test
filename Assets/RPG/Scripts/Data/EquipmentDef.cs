using UnityEngine;
namespace RPG.Data
{
    /// <summary>
    /// 装备 = 一种可挂到角色身上的物品（继承 ItemDef，可直接放进背包）。
    /// 换装采用模块化网格切换：MeshName 指向角色预制体内已烘焙的网格子物体名。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG/Equipment")]
    public class EquipmentDef : ItemDef
    {
        public string Slot;      // "Weapon" | "Shield"
        public string MeshName;  // 角色内置网格子物体名，如 BRB_weapon_axe_A
        public bool IsTwoHanded; // 是否为双手武器（互斥盾牌）
    }
}

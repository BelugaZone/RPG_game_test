using UnityEngine;
using RPG.Core;

namespace RPG.Gameplay
{
    public class EnemyHitboxTrigger : MonoBehaviour
    {
        public int Damage = 10;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (other.isTrigger) return; // 忽略玩家身上的交互检测用触发器（大球），只计算真实肉体（CharacterController）
            PlayerDamageBus.Damage(Damage);
        }
    }
}

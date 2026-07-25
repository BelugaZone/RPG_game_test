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
            PlayerDamageBus.Damage(Damage);
        }
    }
}

using UnityEngine;
using RPG.Core;

namespace RPG.Gameplay
{
    public struct HealthChanged { public Component Target; public int HP; public int MaxHP; }

    public class Health : MonoBehaviour
    {
        public int MaxHP = 100;
        public int HP { get; private set; }

        void Awake() { HP = MaxHP; }

        public void TakeDamage(int dmg)
        {
            if (dmg <= 0 || HP <= 0) return;
            HP = Mathf.Max(0, HP - dmg);
            EventBus.Publish(new HealthChanged { Target = this, HP = HP, MaxHP = MaxHP });
        }
    }
}

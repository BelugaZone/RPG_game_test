using UnityEngine;
using RPG.Core;
using RPG.Gameplay;

namespace RPG.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            PlayerDamageBus.Handler = TakeDamage;
        }

        void OnDestroy()
        {
            if (PlayerDamageBus.Handler == TakeDamage)
                PlayerDamageBus.Handler = null;
        }

        public void TakeDamage(int dmg)
        {
            var gs = GameState.Instance;
            if (gs == null || gs.PlayerHP <= 0) return;
            gs.PlayerHP = Mathf.Max(0, gs.PlayerHP - dmg);
            EventBus.Publish(new HealthChanged { Target = this, HP = gs.PlayerHP, MaxHP = gs.PlayerMaxHP });
        }
    }
}

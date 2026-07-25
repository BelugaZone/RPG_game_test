using UnityEngine;
using RPG.Core;
using RPG.Gameplay;

namespace RPG.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }
        CameraFollow _cam;

        void Awake()
        {
            Instance = this;
            PlayerDamageBus.Handler = TakeDamage;
            if (Camera.main != null)
                _cam = Camera.main.GetComponent<CameraFollow>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (PlayerDamageBus.Handler == TakeDamage)
                PlayerDamageBus.Handler = null;
        }

        public void TakeDamage(int dmg)
        {
            var gs = GameState.Instance;
            if (gs == null || gs.PlayerHP <= 0) return;
            gs.PlayerHP = Mathf.Max(0, gs.PlayerHP - dmg);
            EventBus.Publish(new HealthChanged { Target = this, HP = gs.PlayerHP, MaxHP = gs.PlayerMaxHP });
            if (_cam != null) _cam.Shake(0.1f, 0.05f);
        }

        public void Heal(int amount)
        {
            var gs = GameState.Instance;
            if (gs == null || amount <= 0) return;
            if (gs.PlayerHP <= 0 || gs.PlayerHP >= gs.PlayerMaxHP) return; // 死亡或满血不消耗
            gs.PlayerHP = Mathf.Min(gs.PlayerMaxHP, gs.PlayerHP + amount);
            EventBus.Publish(new HealthChanged { Target = this, HP = gs.PlayerHP, MaxHP = gs.PlayerMaxHP });
        }
    }
}

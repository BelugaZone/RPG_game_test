// Deviation: static dispatcher in Core to break the RPG.Gameplay ↔ RPG.Player asmdef cycle (Player refs Gameplay for HealthChanged; EnemyHitboxTrigger in Gameplay must not ref Player back). PlayerHealth subscribes in Awake.
namespace RPG.Core
{
    public static class PlayerDamageBus
    {
        public static System.Action<int> Handler;
        public static void Damage(int dmg) => Handler?.Invoke(dmg);
    }
}

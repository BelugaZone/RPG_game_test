namespace RPG.Core
{
    public static class PlayerDamageBus
    {
        public static System.Action<int> Handler;
        public static void Damage(int dmg) => Handler?.Invoke(dmg);
    }
}

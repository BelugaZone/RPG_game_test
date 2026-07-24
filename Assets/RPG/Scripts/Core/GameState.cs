using UnityEngine;
namespace RPG.Core
{
    public enum InputContext { Gameplay, UI, Dialogue, Loading }
    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }
        public int PlayerHP = 100;
        public int PlayerMaxHP = 100;
        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}

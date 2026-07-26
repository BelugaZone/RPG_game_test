using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Interaction;
using RPG.Player;
using RPG.Gameplay;

namespace RPG.UI
{
    public class HUDPanel : MonoBehaviour
    {
        public Image HealthFill;
        public TMP_Text PlayerName;
        public TMP_Text HintText;

        void Start()
        {
            PlayerName.text = "旅行者";
            EventBus.Subscribe<InteractHintChanged>(OnHint);
            EventBus.Subscribe<HealthChanged>(OnHealthChanged);
            UpdateHealth();
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<InteractHintChanged>(OnHint);
            EventBus.Unsubscribe<HealthChanged>(OnHealthChanged);
        }

        void OnHint(InteractHintChanged e) { HintText.text = e.Hint; }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target is PlayerHealth) UpdateHealth();
        }

        public void UpdateHealth()
        {
            HealthFill.fillAmount = (float)GameState.Instance.PlayerHP / GameState.Instance.PlayerMaxHP;
        }

        void Update()
        {
            bool inMainMenu = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu";
            if (transform.childCount > 0 && transform.GetChild(0).gameObject.activeSelf == inMainMenu)
            {
                foreach(Transform child in transform) child.gameObject.SetActive(!inMainMenu);
            }
        }
    }
}

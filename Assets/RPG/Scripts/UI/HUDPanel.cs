using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Interaction;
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
            UpdateHealth();
        }
        void OnDestroy() { EventBus.Unsubscribe<InteractHintChanged>(OnHint); }
        void OnHint(InteractHintChanged e) { HintText.text = e.Hint; }
        public void UpdateHealth() { HealthFill.fillAmount = (float)GameState.Instance.PlayerHP / GameState.Instance.PlayerMaxHP; }
    }
}

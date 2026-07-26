using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.UI
{
    public class BossHealthBar : MonoBehaviour
    {
        public Gameplay.Health BossHealth;
        public string BossName = "Demon Warrior";
        
        Slider _slider;
        Text _nameText;
        Canvas _canvas;

        void Start()
        {
            CreateUI();
            if (BossHealth != null)
            {
                _slider.maxValue = BossHealth.MaxHP;
                _slider.value = BossHealth.HP;
            }
            // Hide initially until boss is activated
            _canvas.enabled = false;
        }

        void OnEnable() { EventBus.Subscribe<Gameplay.HealthChanged>(OnHealthChanged); }
        void OnDisable() { EventBus.Unsubscribe<Gameplay.HealthChanged>(OnHealthChanged); }

        void OnHealthChanged(Gameplay.HealthChanged e)
        {
            if (e.Target != BossHealth) return;
            
            // Show bar when health changes (or when boss takes damage)
            if (!_canvas.enabled) _canvas.enabled = true;
            
            _slider.value = BossHealth.HP;
            
            if (BossHealth.HP <= 0)
            {
                _canvas.enabled = false;
            }
        }

        void Update()
        {
            // Simple distance check to show health bar if player is near
            if (!_canvas.enabled && BossHealth != null && BossHealth.HP > 0)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    float dist = Vector3.Distance(player.transform.position, BossHealth.transform.position);
                    if (dist < 20f) // Activate boss bar
                    {
                        _canvas.enabled = true;
                    }
                }
            }
        }

        void CreateUI()
        {
            var go = new GameObject("BossHealthBarCanvas");
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            // Background
            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0, 0, 0, 0.8f);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0.2f, 0.9f);
            bgRt.anchorMax = new Vector2(0.8f, 0.95f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            // Fill
            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(bg.transform, false);
            var fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(5, 5);
            fillAreaRt.offsetMax = new Vector2(-5, -5);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.8f, 0.1f, 0.1f, 1f);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            // Slider
            _slider = bg.AddComponent<Slider>();
            _slider.interactable = false;
            _slider.transition = Selectable.Transition.None;
            _slider.fillRect = fillRt;
            
            // Name Text
            var nameGo = new GameObject("NameText");
            nameGo.transform.SetParent(bg.transform, false);
            _nameText = nameGo.AddComponent<Text>();
            _nameText.text = BossName;
            _nameText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _nameText.fontSize = 24;
            _nameText.color = Color.white;
            _nameText.alignment = TextAnchor.MiddleCenter;
            var nameRt = nameGo.GetComponent<RectTransform>();
            nameRt.anchorMin = Vector2.zero;
            nameRt.anchorMax = Vector2.one;
            nameRt.offsetMin = Vector2.zero;
            nameRt.offsetMax = Vector2.zero;
        }
    }
}

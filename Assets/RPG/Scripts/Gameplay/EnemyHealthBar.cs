using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.Gameplay
{
    public class EnemyHealthBar : MonoBehaviour
    {
        public Image Fill;
        public float HideDelay = 2f;

        Health _health;
        Canvas _canvas;
        Coroutine _hideRoutine;

        void Awake()
        {
            _canvas = GetComponentInChildren<Canvas>();
            _health = GetComponentInParent<Health>();
            if (Fill != null) Fill.fillAmount = 1f;
            SetVisible(false);
        }

        void OnEnable()  { EventBus.Subscribe<HealthChanged>(OnHealthChanged); }
        void OnDisable()
        {
            _hideRoutine = null;
            EventBus.Unsubscribe<HealthChanged>(OnHealthChanged);
        }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target != _health) return;
            if (Fill != null) Fill.fillAmount = (float)e.HP / e.MaxHP;
            SetVisible(true);
            if (_hideRoutine != null) StopCoroutine(_hideRoutine);
            _hideRoutine = StartCoroutine(HideAfter());
        }

        IEnumerator HideAfter()
        {
            yield return new WaitForSeconds(HideDelay);
            SetVisible(false);
            _hideRoutine = null;
        }

        void SetVisible(bool v)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(v);
        }

        void LateUpdate()
        {
            if (_canvas == null || !_canvas.gameObject.activeSelf) return;
            if (Camera.main != null)
            {
                Vector3 dir = Camera.main.transform.position - _canvas.transform.position;
                if (dir.sqrMagnitude > 0.0001f)
                    _canvas.transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}

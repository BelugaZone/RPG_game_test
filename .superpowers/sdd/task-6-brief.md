## Task 6: EnemyHealthBar（头顶血条，受击闪现）

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs`

**Interfaces:**
- Consumes: `RPG.Gameplay.HealthChanged`（Task 1）、`Component.GetComponentInParent<Health>()`、`UnityEngine.UI.Image`、`UnityEngine.Canvas`
- Produces: `class RPG.Gameplay.EnemyHealthBar : MonoBehaviour`，公开字段 `Fill`(Image)、`HideDelay`(float)

- [ ] **Step 1: 创建 EnemyHealthBar.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs`）：

```csharp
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
        void OnDisable() { EventBus.Unsubscribe<HealthChanged>(OnHealthChanged); }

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
```

- [ ] **Step 2: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs.meta
git commit -m "feat(combat): add EnemyHealthBar (hit-popup, billboard, 2s hide)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---


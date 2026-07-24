## Task 7: 换装面板 + EquipmentManager 配件挂点

**Files:**
- Create: `Assets/RPG/Scripts/Data/EquipmentDef.cs`
- Create: `Assets/RPG/Scripts/Player/EquipmentManager.cs`
- Create: `Assets/RPG/Scripts/UI/EquipmentPanel.cs`

**Interfaces:**
- Produces:
  - `EquipmentManager.Equip(EquipmentDef)`、`EquipmentManager.Current`（`Dictionary<string,string>` slot→itemId，存档用）
  - `EquipmentDef { string ItemId; string Slot; GameObject ModelPrefab; string BoneName; }`

- [ ] **Step 1: EquipmentDef（SO）**

```csharp
using UnityEngine;
namespace RPG.Data
{
    [CreateAssetMenu(menuName = "RPG/Equipment")]
    public class EquipmentDef : ScriptableObject
    {
        public string ItemId;
        public string Slot;      // "Weapon" | "Shield"
        public GameObject ModelPrefab;
        public string BoneName;  // 挂点骨骼名
    }
}
```

- [ ] **Step 2: EquipmentManager（骨骼挂点实例化）**

```csharp
using System.Collections.Generic;
using UnityEngine;
namespace RPG.Player
{
    public class EquipmentManager : MonoBehaviour
    {
        public Dictionary<string, string> Current = new Dictionary<string, string>();
        readonly Dictionary<string, GameObject> _instances = new Dictionary<string, GameObject>();
        public RPG.Data.EquipmentDef[] AllDefs;

        public void Equip(RPG.Data.EquipmentDef def)
        {
            if (_instances.TryGetValue(def.Slot, out var old)) Destroy(old);
            var bone = FindBone(transform, def.BoneName);
            if (bone == null) { Debug.LogWarning("Bone not found: " + def.BoneName); return; }
            var inst = Instantiate(def.ModelPrefab, bone);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            _instances[def.Slot] = inst;
            Current[def.Slot] = def.ItemId;
        }

        Transform FindBone(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root) { var r = FindBone(c, name); if (r != null) return r; }
            return null;
        }
    }
}
```

- [ ] **Step 3: EquipmentPanel（半透明实时预览）**

```csharp
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;
namespace RPG.UI
{
    public class EquipmentPanel : UIPanel
    {
        public RPG.Player.EquipmentManager Manager;
        public Transform GridRoot;
        public GameObject SlotButtonPrefab;
        void Start() => BuildGrid();
        void Update()
        {
            if (InputRouter.Instance.EquipmentPressed)
            {
                if (IsOpen) UIManager.Instance.ClosePanel();
                else if (!UIManager.Instance.HasOpenPanel) UIManager.Instance.OpenPanel(this);
            }
        }
        void BuildGrid()
        {
            foreach (var def in Manager.AllDefs)
            {
                var go = Instantiate(SlotButtonPrefab, GridRoot);
                go.GetComponentInChildren<TMPro.TMP_Text>().text = def.ItemId;
                var d = def;
                go.GetComponent<Button>().onClick.AddListener(() => Manager.Equip(d));
            }
        }
    }
}
```

- [ ] **Step 4: 探骨骼名 + 建 EquipmentDef 资产**

unity-mcp `find_gameobjects`/`read_resource` 查 Player 骨骼层级，确认手/臂骨骼名（如 `hand.R`/`Hand_R`/`RightHand`）。建 4 个 EquipmentDef：axe_A（Weapon）、sword_A（Weapon）、shield_A（Shield）、shield_B（Shield），BoneName 填实际骨骼。

- [ ] **Step 5: 验证**

Play：按 C 换装面板淡入且半透明能看到角色，点 axe_A 角色手上即时出现斧头，再点 sword_A 替换为剑。

---


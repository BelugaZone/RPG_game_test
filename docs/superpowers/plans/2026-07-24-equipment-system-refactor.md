# 换装系统重构 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 将换装从「实例化外部预制体」重构为「切换角色内置模块化网格显隐」，修复换装叠加与预览不实时更新两个 bug。

**Architecture:** 玩家是 BRB 模块化角色，所有武器/盾牌网格已烘焙为骨骼容器子物体。EquipmentManager 改为按槽位禁用容器内所有网格、启用选中网格；EquipmentDef 用 MeshName 引用内置网格名；右手常驻单一 Hitbox；预览由架构切换自动修复。

**Tech Stack:** Unity 2022 URP、C#、TextMeshPro、MCP for Unity（脚本编辑/场景/预制体/资源管理 + Console 校验 + Play 模式状态检查）。本项目无单元测试框架，验收依赖 Unity 编辑器（编译零错误 + Console 零红 + Play 模式状态断言）。

## Global Constraints

- 目标 Unity 项目路径：`e:\Unity2022\New Unity Project`，RPG 脚本在 `Assets/RPG/Scripts`。
- 只接入现有 4 件装备：axe_A、sword_A、shield_A、shield_B。
- 不改 `InventoryPanel.cs`、`MeleeAttack.cs`。
- 不改主相机 cullingMask。
- 每次脚本改动后必须 `refresh_unity`（compile=request, scope=scripts, wait_for_ready=true）并 `read_console` 检查零 error。
- 预制体/场景改动在编辑模式（非 Play 模式）进行。
- C# 命名空间约定：`RPG.Data`（EquipmentDef）、`RPG.Player`（EquipmentManager）。

---

## File Structure

| 文件 | 责任 | 改动 |
|---|---|---|
| `Assets/RPG/Scripts/Data/EquipmentDef.cs` | 装备数据定义：Slot + MeshName | 改：移除 ModelPrefab/BoneName，新增 MeshName |
| `Assets/RPG/Scripts/Player/EquipmentManager.cs` | 换装逻辑：切换内置网格显隐 | 重写 Equip/Unequip + Start |
| `Assets/RPG/Prefabs/Player.prefab` | 玩家预制体：R_hand_container 下加 Hitbox | 改预制体 |
| `Assets/RPG/Data/*.asset`（4 个） | 装备资产：MeshName 取值 | 改资产字段 |
| `Assets/RPG/Prefabs/Axe_A_Equipped.prefab` | 旧外部预制体（含重复骨骼） | 删除 |

接口契约（跨任务依赖）：
- `EquipmentDef.Slot : string`（"Weapon" | "Shield"）
- `EquipmentDef.MeshName : string`（内置网格子物体名）
- `EquipmentManager.Equip(RPG.Data.EquipmentDef def) : void`
- `EquipmentManager.Unequip(string slot) : void`
- `EquipmentManager.Current : Dictionary<string,string>`（slot→ItemId）
- `EquipmentManager.FindDef(string itemId) : EquipmentDef`
- `struct EquipmentChanged { string Slot; RPG.Data.EquipmentDef Def; }`（不变）

---

### Task 1: 改 EquipmentDef 数据结构

**Files:**
- Modify: `Assets/RPG/Scripts/Data/EquipmentDef.cs`

**Interfaces:**
- Produces: `EquipmentDef.MeshName : string`（供 Task 3 的 EquipmentManager 读取）

- [ ] **Step 1: 用 manage_script 重写 EquipmentDef.cs**

调用 `mcp__UnityMCP__manage_script` action=create（覆盖既有同名）或直接 Write 文件，内容：

```csharp
using UnityEngine;
namespace RPG.Data
{
    /// <summary>
    /// 装备 = 一种可挂到角色身上的物品（继承 ItemDef，可直接放进背包）。
    /// 换装采用模块化网格切换：MeshName 指向角色预制体内已烘焙的网格子物体名。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG/Equipment")]
    public class EquipmentDef : ItemDef
    {
        public string Slot;      // "Weapon" | "Shield"
        public string MeshName;  // 角色内置网格子物体名，如 BRB_weapon_axe_A
    }
}
```

- [ ] **Step 2: 刷新编译并检查 Console**

调用 `mcp__UnityMCP__refresh_unity`（compile=request, scope=scripts, wait_for_ready=true）。
然后 `mcp__UnityMCP__read_console`（types=["error"], count=20）。
Expected: 0 error。若出现 `ModelPrefab`/`BoneName` 引用错误，记录位置——Task 3 会清掉 EquipmentManager 里的引用（EquipmentManager 当前不引用这两个字段，InventoryPanel 也不引用，应零错误）。

- [ ] **Step 3: 提交（跳过，非 git 仓库）**

本项目非 git 仓库，跳过 commit。

---

### Task 2: 更新 4 个装备资产的 MeshName

**Files:**
- Modify: `Assets/RPG/Data/axe_A.asset`
- Modify: `Assets/RPG/Data/sword_A.asset`
- Modify: `Assets/RPG/Data/shield_A.asset`
- Modify: `Assets/RPG/Data/shield_B.asset`

**Interfaces:**
- Consumes: Task 1 的 `EquipmentDef.MeshName` 字段
- Produces: 4 个资产含合法 MeshName，供 Task 3/4 的 EquipmentManager 与 InventoryPanel 使用

- [ ] **Step 1: 逐个设置 MeshName 字段**

对每个资产调用 `mcp__UnityMCP__manage_scriptable_object` action=modify，target={"path":"Assets/RPG/Data/<file>.asset"}，patches 设 MeshName：

| 资产 path | patches |
|---|---|
| `Assets/RPG/Data/axe_A.asset` | `[{"path":"MeshName","value":"BRB_weapon_axe_A"}]` |
| `Assets/RPG/Data/sword_A.asset` | `[{"path":"MeshName","value":"BRB_weapon_sword_A"}]` |
| `Assets/RPG/Data/shield_A.asset` | `[{"path":"MeshName","value":"BRB_Shield_A"}]` |
| `Assets/RPG/Data/shield_B.asset` | `[{"path":"MeshName","value":"BRB_Shield_B"}]` |

（已移除的 ModelPrefab/BoneName 字段在资产 YAML 里会变成孤儿数据，无害；若 manage_scriptable_object 报字段不存在则忽略。）

- [ ] **Step 2: 校验取值**

用 `mcp__UnityMCP__execute_code` 加载 4 个资产并返回 `{ItemId, Slot, MeshName}`，确认 MeshName 非空且拼写与角色内置网格名一致（见下表）。

内置网格名核对（来自 Player 预制体，Task 4 将验证存在性）：
- `BRB_weapon_axe_A`（R_hand_container 下）
- `BRB_weapon_sword_A`（R_hand_container 下）
- `BRB_Shield_A`（L_shield_container 下）
- `BRB_Shield_B`（L_shield_container 下）

Expected: 4 条记录 MeshName 均匹配。

- [ ] **Step 3: 刷新 + Console**

`refresh_unity`（compile=none, mode=if_dirty）+ `read_console`（types=["error"]）。Expected: 0 error。

---

### Task 3: 重写 EquipmentManager

**Files:**
- Modify: `Assets/RPG/Scripts/Player/EquipmentManager.cs`

**Interfaces:**
- Consumes: Task 1 的 `EquipmentDef.Slot`/`MeshName`
- Produces: 重写后的 `Equip`/`Unequip`（切换内置网格），供 InventoryPanel 调用；发 `EquipmentChanged` 事件供 InventoryPanel 预览/刷新

- [ ] **Step 1: 用 manage_script 重写 EquipmentManager.cs**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    /// <summary>装备切换事件（槽位 + 新装备，卸下时 def 为 null）。</summary>
    public struct EquipmentChanged
    {
        public string Slot;
        public RPG.Data.EquipmentDef Def;
    }

    public class EquipmentManager : MonoBehaviour
    {
        public static EquipmentManager Instance { get; private set; }
        public System.Collections.Generic.Dictionary<string, string> Current = new System.Collections.Generic.Dictionary<string, string>();
        public RPG.Data.EquipmentDef[] AllDefs;

        // 槽位 → 角色内置容器子物体名
        static readonly System.Collections.Generic.Dictionary<string, string> SlotContainers = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Weapon", "R_hand_container" },
            { "Shield", "L_shield_container" },
        };

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void Start()
        {
            // 初始隐藏所有装备容器的网格（空手进场）
            foreach (var kv in SlotContainers)
            {
                var container = FindBone(transform, kv.Value);
                if (container != null) SetChildrenRenderersEnabled(container, false);
            }
        }

        public void Equip(RPG.Data.EquipmentDef def)
        {
            if (def == null) return;
            if (string.IsNullOrEmpty(def.ItemId) || string.IsNullOrEmpty(def.Slot) || string.IsNullOrEmpty(def.MeshName))
            {
                Debug.LogWarning("[EquipmentManager] EquipmentDef 未配置 ItemId/Slot/MeshName，跳过: " + (def != null ? def.name : "null"), def);
                return;
            }
            if (!SlotContainers.TryGetValue(def.Slot, out var containerName))
            {
                Debug.LogWarning("[EquipmentManager] 未知槽位: " + def.Slot + "（装备 " + def.ItemId + "）", this);
                return;
            }
            var container = FindBone(transform, containerName);
            if (container == null)
            {
                Debug.LogWarning("[EquipmentManager] 容器未找到: " + containerName + "（装备 " + def.ItemId + "）", this);
                return;
            }
            var mesh = FindBone(container, def.MeshName);
            if (mesh == null)
            {
                Debug.LogWarning("[EquipmentManager] 网格未找到: " + def.MeshName + "（装备 " + def.ItemId + "）", this);
                return;
            }
            // 同槽位先全部隐藏，再启用目标网格（替换换装）
            SetChildrenRenderersEnabled(container, false);
            SetRendererEnabled(mesh, true);
            Current[def.Slot] = def.ItemId;
            EventBus.Publish(new EquipmentChanged { Slot = def.Slot, Def = def });
        }

        public void Unequip(string slot)
        {
            if (string.IsNullOrEmpty(slot)) return;
            if (SlotContainers.TryGetValue(slot, out var containerName))
            {
                var container = FindBone(transform, containerName);
                if (container != null) SetChildrenRenderersEnabled(container, false);
            }
            Current.Remove(slot);
            EventBus.Publish(new EquipmentChanged { Slot = slot, Def = null });
        }

        public RPG.Data.EquipmentDef FindDef(string itemId)
        {
            if (AllDefs == null) return null;
            return System.Array.Find(AllDefs, d => d != null && d.ItemId == itemId);
        }

        Transform FindBone(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root) { var r = FindBone(c, name); if (r != null) return r; }
            return null;
        }

        static void SetChildrenRenderersEnabled(Transform container, bool enabled)
        {
            for (int i = 0; i < container.childCount; i++)
                SetRendererEnabled(container.GetChild(i), enabled);
        }

        static void SetRendererEnabled(Transform t, bool enabled)
        {
            if (t.TryGetComponent<Renderer>(out var r)) r.enabled = enabled;
        }
    }
}
```

- [ ] **Step 2: 刷新编译 + Console**

`refresh_unity`（compile=request, scope=scripts, wait_for_ready=true）+ `read_console`（types=["error"], count=20）。
Expected: 0 error。

- [ ] **Step 3: 编辑模式断言网格查找成功**

`execute_code`（编辑模式，非 Play）：
```csharp
var player = UnityEngine.GameObject.Find("Player");
if(player==null) return new { found=false, note="Player not found (scene not open? open Main scene first)" };
var em = player.GetComponent<RPG.Player.EquipmentManager>();
var t = typeof(RPG.Player.EquipmentManager);
var fb = t.GetMethod("FindBone", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
var weaponContainer = (UnityEngine.Transform)fb.Invoke(em, new object[]{ player.transform, "R_hand_container" });
var shieldContainer = (UnityEngine.Transform)fb.Invoke(em, new object[]{ player.transform, "L_shield_container" });
var axe = weaponContainer!=null ? (UnityEngine.Transform)fb.Invoke(em, new object[]{ weaponContainer, "BRB_weapon_axe_A" }) : null;
var shieldA = shieldContainer!=null ? (UnityEngine.Transform)fb.Invoke(em, new object[]{ shieldContainer, "BRB_Shield_A" }) : null;
return new { weaponContainer=weaponContainer!=null, shieldContainer=shieldContainer!=null, axeMesh=axe!=null, shieldAMesh=shieldA!=null };
```
Expected: 全部 true。若 Player 未找到：先用 `manage_scene` action=load 加载 `Assets/RPG/Scenes/Main.unity` 再跑。

- [ ] **Step 4: 提交（跳过）**

---

### Task 4: Player 预制体加常驻 Hitbox

**Files:**
- Modify: `Assets/RPG/Prefabs/Player.prefab`（R_hand_container 下新增 Hitbox 子物体）

**Interfaces:**
- Produces: 常驻 `WeaponHitbox`+`BoxCollider` 子物体，供 MeleeAttack.GetComponentInChildren 找到

- [ ] **Step 1: 确保编辑模式 + Player 预制体可编辑**

确认非 Play 模式（`manage_editor` action=telemetry_status 或 execute_code 查 `Application.isPlaying==false`）。若在 Play，先 `manage_editor` action=stop。

- [ ] **Step 2: 用 manage_prefabs 在 R_hand_container 下加 Hitbox 子物体**

调用 `mcp__UnityMCP__manage_prefabs` action=modify_contents：
- prefab_path: `Assets/RPG/Prefabs/Player.prefab`
- create_child: 一个对象数组：
```json
[{
  "name": "Hitbox",
  "parent": "Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand/R_hand_container",
  "components_to_add": ["WeaponHitbox", "BoxCollider"],
  "component_properties": {
    "BoxCollider": { "isTrigger": true, "center": {"x":0,"y":0,"z":0.5}, "size": {"x":0.4,"y":0.4,"z":1.0} },
    "WeaponHitbox": { "HitBox": null }
  }
}]
```
注：WeaponHitbox.HitBox 需引用同物体上的 BoxCollider，create_child 无法自引用；Step 3 用 execute_code 修补。

- [ ] **Step 3: 用 execute_code 把 Hitbox.HitBox 指向自身 BoxCollider**

打开预制体阶段（manage_prefabs action=open_prefab_stage, prefab_path=`Assets/RPG/Prefabs/Player.prefab`），然后 execute_code：
```csharp
// open_prefab_stage 后，PrefabStage 内的 Player 根可通过 PrefabStageUtility 拿到
var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
if(stage==null) return new { ok=false, note="no prefab stage open" };
var root = stage.prefabContentsRoot;
var hand = root.transform.Find("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand/R_hand_container");
var hitbox = hand.Find("Hitbox");
if(hitbox==null) return new { ok=false, note="Hitbox not found" };
var wh = hitbox.GetComponent<RPG.Player.WeaponHitbox>();
var bc = hitbox.GetComponent<UnityEngine.BoxCollider>();
wh.HitBox = bc;
UnityEditor.EditorUtility.SetDirty(wh);
return new { ok=true, hitboxHasCollider=bc!=null, hitBoxAssigned=wh.HitBox!=null };
```
然后 `manage_prefabs` action=save_prefab_stage，再 action=close_prefab_stage。

- [ ] **Step 4: 校验预制体**

`execute_code`（编辑模式）加载预制体资产检查：
```csharp
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/RPG/Prefabs/Player.prefab");
var hand = prefab.transform.Find("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand/R_hand_container");
var hitbox = hand!=null ? hand.Find("Hitbox") : null;
var wh = hitbox!=null ? hitbox.GetComponent<RPG.Player.WeaponHitbox>() : null;
var bc = hitbox!=null ? hitbox.GetComponent<UnityEngine.BoxCollider>() : null;
return new { hitboxExists=hitbox!=null, hasWeaponHitbox=wh!=null, hasBoxCollider=bc!=null, hitBoxAssigned=wh!=null&&wh.HitBox!=null, isTrigger=bc!=null&&bc.isTrigger };
```
Expected: 全部 true。

- [ ] **Step 5: 刷新 + Console**

`refresh_unity`（compile=none, mode=if_dirty）+ `read_console`（types=["error"]）。Expected: 0 error。

- [ ] **Step 6: 提交（跳过）**

---

### Task 5: 删除旧 Axe_A_Equipped.prefab

**Files:**
- Delete: `Assets/RPG/Prefabs/Axe_A_Equipped.prefab`

**Interfaces:**
- Consumes: Task 2 已把 axe_a.asset 的引用改为 MeshName，不再依赖该预制体

- [ ] **Step 1: 确认无引用**

`execute_code` 检查 axe_A.asset 的 ModelPrefab 字段已不存在/为空（Task 1 移除了字段）。同时 grep 项目确保无脚本引用 `Axe_A_Equipped`：
用 `Grep` pattern=`Axe_A_Equipped` path=`Assets/RPG`。Expected: 0 命中（仅可能剩 .meta 文件名，可忽略）。

- [ ] **Step 2: 删除预制体资产**

`mcp__UnityMCP__manage_asset` action=delete path=`Assets/RPG/Prefabs/Axe_A_Equipped.prefab`。

- [ ] **Step 3: 刷新 + Console**

`refresh_unity`（compile=none, mode=force）+ `read_console`（types=["error"]）。Expected: 0 error。

---

### Task 6: Play 模式端到端验收

**Files:** 无（验证任务）

**Interfaces:** 消费 Task 1-5 全部成果

- [ ] **Step 1: 进入 Play 模式**

`manage_editor` action=play。等待就绪（execute_code 查 `Application.isPlaying==true` 且 InputRouter.Instance 非空）。

- [ ] **Step 2: 断言初始空手**

`execute_code`：
```csharp
var player = UnityEngine.GameObject.Find("Player");
System.Func<string,int> countEnabled = (containerName) => {
  var t = player.transform.Find(containerName);
  if(t==null) return -1;
  int n=0;
  for(int i=0;i<t.childCount;i++){ var r=t.GetChild(i).GetComponent<UnityEngine.Renderer>(); if(r!=null&&r.enabled) n++; }
  return n;
};
return new {
  weaponVisible = countEnabled("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand/R_hand_container"),
  shieldVisible = countEnabled("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 L Clavicle/Bip001 L UpperArm/Bip001 L Forearm/Bip001 L Hand/L_shield_container")
};
```
Expected: weaponVisible==0, shieldVisible==0（初始空手）。注意：此 countEnabled 也会把 Hitbox 子物体算进去——Hitbox 无 Renderer，不影响计数。

- [ ] **Step 3: 模拟装备 axe_A 并断言**

`execute_code`：
```csharp
var em = RPG.Player.EquipmentManager.Instance;
var axe = System.Array.Find(em.AllDefs, d => d!=null && d.ItemId=="axe_A");
em.Equip(axe);
var player = UnityEngine.GameObject.Find("Player");
var hand = player.transform.Find("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand/R_hand_container");
int enabled=0; string which="";
for(int i=0;i<hand.childCount;i++){ var c=hand.GetChild(i); var r=c.GetComponent<UnityEngine.Renderer>(); if(r!=null&&r.enabled){enabled++; which=c.name;} }
return new { equippedId = em.Current.TryGetValue("Weapon", out var id)?id:null, enabledCount=enabled, whichMesh=which };
```
Expected: equippedId=="axe_A", enabledCount==1, whichMesh=="BRB_weapon_axe_A"。

- [ ] **Step 4: 模拟换 sword_A（替换换装）**

`execute_code`：
```csharp
var em = RPG.Player.EquipmentManager.Instance;
var sword = System.Array.Find(em.AllDefs, d => d!=null && d.ItemId=="sword_A");
em.Equip(sword);
var player = UnityEngine.GameObject.Find("Player");
var hand = player.transform.Find("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand/R_hand_container");
int enabled=0; string which="";
for(int i=0;i<hand.childCount;i++){ var c=hand.GetChild(i); var r=c.GetComponent<UnityEngine.Renderer>(); if(r!=null&&r.enabled){enabled++; which=c.name;} }
return new { equippedId = em.Current.TryGetValue("Weapon", out var id)?id:null, enabledCount=enabled, whichMesh=which };
```
Expected: equippedId=="sword_A", enabledCount==1, whichMesh=="BRB_weapon_sword_A"（旧 axe_A 已隐藏，无叠加）。

- [ ] **Step 5: 模拟装备/换盾牌**

`execute_code`：
```csharp
var em = RPG.Player.EquipmentManager.Instance;
var sb = System.Array.Find(em.AllDefs, d => d!=null && d.ItemId=="shield_B");
em.Equip(sb);
var player = UnityEngine.GameObject.Find("Player");
var sc = player.transform.Find("Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 L Clavicle/Bip001 L UpperArm/Bip001 L Forearm/Bip001 L Hand/L_shield_container");
int enabled=0; string which="";
for(int i=0;i<sc.childCount;i++){ var c=sc.GetChild(i); var r=c.GetComponent<UnityEngine.Renderer>(); if(r!=null&&r.enabled){enabled++; which=c.name;} }
return new { equippedId = em.Current.TryGetValue("Shield", out var id)?id:null, enabledCount=enabled, whichMesh=which };
```
Expected: equippedId=="shield_B", enabledCount==1, whichMesh=="BRB_Shield_B"。

- [ ] **Step 6: 断言 Hitbox 常驻可被 MeleeAttack 找到**

`execute_code`：
```csharp
var player = UnityEngine.GameObject.Find("Player");
var ma = player.GetComponent<RPG.Player.MeleeAttack>();
// MeleeAttack.Hitbox 用 GetComponentInChildren<WeaponHitbox>(true)
var wh = player.GetComponentInChildren<RPG.Player.WeaponHitbox>(true);
return new { hitboxFound = wh!=null, colliderAssigned = wh!=null && wh.HitBox!=null };
```
Expected: hitboxFound==true, colliderAssigned==true。

- [ ] **Step 7: 退出 Play 模式**

`manage_editor` action=stop。

- [ ] **Step 8: 提交（跳过）**

---

## Self-Review

**1. Spec coverage:**
- 3.1 EquipmentDef 改 MeshName → Task 1 ✓
- 3.2 EquipmentManager 重写 → Task 3 ✓
- 3.3 Hitbox 常驻 → Task 4 ✓
- 3.4 预览实时更新（零代码改动，由架构修复）→ Task 6 Step 3-5 在 Play 中验证装备切换；预览 UI 的实时性由用户在 Play 中按 B 手动确认（计划不自动驱动 B 键，因 execute_code 无法跨帧稳定模拟 GetKeyDown）。
- 3.5 资产更新 → Task 2 ✓；删 Axe_A_Equipped → Task 5 ✓；Player 预制体 → Task 4 ✓
- 验收标准 1-8 → Task 6 覆盖 1/2/3/4/5/7/8；验收 6（背包打开状态下预览实时更新）由用户手动确认。

**2. Placeholder scan:** 无 TBD/TODO；所有代码块完整。

**3. Type consistency:** `Equip(EquipmentDef)`/`Unequip(string)`/`Current`/`FindDef`/`EquipmentChanged` 与既有 InventoryPanel 调用一致；`MeshName` 在 Task 1 定义、Task 2 赋值、Task 3 读取，拼写一致。

**已知限制：** execute_code 是同步单帧，无法可靠模拟 `Input.GetKeyDown(KeyCode.B)` 跨帧。因此「打开背包后按 B 看预览实时更新」这一条 UI 交互由用户在 Play 模式手动确认；自动验证覆盖底层 Equip 切换逻辑（预览实时性在架构上已由「网格是玩家子树、打开时整树挪到 Preview 层、每帧 Render」保证）。

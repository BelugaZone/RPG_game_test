# 存档系统重做 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 将单槽 PlayerPrefs 存档重做为 3 槽位 + ESC 暂停菜单 + 存档点方块交互存档。

**Architecture:** 数据层（Core: `SaveSystem`/`SaveData`/`SaveMeta`）+ 捕获恢复层（Player: `SaveApplier`）+ UI 层（UI: 栈式 `UIManager`、`PauseMenuPanel`、`SaveSlotPanel`、`PauseMenuTrigger`）+ 交互层（Interaction: `SavePoint` 发 `SavePointTriggered` 事件）。跨程序集通信用反射桥接（Core→Player）和 EventBus（Interaction→UI），避免成环。

**Tech Stack:** Unity 2022.1.9f1c1, C#, TMPro, NUnit（EditMode 测试）, Unity MCP（场景搭建）。

## Global Constraints

- 程序集分层不可破坏：`RPG.Core` 不引用 Player/UI；`RPG.Interaction` 不引用 UI（UI 已引用 Interaction，反向成环）。跨层用反射或 EventBus。
- 存储用 PlayerPrefs，槽位 key `RPG_Save_1/2/3`，元信息 key `RPG_SaveMeta`。
- 所有 UI 面板继承 `UIPanel`（CanvasGroup 淡入淡出），不接受直接 SetActive 无过渡。
- UI 与 3C 互斥：打开面板 push `InputContext.UI`，关闭 pop。
- 暂停菜单打开 `Time.timeScale = 0`，关闭恢复 1。
- Console 无红色报错。
- 提交信息末尾加 `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`。

## File Structure

| 文件 | 程序集 | 责任 |
|---|---|---|
| `Assets/RPG/Scripts/Core/SaveSystem.cs` | Core | `SaveData`/`SaveMeta` + 多槽读写 |
| `Assets/RPG/Scripts/Player/SaveApplier.cs` | Player | 捕获/恢复玩家，按槽位保存 |
| `Assets/RPG/Scripts/Core/SceneLoader.cs` | Core | 场景加载 + 按槽位应用存档 |
| `Assets/RPG/Scripts/UI/UIManager.cs` | UI | 栈式面板管理 |
| `Assets/RPG/Scripts/UI/SaveSlotPanel.cs` | UI | 3 槽位存/读面板 |
| `Assets/RPG/Scripts/UI/PauseMenuPanel.cs` | UI | ESC 暂停菜单 |
| `Assets/RPG/Scripts/UI/PauseMenuTrigger.cs` | UI | ESC 监听 |
| `Assets/RPG/Scripts/UI/ItemPickedUp/SavePointTriggered.cs` | UIMessages | 存档点事件 |
| `Assets/RPG/Scripts/Interaction/SavePoint.cs` | Interaction | 存档点交互物 |
| `Assets/RPG/Scripts/UI/MainMenuPanel.cs` | UI | 主菜单（继续改槽位） |
| `Assets/RPG/Tests/SaveSystemTests.cs` | Tests | SaveSystem 槽位逻辑测试 |
| `Assets/RPG/Tests/UIManagerStackTests.cs` | Tests | UIManager 栈测试 |

---

### Task 1: SaveSystem 多槽位存储（Core）

**Files:**
- Modify: `Assets/RPG/Scripts/Core/SaveSystem.cs`
- Test: `Assets/RPG/Tests/SaveSystemTests.cs`
- Modify: `Assets/RPG/Tests/RPG.Tests.asmdef`（加 RPG.Core 引用）

**Interfaces:**
- Produces: `SaveData`（含 `string saveTime`）、`SaveMeta`、`SaveSystem.HasSlot(int)`/`LoadSlot(int)`/`WriteSlot(int,SaveData)`/`ClearSlot(int)`/`GetMeta()`/`ClearAll()`。槽位编号 1..3。

- [ ] **Step 1: 加 RPG.Core 引用到测试 asmdef**

修改 `Assets/RPG/Tests/RPG.Tests.asmdef`，`references` 加 `"RPG.Core"`：

```json
"references": ["RPG.UI", "RPG.Data", "UnityEngine", "RPG.Core"],
```

- [ ] **Step 2: 写失败测试**

创建 `Assets/RPG/Tests/SaveSystemTests.cs`：

```csharp
using NUnit.Framework;
using RPG.Core;
namespace RPG.Tests
{
    public class SaveSystemTests
    {
        const int S1 = 1, S2 = 2, S3 = 3;

        [SetUp]
        public void ClearAllSlots()
        {
            // 用反射拿到静态 Instance 不现实（SaveSystem 是 MonoBehaviour），
            // 改为直接操作 PlayerPrefs key，与 SaveSystem 内部 key 一致来测公开 API。
            // 这里先清干净。
            PlayerPrefs.DeleteKey("RPG_Save_1");
            PlayerPrefs.DeleteKey("RPG_Save_2");
            PlayerPrefs.DeleteKey("RPG_Save_3");
            PlayerPrefs.DeleteKey("RPG_SaveMeta");
        }

        // SaveSystem 是 MonoBehaviour 单例；测试里 new GameObject 挂上。
        SaveSystem Make()
        {
            var go = new GameObject("savetest");
            return go.AddComponent<SaveSystem>();
        }

        [Test]
        public void EmptySlot_HasSlotFalse()
        {
            var s = Make();
            Assert.False(s.HasSlot(S1));
        }

        [Test]
        public void WriteSlot_ThenHasSlotTrue_AndLoadReturnsData()
        {
            var s = Make();
            var d = new SaveData { pos = new[] { 1f, 2f, 3f }, rotY = 42f, hp = 77, scene = "Main", saveTime = "2026-07-25 10:00" };
            s.WriteSlot(S2, d);
            Assert.True(s.HasSlot(S2));
            var loaded = s.LoadSlot(S2);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(42f, loaded.rotY);
            Assert.AreEqual(77, loaded.hp);
            Assert.AreEqual("Main", loaded.scene);
            Assert.AreEqual("2026-07-25 10:00", loaded.saveTime);
        }

        [Test]
        public void GetMeta_ReflectsWrittenSlots()
        {
            var s = Make();
            s.WriteSlot(S1, new SaveData { scene = "Main", saveTime = "T1" });
            s.WriteSlot(S3, new SaveData { scene = "Forest", saveTime = "T3" });
            var meta = s.GetMeta();
            Assert.True(meta.exists[0]);
            Assert.False(meta.exists[1]);
            Assert.True(meta.exists[2]);
            Assert.AreEqual("Main", meta.scene[0]);
            Assert.AreEqual("Forest", meta.scene[2]);
            Assert.AreEqual("T1", meta.time[0]);
        }

        [Test]
        public void ClearSlot_RemovesSlot()
        {
            var s = Make();
            s.WriteSlot(S1, new SaveData { scene = "Main", saveTime = "T" });
            s.ClearSlot(S1);
            Assert.False(s.HasSlot(S1));
            var meta = s.GetMeta();
            Assert.False(meta.exists[0]);
        }

        [Test]
        public void LoadSlot_Empty_ReturnsNull()
        {
            var s = Make();
            Assert.IsNull(s.LoadSlot(S1));
        }
    }
}
```

- [ ] **Step 3: 运行测试确认失败**

Run: `mcp__UnityMCP__run_tests` mode=EditMode, assembly RPG.Tests
Expected: FAIL（`HasSlot` 等方法不存在 / `saveTime` 字段不存在）

- [ ] **Step 4: 重写 SaveSystem 实现**

完全替换 `Assets/RPG/Scripts/Core/SaveSystem.cs`：

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    [System.Serializable]
    public class SaveData
    {
        public float[] pos = new float[3];
        public float rotY;
        public string[] equipSlots = new string[0];
        public string[] equipIds = new string[0];
        public int hp;
        public string scene;
        public string saveTime;
    }

    [System.Serializable]
    public class SaveMeta
    {
        public string[] time = new string[3];
        public string[] scene = new string[3];
        public bool[] exists = new bool[3];
    }

    /// <summary>3 槽位存档（PlayerPrefs）。槽位编号 1..3。</summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        const int SlotCount = 3;
        const string MetaKey = "RPG_SaveMeta";

        static string SlotKey(int slot) => "RPG_Save_" + slot;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        bool ValidSlot(int slot) => slot >= 1 && slot <= SlotCount;

        public bool HasSlot(int slot) => ValidSlot(slot) && PlayerPrefs.HasKey(SlotKey(slot));

        public SaveData LoadSlot(int slot)
        {
            if (!HasSlot(slot)) return null;
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SlotKey(slot))); }
            catch (System.Exception e) { Debug.LogWarning("[SaveSystem] 槽" + slot + "解析失败: " + e.Message); return null; }
        }

        public void WriteSlot(int slot, SaveData d)
        {
            if (!ValidSlot(slot) || d == null) return;
            PlayerPrefs.SetString(SlotKey(slot), JsonUtility.ToJson(d));
            PlayerPrefs.Save();
            WriteMeta(slot, d);
        }

        public void ClearSlot(int slot)
        {
            if (!ValidSlot(slot)) return;
            PlayerPrefs.DeleteKey(SlotKey(slot));
            PlayerPrefs.Save();
            WriteMeta(slot, null);
        }

        public void ClearAll()
        {
            for (int i = 1; i <= SlotCount; i++) { PlayerPrefs.DeleteKey(SlotKey(i)); }
            PlayerPrefs.DeleteKey(MetaKey);
            PlayerPrefs.Save();
        }

        /// <summary>读取三槽元信息（时间/场景/是否存在）。</summary>
        public SaveMeta GetMeta()
        {
            var meta = LoadMeta();
            // 以实际 key 存在性为准，校正 exists
            for (int i = 0; i < SlotCount; i++)
                meta.exists[i] = PlayerPrefs.HasKey(SlotKey(i + 1));
            return meta;
        }

        SaveMeta LoadMeta()
        {
            if (!PlayerPrefs.HasKey(MetaKey)) return new SaveMeta();
            try { return JsonUtility.FromJson<SaveMeta>(PlayerPrefs.GetString(MetaKey)); }
            catch { return new SaveMeta(); }
        }

        void WriteMeta(int slot, SaveData d)
        {
            var meta = LoadMeta();
            int i = slot - 1;
            if (d != null)
            {
                meta.time[i] = d.saveTime ?? "";
                meta.scene[i] = d.scene ?? "";
                meta.exists[i] = true;
            }
            else
            {
                meta.time[i] = "";
                meta.scene[i] = "";
                meta.exists[i] = false;
            }
            PlayerPrefs.SetString(MetaKey, JsonUtility.ToJson(meta));
            PlayerPrefs.Save();
        }
    }
}
```

- [ ] **Step 5: 运行测试确认通过**

Run: `mcp__UnityMCP__run_tests` mode=EditMode, assembly RPG.Tests
Expected: PASS（5 个 SaveSystemTests 全过）

- [ ] **Step 6: 提交**

```bash
git add Assets/RPG/Scripts/Core/SaveSystem.cs Assets/RPG/Tests/SaveSystemTests.cs Assets/RPG/Tests/RPG.Tests.asmdef
git commit -m "$(cat <<'EOF'
feat(save): 3-slot SaveSystem with meta (replaces single-slot)

PlayerPrefs keys RPG_Save_1/2/3 + RPG_SaveMeta; removes OnApplicationQuit
autosave and PendingData.

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: SaveApplier 适配槽位 API（Player）

**Files:**
- Modify: `Assets/RPG/Scripts/Player/SaveApplier.cs`

**Interfaces:**
- Consumes: `SaveSystem.WriteSlot(int, SaveData)`、`SaveData.saveTime`（Task 1）。
- Produces: `SaveApplier.Save(int slot, string scene)`、`Apply(SaveData)`（签名不变，供反射桥接）。

- [ ] **Step 1: 重写 SaveApplier**

替换 `Assets/RPG/Scripts/Player/SaveApplier.cs`：

```csharp
using System.Collections.Generic;
using UnityEngine;
using RPG.Core;

namespace RPG.Player
{
    /// <summary>存档桥接：捕获玩家数据写入指定槽位；从 SaveData 恢复玩家。</summary>
    public class SaveApplier : MonoBehaviour
    {
        public static SaveApplier Instance { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public static void CreateOnSystems()
        {
            if (Instance != null) return;
            var systems = GameObject.Find("Systems");
            if (systems != null) systems.AddComponent<SaveApplier>();
        }

        /// <summary>采集当前玩家数据并写入指定槽位（1..3）。</summary>
        public void Save(int slot, string scene)
        {
            var p = PlayerController.Instance;
            if (p == null) { Debug.LogWarning("[SaveApplier] 无 PlayerController，跳过保存。"); return; }
            var d = Capture(p);
            d.scene = scene;
            d.saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            if (SaveSystem.Instance != null) SaveSystem.Instance.WriteSlot(slot, d);
        }

        /// <summary>从存档恢复位置/朝向/HP/装备。场景切换后由 SceneLoader 反射调用。</summary>
        public void Apply(SaveData d)
        {
            if (d == null) return;
            var p = PlayerController.Instance;
            if (p == null) { Debug.LogWarning("[SaveApplier] 无 PlayerController，无法应用存档。"); return; }
            if (d.pos != null && d.pos.Length >= 3)
                p.Teleport(new Vector3(d.pos[0], d.pos[1], d.pos[2]), d.rotY);
            if (Camera.main != null)
            {
                var cf = Camera.main.GetComponent<CameraFollow>();
                if (cf != null) cf.SyncYaw(d.rotY);
            }
            if (GameState.Instance != null)
                GameState.Instance.PlayerHP = d.hp;

            var em = p.GetComponent<EquipmentManager>();
            if (em != null && d.equipSlots != null && d.equipIds != null)
            {
                int n = Mathf.Min(d.equipSlots.Length, d.equipIds.Length);
                for (int i = 0; i < n; i++)
                {
                    var id = d.equipIds[i];
                    if (string.IsNullOrEmpty(id) || em.AllDefs == null) continue;
                    var def = System.Array.Find(em.AllDefs, x => x != null && x.ItemId == id);
                    if (def != null) em.Equip(def);
                }
            }
        }

        static SaveData Capture(PlayerController p)
        {
            var d = new SaveData
            {
                pos = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z },
                rotY = p.transform.eulerAngles.y,
                hp = GameState.Instance != null ? GameState.Instance.PlayerHP : 100
            };
            var em = p.GetComponent<EquipmentManager>();
            if (em != null && em.Current != null && em.Current.Count > 0)
            {
                var slots = new List<string>();
                var ids = new List<string>();
                foreach (var kv in em.Current) { slots.Add(kv.Key); ids.Add(kv.Value); }
                d.equipSlots = slots.ToArray();
                d.equipIds = ids.ToArray();
            }
            return d;
        }
    }
}
```

- [ ] **Step 2: 编译检查**

Run: `mcp__UnityMCP__refresh_unity` compile=request, wait_for_ready=true
Expected: 无编译错误（旧调用方 `Save(string)` / `CaptureForQuit` 已移除，需在 Task 3/8 修复剩余引用——此时 `SceneLoader`/`MainMenuPanel` 仍引用旧 API 会编译失败，本步骤先确认 SaveApplier 自身正确，Task 3 立即修 SceneLoader）。

> 注：此 Task 后项目暂时编译不过（SceneLoader/MainMenuPanel 引用旧 API），由 Task 3、Task 8 修复。若需每 Task 可编译，可把 Task 2/3/8 合并执行。

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Player/SaveApplier.cs
git commit -m "$(cat <<'EOF'
feat(save): SaveApplier.Save(slot, scene) + saveTime; drop CaptureForQuit

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: SceneLoader 按槽位加载（Core）

**Files:**
- Modify: `Assets/RPG/Scripts/Core/SceneLoader.cs`

**Interfaces:**
- Consumes: `SaveSystem.LoadSlot(int)`（Task 1）、`SaveApplier.Apply(SaveData)`（反射，Task 2）。
- Produces: `SceneLoader.PendingLoadSlot`（static int, -1=走 SpawnPoint）、`SceneLoader.LoadFromSlot(int)`。

- [ ] **Step 1: 重写 SceneLoader**

替换 `Assets/RPG/Scripts/Core/SceneLoader.cs`：

```csharp
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    /// <summary>异步场景加载 + Loading 进度条 + 出生点传送 + 槽位存档应用。</summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        /// <summary>-1=走 SpawnPoint；>=0=加载该槽位存档。</summary>
        public static int PendingLoadSlot = -1;

        void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public void LoadScene(string scene, string spawnPoint = "SpawnPoint")
        {
            StartCoroutine(LoadRoutine(scene, spawnPoint));
        }

        /// <summary>加载指定槽位存档：读槽位 scene，加载后应用。</summary>
        public void LoadFromSlot(int slot)
        {
            if (SaveSystem.Instance == null) return;
            var d = SaveSystem.Instance.LoadSlot(slot);
            if (d == null || string.IsNullOrEmpty(d.scene))
            {
                Debug.LogWarning("[SceneLoader] 槽" + slot + "无有效存档或场景名。");
                return;
            }
            PendingLoadSlot = slot;
            StartCoroutine(LoadRoutine(d.scene, "SpawnPoint"));
        }

        IEnumerator LoadRoutine(string scene, string spawnPoint)
        {
            if (InputRouter.Instance != null)
                InputRouter.Instance.PushContext(InputContext.Loading);

            object panel = FindLoadingPanel();
            PanelCall(panel, "Show", null);
            PanelSetProgress(panel, 0f);
            yield return null;

            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                PanelSetProgress(panel, op.progress / 0.9f);
                yield return null;
            }
            PanelSetProgress(panel, 1f);
            op.allowSceneActivation = true;
            yield return null;
            yield return null;

            if (PendingLoadSlot >= 0)
            {
                int slot = PendingLoadSlot;
                PendingLoadSlot = -1;
                if (SaveSystem.Instance != null)
                {
                    var d = SaveSystem.Instance.LoadSlot(slot);
                    SaveApplierBridge("Apply", d);
                }
            }
            else
            {
                var spawn = GameObject.Find(spawnPoint);
                if (spawn != null)
                    PlayerTeleport(spawn.transform.position, spawn.transform.eulerAngles.y);
            }

            PanelCall(panel, "Hide", null);
            if (InputRouter.Instance != null)
                InputRouter.Instance.PopContext();
        }

        static object FindLoadingPanel()
        {
            var t = System.Type.GetType("RPG.UI.LoadingPanel, RPG.UI");
            if (t == null) return null;
            return Resources.FindObjectsOfTypeAll(t) is { } all
                ? System.Array.Find(all, o => o is Component c && c.gameObject.scene.IsValid())
                : null;
        }

        static void PanelCall(object panel, string method, object arg)
        {
            if (panel == null) return;
            var m = panel.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
            m?.Invoke(panel, arg == null ? null : new[] { arg });
        }

        static void PanelSetProgress(object panel, float v)
        {
            if (panel == null) return;
            var m = panel.GetType().GetMethod("SetProgress", BindingFlags.Public | BindingFlags.Instance);
            m?.Invoke(panel, new object[] { v });
        }

        static void PlayerTeleport(Vector3 pos, float yaw)
        {
            var t = System.Type.GetType("RPG.Player.PlayerController, RPG.Player");
            if (t == null) return;
            var inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (inst == null) return;
            t.GetMethod("Teleport", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(inst, new object[] { pos, yaw });
        }

        static void SaveApplierBridge(string method, object arg)
        {
            var t = System.Type.GetType("RPG.Player.SaveApplier, RPG.Player");
            if (t == null) { Debug.LogWarning("[SceneLoader] 反射找不到 SaveApplier，跳过 " + method + "。"); return; }
            var inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (inst == null) { Debug.LogWarning("[SceneLoader] SaveApplier.Instance 为 null，跳过 " + method + "。"); return; }
            t.GetMethod(method, BindingFlags.Public | BindingFlags.Instance)?.Invoke(inst, new[] { arg });
        }
    }
}
```

- [ ] **Step 2: 编译检查**

Run: `mcp__UnityMCP__refresh_unity` compile=request, wait_for_ready=true
Expected: Core + Player 编译通过；UI 仍可能因 `MainMenuPanel` 引用旧 `PendingLoadSave`/`HasSave`/`Load`/`Clear` 失败（Task 8 修）。

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Core/SceneLoader.cs
git commit -m "$(cat <<'EOF'
feat(save): SceneLoader.LoadFromSlot + PendingLoadSlot (replaces bool)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: UIManager 栈式重构（UI）

**Files:**
- Modify: `Assets/RPG/Scripts/UI/UIManager.cs`
- Test: `Assets/RPG/Tests/UIManagerStackTests.cs`

**Interfaces:**
- Produces: `UIManager.Current`（栈顶 UIPanel）、`OpenPanel(UIPanel)`（push）、`ClosePanel()`（pop，重显下层）、`HasOpenPanel`。

- [ ] **Step 1: 写失败测试**

创建 `Assets/RPG/Tests/UIManagerStackTests.cs`：

```csharp
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using RPG.UI;
namespace RPG.Tests
{
    public class UIManagerStackTests
    {
        UIManager _mgr;
        UIPanel MakePanel(string name)
        {
            var go = new GameObject(name);
            var cg = go.AddComponent<CanvasGroup>();
            go.AddComponent<Canvas>();
            go.AddComponent<GraphicRaycaster>();
            var img = go.AddComponent<Image>();
            var p = go.AddComponent<TestPanel>();
            return p;
        }

        [SetUp]
        public void Setup()
        {
            var go = new GameObject("UIManager");
            _mgr = go.AddComponent<UIManager>();
            // UIManager.Awake 设 Instance
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mgr.gameObject);
        }

        [Test]
        public void OpenPanel_PushesAndShows()
        {
            var p = MakePanel("A");
            _mgr.OpenPanel(p);
            Assert.AreSame(p, _mgr.Current);
            Assert.True(p.IsOpen);
        }

        [Test]
        public void OpenPanel_HidesLowerLayer()
        {
            var a = MakePanel("A");
            var b = MakePanel("B");
            _mgr.OpenPanel(a);
            _mgr.OpenPanel(b);
            Assert.AreSame(b, _mgr.Current);
            Assert.False(a.IsOpen);   // 下层被隐藏
            Assert.True(b.IsOpen);
        }

        [Test]
        public void ClosePanel_ReShowsLowerLayer()
        {
            var a = MakePanel("A");
            var b = MakePanel("B");
            _mgr.OpenPanel(a);
            _mgr.OpenPanel(b);
            _mgr.ClosePanel();        // 关 B
            Assert.AreSame(a, _mgr.Current);
            Assert.True(a.IsOpen);    // 下层重显
            Assert.False(b.IsOpen);
        }

        [Test]
        public void ClosePanel_EmptyStack_NoOp()
        {
            Assert.DoesNotThrow(() => _mgr.ClosePanel());
            Assert.IsNull(_mgr.Current);
        }

        // 最小 UIPanel 子类，绕过需要 CanvasGroup 已配置
        public class TestPanel : UIPanel { }
    }
}
```

> 注：`UIPanel.Awake` 调 `SetClosedImmediate` 需要 `CanvasGroup`，`MakePanel` 已加。`UIManager.Awake` 仅设 Instance；测试里 `AddComponent` 会触发 Awake。若 `UIManager` 未 `DontDestroyOnLoad`，测试 `TearDown` 销毁即可。`OpenPanel` 内调 `InputRouter.Instance.PushContext` —— 测试环境无 InputRouter，需让 `OpenPanel` 容忍 null。在实现里加 `InputRouter.Instance?.PushContext(...)`。

- [ ] **Step 2: 运行测试确认失败**

Run: `mcp__UnityMCP__run_tests` mode=EditMode, assembly RPG.Tests
Expected: FAIL（`UIManager.Current` 不存在 / 旧单 `_current` 行为不符合栈语义——`OpenPanel_HidesLowerLayer` 下层 IsOpen 仍 true）

- [ ] **Step 3: 重写 UIManager**

替换 `Assets/RPG/Scripts/UI/UIManager.cs`：

```csharp
using System.Collections.Generic;
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>栈式面板管理：支持暂停菜单→槽位面板嵌套，关闭上层自动重显下层。</summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        readonly Stack<UIPanel> _stack = new Stack<UIPanel>();

        public UIPanel Current => _stack.Count > 0 ? _stack.Peek() : null;
        public bool HasOpenPanel => _stack.Count > 0;

        void Awake() { Instance = this; }

        public void OpenPanel(UIPanel p)
        {
            if (p == null) return;
            if (Current != null) Current.Hide();
            _stack.Push(p);
            p.Show();
            InputRouter.Instance?.PushContext(InputContext.UI);
        }

        public void ClosePanel()
        {
            if (_stack.Count == 0) return;
            var top = _stack.Pop();
            top.Hide();
            InputRouter.Instance?.PopContext();
            if (_stack.Count > 0) Current.Show();
        }
    }
}
```

- [ ] **Step 4: 运行测试确认通过**

Run: `mcp__UnityMCP__run_tests` mode=EditMode, assembly RPG.Tests
Expected: PASS（4 个 UIManagerStackTests 全过）

- [ ] **Step 5: 提交**

```bash
git add Assets/RPG/Scripts/UI/UIManager.cs Assets/RPG/Tests/UIManagerStackTests.cs
git commit -m "$(cat <<'EOF'
refactor(ui): UIManager stack-based panel nesting (push/pop + reshow)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 5: SavePointTriggered 事件 + SavePoint 交互物

**Files:**
- Create: `Assets/RPG/Scripts/UI/ItemPickedUp/SavePointTriggered.cs`
- Create: `Assets/RPG/Scripts/Interaction/SavePoint.cs`

**Interfaces:**
- Produces: `RPG.UIMessages.SavePointTriggered`（struct）、`SavePoint`（IInteractable，发事件）。

- [ ] **Step 1: 创建事件**

创建 `Assets/RPG/Scripts/UI/ItemPickedUp/SavePointTriggered.cs`：

```csharp
namespace RPG.UIMessages
{
    public struct SavePointTriggered { }
}
```

- [ ] **Step 2: 创建 SavePoint**

创建 `Assets/RPG/Scripts/Interaction/SavePoint.cs`：

```csharp
using UnityEngine;
using RPG.Core;
using RPG.UIMessages;
namespace RPG.Interaction
{
    /// <summary>存档点：靠近按 F 发 SavePointTriggered 事件，由 UI 侧打开存档面板。</summary>
    public class SavePoint : MonoBehaviour, IInteractable
    {
        public string GetHint() => "按 F 存档";
        public void Interact()
        {
            EventBus.Publish(new InteractHintChanged { Hint = "" });
            EventBus.Publish(new SavePointTriggered());
        }
    }
}
```

- [ ] **Step 3: 编译检查**

Run: `mcp__UnityMCP__refresh_unity` compile=request, wait_for_ready=true
Expected: 通过（Interaction 已引用 Core + UIMessages）

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/ItemPickedUp/SavePointTriggered.cs Assets/RPG/Scripts/Interaction/SavePoint.cs
git commit -m "$(cat <<'EOF'
feat(save): SavePoint interactable + SavePointTriggered event

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 6: SaveSlotPanel（UI）

**Files:**
- Create: `Assets/RPG/Scripts/UI/SaveSlotPanel.cs`

**Interfaces:**
- Consumes: `SaveSystem.GetMeta()`/`LoadSlot`/`WriteSlot`（Task 1）、`SaveApplier.Save(int,string)`（Task 2，反射或直接引用——UI 已引用 Player，可直接调 `SaveApplier.Instance.Save`）、`SceneLoader.LoadFromSlot(int)`（Task 3）、`SavePointTriggered`（Task 5）。
- Produces: `SaveSlotPanel.OpenSave()`/`OpenLoad()`。

- [ ] **Step 1: 创建 SaveSlotPanel**

创建 `Assets/RPG/Scripts/UI/SaveSlotPanel.cs`：

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Player;
using RPG.UIMessages;
using UnityEngine.SceneManagement;

namespace RPG.UI
{
    /// <summary>3 槽位存/读面板。Save 模式写入指定槽；Load 模式加载指定槽。</summary>
    public class SaveSlotPanel : UIPanel
    {
        public enum SlotMode { Save, Load }

        [System.Serializable]
        public class SlotUI
        {
            public Button Button;
            public TMP_Text Label;
        }

        [Header("Slots (1..3)")]
        public SlotUI[] Slots = new SlotUI[3];

        [Header("Confirm")]
        public GameObject ConfirmDialog;        // 覆盖确认弹窗
        public TMP_Text ConfirmText;
        public Button ConfirmYes;
        public Button ConfirmNo;

        [Header("Feedback")]
        public TMP_Text StatusText;              // "已保存" 反馈

        SlotMode _mode;
        int _pendingSlot;                         // 确认弹窗等待的槽位
        Coroutine _statusRoutine;

        void OnEnable() { EventBus.Subscribe<SavePointTriggered>(OnSavePoint); }
        void OnDisable() { EventBus.Unsubscribe<SavePointTriggered>(OnSavePoint); }

        void OnSavePoint(SavePointTriggered _)
        {
            if (!IsOpen && !UIManager.Instance.HasOpenPanel)
            {
                UIManager.Instance.OpenPanel(this);
                OpenSave();
            }
        }

        public void OpenSave() { _mode = SlotMode.Save; Refresh(); }
        public void OpenLoad() { _mode = SlotMode.Load; Refresh(); }

        protected override void OnEnable() { /* 父类无 OnEnable，避免冲突；订阅在上方 */ }
        // 注：UIPanel 无 OnEnable；上面已用 OnEnable 订阅。重复声明会冲突，删除本行实现。
    }
}
```

> 上面 `OnEnable` 重复声明是已知陷阱——实现时**只保留一个 `OnEnable`**（订阅事件），不要写第二个。最终实现：

最终 `Assets/RPG/Scripts/UI/SaveSlotPanel.cs`：

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Player;
using RPG.UIMessages;
using UnityEngine.SceneManagement;

namespace RPG.UI
{
    public class SaveSlotPanel : UIPanel
    {
        public enum SlotMode { Save, Load }

        [System.Serializable]
        public class SlotUI
        {
            public Button Button;
            public TMP_Text Label;
        }

        [Header("Slots (1..3)")]
        public SlotUI[] Slots = new SlotUI[3];

        [Header("Confirm")]
        public GameObject ConfirmDialog;
        public TMP_Text ConfirmText;
        public Button ConfirmYes;
        public Button ConfirmNo;

        [Header("Feedback")]
        public TMP_Text StatusText;

        SlotMode _mode;
        int _pendingSlot;
        Coroutine _statusRoutine;

        void OnEnable() { EventBus.Subscribe<SavePointTriggered>(OnSavePoint); }
        void OnDisable() { EventBus.Unsubscribe<SavePointTriggered>(OnSavePoint); }

        void OnSavePoint(SavePointTriggered _)
        {
            if (!IsOpen && !UIManager.Instance.HasOpenPanel)
            {
                UIManager.Instance.OpenPanel(this);
                OpenSave();
            }
        }

        public void OpenSave() { _mode = SlotMode.Save; ShowConfirm(false); Refresh(); }
        public void OpenLoad() { _mode = SlotMode.Load; ShowConfirm(false); Refresh(); }

        public void OnSlotClicked(int slot)
        {
            if (slot < 1 || slot > 3) return;
            if (_mode == SlotMode.Load)
            {
                if (SaveSystem.Instance == null || !SaveSystem.Instance.HasSlot(slot)) return;
                Time.timeScale = 1f;
                SceneLoader.Instance.LoadFromSlot(slot);
                return;
            }
            // Save 模式：已有档 → 二次确认；空槽直接存
            if (SaveSystem.Instance != null && SaveSystem.Instance.HasSlot(slot))
            {
                _pendingSlot = slot;
                if (ConfirmText != null) ConfirmText.text = "覆盖槽位 " + slot + " 的存档？";
                ShowConfirm(true);
            }
            else DoSave(slot);
        }

        public void OnConfirmYes()
        {
            ShowConfirm(false);
            DoSave(_pendingSlot);
        }

        public void OnConfirmNo() { ShowConfirm(false); }

        void DoSave(int slot)
        {
            if (SaveApplier.Instance != null)
                SaveApplier.Instance.Save(slot, SceneManager.GetActiveScene().name);
            Refresh();
            ShowStatus("已保存到槽位 " + slot);
        }

        void ShowConfirm(bool show)
        {
            if (ConfirmDialog != null) ConfirmDialog.SetActive(show);
        }

        void ShowStatus(string msg)
        {
            if (StatusText == null) return;
            StatusText.text = msg;
            if (_statusRoutine != null) StopCoroutine(_statusRoutine);
            _statusRoutine = StartCoroutine(ClearStatus(1.5f));
        }

        IEnumerator ClearStatus(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (StatusText != null) StatusText.text = "";
        }

        void Refresh()
        {
            if (Slots == null) return;
            SaveMeta meta = SaveSystem.Instance != null ? SaveSystem.Instance.GetMeta() : new SaveMeta();
            for (int i = 0; i < Slots.Length; i++)
            {
                var s = Slots[i];
                if (s?.Button == null) continue;
                int slot = i + 1;
                bool exists = i < meta.exists.Length && meta.exists[i];
                string time = i < meta.time.Length ? (meta.time[i] ?? "") : "";
                string scene = i < meta.scene.Length ? (meta.scene[i] ?? "") : "";
                if (s.Label != null)
                    s.Label.text = exists ? ("槽 " + slot + "\n" + time + "\n" + scene) : ("槽 " + slot + "\n（空）");
                if (_mode == SlotMode.Load) s.Button.interactable = exists;
                else s.Button.interactable = true;
            }
        }

        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (!IsOpen) return;
            if (InputRouter.Instance.EscapePressed && UIManager.Instance.Current == this)
            {
                if (ConfirmDialog != null && ConfirmDialog.activeSelf) ShowConfirm(false);
                else UIManager.Instance.ClosePanel();
            }
        }
    }
}
```

- [ ] **Step 2: 编译检查**

Run: `mcp__UnityMCP__refresh_unity` compile=request, wait_for_ready=true
Expected: 通过（UI 引用 Player/Core/UIMessages，OK）

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/UI/SaveSlotPanel.cs
git commit -m "$(cat <<'EOF'
feat(save): SaveSlotPanel — 3-slot save/load UI with confirm + feedback

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 7: PauseMenuPanel + PauseMenuTrigger（UI）

**Files:**
- Create: `Assets/RPG/Scripts/UI/PauseMenuPanel.cs`
- Create: `Assets/RPG/Scripts/UI/PauseMenuTrigger.cs`

**Interfaces:**
- Consumes: `UIManager`（Task 4）、`SceneLoader.LoadScene`（Task 3）、`SaveSlotPanel.OpenSave/OpenLoad`（Task 6）。
- Produces: `PauseMenuPanel`、`PauseMenuTrigger`。

- [ ] **Step 1: 创建 PauseMenuPanel**

创建 `Assets/RPG/Scripts/UI/PauseMenuPanel.cs`：

```csharp
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>ESC 暂停菜单：继续/存档/加载/返回主菜单。打开时冻结世界。</summary>
    public class PauseMenuPanel : UIPanel
    {
        public SaveSlotPanel SaveSlots;

        public void OnContinue()
        {
            Time.timeScale = 1f;
            UIManager.Instance.ClosePanel();
        }

        public void OnSave()
        {
            if (SaveSlots == null) return;
            UIManager.Instance.OpenPanel(SaveSlots);
            SaveSlots.OpenSave();
        }

        public void OnLoad()
        {
            if (SaveSlots == null) return;
            UIManager.Instance.OpenPanel(SaveSlots);
            SaveSlots.OpenLoad();
        }

        public void OnReturnToMenu()
        {
            Time.timeScale = 1f;
            UIManager.Instance.ClosePanel();
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("MainMenu");
        }
    }
}
```

- [ ] **Step 2: 创建 PauseMenuTrigger**

创建 `Assets/RPG/Scripts/UI/PauseMenuTrigger.cs`：

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>监听 ESC：Gameplay 时打开暂停菜单；暂停菜单为栈顶时关闭。</summary>
    public class PauseMenuTrigger : MonoBehaviour
    {
        public PauseMenuPanel PausePanel;

        void Update()
        {
            if (InputRouter.Instance == null || PausePanel == null) return;
            if (!InputRouter.Instance.EscapePressed) return;

            if (InputRouter.Instance.Current == InputContext.Gameplay)
            {
                Time.timeScale = 0f;
                UIManager.Instance.OpenPanel(PausePanel);
            }
            else if (InputRouter.Instance.Current == InputContext.UI
                     && UIManager.Instance.Current == PausePanel)
            {
                Time.timeScale = 1f;
                UIManager.Instance.ClosePanel();
            }
        }
    }
}
```

- [ ] **Step 3: 编译检查**

Run: `mcp__UnityMCP__refresh_unity` compile=request, wait_for_ready=true
Expected: 通过

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/PauseMenuPanel.cs Assets/RPG/Scripts/UI/PauseMenuTrigger.cs
git commit -m "$(cat <<'EOF'
feat(save): PauseMenuPanel + PauseMenuTrigger (ESC pause, freeze world)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 8: MainMenuPanel 适配槽位（UI）

**Files:**
- Modify: `Assets/RPG/Scripts/UI/MainMenuPanel.cs`

**Interfaces:**
- Consumes: `SaveSystem.GetMeta()`（Task 1）、`SaveSlotPanel.OpenLoad`（Task 6）。
- Removes: 旧 `SaveSystem.HasSave/Load/Clear`、`SceneLoader.PendingLoadSave` 引用。

- [ ] **Step 1: 重写 MainMenuPanel**

替换 `Assets/RPG/Scripts/UI/MainMenuPanel.cs`：

```csharp
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;
namespace RPG.UI
{
    /// <summary>主菜单：新游戏/继续游戏(选槽)/退出。继续走槽位选择。</summary>
    public class MainMenuPanel : UIPanel
    {
        public Button ContinueButton;
        public SaveSlotPanel SaveSlots;

        void Start()
        {
            Show();
            if (InputRouter.Instance != null)
                InputRouter.Instance.PushContext(InputContext.UI);

            if (ContinueButton != null)
            {
                bool any = false;
                if (SaveSystem.Instance != null)
                {
                    var meta = SaveSystem.Instance.GetMeta();
                    any = meta.exists[0] || meta.exists[1] || meta.exists[2];
                }
                ContinueButton.interactable = any;
            }
        }

        void OnDestroy()
        {
            if (InputRouter.Instance != null)
                InputRouter.Instance.PopContext();
        }

        public void OnNewGame()
        {
            // 新游戏不清档；走 SpawnPoint
            SceneLoader.PendingLoadSlot = -1;
            SceneLoader.Instance.LoadScene("Main");
        }

        public void OnContinue()
        {
            if (SaveSlots == null) return;
            UIManager.Instance.OpenPanel(SaveSlots);
            SaveSlots.OpenLoad();
        }

        public void OnQuit() => Application.Quit();
    }
}
```

- [ ] **Step 2: 全量编译检查**

Run: `mcp__UnityMCP__refresh_unity` compile=request, wait_for_ready=true
Expected: 全项目编译通过（无旧 API 残留引用）

Run: `mcp__UnityMCP__read_console` types=["error"]
Expected: 0 error

- [ ] **Step 3: 运行全部 EditMode 测试**

Run: `mcp__UnityMCP__run_tests` mode=EditMode, assembly RPG.Tests
Expected: 全过

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/UI/MainMenuPanel.cs
git commit -m "$(cat <<'EOF'
feat(save): MainMenu continue → slot selection; new game keeps saves

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 9: Main 场景搭建（PauseMenuPanel + SaveSlotPanel + SavePoint + Trigger）

**Files:** 场景 `Assets/RPG/Scenes/Main.unity`（无脚本改动）

**Interfaces:** 消费 Task 6/7/5 产出的组件。

- [ ] **Step 1: 确认 Main 场景已有 UIManager + Canvas**

Run: `mcp__UnityMCP__find_gameobjects` search_method=by_name search_term="UIManager" （在 Main 场景）
若不存在 UIManager 物体，需在 Canvas 上挂 `UIManager`。用 `mcp__UnityMCP__manage_components` action=add。

- [ ] **Step 2: 创建 PauseMenuPanel UI**

用 `mcp__UnityMCP__manage_gameobject` action=create 在现有 UI Canvas 下创建 `PauseMenuPanel`（空物体 + CanvasGroup + 三个 Button：Continue/Save/Load/Return，标题 Text）。挂 `PauseMenuPanel` 组件。按钮 OnClick 绑定对应方法（用 `manage_components` set_property 或在 Editor 手动——MCP 绑定 OnClick 较繁琐，可留 Editor 手动步骤并记录）。

> 说明：按钮 OnClick 绑定 Unity 事件在 MCP 里不易脚本化，此步骤可拆为「MCP 创建物体+组件」+「人工在 Inspector 绑 OnClick」两部分。实施时优先 MCP 创建结构，OnClick 绑定若 MCP 不便则记录为人工步骤。

- [ ] **Step 3: 创建 SaveSlotPanel UI**

类似在 Canvas 下创建 `SaveSlotPanel`：3 个槽位 Button（各带 Label TMP_Text）+ ConfirmDialog（确认弹窗子物体，含 Yes/No 按钮 + 文本）+ StatusText。挂 `SaveSlotPanel` 组件，Inspector 配 `Slots[0..2]`、`ConfirmDialog`、`ConfirmText`、`ConfirmYes/No`、`StatusText`。槽位按钮 OnClick 绑 `OnSlotClicked(1/2/3)`，确认按钮绑 `OnConfirmYes/OnConfirmNo`。

- [ ] **Step 4: 互连 PauseMenuPanel↔SaveSlotPanel**

`PauseMenuPanel.SaveSlots` 拖入 SaveSlotPanel 引用。

- [ ] **Step 5: 创建 SavePoint 方块**

用 `mcp__UnityMCP__manage_gameobject` action=create primitive_type=Cube，位置在 SpawnPoint 附近（如 `(5, 0.5, 0)`），scale `(1,1,1)`。打 Tag `Interactable`（`manage_gameobject` tag="Interactable"）。挂 `BoxCollider`（isTrigger=true，`manage_components` set_property `isTrigger=true`）+ `SavePoint` 组件。给一个醒目材质（`manage_material` create + assign，亮黄/蓝）。

- [ ] **Step 6: 创建 PauseMenuTrigger**

在 Canvas 或 Systems 上挂 `PauseMenuTrigger` 组件，`PausePanel` 拖入 PauseMenuPanel 引用。

- [ ] **Step 7: 保存场景**

Run: `mcp__UnityMCP__manage_scene` action=save

- [ ] **Step 8: Play 模式冒烟验证**

Run: `mcp__UnityMCP__manage_editor` action=play
- ESC → 暂停菜单出现、世界冻结；再 ESC → 关闭、恢复。
- 走到方块 → 提示"按 F 存档" → F → 槽位面板（Save）打开。
- 选空槽 → "已保存" 反馈；选已有槽 → 确认弹窗。
- 暂停菜单"加载" → 选槽 → 场景重载、位置恢复。
- 暂停菜单"返回主菜单" → 切 MainMenu。
Run: `mcp__UnityMCP__manage_editor` action=stop
Run: `mcp__UnityMCP__read_console` types=["error"]
Expected: 0 error

- [ ] **Step 9: 提交**

```bash
git add Assets/RPG/Scenes/Main.unity
git commit -m "$(cat <<'EOF'
feat(save): wire Main scene — pause menu, slot panel, save-point cube

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 10: MainMenu 场景搭建（SaveSlotPanel for 继续选槽）

**Files:** 场景 `Assets/RPG/Scenes/MainMenu.unity`

- [ ] **Step 1: 确认 MainMenu 场景有 UIManager + Canvas**

Run: `mcp__UnityMCP__manage_scene` action=load path="Assets/RPG/Scenes/MainMenu.unity"
Run: `mcp__UnityMCP__find_gameobjects` search_method=by_name search_term="UIManager"

- [ ] **Step 2: 创建 SaveSlotPanel**

在 MainMenu Canvas 下创建 `SaveSlotPanel`（同 Task 9 Step 3 结构）。挂组件并配引用。

- [ ] **Step 3: 互连 MainMenuPanel↔SaveSlotPanel**

`MainMenuPanel.SaveSlots` 拖入新 SaveSlotPanel。

- [ ] **Step 4: 保存场景**

Run: `mcp__UnityMCP__manage_scene` action=save

- [ ] **Step 5: Play 模式验证**

Run: `mcp__UnityMCP__manage_editor` action=play
- 主菜单"继续游戏"（若有档可点）→ 槽位面板（Load）→ 选槽 → 加载 Main。
Run: `mcp__UnityMCP__manage_editor` action=stop
Run: `mcp__UnityMCP__read_console` types=["error"]
Expected: 0 error

- [ ] **Step 6: 提交**

```bash
git add Assets/RPG/Scenes/MainMenu.unity
git commit -m "$(cat <<'EOF'
feat(save): wire MainMenu scene — slot panel for continue

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>
EOF
)"
```

---

## Self-Review（已完成）

**Spec coverage:**
- §1 数据/存储层 → Task 1（SaveSystem）+ Task 2（SaveApplier）。
- §2 暂停菜单 UI → Task 4（UIManager 栈）+ Task 6（SaveSlotPanel）+ Task 7（PauseMenuPanel/Trigger）。
- §3 存档点方块 → Task 5（SavePoint+事件）+ Task 9 Step 5（场景方块）。
- §4 主菜单衔接 → Task 3（SceneLoader）+ Task 8（MainMenuPanel）+ Task 10（MainMenu 场景）。
- 取消退出自动存档 → Task 1（移除 OnApplicationQuit）。
- 暂停冻结世界 → Task 7（timeScale=0）。
- 二次确认 → Task 6（ConfirmDialog）。
- "新游戏不清档" → Task 8（OnNewGame 不调 Clear）。

**Placeholder scan:** Task 6 Step 1 含一段"已知陷阱"示范 + 最终正确实现——实施时**只用最终实现**，删除示范段。已用注释标明。

**Type consistency:** `SaveSystem.WriteSlot(int, SaveData)` / `LoadSlot(int)` / `HasSlot(int)` / `GetMeta()` 在 Task 1 定义，Task 2/6/8 调用签名一致。`SaveApplier.Save(int, string)` Task 2 定义，Task 6 调用一致。`SceneLoader.LoadFromSlot(int)` / `PendingLoadSlot` Task 3 定义，Task 6/8 调用一致。`UIManager.Current/OpenPanel/ClosePanel/HasOpenPanel` Task 4 定义，Task 6/7/8 调用一致。`SaveSlotPanel.OpenSave/OpenLoad/OnSlotClicked/OnConfirmYes/OnConfirmNo` Task 6 定义，Task 7/8 调用一致。

**已知风险：**
- Task 2/3 之间项目短暂编译不过（旧 API 残留），Task 8 后恢复。若执行者要求每步可编译，可合并 Task 2+3+8 为一批。
- 按钮 OnClick 绑定 MCP 不易脚本化，Task 9/10 可能含人工 Inspector 步骤。

## Task 12: 主菜单 + 全流程联调 + Build 验证

**Files:**
- Create: `Assets/RPG/Scripts/UI/MainMenuPanel.cs`

**Interfaces:**
- Consumes: `SceneLoader`, `SaveSystem`

- [ ] **Step 1: MainMenuPanel（开始新游戏 / 继续游戏 / 退出）**

```csharp
using UnityEngine;
using RPG.Core;
namespace RPG.UI
{
    public class MainMenuPanel : UIPanel
    {
        public void OnNewGame() => SceneLoader.Instance.LoadScene("Main");
        public void OnContinue()
        {
            var d = SaveSystem.Instance.Load();
            if (d != null) SceneLoader.Instance.LoadScene(d.scene);
        }
        public void OnQuit() => Application.Quit();
    }
}
```

- [ ] **Step 2: 全场景终审**

unity-mcp 逐项 Play 验证 10 条要求清单：
1. 可交互物件触发 ✓ 2. Layer/Tag 分类 ✓ 3. 目录结构 ✓ 4. 移动/跳跃/冲刺 ✓ 5. 三动画状态过渡 ✓ 6. 斜坡台阶 ✓ 7. 相机跟随+俯仰限制+不穿墙 ✓ 8. HUD/背包/换装 ✓ 9. 输入互斥 ✓ 10. 面板过渡动画 ✓
加分：攻击 ✓ 存档 ✓ 对话 ✓ 场景切换 ✓

- [ ] **Step 3: Build 验证**

`manage_build action=build target=windows64 output_path=Builds/RPG.exe`，跑 exe 确认无 Console 红色、全功能正常。

# RPG 项目实施进度

计划: docs/superpowers/plans/2026-07-23-rpg-implementation.md
子代理: .claude/agents/rpg-* (core/gameplay/ui/interaction/scene/reviewer)

## 进度
（任务完成时追加一行）
Task 0: complete (review clean, spec ✅ quality Approved, Player=8/Interactable=9/Environment=10)
Task 1: complete (InputRouter, review clean, spec ✅ quality Approved, Push/Pop+光标行为实测通过)
Task 2: complete (3C+相机, review clean, spec ✅ quality Approved, 3处防御性null检查增强)
Task 3: 产物完成 (Animator controller+BlendTree+5过渡已落盘并静态校验, spec 结构✅)
  ⚠️ 编辑器在 Play 验证阶段挂起(PID 59856), 端到端动画过渡待编辑器重启后人工补验
  ⚠️ 等待用户重启 Unity 后继续 Task 4
Task 3: complete (编辑器恢复在线, Task 4 Play 验证顺带通过, 动画状态机无红色)
Task 4: complete (review clean, spec ✅ quality Approved)
  Minor#1: InteractableHighlighter.cs 悬空未接线 — 终审时决定接线或剔除
  Minor#2: InteractionDetector.OnTriggerExit 不校验退出对象 — 重叠触发区提示提前消失(规格原样)
  回归项: F键交互实测(走近宝箱→F→音效+事件) 列入 Task 5 验证
Task 5: complete (review clean, spec ✅ quality Approved)
  Minor: UIManager.OpenPanel 无 null 防护 / UIPanel.Show 早于 Awake 时 Cg 为 null(规格原样)
  ⚠️ 观察项: 首次 Play InputRouter.Instance NRE 疑似 Bootstrap 竞态, 未复现, 后续任务留意
  人工回归项(累积): 走近宝箱F交互 / 0.2s淡入淡出运行期观感
Task 6: complete (静态审查 clean, spec ✅ quality Approved; Play 复验因 unity-mcp 桥接中断待编辑器恢复后补验)
  Minor#1: InventoryPanel 订阅 InventoryChanged 用 lambda 无退订(规格原样)
  Minor#2: Tooltip 跟随鼠标仅 Screen Space-Overlay 正确
  Minor#3: ItemDef Icon 均为空(灰底空格, 内容缺失非缺陷)
  ⚠️ unity-mcp 桥接中断, 需重启 Unity 恢复后补验: Task 6 Play 0-Error + B键 + 悬停 + 开箱进背包
Task 6 Play 复验: pass (编辑器重启后 Play 0-Error, 场景已保存; B键/悬停/开箱进背包仍为人工回归项)
Task 7: complete (review clean, spec ✅ quality Approved)
  结构变更: 6 个 asmdef (Core/Data/Player/Interaction/UI/UIMessages) 解 CS0234 与循环依赖; ItemPickedUp.cs 移至 UI/ItemPickedUp/
  骨骼: Weapon="Bip001 R Hand", Shield="Bip001 L Forearm" (Biped 命名)
  Minor: Equip 无 null 防护 / 面板 Update 退出 Play 瞬间 NRE(既有, 后续统一加防护)
  人工回归(累积): C键开合/点击换装/武器轴向目视/半透明面板观感/prefab 内部核对
Task 8: complete (1轮修复后复审 clean, spec ✅ quality Approved)
  修复: 动画事件直写 FBX.meta(manage_animation 静默失败) / MeleeAttack+WeaponHitbox null 防护 / prefab 子物体改名
  注意: 动画事件在 FBX importer 上, 重导入第三方 FBX 会丢失(已写入 meta 持久化)
  人工回归(累积): 左键挥砍命中音效+震屏 / 动画事件时机手感
Task 9: complete (1轮修复后复审 clean, spec ✅ quality Approved)
  修复: DialogueRequested 命名空间→RPG.UIMessages / Esc同帧互斥 / 空资产防护上移+Pop配平 / DialoguePanel 登记 UIManager.Panels
  内容项: TMP 默认字体无中文字形(对话显示方框) — 需中文 SDF 字体, 终审时处理
  ⚠️ 运行期重点回归: 按F开对话同帧二次Interact致Dialogue上下文残留(InteractionDetector) / 对话中按B/C栈错位(UIManager单面板模型)
  既有 error(非Task9): 8条攻击动画事件无接收者(武器未装备时) + 1条 Forest 未入 Build Settings(Task 11 解决)
Task 10: complete (review clean, spec ✅ quality Approved)
  架构: SaveSystem(Core, PlayerPrefs IO) + SaveApplier(Player, 反射挂接解环) + CameraFollow.SyncYaw
  冒烟 PASS: Teleport→Save→移走→Load→Apply 位置/朝向/HP 恢复; OnApplicationQuit 真实写盘
  Minor: 单例 Destroy(this) 而非 Destroy(gameObject) 不一致
  ⚠️ 技术债(终审前统一处理): OnApplicationQuit 顺序竞态 / 反射静默失败 / 退出Play NRE刷屏(MeleeAttack/两面板) / 5条missing script
  Task 11 接入点: 场景加载完成回调需调 SaveApplier.Apply
Task 11: complete (1项 Critical 修复后通过, spec ✅ quality Approved)
  修复: manage_build action=scenes 假成功未落盘 → 经 execute_code EditorBuildSettings.scenes + SaveAssets 落盘(Main 0/Forest 1 已核验)
  教训: manage_build scenes 返回值不可信, 需读 EditorBuildSettings.asset 核验
  方案: Player 跨场景=Player.prefab 双场景实例; LoadingPanel 双场景各一份; SceneLoader 反射桥接(Core 零引用); PendingLoadSave 供主菜单
  人工回归(累积): 传送往返/进度条/出生点/继续游戏恢复
Task 12(主菜单+技术债): complete (review clean, spec ✅ quality Approved)
  主菜单: MainMenu.unity(index 0), 三按钮持久接线, 无存档置灰; Build Settings MainMenu0/Main1/Forest2 已落盘核验
  技术债清零: 5处Update null防护 / 退出保存单一入口 / 反射LogWarning / missing script 未复现已核销
  报告勘误: MainMenu 相机实际有 URP 附加数据(报告描述反了, 无功能影响)
  终审待办: Build 验证(exe) + 人工回归清单 + TMP 中文字体
终审修复: complete
  字体: ChineseSDF(动态atlas) 以 fallback 方式挂入 TMP Settings(官方推荐方案B), 默认字体保持 LiberationSans; Play 实测中文"旅行者/按F开启宝箱"经 fallback 渲染, 0 字体警告
  备注: 修复代理先执行了方案A(替换默认字体)后回滚为方案B; 期间 Forest 相机运行时兜底(CameraFollow Start 自动解析 Target/CollisionMask)是否落实未单独复验 — 待终审回归
终审: complete (可交付)
  Forest 相机: CameraFollow Start 运行时兜底已落实(Play 实测 Target=Player Mask=1024)
  Build: succeeded (Builds/RPG.exe, 33.5s, 331.75MB, 0 errors/10 warnings)
  终审结论: 全部必做10项+加分4项满足; 人工回归清单见下
  人工回归清单: exe实机运行 / F交互音效+进背包 / C键换装 / 挥砍命中震屏 / 传送往返+进度条 / 继续游戏恢复 / 斜坡台阶目视

---

# 进度（combat-enemy-demo 计划）
计划: docs/superpowers/plans/2026-07-24-combat-enemy-demo.md
分支: feat/combat-enemy-demo
（任务完成时追加一行）
Task 1: complete (commits 5bb4cb7..4b827ad, review clean, spec ✅ quality Approved, asmdef RPG.Gameplay added)
Task 2: complete (commits 4b827ad..9b5e2ac, review clean, spec ✅ quality Approved, Player+=RPG.Gameplay UI+=RPG.Gameplay asmdef)
Task 3: complete (commits 9b5e2ac..d8018af, review clean, spec ✅ quality Approved, WeaponHitbox Enemy branch + Enemy tag, trailer verified)
Task 4: complete (commits d8018af..b067dc0, review clean, spec ✅ quality Approved, deviation: PlayerDamageBus in Core to break Gameplay↔Player asmdef cycle)
Task 5: complete (commits b067dc0..d0e735a, review clean, spec ✅ quality Approved, deviation: FindWithTag("Player") to avoid Gameplay↔Player cycle)
Task 6: complete (commits d0e735a..1c09565, review clean, spec ✅ quality Approved, EnemyHealthBar verbatim brief)
Task 7: complete (commits 1c09565..d2d84c1, review clean, spec ✅ quality Approved, EnemyAnimator 2 triggers/3 states/5 transitions, attack_A events intact, motion GUIDs verified)
Task 8: complete (commits d2d84c1..2537a3a, review clean, spec ✅ quality Approved, Enemy.prefab assembled, all refs wired+resolved, editor helper self-deleted)
Task 9: complete (commits 2537a3a..aa1d22b, review clean, spec ✅ quality Approved, 1 prefab-linked Enemy at [0,0,6] facing player; reviewer "Damage:25" Important=resolved: Unity auto-serialized Task3 WeaponHitbox.Damage field into scene instance on save, value 25 is intended default, no fix)
Task 10: complete (acceptance after fix loop)
  CRITICAL fix: PlayerHealth was missing from runtime Player — Main scene Player is a detached GameObject (not prefab instance), so prefab add didn't propagate. Added PlayerHealth to scene Player directly (commit 3edea51); also added camera shake to PlayerHealth.TakeDamage (commit 426e3ef).
  Play-mode verified (controller, execute_code): PlayerDamageBus.Handler non-null; PlayerHealth.TakeDamage(10)->HP 100->90, HUD fill 1.0->0.9; enemy Health.TakeDamage(25)->100->75; enemy HP clamps 0 no destroy. Console 0 red.
  Criteria: 1✅ 2✅(logic,visual=manual) 3✅ 4✅(logic,visual=manual) 5✅(logic) 6✅ 7✅
  Manual play-test remaining: 左键挥砍命中敌人 take_damage 动画+头顶血条闪现+2s隐藏; 走近1.8m 敌人转身挥砍+震屏观感; F/B/C 回归.
  Minor (deferred): Enemy.prefab 是扁平副本非 BRB 变体(spec §3.6 期望 variant, 功能无影响).
终审修复: complete (commit 4c03f81, play-mode verified by controller)
  Fix1(Important): Enemy.OnHealthChanged 调 DisableHitbox() 再 SetTrigger(Damage) — 攻击被击打断时打击盒不再残留。Play 验证: 强制 armed→TakeDamage(25)→armedAfter=false (DISARMED=True)。
  Fix2(Minor): PlayerHealth.OnDestroy 清 Instance。
  Fix3(Minor): EnemyHealthBar.OnDisable 清 _hideRoutine。
  Fix4(docs): PlayerDamageBus + FindWithTag 加 deviation 注释。
  终审结论: Ready to merge (Issue 1 已修+验证)。Minor #2/#4/#5 deferred(架构/既有模式/微优化)。
  人工回归待办: 左键挥砍命中敌人(take_damage+头顶血条+2s隐藏) / 走近1.8m(转身挥砍+震屏) / F/B/C 回归。

# 战斗与第一章代码导览

从 [DeckBattle.Start](../Assets/SkyDeck/DeckBattle.cs) 开始读。场景仍然在这个组件上绑定玩家、相机、敌人模板、特效、平衡配置和常驻技能。它创建每局独立的普通 C# 对象。无需把这些类逐一挂到 GameObject 上。

同一物体挂有 [Expedition](../Assets/Adventure/Expedition.cs) 时，游戏进入冒险模式。独立训练场使用 [TrainingFlow](../Assets/SkyDeck/TrainingFlow.cs)。冒险中的 Court 属于章节区域，与独立训练场的三波规则分开。

## 一帧的执行顺序

1. [模式接口](../Assets/SkyDeck/IBattleMode.cs) 先处理菜单、交互和重开。暂停及加载期间跳过战斗更新。
2. [CombatSkills](../Assets/SkyDeck/CombatSkills.cs) 计算战斗时间并推进状态。施法前摇按实际时间倒计时，敌人移动、弹幕和技能图冷却使用战斗时间。单帧时间上限为 0.05 秒。
3. [BattleInput](../Assets/SkyDeck/BattleInput.cs) 读取输入。[PlayerController](../Assets/SkyDeck/PlayerController.cs) 处理移动、瞄准、翻滚、蓄力与动作，再调用 [PlayerWeapons](../Assets/SkyDeck/PlayerWeapons.cs)。[BattleCamera](../Assets/SkyDeck/BattleCamera.cs) 控制跟随和缩放。
4. 当前模式推进敌人和波次。[Encounters](../Assets/Adventure/Encounters.cs) 调用敌人 AI，[EnemyAttacks](../Assets/SkyDeck/EnemyAttacks.cs) 处理弹幕、激光和地面电网。冒险中倒序遍历敌人，允许地雷移除自身和首领召唤增援。
5. [SkillRuntime](../Assets/SkyDeck/SkillRuntime.cs) 处理本帧队列，[SkillExecution](../Assets/SkyDeck/SkillExecution.cs) 把效果施加到场景。二次伤害沿用 [DamageResolver](../Assets/SkyDeck/DamageResolver.cs) 的击破逻辑，执行期间禁止再次入队。若附加技能击破最后一个敌人，下一帧检查清场。
6. 战斗结束时执行一次结算。[DeckHud](../Assets/SkyDeck/DeckHud.cs) 负责组织绘制，[HudCanvas](../Assets/SkyDeck/HudCanvas.cs) 复用图元，[CombatHud](../Assets/SkyDeck/CombatHud.cs) 绘制战斗信息，[Journal](../Assets/Adventure/Journal.cs) 绘制章节提示、地图和背包。

## 常见修改

| 要改的内容 | 优先查看 |
| --- | --- |
| 伤害、能量、冲刺、首领阶段与攻击参数 | [DefaultBalance.asset](../Assets/SkyDeck/DefaultBalance.asset) 与 [CombatBalance.cs](../Assets/SkyDeck/CombatBalance.cs) |
| 命中范围、穿透与墙体遮挡 | [PlayerWeapons](../Assets/SkyDeck/PlayerWeapons.cs)、[BattleMath](../Assets/SkyDeck/BattleMath.cs)、[ChapterDevices](../Assets/Adventure/ChapterDevices.cs) |
| 普通敌人移动、特殊敌人、首领招式 | [Enemy](../Assets/SkyDeck/Enemy.cs)、[Encounters](../Assets/Adventure/Encounters.cs)、[SentinelBoss](../Assets/Adventure/SentinelBoss.cs) |
| 冒险刷怪组合 | [ChapterWaves.Patrols](../Assets/Adventure/ChapterWaves.cs)，按区域编号排列，每三只为一组 |
| 七种新敌人的行为和外观 | [PatrolAI](../Assets/Adventure/PatrolAI.cs) 负责移动、攻击和增援，[RobotTrim](../Assets/SkyDeck/RobotTrim.cs) 为原机体添加装备 |
| 容量、奖励与搭配 | [ChipProgression](../Assets/Adventure/ChipProgression.cs) 计算解锁和预设，[ChipLoadout](../Assets/Adventure/ChipLoadout.cs) 校验消耗并计算属性，[ChipSupport](../Assets/SkyDeck/ChipSupport.cs) 驱动无人机和残响 |
| 限时挑战 | [TrialRun](../Assets/Adventure/TrialRun.cs) 根据活动时间倒计时，[ChapterFlow](../Assets/Adventure/ChapterFlow.cs) 处理进出、重试、首胜和存档 |
| 出口限制、机关与换区 | [Progress.LockReason](../Assets/Adventure/Progress.cs)、[ChapterDevices](../Assets/Adventure/ChapterDevices.cs)、[ChapterFlow.Travel](../Assets/Adventure/ChapterFlow.cs)、[SectorLoader](../Assets/Adventure/SectorLoader.cs) |
| 芯片装备、技能图、重建备份 | [技能编辑与调参说明](SkillStudio.md) |

## 状态与存档

[BattleArena](../Assets/SkyDeck/BattleArena.cs) 持有当前区域、敌人和子弹列表、时钟与流程标志。普通换区清理场上对象、技能节点冷却、蓄力和连击，保留生命、能量、冲刺和脉冲的剩余冷却。从终端复活时恢复生命，并清空能量和冷却。

[Progress](../Assets/Adventure/Progress.cs) 的字段沿用原 JSON 名称和位编号。[ChapterSave](../Assets/Adventure/ChapterSave.cs) 先读主文件，再尝试备份。写入时先生成临时文件，再替换主文件。存档恢复的是终端位置与章节进度，当前房间中的敌人、弹幕和技能冷却不会写入存档。

v0.3 继续用 `found` 和 `equipped` 的第 0 至 4 位表示原有芯片，新增芯片使用第 5 至 14 位。挑战房追加为区域 8，`cleared` 第 8 位只表示历史首胜。每次进入重新生成三波敌人，当前挑战状态不落盘。扩容点数从隐藏区宝箱数量和历史首胜推导，重复加载不会多发。新的普通击破、满蓄命中等效果经技能图执行，无人机和残响等二次伤害明确跳过击破事件。

## 回归检查

[Version03Tests](../Assets/SkyDeck/Editor/Version03Tests.cs) 覆盖旧档补发、预设切换、属性叠加、挑战倒计时、技能图绑定、双向出口和机型生命配置。

在 Unity Test Runner 的 EditMode 下运行 `SkyDeck.Tests`。[BattleTests](../Assets/SkyDeck/Editor/BattleTests.cs) 覆盖伤害、芯片和技能图，[BattleFlowTests](../Assets/SkyDeck/Editor/BattleFlowTests.cs) 覆盖关卡门锁、存档回退、首领阶段、换区与复活重置、直线命中范围。

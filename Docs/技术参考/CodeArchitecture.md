# ALISarchive MVC 代码导览

## 从一帧开始

1. [DeckBattle](../../Assets/Scripts/Core/DeckBattle.cs) 保留 Unity 场景绑定和技能预览入口。[GameBootstrap](../../Assets/Scripts/Core/GameBootstrap.cs) 创建本局对象，按同一物体上有无 Expedition 选冒险或独立训练。冒险中的晴空训练场仍是章节区域。
2. [GameInput](../../Assets/Scripts/System/Input/GameInput.cs) 和 [BattleInput](../../Assets/Scripts/System/Input/BattleInput.cs) 每帧采样键鼠输入。[GameLoop](../../Assets/Scripts/Core/GameLoop.cs) 先交给模式处理菜单、交互、加载、重开，再按当前状态推进时间。冒险模式按 F 使用缓存的最近机关时会消耗本帧。
3. [PlayerController](../../Assets/Scripts/Controller/Player/PlayerController.cs) 更新冷却、镜头、移动与出招。[PlayerView](../../Assets/Scripts/View/Player/PlayerView.cs) 在射击判定前更新姿势和枪口偏移，[PlayerWeapons](../../Assets/Scripts/Controller/Weapon/PlayerWeapons.cs) 用当前枪口执行命中。
4. [ChapterFlow](../../Assets/Scripts/Controller/Game/ChapterFlow.cs) 依次处理机关、超时、敌人、弹幕、死亡及波次。[TrainingFlow](../../Assets/Scripts/Controller/Game/TrainingFlow.cs) 保留独立三波规则。
5. [SkillRuntime](../../Assets/Scripts/Controller/Skill/SkillRuntime.cs) 最后消费本帧已收集的技能事件。附加伤害不能递归入队。若附加技能击杀最后一个敌人，下一帧才检查清场。结算只执行一次，最后绘制 HUD。

## 哪些文件负责什么

| 功能 | 数据及规则 | 操作、显示与系统 |
|---|---|---|
| 战场 | [BattleModel](../../Assets/Scripts/Model/Battle/BattleModel.cs) 保存阶段、位置、敌人及弹幕 | [BattleArena](../../Assets/Scripts/Core/BattleArena.cs) 配对每局的模型和场景实例，统一生成、移除和换区清理 |
| 玩家 | [PlayerModel](../../Assets/Scripts/Model/Player/PlayerModel.cs)、[HealthModel](../../Assets/Scripts/Model/Player/HealthModel.cs)、[WeaponModel](../../Assets/Scripts/Model/Weapon/WeaponModel.cs) | [CombatSkills](../../Assets/Scripts/Controller/Player/CombatSkills.cs) 连接游戏时间和技能事件，[CombatFeedbackView](../../Assets/Scripts/View/Battle/CombatFeedbackView.cs) 订阅受击、闪避、伤害等表现 |
| 敌人 | [Enemy](../../Assets/Scripts/Model/Enemy/Enemy.cs)、[BossModel](../../Assets/Scripts/Model/Enemy/BossModel.cs) | [Encounters](../../Assets/Scripts/Controller/Enemy/Encounters.cs)、[PatrolAI](../../Assets/Scripts/Controller/Enemy/PatrolAI.cs)、[SentinelBoss](../../Assets/Scripts/Controller/Enemy/SentinelBoss.cs)、[EnemyView](../../Assets/Scripts/View/Enemy/EnemyView.cs) |
| 伤害和弹幕 | [DamageResult](../../Assets/Scripts/Model/Battle/DamageResult.cs)、[BattleMath](../../Assets/Scripts/Common/BattleMath.cs) | [DamageResolver](../../Assets/Scripts/Controller/Battle/DamageResolver.cs)、[EnemyAttacks](../../Assets/Scripts/Controller/Battle/EnemyAttacks.cs)、[ProjectileView](../../Assets/Scripts/View/Battle/ProjectileView.cs) |
| 机关和墙体 | [DeviceModel](../../Assets/Scripts/Model/Device/DeviceModel.cs)、[RoomModel](../../Assets/Scripts/Model/Map/RoomModel.cs) | [DeviceTriggers](../../Assets/Scripts/Controller/Device/DeviceTriggers.cs)、[ChapterDevices](../../Assets/Scripts/Controller/Device/ChapterDevices.cs)、[DeviceInteractionController](../../Assets/Scripts/Controller/Device/DeviceInteractionController.cs)、[LineOfSight](../../Assets/Scripts/System/Collision/LineOfSight.cs) |
| 换区 | [Progress](../../Assets/Scripts/Model/Progress/Progress.cs)、[ChapterModel](../../Assets/Scripts/Model/Game/ChapterModel.cs) | [RoomController](../../Assets/Scripts/Controller/Map/RoomController.cs)、[SectorLoader](../../Assets/Scripts/System/Scene/SectorLoader.cs)、[Sector](../../Assets/Scripts/View/Map/Sector.cs)、[DeviceView](../../Assets/Scripts/View/Device/DeviceView.cs) |
| 训练和挑战 | [TrainingModel](../../Assets/Scripts/Model/Game/TrainingModel.cs)、[TrialRun](../../Assets/Scripts/Model/Challenge/TrialRun.cs) | [ChapterWaves](../../Assets/Scripts/Controller/Battle/ChapterWaves.cs)、[ChallengeController](../../Assets/Scripts/Controller/Challenge/ChallengeController.cs) |
| 冒险核心 | [CoreBook](../../Assets/Scripts/Model/Progress/CoreBook.cs)、[CoreRuntime](../../Assets/Scripts/Controller/Battle/CoreRuntime.cs) | [ChapterOverlay](../../Assets/Scripts/View/UI/ChapterOverlay.cs)、[ChapterGuide](../../Assets/Scripts/Controller/Game/ChapterGuide.cs) |
| 旧档与技能图 | [ChipLoadout](../../Assets/Scripts/Model/Chip/ChipLoadout.cs)、[SkillPlan](../../Assets/Scripts/Model/Skill/SkillPlan.cs) | [SkillExecution](../../Assets/Scripts/Controller/Skill/SkillExecution.cs) |
| UI | 读取本局模型和反馈状态 | [DeckHud](../../Assets/Scripts/View/UI/DeckHud.cs)、[CombatHud](../../Assets/Scripts/View/UI/CombatHud.cs)、[Journal](../../Assets/Scripts/View/UI/Journal.cs)、[HudCanvas](../../Assets/Scripts/View/UI/HudCanvas.cs) |
| 调参 | [CombatBalance](../../Assets/Scripts/Config/CombatBalance.cs)、[ChipCatalog](../../Assets/Scripts/Config/ChipCatalog.cs)、[SkillGraph](../../Assets/Scripts/Config/SkillGraph.cs) | [战斗默认值](../../Assets/SkyDeck/DefaultBalance.asset)、[默认芯片](../../Assets/Adventure/DefaultChips.asset)、[技能编辑说明](SkillStudio.md) |

## 跨层协作约定

- 模型不持有场景对象，不读取 Unity 输入或帧时间。控制器决定顺序，调用模型规则。持续显示读取模型，瞬时反馈使用每局独立的 [BattleEvents](../../Assets/Scripts/System/Event/BattleEvents.cs)。视图与该局一起创建和释放。独立于对局生命周期的监听需要主动退订。
- 直接伤害在命中帧结算。致命轨道炮命中会立刻移除敌人逻辑，将模型外壳交给弹道特效延迟回收。其他击杀和清场由战场统一回收。不要在外部直接移除敌人或弹幕列表元素。
- [GameTimeSystem](../../Assets/Scripts/System/Time/GameTimeSystem.cs) 每帧只计算一次倍率。有效游戏时间每帧最多 0.05 秒。战斗时间按必杀 0.18、普通慢动作 0.32、正常 1 的优先级推进。慢动作和必杀前摇消耗有效时间，护盾、弹幕、蓄力、冷却消耗战斗时间。限时挑战只看累计有效游戏时间。训练待机只推进战斗时钟和表现。暂停菜单长按重置读取未裁剪的帧时间。
- 房间加载时把场景中的 Station 绑定到 DeviceModel。场景中静态机关的位置在绑定时读取。激光按周期更新，射击机关检测射线，电网在位移与碰撞之前检测冲刺，脉冲按入口距离检测。新增移动机关时应更新模型坐标和表现同步方式。
- 现有技能编辑、场景生成、导入和测试脚本继续使用 Unity 默认程序集及 SkyDeck 命名空间。保留组件文件名、序列化字段、脚本 .meta 和配置资产路径。

## 存档和回归

[ChapterSave](../../Assets/Scripts/System/Save/ChapterSave.cs) 保留历史字段与备份恢复机制，新增 book 字段。首次导入旧档后写入独立的 Skyline-Chapter1-Refit.json。换区保留生命、能量、冲刺及脉冲冷却，清空蓄力、护盾、连击、技能图冷却和慢动作。复活额外重置生命、能量及冷却。试炼第 8 位只保存历史首胜，重新进入仍生成三波。

在 Unity Test Runner 的 EditMode 运行 SkyDeck.Tests。[BattleTests](../../Assets/Scripts/Tests/Editor/BattleTests.cs)、[BattleFlowTests](../../Assets/Scripts/Tests/Editor/BattleFlowTests.cs)、[Version03Tests](../../Assets/Scripts/Tests/Editor/Version03Tests.cs) 覆盖存档、技能、门锁与数值。[MvcRegressionTests](../../Assets/Scripts/Tests/Editor/MvcRegressionTests.cs) 覆盖时间、伤害、机关、敌人和场景绑定。执行场景检查时只关闭测试自行打开的场景。

播放模式回归建议从独立训练场开始，检查待机、首波、清弹和下一波。冒险模式使用独立测试存档，检查换区、Boss 阶段、挑战超时与首胜、暂停和复活。技能预览仍仅在独立训练场生效。

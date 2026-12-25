# 技能编辑器

Unity 2022.3.10f1 中打开 **Sky Deck → 技能编辑器**，或在 Project 面板双击 [ArcRelay.asset](../../../Assets/Demos/ALISGame/SkyDeck/Skills/ArcRelay.asset)。编辑器与游戏共用一套战斗执行逻辑。

![连锁电弧的运行追踪](../../../Previews/SkillStudio.png)

## 第一次调试

1. 点击左侧的「连锁电弧」。建议先「另存为」一份副本，在副本上做实验。
2. 点击「运行训练场」，切到 Game 窗口，瞄准一架靠近同伴的敌机，单击左键。入口会暂时切换为训练场，进入运行模式后还原原有启动设置。
3. 观察节点顶部和右侧运行追踪。首次命中通过冷却检查，电弧从命中点开始跳转。0.7 秒内再次命中会停在冷却节点。「上一次」「下一次」可回看最近 12 次触发，「实时」跟随最新一次。
4. 选中「连锁电弧」，将伤害由 18 改为 36，按 Enter 确认，再点击「应用到训练场」。无需退出 Play 模式。应用会重置预览技能的冷却与追踪。R 重新开始训练。
5. 点击「卸下预览」可对照原版效果。确认修改后用 Ctrl+S 保存。运行训练场前会保存当前资产。预览时改动的是技能资产本身，退出 Play 模式不会撤销资产修改。

![模拟射击命中主目标并连锁两名敌人](../../../Previews/SkillArc.jpg)

## 三个示例

| 示例资产 | 触发方式 | 预期结果 |
| --- | --- | --- |
| [连锁电弧](../../../Assets/Demos/ALISGame/SkyDeck/Skills/ArcRelay.asset) | 普通射击命中 | 冷却 0.7 秒，每跳在 6 米内寻找最近的新目标，最多 3 跳，每个目标承受 18 点基础伤害 |
| [闪避爆发](../../../Assets/Demos/ALISGame/SkyDeck/Skills/DodgeBurst.asset) | 极限闪避成功 | 半径 3.8 米爆炸，基础伤害 40，额外返还 0.4 秒闪避冷却 |
| [脉冲力场](../../../Assets/Demos/ALISGame/SkyDeck/Skills/PulseField.asset) | 按 G | 冷却 3 秒，清除 5 米内弹幕并造成 35 点范围伤害。生命不高于 40% 时回复 20 点生命，否则回复 10 点必杀能量 |

## 从空白技能开始

点击「新建」，选择资产位置。点选入口设定事件。点击节点库或在画布上右键添加节点，将输出端拖到下一个节点的输入端。条件的「通过」必须连接，「否则」可以留空。效果节点可以继续串联。框选后按 Delete 删除，Ctrl+Z 撤销。滚轮缩放，中键拖动画布，点击「居中」查看全图。

可选事件包括普通射击命中、蓄力炮命中、满蓄力命中、完美蓄力命中、直接击破、极限闪避、释放 E 和主动按 G。每张图只有一个入口，最多 64 个节点。断开的节点、循环、错误端口和越界参数会阻止应用，底栏会指出错误。参数上限为距离 30 米、跳数 12、时间 120 秒、百分比 100、伤害或回复量 9999，数值均需大于零。

**试做一张「完美回收」技能图**。入口选「完美蓄力命中」，连接「冷却检查」并设为 1 秒。从「通过」连接「回复能量」并设为 12，再连接「扩散光环」。一炮贯穿多架敌机时，每个命中都会触发检查，只有首次通过并回能。

## 正式接入与限制

- 将技能资产拖入场景中 `DeckBattle` 组件的 **Skill Graphs** 数组，保存场景后生效。常驻技能按数组顺序执行，然后按芯片编号执行已装备的技能。同一资产仅执行一次，装卸芯片不会刷新冷却。
- v0.3 冒险从左侧「冒险行为核心」打开爆破、维修、拦截。运行训练场后按 G 预览默认入口。游戏中的触发事件取自玩家安装的槽位。详情见[第一章配置指南](第一章配置指南.md)。
- v0.3 两套配置都绑定了 [SplitShot](../../../Assets/Demos/ALISGame/SkyDeck/Skills/SplitShot.asset)、[ArcRelay](../../../Assets/Demos/ALISGame/SkyDeck/Skills/ArcRelay.asset)、[Overload](../../../Assets/Demos/ALISGame/SkyDeck/Skills/Overload.asset) 和 [Recycle](../../../Assets/Demos/ALISGame/SkyDeck/Skills/Recycle.asset)。分裂弹会选择半径内最近的两名其他可见目标。隐身时分裂弹、电弧与无人机跳过该目标，E 可使其显形 4 秒。
- 训练场可以单独预览一张图。同一资产已常驻时，预览会临时替代它。冒险模式不会挂载训练预览。
- 命中与击破以命中目标为中心，其他事件以角色为中心。分裂弹、电弧、范围爆炸与清除弹幕受墙壁阻挡。延迟爆破、维修区和近身拦截按水平距离判断。完美蓄力同时触发蓄力、满蓄和完美命中。错过完美窗口后仍能触发满蓄。Q 不派发命中和击破事件。技能、无人机和残响的二次伤害保留基础击破结算，但不会再次触发技能图。
- 冷却使用战斗时间，暂停时冻结。换区、复活和重开重置节点状态。技能图不写入冒险存档。
- 编辑器负责组装已有节点。新增一种底层攻击方式仍需编写对应的 C# 效果。入口和节点定义见 [SkillGraph.cs](../../../Assets/Demos/ALISGame/Scripts/Config/SkillGraph.cs)，事件、条件与冷却见 [SkillRuntime.cs](../../../Assets/Demos/ALISGame/Scripts/Controller/Skill/SkillRuntime.cs)，场景效果见 [SkillExecution.cs](../../../Assets/Demos/ALISGame/Scripts/Controller/Skill/SkillExecution.cs)，画布和窗口见 [SkillCanvas.cs](../../../Assets/Demos/ALISGame/Editor/SkillEditor/SkillCanvas.cs) 与 [SkillStudio.cs](../../../Assets/Demos/ALISGame/Editor/SkillEditor/SkillStudio.cs)。

## 调参与重建

两个入口场景的 `DeckBattle → Balance` 共享 [DefaultBalance](../../../Assets/Demos/ALISGame/SkyDeck/DefaultBalance.asset)。单独调整训练场时，先复制资产并替换训练场的引用。移动速度、冲刺冷却和脉冲冷却仍可在各自场景中设置。

旧版芯片逻辑仅供兼容参考。冒险保留 Expedition 的 Chips 引用，启动时解除装备绑定。[ChipLoadout](../../../Assets/Demos/ALISGame/Scripts/Model/Chip/ChipLoadout.cs) 根据存档中的收集和装备位恢复加成。编号 0 至 4 对应装甲、弹头、充能、脉冲、推进。降低容量或提高消耗后，按编号从小到大保留装得下的芯片，其他芯片保留在背包中。之后的自动存档会写入调整后的装备。

在 Sky Deck 菜单重建训练场或第一章时，工具先将磁盘上的目标场景、生成资源及构建场景列表备份到项目根目录的 `LocalBackups`。重建会保留各入口的战斗配置、常驻技能、移动速度和两项冷却，以及冒险的芯片配置。其他手动摆放的物体仍会被替换。恢复时关闭 Unity，将对应备份目录下的文件按原相对路径复制回项目，包含配套的 .meta 文件。

在 Unity Test Runner 的 EditMode 下运行 `SkyDeck.Tests.BattleTests` 可检查装备、伤害、技能触发、冷却与训练预览。

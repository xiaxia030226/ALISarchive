# 晴空训练场　v0.2.0

[战斗演示](Combat-v0.2.mp4) · [战斗数值与测试记录](../Docs/ALISGame/技术参考/试玩版记录.md#3-v020-战斗体验升级)

三段能量槽总计 100 点。普攻命中 +2，击破 +8，一炮贯穿至少两名敌人 +15，极限闪避 +20。奖励可叠加。训练重开时能量归零。

在 Windows 上运行 [SkyDeck.exe](../Build/SkyDeck/SkyDeck.exe)，保留同目录的 DLL 和数据文件。也可以在 Unity 2022.3.10f1 双击 [SkyDeck.unity](../Assets/Demos/ALISGame/Scenes/SkyDeck.unity)，按 Play 后点击 Game 窗口。

[侦察机动作预览](CS01.mp4) · [训练场截图](CS01-Training.png) · [当前角色动作预览](Arisu-GLB.mp4) · [旧版实机演示](SkyDeck.mp4)

动作预览在 Unity 运行模式中使用固定镜头和模拟动作录制，无声。试玩版使用键鼠控制，含音效。项目的默认构建入口已切换至[冒险第一章](Adventure.md)。要单独打包训练场，可在 Unity 的 Build Settings 中只勾选 SkyDeck。

## 玩法

移动或开火开始。消灭三波共 12 架训练机。红色虚线提示敌机即将开火，黄色重型机一次发射三枚弹丸。前两波结束后恢复最多 20 点生命。

| 操作 | 效果 |
| --- | --- |
| WASD | 沿屏幕方向移动 |
| 移动鼠标 | 独立瞄准，准星对准敌机机身 |
| 按住左键 | 连续射击 |
| 按住右键再松开 | 准星变黄可贯穿。满蓄提示音响起后 0.2 秒内松开，伤害从 120 提升至 180 |
| 空格或左 Shift | 开局可用，沿移动方向翻滚，静止时朝准星翻滚，期间可射击。即将被击中时翻滚可触发慢动作并返还 45% 冷却 |
| Q | 能量满时锁定当前瞄准方向，短暂蓄能后发射「光之剑」，造成 420 点贯穿伤害并清除沿途弹幕。必杀技不回能 |
| E | 清除场上敌弹，对附近敌机造成伤害 |
| 滚轮 | 调整镜头远近 |
| Esc / R / H | 暂停或继续 / 立即重开 / 显示或隐藏操作提示 |

## 编辑

[翻滚动作预览](Aris-Roll.mp4) 在 Unity 运行模式下用固定镜头录制。前半段以正常速度展示六个方向，后半段为四分之一速度回放。动作由 [GunnerRoll.cs](../Assets/Scripts/View/Player/GunnerRoll.cs) 驱动，约 0.33 秒内完成收腿、翻滚和起身。位移仍在前 0.16 秒内完成。

- [Gunner.cs](../Assets/Scripts/View/Player/Gunner.cs) 从 24 段内置动画中使用 8 段。移动射击时腿部使用 Move_Ing，上身使用攻击动画。游戏以 fire_01 的实际位置计算枪口偏移。
- [ArisuImporter.cs](../Assets/Scripts/Editor/AssetImporter/ArisuImporter.cs) 专门读取同目录配对的 [Arisu.glb](../Assets/Art/Arisu.glb) 和 [Arisu.aris](../Assets/Art/Arisu.aris)。Unity 中展开 .aris 可查看材质、网格和动作。更新 GLB 后可在 .aris 上选择 Reimport。
- [DeckBattle.cs](../Assets/Scripts/Core/DeckBattle.cs) 管理战斗、镜头、波次与敌机。选中场景中的 Flight deck | Survival 可调整移速与技能冷却。
- [Campus.cs](../Assets/Scripts/Editor/SceneBuilder/Campus.cs) 生成教学楼、跑道、护栏和重装守卫。普通编辑无需重新生成。使用 Sky Deck 菜单重建会覆盖 SkyDeck 场景和生成的网格，请先另存手工修改。
- 普通版来自本地 [BlueArchiveModel](https://github.com/kevsoft-dev/BlueArchiveModel) 仓库。原始 FBX 仅保留为备份。模型的游戏使用与分发授权尚未确认，公开发布前请核实授权。

## CS-01 侦察机

[Blender 源文件](../Models/CS01.blend) · [棚拍渲染](CS01.png) · [Unity 近景](CS01-Unity.png) · [共用预制体](../Assets/Art/Scout/CS01.prefab)

训练场第一波的两架红白小型机使用 CS-01。冒险模式从教学楼屋顶开始出现。机身、左右风扇、镜头和炮管共五组网格，共用一份顶点色材质。旋翼、扫描、锁定灯和炮管后坐由 [ScoutFlight.cs](../Assets/Scripts/View/Enemy/ScoutFlight.cs) 按战斗时间驱动。预览视频在 Unity 中用固定镜头和模拟开火展示模型，正式游戏沿用弹丸攻击。

在 Blender 中可单独隐藏 Studio 集合查看机体。以下命令从脚本重新生成源文件、FBX 和预览，会覆盖手工修改，运行前请另存修改过的模型。请从项目根目录执行。

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --factory-startup --python-exit-code 1 -P Tools/build_scout.py -- --render
```

FBX 导入完成后，在 Unity 选择 Sky Deck → Rebuild CS-01 scout prefab 更新预制体和炮口位置。保留 Airframe、Fan_L、Fan_R、Optic、Cannon 五个节点名及其旋转中心。

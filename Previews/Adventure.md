# 第一章 · 晴空之下的勇者　v0.3.0 历史记录

当前 Unity 工程请看 [v0.3 重构版操作指南](ChapterRefit.md)。以下保留旧构建的芯片和任务说明。

[战斗演示](Combat-v0.2.mp4) · [战斗数值与测试记录](../Docs/ALISGame/技术参考/试玩版记录.md#3-v020-战斗体验升级)

三段能量槽总计 100 点。普攻命中 +2，击破 +8，一炮贯穿至少两名敌人 +15，极限闪避 +20，击中暴露的首领核心 +10。奖励可叠加。正常换区保留能量，复活、返回终端或重新启动后归零。

从游戏开发部出发，调查校园断电的原因，找回武器能力，把联络信号送到中央广场。

[Windows 试玩版](../Build/Adventure-v0.3.0/Adventure.exe) · [战斗录像](Chapter-Combat.mp4) · [主线八区全景](Chapter-Areas.png) · [当前角色动作预览](Arisu-GLB.mp4) · [旧版实机片段](Adventure.mp4) · [Unity 入口](../Assets/Demos/ALISGame/Scenes/Adventure.unity)

直接运行 Adventure.exe，保留同目录的数据文件。用 Unity 2022.3.10f1 编辑时，打开 Adventure.unity 后按 Play。关卡在运行时按需加载，编辑单个关卡请打开 [Areas](../Assets/Adventure/Areas)。原有 [SkyDeck 训练场](../Assets/Demos/ALISGame/Scenes/SkyDeck.unity) 可单独运行。

## 第一次出发

向画面右侧的蓝色信标移动，出现区域名和 F 时按 F 通过。留意右上方目标，红色地面激光可以绕过，也可以趁熄灭时穿过。没有开火指令时，角色不会自动射击。

| 操作 | 效果 |
| --- | --- |
| WASD、鼠标移动 | 沿屏幕方向移动、独立瞄准 |
| 左键、右键 | 左键连射。右键在屋顶通关后解锁，准星变黄可贯穿。满蓄提示音响起后 0.2 秒内松开，伤害从 120 提升至 180 |
| Q | 能量满时锁定当前瞄准方向，短暂蓄能后发射「光之剑」，造成 420 点贯穿伤害并清除沿途弹幕。必杀技不回能 |
| E | 电磁脉冲，清除敌弹、攻击周围敌人，触发部分机关 |
| 空格或左 Shift | 开局可用，沿移动方向翻滚，静止时朝准星翻滚，期间可射击。即将被击中时翻滚可触发慢动作并返还 45% 冷却。获得冲刺核心后可穿越屋顶电网 |
| F | 过门、操作终端、拾取芯片与能力核心 |
| M | 查看区域连通关系、探索状态与收集进度 |
| Tab、A/D 或左右方向键、数字 1–5 | 打开芯片面板、翻页、装卸本页芯片。未收集的芯片会显示获取条件 |
| 芯片面板内 F1–F4 | 分别切换狙击、连射、召唤、闪避搭配。缺少芯片或容量不足时保留当前装备 |
| 滚轮、H | 缩放镜头、隐藏或显示操作提示 |
| Esc | 暂停或返回。暂停后按 R 返回上次维修终端 |
| 战败后 R、通关后 Enter | 在维修终端复活、继续自由探索 |

## 芯片与限时挑战

[芯片面板截图](Chips-v0.3.png) · [挑战房第一波截图](Trial-v0.3.png)（来自 Unity 运行测试，使用模拟进度并调整了站位）

初始容量为 3 点。打开任意两个不同隐藏区的宝箱，每个增加 1 点。在维修站从南侧橙色门进入挑战房，90 秒内击败三波敌人，首次成功获得「勇者之心」和最后 1 点容量。可以先去东侧打主线首领，稍后回来挑战。旧存档会按已有进度补发芯片与容量。

第一波先解决绿色维修机，再绕到盾卫背后。第二波用 E 让附近的隐形侦察机显形，注意炮塔的红色瞄准线和运输机的增援。第三波的精英安保机有 140 点护盾，会交替使用扇形弹、环形弹和激光。

地图、背包和暂停菜单会冻结倒计时。挑战中途可从西门返回，失败后按 R 重试或按 F 返回维修站。重复挑战会重置敌群和计时，首胜奖励只发一次。详见[芯片效果与搭配](../Docs/ALISGame/技术参考/试玩版记录.md#4-v030-芯片搭配与新敌人)。

## 进度

两个绿色终端分别位于游戏开发部和维修站。靠近按 F 回满生命并设置复活地点。换区、清除整区、触发机关、获得与更换芯片时自动保存。重新启动从最近终端开始，未清完的战区会重新布置敌人。

Windows 版从 0.1.0 起使用 `%USERPROFILE%\AppData\LocalLow\ALISarchive\晴空之下的勇者\Skyline-Chapter1.json` 存档，同名 .bak 保留上一次写入的版本。旧版存档位于 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\ALISarchive`。需要重新开始时，先按 Esc，再长按 N 两秒。此操作会清空本章进度。

<details>
<summary>卡关提示与收集路线（包含剧透）</summary>

1. 在教学楼屋顶消灭敌机，获得蓄力贯穿。记住北侧的青色电网。
2. 在训练场拿走东北侧装甲芯片，从南侧去物资仓库。蓄力击破北侧隔板可以拿超导弹头。东侧供电模块解锁脉冲。
3. 原路返回训练场，向东进入连廊。射击两枚金色开关恢复通行，靠近北侧紫色屏障施放脉冲可以拿到快速充能芯片。
4. 在维修站按 F 保存。南侧有脉冲增幅芯片。安保中枢的巡航守卫会召唤增援、冲撞和扫射，核心暴露时伤害提高。
5. 在安保中枢中央领取冲刺核心，乘南侧升降梯回到开发部。再去屋顶，在电网前向北冲刺。拿到快速推进芯片，前往广场，绕过喷泉后操作东侧通讯台。
</details>

## 第一章场景与战斗表现

[四种小怪](Security.png) · [巡航守卫](Sentinel.png) · [蓄力贯穿](Railgun.png)

新版录像来自 Unity 运行模式。为看清动作，测试脚本隐藏了界面，安排了目标位置、开火和 Boss 阶段切换。正式游戏仍由你控制爱丽丝。

- 重装机双弹舱会抬升、后坐。狙击机瞄准时展开翼面并伸出导轨。自爆机接近时收腿，环灯加速。
- 巡航守卫会在生命降至 70% 和 35% 时切换阶段。冲撞或扫射结束后，核心放大，此时伤害提高 60%。
- 普通炮弹停在首个命中点。蓄力达到 75% 后贯穿敌人，依然受墙和机关阻挡。伤害在开火帧结算，弹芯飞到时播放受击效果。

[Blender 源文件](../Models)和 [Unity 模型](../Assets/Art/Chapter)分别存放。用 Blender 5.3 在项目根目录运行以下命令可以重新生成文件，运行前请备份手改的模型。

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
foreach ($model in 'Guard','Marksman','Mine','Sentinel') {
    & $blender -b --factory-startup --python-exit-code 1 -P Tools/build_security.py -- $model
}
& $blender -b --factory-startup --python-exit-code 1 -P Tools/build_campus.py
```

保留 FBX 部件名称和轴心。改动模块布局或节点后，先在 Unity 里执行 Sky Deck → Rebuild generated scene，再执行 Rebuild chapter one。这两步会覆盖生成场景。动作代码见 [SecurityRig.cs](../Assets/Scripts/View/Enemy/SecurityRig.cs)，弹道绘制见 [RailFX.cs](../Assets/Scripts/View/Effect/RailFX.cs)。

## 工程与验证

默认构建入口为 Adventure。Unity 菜单 Sky Deck → Build chapter one for Windows 可单独构建第一章到 `Build/Adventure`。Rebuild chapter one 会重建入口、9 个区域及生成网格，手工修改关卡前请备份。

游戏使用项目自带角色、武器、训练场及原有控制脚本。新增场景布局和网格生成代码在 [Editor](../Assets/Adventure/Editor)，战斗与地图逻辑在 [Adventure](../Assets/Adventure)。旧版实机片段为模拟键鼠输入录制的无声剪辑。Windows 试玩版使用手动输入，有游戏音效。

冒险和训练场共用普通版 [Arisu.glb](../Assets/Art/Arisu.glb) 与[角色动画控制器](../Assets/Scripts/View/Player/Gunner.cs)。[模型来源](https://github.com/kevsoft-dev/BlueArchiveModel)未明确授予游戏分发许可，公开发布前请核实授权。

## 模型目录

[可搜索的离线清单](BlueArchiveModel.html) · [Excel 可读的 CSV](BlueArchiveModel.csv)

在项目根目录运行 `python Tools/model_catalog.py` 可重新扫描同级的 BlueArchiveModel 目录。也可将其他目录路径作为第一个参数传入。脚本只读取 GLB 的 JSON 头，不会复制或改动原仓库的文件。动作名称匹配仅用于初选，仍需分别检查骨骼、握持姿势和材质。

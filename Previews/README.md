# 爱丽丝 · 屋顶训练场

用 Unity 2022.3.10f1 打开项目，双击 `Assets/Scenes/ArisRange.unity` 并按 Play。构建列表的第一个场景是训练场，原有 SampleScene 保留。当前版本是单屏动作原型，包含三个会自动复原的浮空训练靶。试玩版位于本机的 `Build/ArisRange/ArisRange.exe`，运行时请保留同目录的数据文件。

[双手提炮跑步](ArisCarry.gif) · [持炮大图](ArisArmed.png) · [无武器立绘](Aris.png) · [Unity 实机动作演示](ArisRange.mp4)

## 操作

|按键|动作|试用方式|
|---|---|---|
|A、D 或左右方向键|移动与转身|用面朝的方向瞄准|
|空格|跳跃|提前松开可短跳。在最高点附近攻击高处的靶子|
|左 Shift|冲刺|空中也可使用一次，落地后恢复|
|J 或鼠标左键|普通电磁射击|按住持续开火，单发伤害 12|
|K|蓄力贯穿|按住约 1.05 秒后松开，满蓄力伤害 110，可贯穿多个目标|
|L|扇形散射|同时发出五束，冷却 1.5 秒|
|U|五连射|连续射出五发，冷却 2.6 秒|
|I|电磁脉冲|震击周围 3.3 个单位内的目标，冷却 3.5 秒|
|H|显示或隐藏按键提示|底部横条显示蓄力或冷却进度|

每个靶子有 100 点生命值，击破后约 1.4 秒复原。站在出生点按住 K，等到炮口能量球充满后松开，可同时击破两个低处目标。

## 角色与美术

- [常服分层原画](../Tools/Art/Aris.svg) 沿用了项目内四张参考图的 Q 版角色比例，以及第一版的眼睛和嘴巴。发型、服装和电磁炮配色参考[常服与武器设定图](https://cdn.ourplay.net/xspace/news/1705301085753088.jpg)。[女仆版原画](../Tools/Art/ArisMaid.svg) 单独保留。
- [电磁炮](../Tools/Art/HeavyRail.svg) 和[持炮手臂](../Tools/Art/CarryArms.svg) 均为手绘矢量分件。身体、长发、双腿、头、眼睛和光环使用 [Rig.json](../Assets/Art/Aris/Rig.json) 中的关节位置。原画中自然下垂的两条手臂仅供无武器预览使用。
- 在 [主角预制体](../Assets/Prefabs/Aris.prefab) 内选中 Rig，用 Animation 窗口编辑[动画片段](../Assets/Animations/Aris)。Motion 层处理待机、跑步、起跳、下落、落地和冲刺，Weapon 层处理准备、普攻、蓄力、释放、散射和脉冲。五连射复用普攻片段。
- Hips 下挂双腿和 Body。Head 下的 Ponytail 控制披发。Stabilizer 抵消身体前倾，Grip 控制后坐力，Load 记录提炮动作。[HeavyCarry](../Assets/Scripts/HeavyCarry.cs) 在每帧动画更新后调节 Cradle 的位置和角度，并用双骨骼逆向运动学让手臂跟随两个提把。[Railgun](../Assets/Scripts/Railgun.cs) 等炮身抬平后从 Muzzle 开火。
- 在 Node.js 环境安装 `@resvg/resvg-js@2.6.2` 和 `pngjs@7`，然后运行 `node Tools/Art/export-aris.js` 和 `node Tools/Art/export-cannon.js`。脚本会重写分件和 Rig.json。改变图层边界或关节位置后需同步调整预制体。角色每 400 像素对应一个世界单位，原点为 (560, 970)，向上为正。电磁炮每 420 像素对应一个世界单位，两手之间的支点为 (585, 44)。
- [屋顶背景](../Assets/Art/Range/Rooftop.png) 由内置图像工具生成，[生成提示词](../Tools/Art/RangePrompts.md)已保存。

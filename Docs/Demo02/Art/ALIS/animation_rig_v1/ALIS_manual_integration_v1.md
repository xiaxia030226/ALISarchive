# ALIS 分层与动画手动接入说明

## 交付方式与范围

这套素材采用透明 PNG 分层、关节 Transform 旋转与 AnimationClip，不是网格蒙皮或已完成的玩家预制体。所有原始部件均为 1024×1024，同坐标画布，基础形象不覆盖。闪光层是独立新增效果，待机时透明度为零。

当前为 v6 腿部关节重做版：保持锁定原图与头身比例不变，重切 6 个腿部部件（连续补画的大腿与袜筒、完整鞋领归属），修正腿部层级顺序与锚点，重新烘焙走/跑/射击的腿部关节曲线，并约束鞋底随小腿旋转时的净空。`Docs/Demo02/Art/ALIS/animation_rig_v1/` 内的切件与预览已更新为 v6；预览主文件沿用原 `_v1` 文件名，新增 `animation_previews/leg_checks/ALIS_walk_legs_v2.png`、`ALIS_run_legs_v2.png` 作为 v6 腿部逐帧放大图。

源切件、清单与拼合校验位于 `Docs/Demo02/Art/ALIS/animation_rig_v1/sprite_parts/`。Unity 可用的 Sprite 与 AnimationClip 位于 `Assets/Demos/Demo02/` 独立目录。没有安装新包，没有修改已有场景、预制体、Demo01 或 Launcher。

## 已完成的静态校验

- 24 张分层 PNG 均为 1024×1024 RGBA，四边保留透明空间；不含闪光的待机重组与锁定原图的 RGBA 四通道差值均为零（v6 重切腿部后重新核对，四通道差值极值仍全部为 0，基础图 SHA256 不变）。
- v6 相对 v5 实际变化 9 张 PNG：ThighNear/ShinNear/ShoeNear/ThighFar/ShinFar/ShoeFar 6 个腿件，以及因可见像素归属/遮挡补画边界变化而更新的 Torso、Skirt、Head；其余 15 张 PNG 字节相同。
- 已通过 UnityMCP 在 Unity 2022.3.10f1 导入 24 张 Sprite：Single、Full Rect、100 PPU、自定义锚点、无压缩、Bilinear、无 mipmap；尺寸与像素锚点逐件核对通过。v6 已更新 9 张变化的 PNG 并在编辑器中重新导入，6 个腿件的新锚点与导入设置已读回核对。
- `Assets/Demos/Demo02/Animations/ALIS_Idle.anim`、`ALIS_Walk.anim`、`ALIS_Run.anim`、`ALIS_ShootAimLocal.anim` 已存在并保持原 GUID。v6 重建了 Idle（24 条曲线变化）、Walk（42 条变化）、Run（42 条变化），ShootAimLocal 4 条曲线与 v5 逐值相同未变；前三者各 52 条曲线，射击 4 条；24 fps、时长与循环设置核对通过。
- 全部曲线采样与制作数据一致，最大浮点误差小于 0.00001；循环动作首末值差为零。射击闪光在 0.375 秒开启、0.458333 秒关闭，末帧回到局部基准。
- 没有任何 Clip 写入 AimPivot 旋转；Idle/Walk/Run 不写炮组与双臂。未创建 GameObject、预制体、场景或 Animator Controller，未进 Play。原 DemoList 场景仍保持不脏，无编译 Error；Console 中读到三条 MCP 连接 Warning，但此次导入和校验均执行成功。
- 制作前的 731 个保护文件中 730 个哈希不变，仅 `Docs/Demo02/01-策划案.md` 检测到并发更新，本会话没有写入该文件并保留了该更新。Demo01、Launcher 和锁定基础图哈希均未变，未 commit/push。

## 部件与坐标

`parts_list.csv` 列出每件名称、用途、父节点、完整动画路径、Sorting Order、像素锚点与建议局部位置；`parts_manifest.json` 提供同一数据的机器可读形式。

- 根基准为图片坐标 `(480,928)`，像素坐标从左上角起算，X 向右、Y 向下。
- Pixels Per Unit 为 100。根级关节的位置为 `((锚点X-480)/100, (928-锚点Y)/100, 0)`。
- 子关节的位置为 `((子锚点X-父锚点X)/100, (父锚点Y-子锚点Y)/100, 0)`。
- Sprite 的 Custom Pivot 为 `(锚点X/1024, 1-锚点Y/1024)`，无需手动裁剪图片或移动图案。
- 炮组独立旋转支点 `AimPivot` 为 `(451,636)`，根级局部位置 `(-0.29,2.92,0)`；炮体 `Weapon` 的自身锚点为 `(454,637)`，相对 AimPivot 的局部位置为 `(0.03,-0.01,0)`。
- 手指与炮口、显示区、能量柱作为 Weapon 子节点，炮口闪光随炮组旋转。左右是画面近侧/远侧命名，不宣称是角色解剖学左右。
- v6 腿部链与顺序：近侧 `ThighNear(390,774)` → `ShinNear(386,819)` → `ShoeNear(386,858)`，Sorting Order 5/6/7；远侧 `ThighFar(535,770)` → `ShinFar(537,819)` → `ShoeFar(540,858)`，Sorting Order 2/3/4。每条腿内严格为 Thigh < Shin < Shoe，且所有腿件都低于 Torso(8) 与 Skirt(9)；Thigh 挂 `Visual`，Shin 挂同侧 Thigh，Shoe 挂同侧 Shin。完整数值以 `parts_list.csv` 与 `parts_manifest.json` 为准。

## 手动建立层级

1. 在用户选定的 Demo02 场景中，创建空物体 `ALIS`，不要在 Demo01 或 DemoList 场景中组装。添加 Animator 与 Sorting Group。
2. 在 ALIS 下创建空物体 `Visual`，位置和旋转为零、缩放为一。
3. 在 Visual 下创建空物体 `AimPivot`，位置设置为 `(-0.29,2.92,0)`。
4. 按清单中的父子关系创建每个关节，名称、大小写和路径必须一致。各关节添加 SpriteRenderer，使用 Assets/Demos/Demo02 中的对应同名 Sprite，位置按清单，旋转零、缩放一。
5. SpriteRenderer 的 Sorting Order 按清单设置；Flash 的 Color Alpha 初始设为零。不要把所有部件直接拖到不同位置再凭目测拼接。
6. 将 Head 的 Bangs 与 Halo、腿部的 Shin/Shoe、手臂的 Lower、炮的子件分别放在指定父节点下；它们不能同时成为 Visual 的直接子节点。
7. 在 Project 窗口独立目录中手动创建 Animator Controller。Base Layer 创建 Idle、Walk、Run 三个状态，分别挂接同名 AnimationClip。
8. 新建 Shot Override 层，Weight=1，默认是无 Motion 的 Ready 状态，另建 Shoot 状态挂接 ALIS_ShootAimLocal，射击结束返回 Ready。必要时加 Avatar Mask，仅保留 AimPivot/Weapon 子树；不要使用 Additive 层直接叠加绝对位置曲线。
9. Idle/Walk/Run 不写入 AimPivot 旋转和上肢瞄准曲线。射击的局部后坐 Clip 也不写入 AimPivot 角度，避免 Animator 覆盖程序的自由瞄准。
10. 射击结束退出到无射击状态；末帧已回到炮体基准位置、旋转和闪光关闭状态。Animator 状态切换与输入参数由用户或程序角色连接。

## 三套动作

- Walk：24 fps，1 秒循环，24 帧加末帧。近/远侧腿相差 0.5 相位；支撑相占 0.6、摆动相占 0.4；步幅 ±17 像素、抬脚 12 像素；身体以 (480,780) 为轴做小幅倾斜与起伏，并带头发/裙摆跟随。
- Run：24 fps，16/24 秒循环，16 帧加末帧。步幅 ±20 像素、抬脚 24 像素，身体前倾更明显，头发/裙摆跟随更大。
- 走/跑/射击的腿部运动均为二节 IK（髋—膝—踝）逐帧解算后烘焙为 Thigh/Shin/Shoe 的局部位置与 Z 旋转曲线，踝部目标走直线轨迹；鞋在摆动相随小腿旋转，并用鞋底净空表限制旋转角度，避免鞋底穿地。
- ShootAimLocal：24 fps，1.25 秒，不循环，短蓄力、沿炮局部负 X 后坐、炮口轻抬与独立闪光，末帧恢复。GIF 循环只是审阅播放方式，不代表射击 Clip 勾选 Loop Time。
- Idle 是复位辅助 Clip，不是额外玩法。GIF 以 10 毫秒单位记录时长，不能表示精确 1/24 秒；自由瞄准 GIF 可隔帧展示，AnimationClip 本身仍为 24 fps。

## 自由瞄准与后坐的程序接入契约

当前资产不是鼠标控制脚本，也没有替用户创建运行时角色。程序应在 Animator 写入动作后更新瞄准与上肢，通常放在 LateUpdate。GIF/拼图是离线合成审阅，不是 Unity 播放录像；其中炮跟随、双臂 IK 和射击身体反向反馈是拟接入的程序效果，不包含在 Walk/Run 与局部射击 Clip 中。

1. 先从当前躯干姿态计算原近手握持基点并更新 AimPivot 的世界位置，再将鼠标转换为角色所在平面的世界坐标，计算从 AimPivot 到目标的方向，以 `atan2(dir.y,dir.x)` 设置炮组朝向。不要把头、躯干和整个人一起转向炮口；只固定 AimPivot 的初始局部位置会在行走时与身体脱节。
2. 身体朝向由移动方向决定；若翻转 Visual，需要根据翻转后的父变换计算 AimPivot 的世界角度，不能只把角度取反。炮口和手臂必须维持真实世界目标方向。
3. 两条手臂使用二节 IK，肩点来自上臂锚点，肘点来自前臂锚点，手点来自炮组握持目标。近侧握持手随炮后坐，远侧承托手在大角度瞄准时可沿炮轴向后滑动。
4. 固定水平原图的两个握持点不能在 360° 下同时被短手臂触及。预览采用承托点滑动，在不拉长手臂的前提下选择可达握持目标；程序应采用同样策略或补画分角度的握持姿势，不能强行把远手拉到超出臂长的位置。
5. 游戏物理后坐由程序作用于玩家根对象，方向为 `-normalize(aimDirection)`。例如炮向下，则玩家向上；向左开火，则玩家向右。这不是让动画强制修改 Transform 世界 X，也不是 GIF 里的像素位移数值直接作为游戏冲量。
6. 身体局部姿态的后仰/抖动也应沿瞄准反方向驱动；ShootAimLocal 仅负责枪自身轴线上的后坐和闪光。这样同一 Clip 能在任意瞄准角下复用，不会把行走与瞄准锁成朝右。
7. 本轮没有制作蓄力重炮、炮跳、受击、空中腿姿或碰撞/伤害逻辑。

## 用户验收与限制

先在非 Play 状态用 Animation 窗口预览 Walk/Run，检查循环端点、脚底、裙摆、头发与上肢握持。再旋转 AimPivot 检查六个典型角度并执行射击。实际鼠标瞄准、左右翻转、跳跃和物理后坐的运行验证由用户进入 Play 后完成。

扁平原图不能恢复真实背面、被完全遮挡的机械结构或完整人体。本轮隐蔽补画采用原配色的简化平面，不宣称是原设精确复原。六角度图不裁切、身体不随炮旋转，但正上时炮体经过头/光环区域被头部挡住，向下和朝后时衣服补画与承托手的轮廓偏硬，尚未达到全角度无穿帮。

v6 已针对走/跑修复断腿与鞋子脱节：6 个腿件改为连续补画的大腿/袜筒与完整鞋形，层级顺序改为 Thigh→Shin→Shoe，鞋随小腿旋转并受鞋底净空约束；离线逐帧放大检查与鞋底复测未再出现断腿、鞋脱袜或额外穿地（原站姿鞋底本身位于参考地线下方约 2 像素，这是原图既有位置）。剩余限制：膝部原图肤色高光/抗锯齿切边与补画平涂之间仍有轻微锯齿接缝，补画为简化平涂；远侧鞋体积较大，旋转角被净空表钳制得更保守；袖口等其它纸片关节仍非网格蒙皮，不能标为最终精修动作。编辑器中未创建或绑定角色，不能宣称运行时 360° 瞄准已经完成。

单独旋转 AimPivot 并不会让两条手臂自动跟随；不接 IK 时只能静态检查炮组和原待机重组。ShootAimLocal 的身体后坐与发丝受开火冲击的延迟跟随尚未进 Unity Clip，需要程序驱动；Walk/Run 的发丝跟随已在 Clip 中。

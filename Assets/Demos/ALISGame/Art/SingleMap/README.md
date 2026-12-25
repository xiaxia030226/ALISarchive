# 单地图美术接口
所有预制体用 Resources.Load<GameObject>("ALISGame/SingleMap/"+下列名称)，仅视觉无碰撞。Adventure 和逻辑由程序放置。朝向 +Z，Y 向上，地标原点地面中心。
- BlueTower 安保蓝塔，Plaza 广场喷泉，Repair 维修十字标，Club 开发部，Warehouse 仓库，Court 训练场靶标，Bridge 连廊灯柱，Challenge 挑战庭院标。建筑 Club / Warehouse 8×6，南侧门宽 2.4，直接子节点 Roof 和 FrontWall 可通过 Renderer 的 MaterialPropertyBlock 设置 _Fade（1 正常，0 隐藏），Base 墙脚保留。Shelf 4×1、Cover 2×1。Gate 横跨 X 轴，净开口 3。Cable 黄缆沿 +Z 长 1，Ramp 宽 4 长 6，踏面贴合 Y=0 平面碰撞，侧轨抬升约 0.42，不抬高角色或子弹。Gate、Cable、Ramp、PowerBox 用直接子物体 On / Off 切换，初始断电。
- RailGun 挂在 fire_01，根为炮口世界位置，请按实际射向设世界旋转，世界缩放 1。子物体 LeftRail / RightRail 局部 X 分别为 ±0.10，±0.19，±0.30（左负，闭合/就绪/全开），Bore 闭合时隐藏，Muzzle 局部零。RailReady / RailOpen 是姿态样本。
- Bolt / Laser / AimLine 沿本地 +Z 从原点到 1，XY 直径 1。Bolt 根放弹尾，缩放 (0.08H,0.08H,0.45H)。Laser 和 AimLine 根在起点，缩放 (束宽,束宽,距离)。Spark 命中火星、Charge 聚能环以中心为原点，直径 1。以上特效用 MPB 设置 _Phase 0→1，程序按战斗时钟驱动并回收。

- CampusGround 请在 Campus.Build 内以 Art("CampusGround", transform, Vector3.zero) 加载一次。九块分区地面使用当前 Centers 的世界坐标，含瓷砖、护栏、樱花和绿植，表面高度 0.002，保留原有通路碰撞和底层地板。请勿按每区域重复加载。
- 美术重建菜单 ALISGame/Art/Rebuild Single Map Kit，仅在停止播放时使用。


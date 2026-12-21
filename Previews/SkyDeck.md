# 晴空训练场

在 Windows 上运行 [SkyDeck.exe](../Build/SkyDeck/SkyDeck.exe)，保留同目录的 DLL 和数据文件。也可以在 Unity 2022.3.10f1 双击 [SkyDeck.unity](../Assets/Scenes/SkyDeck.unity)，按 Play 后点击 Game 窗口。

[实机演示](SkyDeck.mp4) · [初始画面](SkyDeck.png) · [射击画面](SkyDeckBattle.png)

演示由独立测试版本以模拟输入录制，时长约 14 秒，无声。试玩版使用键鼠控制，含音效。项目的默认构建入口已切换至[冒险第一章](Adventure.md)。要单独打包训练场，可在 Unity 的 Build Settings 中只勾选 SkyDeck。

## 玩法

移动或开火开始。消灭三波共 12 架训练机。红色虚线提示敌机即将开火，黄色重型机一次发射三枚弹丸。前两波结束后恢复最多 20 点生命。

| 操作 | 效果 |
| --- | --- |
| WASD | 沿屏幕方向移动 |
| 移动鼠标 | 独立瞄准，准星对准敌机机身 |
| 按住左键 | 连续射击 |
| 按住右键再松开 | 蓄力攻击，准星变黄后可以贯穿多个目标 |
| 空格或左 Shift | 冲刺，短暂无敌。没有移动输入时向准星方向冲刺 |
| E | 清除场上敌弹，对附近敌机造成伤害 |
| 滚轮 | 调整镜头远近 |
| Esc / R / H | 暂停或继续 / 立即重开 / 显示或隐藏操作提示 |

## 编辑

- [Gunner.cs](../Assets/SkyDeck/Gunner.cs) 用模型骨骼驱动双臂、跑步、后坐力、头发与光环。模型不含动作片段。嘴型由 [Daylight.shader](../Assets/SkyDeck/Daylight.shader) 绘制。
- [DeckBattle.cs](../Assets/SkyDeck/DeckBattle.cs) 管理战斗、镜头、波次与敌机。选中场景中的 Flight deck | Survival 可调整移速与技能冷却。
- [Campus.cs](../Assets/SkyDeck/Editor/Campus.cs) 生成教学楼、跑道、护栏和无人机。普通编辑无需重新生成。使用 Sky Deck 菜单重建会覆盖 SkyDeck 场景和生成的网格，请先另存手工修改。
- 角色来自项目内的 [Aris_Original](../Assets/Art/Aris_Original)。[模型发布页](https://www.aplaybox.com/details/model/0AEO88ZsQvyL) 标注禁止视频以外用途及二次配布。未取得额外游戏授权，请勿传播模型、工程或试玩包。对外发布前应取得相关许可或换用已获授权的角色与武器，并核对[国服同人创作指引](https://www.taptap.cn/moment/426033992362361796)。

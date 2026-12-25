# ALISGame · 返回合集

[界面与演出](../../../../Docs/ALISGame/05-界面与演出.md) · [菜单实现](../Scripts/View/UI/ChapterMenu.cs) · [共用控件](../Scripts/View/UI/AcademyUI.cs)

## 美术预览

以下为 Unity 独立预览场景中的设计稿。预览使用临时进度，应用了下文的完成页间距和确认按钮文案，不写入运行场景或存档。

| 页面 | 预览 |
| --- | --- |
| 冒险暂停 | [入口](../../../../Previews/Interface/ReturnToCollection/Pause.png) · [默认取消](../../../../Previews/Interface/ReturnToCollection/Cancel.png) · [切至返回合集](../../../../Previews/Interface/ReturnToCollection/Confirm.png) |
| 第一章完成 | [入口](../../../../Previews/Interface/ReturnToCollection/Ending.png) · [打开确认框](../../../../Previews/Interface/ReturnToCollection/EndCancel.png) |
| 反馈 | [正在返回](../../../../Previews/Interface/ReturnToCollection/Leaving.png) · [失败](../../../../Previews/Interface/ReturnToCollection/Failed.png) |
| 比例 | [21∶9](../../../../Previews/Interface/ReturnToCollection/Wide.png) · [4∶3](../../../../Previews/Interface/ReturnToCollection/Tablet.png) |

## 程序接入重点

**完成页入口要避开弹窗确认键。** Unity 热区检查发现，完成页原入口 (747, 433, 151, 76) 与弹窗右键 (737, 448, 260, 68) 重叠。原地双击 (822, 471) 会依次命中 AskReturn 和 AcceptReturn。完成页的右侧信息卡和整排操作一起下移 112，保留人物名牌的位置。在 Journal.Pause 绘完「光之剑」名牌后、绘制右侧信息卡前，仅当 ending 为真时令 y 增加 112。按钮和 Bind 热区一同移动。这样完成页入口顶边 545 距确认键底边 516 有 29 像素空隙。暂停页无需移动。若程序已有其他防误触处理，仍需验证原地双击不会完成确认。

## 按钮

暂停与第一章完成共用一排操作。最左是白色「返回合集」，中间是白色「R　返回终端」，最右是黄色「Esc　继续冒险」或「Enter　继续探索」。保留继续操作的右边缘，不加返回图标，避免和左上角的关闭菜单箭头混淆。战斗、挑战失败和信号中断界面不增加合集入口。

使用 HudCanvas 逻辑坐标，左上为原点。参考画布 1440 × 810。以下位置随画布中心一起偏移，偏移量为 ((uiWidth − 1440) / 2, (uiHeight − 810) / 2)。暂停页按钮顶边为 575，完成页为 545。

| 控件 | 左边 | 宽 × 高 | 字号 | 常态 |
| --- | ---: | ---: | ---: | --- |
| 返回合集 | 747 | 151 × 76 | 21 | Paper / Ink |
| 返回终端 | 913 | 180 × 76 | 21 | Paper / Ink |
| 继续 | 1108 | 224 × 76 | 22 | Sun / Brown |

## 确认框

复用 DeckPanel 和 HudCanvas.Command。底页保持原位置，整屏覆盖深蓝遮罩，颜色为 RGBA(12, 29, 55, 172)。遮罩接管底页输入，屏蔽底层按钮悬停反馈。白色外框居中，宽 644、高 288，使用 Paper 和 Plate，倾斜为 0。下表以白色外框左上角为原点。

| 内容 | x | y | 宽 × 高 | 样式 |
| --- | ---: | ---: | --- | --- |
| 返回合集？ | 12 | 12 | 620 × 72 | Slate，Facets 倾斜 0.05，Snow 30 居中 |
| 再次进入时将从最近的存档继续。 | 0 | 91 | 644 × 81 | Ink 23 居中 |
| Esc　取消 | 45 | 187 | 260 × 68 | 默认焦点，23 |
| 返回合集 | 339 | 187 | 260 × 68 | 次级，23 |

两键均用 Facets。焦点为 Sun / Brown，悬停为 #FFF692 / Brown。另一键为 Paper / Ink，悬停为 Sky / Ink。初次弹出只高亮左侧「取消」。右侧按钮文案与入口统一为「返回合集」。

## 交互交接

- 打开时 Enter 与 Esc 都取消。切到右侧后 Enter 确认，Esc 始终只关闭弹窗。鼠标可直接点击任一操作。取消后仍在原页面，保留暂停或通关状态。
- 返回途中隐藏两个操作，只保留标题和「正在返回合集…」。正文区域为 (0, 98, 644, 124)，Ink 24 居中。若加载失败，正文改为「无法打开合集，请重试。」，恢复两个操作，焦点回到取消。
- 进入列表后聚焦 ALISGame，使用合集自己的 CardFocus。等待原确认输入释放。沿用现有存档规则，不展示额外存档承诺或清档提示。

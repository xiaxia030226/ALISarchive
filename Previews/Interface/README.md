# 游戏界面预览

- [冒险暂停](Pause.png)
- [冒险 HUD](HUD.png)
- [核心管理](Cores.png) · [拖放替换](CoreDrag.png) · [事件选择](CoreEvents.png)
- [4∶3 核心管理](tablet-Cores.png) · [宽屏核心管理](wide-Cores.png)
- [全局 BUG](Bugs.png) · [全部解锁](BugsUnlocked.png) · [演习临时规则](BugsTrial.png) · [4∶3 显示](tablet-Bugs.png)
- [尚未解锁](Locked.png)
- [校园导览](Map.png)
- [剧情回看](Archive.png)
- [章节对话](Dialogue.png)
- [对话记录](History.png)
- [信号中断](Result.png)
- [训练场运行画面](Training.png)
- [训练暂停](TrainingPause.png)
- [宽屏暂停](wide-Pause.png)
- [宽屏 HUD](wide-HUD.png)
- [4∶3 暂停](tablet-Pause.png)
- [4∶3 地图与升降梯捷径](tablet-Map.png)

训练场两张图取自 Unity 播放模式。冒险界面使用工程中的场景与 UI 代码在独立 Unity 预览场景中渲染，使用临时的生命值、装备及剧情进度来展示不同状态。预览没有读取或覆盖玩家存档。

## 交互

- 战斗中可点击右上角暂停图标。冒险模式下也可点击底栏的地图和核心入口。
- 暂停时可以回到最近终端、进入校园导览、配置行为核心或回看已读剧情。原快捷键仍有效，长按 N 两秒的进度重置仍只支持键盘。
- 对话右上角可以查看对话记录或跳过。回看模式中，返回按钮会退出当前故事。点击对话正文继续，鼠标滚轮翻阅记录。
- 核心页可把背包里的核心拖到任一事件行，松手前能看到替换提示，拖到行外松手会取消。也可以点选核心后点击行右侧装入。点击左侧徽章切换事件，点击“卸下”移除绑定。卡片角标对应绑定行号。全局 BUG 页保留原解锁条件。
- 全局 BUG 按配置顺序展示，开关不会改变规则的位置。紫色徽章对应副弹和延迟重演，演习中借用的规则会标出临时解锁状态。
- 菜单顶部只保留标题和上下文。探索进度在暂停页内查看，核心收录数在背包标题旁，已读进度在故事列表内。战斗生命值在头像旁，光之剑能量在 Q 技能上。
- 训练模式保留独立的暂停、继续和重试流程。

## 美术资源

核心管理页用 [TriggerBadge](../../Assets/Scripts/View/UI/TriggerBadge.cs) 绘制六种事件徽章，物品图标沿用场景掉落标签的映射。详情里的时间表示爆炸延迟或维修区持续时间，核心本身没有冷却时间。

界面参考来自工程 Assets/Art/新建文件夹 的第 5 至第 9 张截图。按钮、卡片、斜切轮廓、几何背景以及边框由 [DeckPanel](../../Assets/Scripts/View/UI/DeckPanel.cs) 绘制。[九个区域的缩略图](../../Assets/Resources/Interface/Areas) 使用工程实际场景的独立相机渲染。图标按 [Emblem 枚举](../../Assets/Scripts/View/UI/AcademyUI.cs) 从左到右、从上到下排列。

以下两张图使用内置 ImageGen 生成，保留原始输出尺寸。图像工具的完整提示词如下。

### [暂停页插画](../../Assets/Resources/Interface/Clubroom.png)

参考图为工程中的 7.jpg 和 Resources/Chapter/Portraits/Aris.png。

Create ONE borderless horizontal 16:9 game pause menu BACKGROUND ILLUSTRATION with a character, absolutely ZERO interface, lettering, HUD, cards or borders. Use uploaded image 1 only as reference for the identity, clothes, futuristic white railgun and cyan halo of the dark-haired student on the LEFT, image 2 for the matching face and exact hair clip. Draw a new illustration of this same subject in her original white jacket with blue hood, white collar, sky-blue necktie and black backpack, holding one backpack strap, long midnight navy flowing hair, large luminous blue eyes and a tiny relaxed smile looking at us. Keep her blue open diamond clip on viewer right of head and a thin cyan geometric digital floating halo just above her head. IMPORTANT composition: put her face centered at 26 percent of image WIDTH and 36 percent HEIGHT, head to waist hero portrait occupying the LEFT 46% of the canvas, long flowing hair reaching lower edge, part of her characteristic enormous angular white and navy sci-fi railgun diagonally across her back. Leave top 10 percent clear for UI. Scenery is an empty sunny high-tech school game development clubroom painted in watercolor cel anime style with light blue sky, sunlit windows, curtains, monitors, desks, a hint of arcade consoles. Indirect cool daylight rim lights, sharp slender indigo linework, layered tapered hair highlights, soft cel shadows, glinting eyes, bright clean blues and whites. Right half is ONLY the room background in softer focus and light powder blue, pale and unobtrusive. No other characters, no text, no buttons, no UI whatsoever. Finished key art ready for use behind an actual menu.

### [透明图标图集](../../Assets/Resources/Interface/Icons.png)

参考图为工程中的 6.jpg。

Produce a SQUARE transparent PNG game UI sprite atlas of exactly 16 different isolated, fully colored illustrated items. A strict uniform 4 by 4 grid. Each icon centered precisely at the center of its own identical square cell and takes up only 70 percent of that cell leaving transparent gutter all around. No boxes, no backgrounds, no framing, no labels, no numbers or letters. Take the supplied game screenshot as style reference for the beautiful tiny illustrated item icons only. Cohesive anime school sci-fi RPG mobile game art, miniature three-quarter perspective enamel charms, crisp slate blue outlines, little white rim highlights, very clear silhouettes, minimal cel shading and small bright cyan, sky blue, lemon yellow and coral accents. No UI panels or text.
Row 1 left to right: a cyan futuristic sneaker with two trailing speed streaks, a glowing cobalt blue electromagnetic pulse orb with lightning, a diagonal white and blue luminous energy sword with golden hilt, a steel blue closed padlock with keyhole.
Row 2 left to right: a chunky red mechanical grenade with golden burst spark, a mint green white mechanical first aid kit with white plus, a blue armored shield with white chevron, a lavender electronic microchip with stylized bug.
Row 3 left to right: a folded light blue paper map with a red map pin, a cyan folder containing little photographs, a cyan cube microprocessor with golden corners, a yellow school ID card with blue lanyard.
Row 4 left to right: a glowing green lightning bolt, a faceted cyan diamond crystal, a golden star medal with blue ribbon, a small white and blue sci fi radio terminal with antenna. Only these sixteen icons each in its own correct place.

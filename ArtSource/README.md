# 失落的灯塔 · 八向滑动试玩

在 `art/harbor-v03` 分支，用团结引擎 1.11.4 打开 `OceanCube`，双击 [HarborArt.unity](../OceanCube/Assets/HarborArt/HarborArt.unity)，按 ▶ 播放。打开 [Harbor.unity](../OceanCube/Assets/Harbor.unity) 会进入玩法组用来对照的基础场景。

![开局时八个方向都能走，左下角为撤销和重来](Previews/SwipeStart.png)

## 怎么玩

- **电脑**　把鼠标移到方块上，按住左键，向上、下、左、右或四个斜向拖动。**手机**　单指在方块上做同样的动作。罗盘上的亮点表示当前能走的方向，橙色标出选中的航线。
- **出发**　按住可以预览和改向。提示「松开出发」时松手，船就自动前进一站，消耗一步。每次等船停稳再滑下一次。
- **取消**　滑回按下的位置再松开。轻点、滑动太短、滑向不通的水道均不耗步。左下角的回弯箭头撤销一步，圆形箭头从码头重来。
- 方向键按住预览四个正方向，松开出发。Esc 取消，Z 撤销。鼠标右键拖动观察，滚轮缩放。
- 只有出发才推进时间。第三步到落日，第五步到月夜，撤销会恢复上一步的天色。赢了以后点「确认回港」才会写入本机存档。

| 试一次 | 预期结果 |
| --- | --- |
| ↑ ↓ ↑ 或 ↗ ↙ ↖ | 从码头接人，经断桥到灯塔，余两步 |
| ↑ ↑ ↑ ↑ ↑ | 经过鲸湾、水闸，救出白鲸，夜里送达居民 |
| → ← ← 或 → → → → ← | 原来的三步救人和五步双救援都保留 |
| ↑ 后向左滑 | 提示水道不通，松开仍在车站，剩四步 |
| ↑ 后向下滑，按住再滑回起点 | 先看到断桥测算，随后取消，居民仍在船上 |

## 断桥预览

上滑到达车站，向下滑并按住，对照水深和净高。按住改成向上滑时，目的地变为鲸湾，测算卡收起。原航线可通过右滑到达车站后左滑，或连续右滑三次到达水闸后再右滑来复测。

| 横屏 · 车站往断桥 | 竖屏 · 相同航线 |
| --- | --- |
| ![横屏预览](Previews/SwipeBridge.png) | ![竖屏预览](Previews/SwipePortrait.png) |

以上画面来自 Windows 测试程序，竖屏为 490 × 870 窗口。所有进桥动作都在朝向 0 抵达，沿用 [断桥参考截面](Bridge.md)。测算只提供提示。

## 团结引擎相机实拍

| 晴昼 · 码头 | 落日 · 水闸 | 月夜 · 灯塔 |
| --- | --- | --- |
| ![晴昼](Previews/Day.png) | ![落日](Previews/Dusk.png) | ![月夜](Previews/Night.png) |

## 与玩法组并行开发

- [HarborGestures.cs](../OceanCube/Assets/HarborArt/HarborGestures.cs) 处理方块拾取、拖动、松手、取消和触点归属。[HarborIcons.cs](../OceanCube/Assets/HarborArt/HarborIcons.cs) 绘制撤销和重来图标。
- [HarborCompass.cs](../OceanCube/Assets/HarborArt/HarborCompass.cs) 只给美术场景的 `Voyage` 实例在内存中增加航线。正向转 90°，斜向沿体对角线转 120°。姿态表包含立方体的 24 个朝向，前四项沿用 G01 的编号。船能走的路线取决于当前位置和朝向。
- [双人开发看板](../HANDOFF.md) 中的 G02 仍按原始 `level01.json` 的七条航段对照 E02 和 E06。不需要修改原版关卡、存档键或给 G01 传入新朝向。两场景共用回合结算、撤销与存档。

## 美术结构

- [概念图与原始提示词](Concepts.md) 记录三套方向。[harbor.py](harbor.py) 是可重建的模型源文件，游戏读取 [Harbor.fbx](../OceanCube/Assets/HarborArt/Models/Harbor.fbx)。安装引擎即可试玩，不需要额外安装 Blender。
- 在 Blender 5.1.1 中重做模型可从仓库根目录运行 `blender -b --factory-startup --python-exit-code 1 --python ArtSource/harbor.py -- <输出目录>`，输出可编辑的 Harbor.blend 和用于导入的 Harbor.fbx。保留原有 .meta，确认九个对象名字不变。顶点色保存局部遮蔽，透明度标识灯光、屋顶和普通材质。
- [HarborLook.cs](../OceanCube/Assets/HarborArt/HarborLook.cs) 按已确认步数调整镜头、海面裁剪、船和鲸的局部动作以及着色器参数。[HarborHud.cs](../OceanCube/Assets/HarborArt/HarborHud.cs) 显示航线、余步和回港结果。美术组件只挂在新场景。
- 海水使用实时着色器表现波光与焦散。断桥先分开再下沉，闸门和玻璃随壳体转动，港口地标保持竖直。水面始终水平，按当前立方体朝向裁剪。目前没有引入流体模拟。

## 复测方法

在命令行运行 `Tuanjie.exe -batchmode -force-d3d11 -projectPath "<OceanCube 的绝对路径>" -executeMethod HarborArtCheck.Run -logFile "<日志路径>"`，脚本完成后自行退出。用未被其他编辑器占用的工程副本测试。成功标志为 `SEA_OK rules`、`SEA_OK scene + URP`、`G01_OK`、`COMPASS_OK`、`A03_OK`、`GESTURE_OK` 和 `ART_OK`。相机画面输出到工程的 `Logs/`，不含屏幕界面。

只有需要从基础场景重新生成美术副本时才使用 `HarborArtCheck.Rebuild`，它会重写独立的 HarborArt.unity。若手工调整过该场景，请先检查更改。

## 本轮交接

Windows、团结引擎 1.11.4、D3D11。已复测基础场景、美术场景、断桥及两条原解法。八向测试遍历了 79 个可达状态和 100 次状态转移。手势测试从方块拾取开始，覆盖短滑、滑回、改向、触点切换、重复松手、受阻和上滑、下滑、左上滑通关。

触摸测试在 Windows 中向手势处理函数传入模拟触点。Android 和 iOS 真机上的触控、字体和安全区，第二台电脑上的操作手感，以及回港后重启读取存档仍需实测。测试脚本没有写入玩家存档。

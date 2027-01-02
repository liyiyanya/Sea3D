# 失落的灯塔 · A05 灯塔救援

在 `art/harbor-v03` 分支，用团结引擎 1.11.4 打开 `OceanCube`，双击 [HarborArt.unity](../OceanCube/Assets/HarborArt/HarborArt.unity)，按 ▶ 播放。打开 [Harbor.unity](../OceanCube/Assets/Harbor.unity) 会进入玩法组用来对照的基础场景。

## A05 · 跟着居民走一遍

先保持默认水位。**上滑、下滑、左上滑**，三步抵达灯塔。船到站后留意船头的黄衣旅客。终点移到了灯塔台阶前，居民下船后会走上石阶。试着撤销，居民会随船回到断桥。

想同时救白鲸，重来后**连续上滑五次**。第三步抵达水闸，第四步开闸，第五步到灯塔。途中可以看到船尾碎浪、黄昏的远帆和入夜后的灯塔光束。

![双重救援后的灯塔](Previews/A05Beacon.png)

| 黄昏 · 居民在船头 | 开闸 · 白鲸换气 |
| --- | --- |
| ![水闸](Previews/A05Dusk.png) | ![开闸](Previews/A05Rise.png) |

**预览水位**　停船后打开「水位试航」。电脑用鼠标悬停，触屏按住档位。移开或取消就回到原水位，选中才改变通行判断。预览不消耗步数，不影响撤销。按步数自动变化的潮位仍待 G04 接口确定。

<details>
<summary>查看三步送达的竖屏模拟画面</summary>

![居民走到灯塔门前](Previews/A05Portrait.png)

</details>

## 一分钟试出水位差别

1. 在方块上向上滑，接到车站居民。等船停稳，点横屏右上角或竖屏右下角的「水位试航」。
2. 选「低水位」，向下滑并按住。观察水位、浮台和小船降低，桥墩露出，航线变橙。松手后仍在车站，余 4 步。
3. 切到「高水位」再次下滑。水深足够，船顶却过不去。试试切到「临界水位」，下滑就能过桥，再向左上滑可以把居民送到灯塔。
4. 想验证救鲸时，点圆形箭头重来，连续上滑三次到水闸。高水位下再上滑应保持闸门关闭，剩 2 步。换回正常水位，上滑放鲸再撤销，应回到未开闸的水闸。

![到达车站后打开水位试航](Previews/TideMenu.png)

| 试航档位 | 水面 Y | 可用水深 | 桥下净高 | 进桥 |
| --- | ---: | ---: | ---: | --- |
| 正常 | 0.00 | 1.20 | 0.92 | 通过 |
| 临界 | +0.03 | 1.23 | 0.89 | 刚好通过 |
| 高 | +0.05 | 1.25 | 0.87 | 净高差 0.02 |
| 低 | −1.04 | 0.16 | 1.96 | 水深差 0.03 |

水位按场景单位计。小船吃水 0.19，水上高 0.89。绿色航线可以通过，橙色航线表示受阻。被挡住时，松手也能看到原因，不用一直按着。

| 低水位 · 船底会搁浅 | 高水位 · 船顶会碰桥 |
| --- | --- |
| ![低水位进桥受阻](Previews/TideLow.png) | ![高水位进桥受阻](Previews/TideHigh.png) |

**默认关闭试航**，此时进桥测算仅供参考。切换水位不会推进航程和天色。拖动或航行过程中不能换档，停稳后可以继续调整。重来会保留试航档位。选「退出试航」可立即回到原规则。确认回港会清除游戏内选择的档位，水位不写入存档。

<details>
<summary>查看 Windows 竖屏模拟画面</summary>

![竖屏航线受阻](Previews/TidePortrait.png)

</details>

## 怎么玩

- **电脑**　把鼠标移到方块上，按住左键，向上、下、左、右或四个斜向拖动。**手机**　单指在方块上做同样的动作。罗盘上的亮点表示当前能走的方向，金色标出当前方向，橙红色标出进桥受阻的方向。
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

在命令行运行 `Tuanjie.exe -batchmode -force-d3d11 -projectPath "<OceanCube 的绝对路径>" -executeMethod HarborArtCheck.Run -logFile "<日志路径>"`，脚本完成后自行退出。用未被其他编辑器占用的工程副本测试。成功标志为 `SEA_OK rules`、`SEA_OK scene + URP`、`G01_OK`、`G02_OK`、`G03_OK`、`COMPASS_OK`、`TIDE_OK`、`A03_OK`、`GESTURE_OK`、`A04_OK`、`A05_OK` 和 `ART_OK`。相机画面输出到工程的 `Logs/`，不含屏幕界面。

只有需要从基础场景重新生成美术副本时才使用 `HarborArtCheck.Rebuild`，它会重写独立的 HarborArt.unity。若手工调整过该场景，请先检查更改。

## 联调记录

- [HarborRescue.cs](../OceanCube/Assets/HarborArt/HarborRescue.cs) 复用场景内的旅客和白鲸模型，最后一段预览和实航共用同一条靠岸曲线。[HarborWake.cs](../OceanCube/Assets/HarborArt/HarborWake.cs) 按船体实际位置记录短航迹。撤销和重来会清空航迹。
- A05 在播放模式中验证了四档悬停命中、取消、低潮浮台、登船、上岸、撤销和重来。Windows 测试程序通过鼠标和触点处理方法走完三步与五步路线，核对船头和台阶位置。
- [HarborTide.cs](../OceanCube/Assets/HarborArt/HarborTide.cs) 提供可选的试航入口。沿用 [G03](https://github.com/liyiyanya/Sea3D/pull/3) 的 `Voyage.Inspect` 取得候选路线、测量和通行结论。航行前由 `Voyage.Sail` 复核，未配置时按 [A03 截面](Bridge.md) 给出参考值。
- 在「一立方海 → 玩法 → G03 断桥试航」窗口挂上外部配置时，游戏内入口只读。关闭窗口会解除该配置并取消当前预览。基础场景使用固定画面水位，美术场景会随配置改变水面和船只位置。两者只在已标定的断桥入口进行测算。
- Windows、团结引擎 1.11.4、D3D11。原版和美术场景均通过播放检查。八向图遍历 79 个状态、100 次转移。[试航测试](../OceanCube/Assets/HarborArt/Editor/HarborTideCheck.cs) 对照全部 43 条航段和 11 个进桥入口，检查过期预览、受阻不耗步、不放鲸、撤销与关闭试航。测试不写入玩家存档。
- 页面截图来自 Windows 测试程序，使用 1440 × 810 和 490 × 870 窗口。触摸在 Windows 上用模拟触点验证。手机真机、第二台电脑和新版回港重启读档待复测。

# 失落的灯塔 · 美术试玩

用团结引擎 1.11.4 打开仓库的 `OceanCube`，双击 [HarborArt.unity](../OceanCube/Assets/HarborArt/HarborArt.unity)，按播放。原版 [Harbor.unity](../OceanCube/Assets/Harbor.unity) 保留给玩法组复测。两个场景共用同一份关卡、回合逻辑和回港记录。

## A03 · 怎样看到断桥测算

起点选右转并确认，到车站选左转，先停在预览。观察左侧的可用水深、桥下净高，再和船的需求比较。切到右转去鲸湾，测算卡会收起。取消预览不扣步。另一条路线连续右转并确认三次，到水闸再次预览右转。

![从车站预览去断桥](Previews/BridgeStation.png)

![在落日水闸预览放鲸路线](Previews/BridgeGate.png)

画面来自 Windows 测试程序。水面虚线引导小船对准桥心。只有两条进桥航线使用 [断桥参考截面](Bridge.md)，提示不会改变正式通关规则。

## 团结引擎相机实拍

| 晴昼 · 码头 | 落日 · 水闸 | 月夜 · 灯塔 |
| --- | --- | --- |
| ![晴昼](Previews/Day.png) | ![落日](Previews/Dusk.png) | ![月夜](Previews/Night.png) |

## 航程

以确认为准，等待、预览和取消都不会改变时间。白天起航，第三步达到落日，第五步进入月夜。撤销后天色退回上一步。确认回港后亮灯，再次出航切回晴昼。三步通关会在落日抵达灯塔，五步通关可看到夜景。

| 操作 | 观察 |
| --- | --- |
| 点右转，再取消 | 立方体预览翻转，码头仍余 5 步，光照不变 |
| 右、左、左 | 经车站和断桥到灯塔，送达居民 |
| 连续右转三次 | 坐船到水闸，天空转暖，余 2 步 |
| 再右转、撤销 | 白鲸先游出，随后回到水下，闸门复原，天色恢复 |
| 再右转、左转 | 送达居民并救出白鲸，夜空与灯火出现 |

方向键预览，回车出发，Esc 取消，Z 撤销。右键拖动观察，滚轮缩放。建议横屏。请按原有分工在 [双人开发看板](../HANDOFF.md) 查看 G02。

## 美术结构

- [概念图与原始提示词](Concepts.md) 记录三套方向。[harbor.py](harbor.py) 是可重建的模型源文件，游戏读取 [Harbor.fbx](../OceanCube/Assets/HarborArt/Models/Harbor.fbx)。安装引擎即可试玩，不需要额外安装 Blender。
- 在 Blender 5.1.1 中重做模型可从仓库根目录运行 `blender -b --factory-startup --python-exit-code 1 --python ArtSource/harbor.py -- <输出目录>`，输出可编辑的 Harbor.blend 和用于导入的 Harbor.fbx。保留原有 .meta，确认九个对象名字不变。顶点色保存局部遮蔽，透明度标识灯光、屋顶和普通材质。
- [HarborLook.cs](../OceanCube/Assets/HarborArt/HarborLook.cs) 按已确认步数调整镜头、海面宽度、船和鲸的局部动作以及着色器参数。[HarborHud.cs](../OceanCube/Assets/HarborArt/HarborHud.cs) 使用原首关的确认、撤销、重来与存档逻辑。美术组件只挂在新场景。
- 海水使用实时着色器表现波光与焦散。断桥先分开再下沉，闸门和玻璃随壳体转动，港口地标保持竖直。航路由关卡表决定，G01 负责测算预览航道净空。目前没有引入流体模拟，也没有改关卡判定。

## 复测方法

在命令行运行 `Tuanjie.exe -batchmode -force-d3d11 -projectPath "<OceanCube 的绝对路径>" -executeMethod HarborArtCheck.Run -logFile "<日志路径>"`，脚本完成后自行退出。用未被其他编辑器占用的工程副本测试。成功标志为 `SEA_OK rules`、`SEA_OK scene + URP`、`G01_OK`、`A03_OK` 和 `ART_OK`。相机画面输出到工程的 `Logs/`，不含屏幕界面。

只有需要从基础场景重新生成美术副本时才使用 `HarborArtCheck.Rebuild`，它会重写独立的 HarborArt.unity。若手工调整过该场景，请先检查更改。

## 本轮交接

在 Windows、团结引擎 1.11.4 和 D3D11 下运行了规则测试、基础场景播放和美术场景播放。美术场景覆盖预览、取消、右右右到水闸、放鲸、撤销、再次放鲸、左转到灯塔、模拟回港及再次出航。检查相机输出中的模型遮挡、水平水面和天色。模拟回港不写 PlayerPrefs。

待两台电脑手动核对中文界面、鼠标与快捷键、缩放时遮挡和真实回港后跨次读取存档。本轮已核对 1440×810 与 1024×768 的测试程序截图。玩法组可独立进行 G02。

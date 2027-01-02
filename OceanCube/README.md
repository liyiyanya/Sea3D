# 一立方海 · 团结引擎首关

用团结引擎 Hub 打开仓库中的 `OceanCube` 目录。编辑器版本为 **团结引擎 1.11.4（2022.3.62t21）**，使用 URP 14.2.0-t1。两台电脑请保持相同版本。首次打开需要等待包导入和着色器编译。

**八向试玩**　双击 `Assets/HarborArt/HarborArt.unity`，按 ▶ 播放。在方块上按住鼠标左键或用单指滑动，松开出发，滑回起点取消。连续上滑五次体验双重救援。船停稳后可点「水位试航」，悬停预览四档水位。详见[操作与截图](../ArtSource/README.md)。

## 基础场景复测

在 Project 面板双击 `Assets/Harbor.unity`，按顶部 ▶ 播放。点击 Game 视图后可使用键盘。建议横屏。

- 点击左右方向或按 ← → 预览翻转。允许换方向，按 Esc 取消，按 Enter 或点「确认航行」出发。
- 右键拖动观察，滚轮缩放。按 Z 撤销，点击「重来」回到起点。
- 先去车站接居民，五步内送到灯塔。成功后点「确认回港」保存。浏览器和引擎各用独立的本机存档。

## 基础场景交接范围

首关使用基础几何模型。海面按旋转方块的水平截面生成，航道由关卡数据决定。局部流体、细化模型、声音、拖动翻转、随机冒险和经营尚未迁入。老版留在同一仓库的 Sea3D 目录供对照。

| 文件 | 用途 |
| --- | --- |
| Assets/Voyage.cs | 纯回合状态、预览、撤销、胜负 |
| Assets/Resources/level01.json | 首关数据，来自仓库 T01/src/level01.json，改规则时请同步两处 |
| Assets/SeaView.cs | 三维布局、水平水面、镜头和航线 |
| Assets/OceanGame.cs | 输入、航行动画、中文界面与回港 |
| Assets/Editor/SeaSetup.cs | 首关规则和场景检查。首次生成场景后，已有场景不会被重建 |
| Assets/Editor/SeaPlay.cs | 命令行播放模式冒烟测试 |

## 复测

使用编辑器命令行，项目路径指向本目录。规则测试使用 `-batchmode -nographics -quit -projectPath "<工程绝对路径>" -executeMethod SeaSetup.Verify`。播放测试使用 `-batchmode -force-d3d11 -projectPath "<工程绝对路径>" -executeMethod SeaPlay.Run`，测试脚本负责退出。

下一位开发者请在第二台电脑导入并手动复测。右左左应普通通关。连续右转四次后撤销，应回到水闸，余两步。再右转、左转应同时救人救鲸。确认回港，停止播放，重新播放再普通通关，回港应仍有白鲸。

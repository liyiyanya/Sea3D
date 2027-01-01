# 《一立方海》V0.3 双人开发看板

**逻辑组现在可以开始 G01。** 从 `main` 的团结引擎工程出发，无需等待美术合并。可运行的首关基线为 [c6253da](https://github.com/liyiyanya/Sea3D/commit/c6253da)。这轮先打磨《失落的灯塔》。随机冒险、轻度家园和双人联动留到后面。

| 谁 | 分支与进度 | 本轮交付 |
| --- | --- | --- |
| 发起人和 Codex · 美术 | [art/harbor-v03](https://github.com/liyiyanya/Sea3D/tree/art/harbor-v03) · A02 已提交，待两机试玩 | Blender 模型、玻璃与海水表现、灯光、镜头、操作界面、独立美术场景 |
| 伙伴和 Codex · 玩法 | [gameplay/passage-v03](https://github.com/liyiyanya/Sea3D/tree/gameplay/passage-v03) · G01 待开始 | 先在另一台电脑复测首关，再实现可独立测试的航道净空判断 |
| 两人一起 | 合并前各跑一次对应验收 | 检查两种胜利、失败撤销和重开存档，再决定是否让净空判断影响正式路线 |

**美术进度**　[晴昼、落日和月夜实机截图与试玩说明](https://github.com/liyiyanya/Sea3D/blob/art/harbor-v03/ArtSource/README.md) · [c94e482](https://github.com/liyiyanya/Sea3D/commit/c94e48203c0a876888f8a90f9ac4086c0bcea9cb)。Windows 上原场景与美术场景的播放测试已通过。真实回港存档与界面交互待两机手动核对。玩法组继续在自己的分支做 G01，无需切换美术分支。之后先发 PR，附测试结果，双方确认后再合并。

## 伙伴的第一件事 · G01

1. 用团结引擎 **1.11.4（2022.3.62t21）** 从 Hub 添加 [OceanCube](OceanCube)，打开 [Harbor.unity](OceanCube/Assets/Harbor.unity)，按播放。第一次导入需等待依赖安装。先记下机器上的编辑器版本和控制台第一条错误（如有）。原版网页版位于 Sea3D，方便对照。
2. 读 [Voyage.cs](OceanCube/Assets/Voyage.cs)、[关卡表](OceanCube/Assets/Resources/level01.json) 和 [现有复测](OceanCube/Assets/Editor/SeaSetup.cs)。按下表复测。没有编辑器时，代码与独立测试可以先做，实际运行记为待测。
3. 在 `OceanCube/Assets/Gameplay/` 新建可独立调用的 C# 航道净空判断和 `Editor` 测试，带上引擎生成的 .meta。**第一版先独立验证**，用测试数据模拟桥洞，保留现有七条航段和五步通关解法。不要从水面波纹、碰撞帧或摄像机读数决定胜负。
4. 输入为翻转后的朝向、局部空间中的通道截面顶点、水面高度、船的吃水深度与水面以上高度。沿用 [SeaView](OceanCube/Assets/SeaView.cs) 的约定，竖直轴 Y，水面初始世界 Y=0，朝向 0、1、2、3 对应绕 Z 轴转 0°、−90°、−180°、−270°。把截面顶点转到世界空间，计算最低和最高 Y。先用矩形截面，假定宽度足够。深度和上方空间都足够才通行，刚好相等算通过。返回能否通过、可用水深、可用净高和阻塞原因，调用不得消耗步数或改变存档。
5. 在 PR 写清测试命令和实测结果。下一项 G02 再共同确认桥洞采样点和数据格式，接入预览与提交共用的判断。未确定采样点前别改首关平衡。

### 净空测试样例

只作测试，单位为场景单位。船吃水 0.20、水上高 0.40。矩形局部 X 范围为 −0.25 到 0.25，Y 范围为 −0.30 到 0.60。

| 朝向 | 世界水面 Y | 期望 |
| --- | --- | --- |
| 0 | 0 | 水深 0.30、净高 0.60，可通行 |
| 0 | −0.15 | 水深 0.15，搁浅 |
| 0 | 0.25 | 净高 0.35，桥下过低 |
| 1、3 | 0 | 水深和净高均为 0.25，桥下过低 |
| 2 | 0 | 净高 0.30，桥下过低 |
| 0 | 0.20 | 净高正好 0.40，可通行 |

另测四次右转恢复原值、重复预览结果一致、越界或空截面有明确错误。浮点数比较允许小误差。

### 共同回归

每个方向都需确认，L 左转，R 右转。用独立测试存档。

| 操作 | 应看到 |
| --- | --- |
| 起点 L、R 预览再取消 | 仍在码头，5 步，不能撤销 |
| RLL | 普通成功，余 2 步 |
| RRRR 后撤销 | 回到水闸，余 2 步，闸关，未救鲸 |
| RRRRL | 最后一步送达，白鲸获救。确认回港后重开，再普通通关回港仍有鲸 |
| RLRLR → 撤销 → L | 从失败恢复并以 0 步获胜 |
| RRRRR | 失败，不能保存奖励 |

## 两边的边界

- 美术组用 `OceanCube/Assets/HarborArt/`、`ArtSource/` 和界面层，独立场景演示。玩法组用 `OceanCube/Assets/Gameplay/`。G01 期间保持 `Voyage`、`SeaView.Frame`、原场景、关卡 JSON 和存档键不变。需改共享文件时先在 PR 约定接口。
- 美术按**已确认步数**从晴天过渡到落日和月夜。预览保持当前时间，撤销回退，回港亮灯。三张[方向稿](ArtSource/Concepts)用于沟通，实际效果以引擎为准。
- 不提交引擎缓存、个人账号、存档、令牌和日志。提交新资源及同名 .meta。每次提交写清改动、测试、未验证项、下一位要做的事。

## 把下面这段交给伙伴的 Codex

> 请读取 https://github.com/liyiyanya/Sea3D 的 HANDOFF.md 和 OceanCube/README.md。你负责玩法组 G01。先检查本地未提交的工作，拉取最新基线，在 gameplay/passage-v03 分支工作。复测首关，写独立航道净空判断和测试，记录实测与未测。保留原场景、美术目录、现有通关和存档规则。完成后给出提交号及提交 PR 的链接或步骤。

首次拉取可用 `git clone https://github.com/liyiyanya/Sea3D.git`。进入仓库根目录后执行 `git switch gameplay/passage-v03`，已有该分支先检查工作区再用 `git pull --ff-only`。公开仓库允许读取，写入需要协作者权限。没有写权限可在个人 Fork 从最新 main 创建同名分支，向上游 main 发起 Pull Request。

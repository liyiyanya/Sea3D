# 一立方海 · 失落的灯塔

翻转一座装在玻璃方块里的海港。你有五步，去车站接上居民，再把他们送到灯塔。船会自己沿水路航行，你要做的是决定哪一面朝上。

**八向滑动试玩**　打开 `OceanCube/Assets/HarborArt/HarborArt.unity`，按住方块滑动，松手出发。[操作示例和游戏截图](ArtSource/README.md)

**双人开发中**　[查看 V0.3 分工和验收路线](HANDOFF.md) · 玩法组继续 G02 断桥对照。美术分支已提供 [A03 进桥预览和试玩说明](https://github.com/liyiyanya/Sea3D/blob/art/harbor-v03/ArtSource/README.md)。

**当前开发工程**　[团结引擎 1.11.4 · 打开与协作说明](OceanCube/README.md)。复测基础场景时用 Hub 打开 OceanCube，加载 Assets/Harbor.unity。以下内容介绍保留的网页参考版。

**网页试玩**　打开 [一立方海3D.html](Sea3D/一立方海3D.html)，用文件页右上角的 **Download raw file** 下载到电脑，再用 Edge 或 Chrome 打开。也可以从仓库下载全部文件后，双击 `Sea3D/一立方海3D.html`。支持离线游玩，无需安装开发工具。

## 这一版能做什么

- 选方向后先看转过 90° 的海港。海面保持水平，白色航线和橙色箭头指向下一站。余步显示「4 → 3」时，船仍停在原地，确认才会消耗一步。
- 到车站可以直接换看另一条路，比较桥洞、水面和绕路的代价。取消会回到原来的朝向。也可以横拖方块，按住观察，松手出发。
- 支持撤销、重来和两种成功结局。水面涟漪为静音玩家保留线索。只有胜利后按「确认回港」才会写入记录。

存档保存在当前浏览器。请在原来的文件位置用同一浏览器重开。仓库同步代码，玩家存档留在各自电脑上。更多操作见[航行指南](Sea3D/README.md)。

## 两个人怎样接力

把 [仓库首页](https://github.com/liyiyanya/Sea3D) 发给伙伴或他的 Codex。首次开发可在工作目录执行下列命令。

```sh
git clone https://github.com/liyiyanya/Sea3D.git
cd Sea3D
```

后续在本地项目里先用 `git status` 检查自己的改动。保存好正在做的工作后，回到 `main` 执行 `git pull --ff-only`。每次新任务单独开分支，完成后发起 Pull Request。只有读取权限的伙伴可以先 Fork，在自己的仓库提交分支，再向本仓库提改动。

## 给下一位开发者

当前是单人首关的 Three.js 原型。首关有六个停靠点、七条预设航段。通行由关卡表决定，水面和倒影负责表现。随机航线、家园建设、双人转水属于后续计划。

| 想改的部分 | 从这里开始 |
| --- | --- |
| 地点、航段、提示和步数 | [关卡数据](T01/src/level01.json) |
| 预览、确认、撤销与胜负 | [回合规则](T01/src/rules.js) |
| 拖动、按键、界面和存档 | [交互](Sea3D/src/play.js) · [页面](Sea3D/src/index.html) · [样式](Sea3D/src/style.css) |
| 旋转、航线、船和水面 | [三维场景](Sea3D/src/world.js) · [海水](Sea3D/src/water.js) |
| 规则与浏览器验收 | [规则测试](T01/tests/rules.test.cjs) · [浏览器测试](Sea3D/tests/browser.cjs) |

### 构建和测试

在仓库根目录用 Node.js 24 执行以下命令。前两条命令无需安装额外依赖。

```sh
node --test T01/tests/rules.test.cjs
node Sea3D/build.cjs
```

编辑 `src` 下的源码。构建会重新生成单文件试玩版，提交时把它和源码一起提交，方便下一位直接双击验证。生成器依赖同级的 `T01` 与 `Sea3D`。随包提供 [Three.js 的 MIT 许可证](Sea3D/vendor/LICENSE)。

浏览器测试额外需要 Playwright 和本机 Edge 或 Chrome。以下命令适用于 Windows PowerShell。测试使用临时离线环境。

```powershell
npm install --no-save --no-package-lock playwright
node Sea3D/tests/browser.cjs
$env:BROWSER_CHANNEL = 'chrome'
node Sea3D/tests/browser.cjs
```

### 下一棒 · T20 至 T23

1. **换一台电脑复测。** 下载同一版本，离线启动。到车站，对比两个方向再取消，应仍余 4 步。完成救援、确认回港，完全退出浏览器后重开，点问号核对港湾记录。
2. **找 5 位新玩家独立试玩。** 每人用独立空档，开场只说「请在 5 步内把车站的居民送到灯塔」。记录第一次卡住的地方、是否需要提示、首通路线，以及结算后是否自己再开一局。不要提前讲支线或鼓励重玩。
3. **根据观察决定改动。** 只统计首通错过支线且看完结算选择的玩家。记录其中有几人未经提醒主动重玩。没有符合条件的玩家时记为「暂无样本」。只选一个影响最大的卡点修改并复测。

<details>
<summary>开发者复测路线（包含结局，首次试玩前请勿展开）</summary>

L 是左转，R 是右转，每次选方向后确认。

| 输入 | 应看到的结果 |
| --- | --- |
| L | 起点左转不通，余 5 步 |
| RLL | 居民获救，余 2 步。首次错过白鲸时有鲸鸣字幕和水圈 |
| RRRR 后撤销 | 从断桥回到水闸，余 2 步，闸门关闭，白鲸仍被困 |
| RRRRL | 第 5 步送达，居民和白鲸获救。确认回港后重开，再走近路也不会丢失白鲸 |
| RLRLR | 失败。撤销一步后改走 L 可在最后一步普通通关 |
| RRRRR | 已放出白鲸但居民未上岸，失败且不写入奖励 |

</details>

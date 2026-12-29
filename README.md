# Toto 快跑 · TOTO RUN

**Windows x64 · 单机游戏 · v2.4.1**

带着 Toto 穿过七座校园。选「跑酷挑战」，在三条跑道之间换道，跳过路障，收集车厘子。选「校园漫步」，就能慢下来走进图书馆，去球场打一局，或换上飞行制服驾驶教练机。

**[下载安装包 MSI](https://github.com/luokong58/Toto-Run/releases/download/v2.4.1/TotoRun-Setup-x64.msi)**　·　[下载免安装 ZIP](https://github.com/luokong58/Toto-Run/releases/download/v2.4.1/TotoRun-Win64.zip)　·　[发布说明和校验值](https://github.com/luokong58/Toto-Run/releases/tag/v2.4.1)

两个版本均包含游戏运行环境，**玩家无需安装 Unity**。支持 Windows 10 / 11 x64。MSI 安装到当前用户目录，安装后从开始菜单打开「Toto 快跑」。安装包未作代码签名，Windows 可能提示发布者未知。选择 ZIP 时，请完整解压到可写文件夹，再运行 `TotoRun.exe`。GitHub 自动生成的 Source code 压缩包供开发使用。

[玩法与按键](docs/GAMEPLAY.md)　·　[开发过程](docs/DEVELOPMENT.md)　·　[七校开放区](docs/V23/README.md)　·　[实测记录](docs/Merged/README.md)　·　[美术源文件](ArtSource/README.md)

![海珠校区跑酷，西南门起跑区](docs/Merged/HUD.png)

## 开始第一局

| 模式 | 先试一试 | 常用操作 |
| --- | --- | --- |
| 跑酷挑战 | 跟着车厘子换道，留意提示滑铲的横杆。 | A / D 换道，空格跳，S 滑铲，Enter 重试 |
| 校园漫步 | 选白云校区，按 I 找图书馆，点「到门外」，靠近大门按 E。 | WASD 移动，M 地图，I 导览，E 开门，F 互动，P 拍照 |

校园漫步里有四项活动。按 M 选择目的地，在入口按 F。完成活动后回到原来的校园继续探索。

| 飞行员体验 | 警官演练 |
| --- | --- |
| ![飞机穿环](docs/Merged/Pilot_AirborneRings.png) | ![警官巡逻](docs/Merged/Police_OfficerPatrolHUD.png) |
| **校园羽毛球** | **洪拳擂台** |
| ![羽毛球对战](docs/Merged/Badminton_LiveRally.png) | ![洪拳挑战](docs/Merged/HongQuan_LiveCombat.png) |

## 合并版有什么变化

V2.4.1 将 V2.3 的室内探索和 V2.4 的职业活动放进同一套工程。七张地图共开放 **84 处室内区域、156 个分层打卡点**。校园地图可翻到最后一页，选中楼层后能从室外接续室内指引。人在楼上也可以改选室外活动，导览会先引导下楼和出门。

七张地图包括仲恺白云与海珠、广东警官学院嘉禾与滨江、揭东一中、揭阳真理中学及普宁潮实高中。室内与职业演练包含原创场景，不能用于现实导航。下载工程后可在本地打开 [TOUR.html](docs/V23/TOUR.html)，按校园、建筑或用途筛选 150 张实机截图。

## 从源码运行

1. 用 Git 克隆仓库，在 Unity Hub 中添加含 `Assets`、`Packages` 和 `ProjectSettings` 的根目录。使用 Unity **6000.0.63f1**、URP 17 和 Windows 构建支持，首次打开等待依赖导入。
2. 打开 [00_Bootstrap.unity](Assets/_Toto/Scenes/00_Bootstrap.unity) 后按 Play。模型已导出为 FBX，运行工程无需先安装 Blender。
3. 在根目录用 PowerShell 执行 `.\Tools\Build-Unity.ps1`。脚本默认运行 EditMode 和 PlayMode，再构建 `Builds/Win64/TotoRun.exe`，用 Python 3.11 或更新版本打出免安装包。只构建程序可加 `-SkipTests -SkipZip`。编辑器需要有效许可。
4. 如需重制安装包，设置环境变量 `WIX_BIN` 指向含 `candle.exe` 和 `light.exe` 的 WiX 3.14.1 工具目录，执行 `python Tools/Windows/installer.py`。更多步骤见[复测与打包](docs/DEVELOPMENT.md#复测与打包)。

| 目录 | 内容 |
| --- | --- |
| [Assets/_Toto/Scripts](Assets/_Toto/Scripts) | 跑酷仿真、校园漫步、四项活动、存档与 UI |
| [ArtSource](ArtSource) | 23 个可编辑的 Blender 工程 |
| [Assets/_Toto/Reference](Assets/_Toto/Reference) | 校园资料出处、核实范围及逐楼说明 |
| [Tools](Tools) | 建模、自动走查、存档模拟、Windows 构建与打包脚本 |

地图数据包含 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) 的贡献。详见[素材来源与使用范围](docs/ASSET_LICENSES.md)。原始角色参考图和第三方影像未随仓库发布。

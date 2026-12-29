# Toto 快跑开发过程

[玩法指南](GAMEPLAY.md) · [版本验证](Merged/README.md) · [返回首页](../README.md)

这份记录按工程演进整理。早期开发发生在本地，公开 Git 历史从合并版开始。下文链接到设计文档、可编辑模型、实际脚本和实机记录。各阶段设计稿中的数字、菜单名称和文件路径以当时版本为准。

## 从海珠跑道到七张地图

最早要解决的是同一条跑道上，角色换道、跳跃、碰撞和得分能否在脱离画面的情况下重复测试。工程把这些规则放进纯 C# 的 [RunSimulation](../Assets/_Toto/Scripts/Core/RunSimulation.cs)，场景层再把输入、动画和摄像机接上去。跑道按 [RoutePath](../Assets/_Toto/Scripts/Core/RoutePath.cs) 采样。这样既能在编辑器里跑一圈，也能在命令行用相同的规则压测连续重试。

海珠校区使用局部米制坐标。开发时先核对建筑轮廓、校门与道路，再检查跑道离建筑是否有足够余量。后续加入白云、揭东一中、警院嘉禾与滨江、揭阳真理和普宁潮实。每张地图有独立标识，跑酷成绩与漫步打卡按地图保存。

相关资料包括[路线设计](CAMPUS_ROUTE_DESIGN.md)、[地图选择](MAP_SELECTION_DESIGN.md)、[海珠地图核对](MAP_VERIFICATION.md)及[校园漫步设计](CAMPUS_WALK_DESIGN.md)。

## 角色与场景重做

[早期美术审计](ART_AUDIT.md)记录了空网格引用、动画缺失和重新生成资源时的标识变化。重建时把可编辑网格放在 Blender，游戏加载已导出的 FBX。角色的蒙皮、表情、骨骼和动作分别回读校验，再检查 Unity 里的预制体、材质和场景引用。

Toto 的 [Blender 工程](../ArtSource/Toto.blend) 包含 17 根骨骼、3 个蒙皮网格、6 个表情形变与 62 组动作。角色在跑道上以红衣和深绿短裤保持辨识度。进入职业场景时由 [CareerCostumeController](../Assets/_Toto/Scripts/CampusWalk/Careers/CareerCostumeController.cs) 切换装备，退出后恢复默认外观。建筑、道具和道路采用[统一的日光配色与尺度](ART_DIRECTION.md)。

可对照[资产目录与海珠建筑渲染图](ART_ASSET_CATALOG.md)、[模型制作脚本](../Tools/Art)和[模型回读结果](Merged/SourceChecks.txt)。角色原始转台参考和第三方航拍资料留在开发环境，公开工程使用已制作的模型与地图数据。

## V2.1 至 V2.2 · 让活动从校园里开始

主菜单保留跑酷与漫步。球馆和打卡点负责启动活动，活动场景负责本场的输入、计分和结算，离场再回到原校区。这个分工后来也用在飞行和警务演练上。

- [羽毛球设计](BADMINTON_DESIGN.md)记录击球、落点判断与 AI 对战。
- [洪拳设计](HONGQUAN_DESIGN.md)和[打卡点挑战](V22_CHECKPOINT_BOSS_DESIGN.md)记录动作、难度和挑战进度。
- [活动系统](ACTIVITY_SYSTEM_DESIGN.md)记录场景切换、存档及返回流程。[视觉迭代](V21_VISUAL_UPGRADE.md)记录早期场馆和界面调整。

## V2.3 · 把入口、房间和楼层接起来

先按校园建立[逐楼资料登记](../Assets/_Toto/Reference)，再做入口、走廊、门扇、楼梯与可交互区域。只有外观资料的建筑会标明限制。白云图书馆的现实资料提到七层，游戏只开放两层原创布局，见[图书馆逐层记录](V23/BY_LIBRARY.md)。

[室内制作工具](../Tools/Interiors)输出七套校园工程与一套公共家具。运行时由 [CampusInteriorStreamingSystem](../Assets/_Toto/Scripts/Interiors/CampusInteriorStreamingSystem.cs) 管理附近空间。[InteriorAtlas](../Assets/_Toto/Scripts/Interiors/InteriorAtlas.cs) 显示楼层和房间，[InteriorRoute](../Assets/_Toto/Scripts/Interiors/InteriorRoute.cs) 处理路线。走查包含从道路进入、经过门厅和房间、上下楼及返回道路。

| 白云图书馆中庭 | 普宁场馆分区 |
| --- | --- |
| ![中庭](V23/QA/BaiyunAtrium.png) | ![功能分区](V23/QA/PuningZones.png) |

[全部 84 处开放区](V23/README.md) · [建模与复测流程](V23/PIPELINE.md) · [室内性能记录](V23/PERFORMANCE.md)

## V2.4 · 飞行和警官体验

[职业系统](../Assets/_Toto/Scripts/CampusWalk/Careers)负责换装和职业状态。飞行活动把[输入与视角](../Assets/_Toto/Scripts/CampusWalk/Pilot/AircraftInputRouter.cs)、[任务进度](../Assets/_Toto/Scripts/CampusWalk/Pilot/FlightMissionManager.cs)分别维护。警官活动由[任务管理器](../Assets/_Toto/Scripts/CampusWalk/Police/PoliceMissionManager.cs)跟踪线索和演练进度。两者都通过 [SaveData](../Assets/_Toto/Scripts/Save/SaveData.cs) 的第 6 版格式保存。更多细节见[职业玩法设计](V24_CAREER_PILOT_POLICE_DESIGN.md)。

## V2.4.1 · 合并时解决的三个问题

| 问题 | 改动 | 验证办法 |
| --- | --- | --- |
| 校园地图只能显示一部分室内目的地 | [校园地图](../Assets/_Toto/Scripts/CampusWalk/CampusWalkUIController.cs)每页显示 9 个目标，保留单独的活动入口。 | 在七校逐一翻到末页，选择最后一个目标并检查对应建筑。 |
| 室内指引和室外目标可能同时生效 | [探索系统](../Assets/_Toto/Scripts/Exploration/LandmarkExplorationSystem.cs)与室内导览交接目标。楼上改选活动时先引导下楼出门。 | 选择室内球场，再改选飞行入口，检查回到室内导览和取消目标。 |
| 白云校区截取地图末页后，首轮自动走查过早开始移动 | [走查程序](../Assets/_Toto/Scripts/Interiors/InteriorReview.cs)等下一帧，再明确检查界面已关闭且移动锁已解除。 | 直接运行游戏和从 MSI 解出的程序各测一轮，分别通过 2,247 项检查。 |

把 V2.3 的楼层存档测试并入 V2.4 的职业测试后，模拟程序逐个检查 156 个楼层标识，覆盖首次与重复打卡、保存、读盘和旧进度保留。独立版、源码与安装包统一使用 `2.4.1`。

## 复测与打包

以下命令在仓库根目录的 Windows PowerShell 中运行。Unity 编辑器版本为 6000.0.63f1。脚本默认使用 Unity Hub 的标准安装位置，非默认安装位置可传 `-UnityPath` 或 `-EditorDir`。生成与校验压缩包需要 Python 3.11 或更高版本。

```powershell
# 使用编辑器自带的 Mono 和 Roslyn 运行纯 C# 仿真
.\Tools\SimHarness\Run.ps1

# 运行编辑器测试、构建 Windows 程序并生成免安装包
.\Tools\Build-Unity.ps1

# 两轮实机走查依次运行，使用各自的隔离存档
$game = (Resolve-Path '.\Builds\Win64\TotoRun.exe').Path
foreach ($mode in '-insideReview', '-totoReview') {
    $p = Start-Process -FilePath $game -WorkingDirectory (Split-Path $game) -WindowStyle Hidden -PassThru -ArgumentList "$mode -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -force-d3d11"
    $p.WaitForExit()
    if ($p.ExitCode) { throw "Review failed ($mode)" }
}
```

`-insideReview` 写入 `Builds/Win64/InsideQA`，`-totoReview` 写入 `Builds/Win64/Review`。查看 `checks.txt` 末行的失败计数。需要刷新图册时再运行 `python Tools/Interiors/collect.py`，这一步会更新文档、截图和校园资料表。普通构建使用已有资源，批量再生成资源才需要 `-RegenerateAssets`。

完成上述构建后，把 `WIX_BIN` 指向 WiX Toolset 3.14.1 的解压目录，包含 candle、light 和 WixUIExtension。以下完整工程打包操作要求 Git 工作副本，使用 Git 已纳入管理的文件列表。构建工具与游戏玩家存档均不进入分发包。

```powershell
python Tools/Windows/installer.py
python Tools/Art/archive.py
python Tools/Interiors/verify_release.py
```

[安装包脚本](../Tools/Windows/installer.py)将游戏、运行库和操作指南打入 MSI，创建当前用户的开始菜单快捷方式。验证安装包内容时还可以先在独立目录执行 Windows Installer 的管理解包，再给校验脚本传入 `--installed` 和解包出的 `TotoRun.exe` 所在目录。校验脚本会对每个游戏文件计算 SHA-256。

[安装和测试结果](Merged/README.md)区分了本次实际执行的检查和未完成的编辑器测试。

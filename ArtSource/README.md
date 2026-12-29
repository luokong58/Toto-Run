# 可编辑 3D 资产（V2.4.1 · 23 份 Blender 4.5.9 LTS 源文件）

`Interiors/` 包含 7 套校园室内工程与 1 套公共家具，对应 85 份 FBX，可用 `Tools/Interiors/verify_sources.py` 回读。[室内校验记录](../docs/V23/QA/geometry.txt) 与 [其余 15 份校验记录](../docs/Merged/SourceChecks.txt) 分开保存。

## 角色、活动与室外场景

本项目全部 3D 角色、Boss、飞机与机场、职业配饰、虚构演练嫌犯/市民 NPC、室内场馆、幻想演武场、道具与 **7 所独立校园建筑**均采用 **Blender 4.5.9 LTS** 制作（Z 向上，米制 1:1 真实尺度），一一导出至 Unity FBX 并通过 `Tools/Art/verify_sources.py` 逐网格、逐骨骼、逐动作双向回读校验（**15/15 PASS**）：

| Blender 源文件 | 导出 FBX 路径 | 内容概要 |
|---|---|---|
| `ArtSource/Toto.blend` | `Assets/_Toto/Art/Toto.fbx` | 17 骨骼、3 蒙皮网格、6 表情 BlendShape、**62 组动作**（10 跑酷 + 7 漫步 + 17 羽毛球 + 15 洪拳 + **7 飞行员 + 6 警官**） |
| **`ArtSource/TrainerAircraft.blend`** | **`Assets/_Toto/Art/Pilot/TrainerAircraft.fbx`** | **V2.4 飞行员 9 网格：机身、透明座舱罩、6 仪表可观察驾驶舱内部、可动双角操纵杆、三叶螺旋桨、可收放前三点起落架、天翔 730 客机、天翔航空岛跑道/塔台/机库、发光空中金环** |
| **`ArtSource/CareerGear.blend`** | **`Assets/_Toto/Art/Careers/CareerGear.fbx`** | **V2.4 职业穿戴与道具 11 网格：航空飞行员墨镜、机长帽、四杠肩章领带、原创星徽警帽、警徽战术腰带、卡通战术电击枪、手铐、演练手提箱、物证线索、航空/警务活动浮标** |
| **`ArtSource/SuspectNPC.blend`** | **`Assets/_Toto/Art/Police/SuspectNPC.fbx`** | **V2.4 原创虚构演练嫌犯与市民 NPC：17 命名骨骼、3 蒙皮网格（含可隐藏蒙面头套 `NPC_MaskHat`）、8 组骨骼动作（待机/巡逻/警戒/逃跑/硬直/举手投降/被捕/市民挥手）** |
| `ArtSource/Minotaur.blend` | `Assets/_Toto/Art/HongQuan/Minotaur.fbx` | 原创幻想牛头人 Boss：22 命名骨骼（含可动下颌与双节尾）、3 蒙皮网格（8,950 顶点）、**17 组 Boss 动作**（运行时支持 4 档视觉涂装变体） |
| `ArtSource/BadmintonArena.blend` | `Assets/_Toto/Art/Badminton/BadmintonArena.fbx` | 室内活力羽毛球馆 5 网格（BWF 标准球场、3D 网格球网与球柱、看台计分牌馆体、球拍、16 羽羽毛球） |
| `ArtSource/HongQuanArena.blend` | `Assets/_Toto/Art/HongQuan/HongQuanArena.fbx` | 原创东方幻想「凌云演武场」3 网格（14.5 m 八角石台、8 龙角火盆石柱围栏、翡翠重檐门楼与观战亭/战旗/远峰） |
| `ArtSource/CampusKit.blend` | `Assets/_Toto/Art/CampusKit.fbx` | 47 个障碍、车厘子与稀有收集物、道具光效、校园树木与街具 |
| `ArtSource/Haizhu.blend` | `Assets/_Toto/Art/Haizhu.fbx` | 仲恺农业工程学院海珠校区 72 网格（含 LOD0/L1/L2） |
| `ArtSource/ZhongkaiBaiyun.blend` | `Assets/_Toto/Art/Environment/ZhongkaiBaiyun/ZhongkaiBaiyun.fbx` | 仲恺农业工程学院白云校区 176 网格（65 栋建筑含 LOD、3 校门、升旗台与迎宾校名石，与海珠校区完全独立） |
| `ArtSource/JiedongNo1.blend` | `Assets/_Toto/Art/Environment/JiedongNo1/JiedongNo1.fbx` | 揭阳市揭东第一中学 52 网格（含 LOD0/L1/L2） |
| `ArtSource/GDPolice_Jiahe.blend` | `Assets/_Toto/Art/Environment/GDPolice_Jiahe/GDPolice_Jiahe.fbx` | 广东警官学院嘉禾校区 54 网格 |
| `ArtSource/GDPolice_Binjiang.blend` | `Assets/_Toto/Art/Environment/GDPolice_Binjiang/GDPolice_Binjiang.fbx` | 广东警官学院滨江校区 65 网格 |
| `ArtSource/JieyangZhenli.blend` | `Assets/_Toto/Art/Environment/JieyangZhenli/JieyangZhenli.fbx` | 揭阳市真理中学主校区 13 网格 |
| `ArtSource/PuningChaosShi.blend` | `Assets/_Toto/Art/Environment/PuningChaosShi/PuningChaosShi.fbx` | 普宁市潮实高级中学 20 网格（规划参考 TBD） |

### 全量再生与回读校验命令

```powershell
$blender = ".\Logs\Art\blender-4.5.9-windows-x64\blender.exe"
foreach ($file in "toto","aircraft","career_gear","suspect_npc","campus","baiyun","jiedong","v2_campuses","badminton_arena","minotaur","hongquan_arena","kit") {
    & $blender -b --factory-startup --python-exit-code 1 -P "Tools\Art\$file.py"
    if ($LASTEXITCODE) { throw $file }
}
& $blender -b --factory-startup --python-exit-code 1 -P "Tools\Art\verify_sources.py"
```

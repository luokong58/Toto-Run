# Toto 快跑 V2.0 — 统一多校园管理与地图选择界面设计

## 1. 统一地图管理架构
- **`MapDefinition` ScriptableObject**（`Assets/_Toto/Scripts/World/MapDefinition.cs`）：集中声明每所校园的 `mapId`、`schoolId`、`schoolName`、`campusName`、`category`（分类）、`subtitle`、`description`、`routeSummary`、`verificationStatus`（真实性核验标注）、`supportsRunner`、`supportsCampusWalk`、`isPoliceTheme`、四套独立场景引用（Blockout / Gameplay / Walk / Landmarks）、`walkSpawnPoint`、`menuStagePoint`、`expectedLandmarkCount`、`previewImage` 与解锁条件。
- **`MapRegistry`**（`Assets/_Toto/Scripts/Maps/MapRegistry.cs`）：负责自动加载 `Resources/MapDefinitions/` 下的 6 张独立 `MapDefinition` 资产、按规范顺序与学校分类（`广东高校` / `揭阳校园` / `普宁校园`）分组、缓存各校园 `CampusMapData`、解析不同模式（Runner vs Campus Walk）对应的目标场景并同步存档解锁状态。新增校园时无需改动核心跑酷与漫步控制逻辑。

## 2. 六张独立校园地图注册表
| 分类 | 学校名称 | 校区 | `mapId` | 跑酷场景 | 漫步场景 | 核验状态 |
|---|---|---|---|---|---|---|
| 广东高校 | 仲恺农业工程学院 | 海珠校区 | `ZHKU_HAIZHU` | `11_HaizhuCampus_Gameplay` | `13_HaizhuCampus_Walk` | 官方规划总平图 + 实拍风光核验 |
| 广东高校 | 广东警官学院 | 嘉禾校区 | `GuangdongPoliceCollege_Jiahe` | `31_GDPolice_Jiahe_Gameplay` | `32_GDPolice_Jiahe_Walk` | OSM 校界/16栋楼 + Esri z18 航拍（部分 TBD） |
| 广东高校 | 广东警官学院 | 滨江校区 | `GuangdongPoliceCollege_Binjiang` | `35_GDPolice_Binjiang_Gameplay` | `36_GDPolice_Binjiang_Walk` | OSM 校界/29栋楼 + Esri z18 航拍（楼名 TBD，与嘉禾严格独立） |
| 揭阳校园 | 揭阳市揭东第一中学 | 主校区 | `JiedongNo1HighSchool` | `21_JiedongNo1_Gameplay` | `23_JiedongNo1_Walk` | OSM 实测轮廓 + Esri z18 航拍 + 实拍核对 |
| 揭阳校园 | 揭阳市真理中学 | 主校区（马牙街14号） | `JieyangZhenliMiddleSchool` | `41_JieyangZhenli_Gameplay` | `42_JieyangZhenli_Walk` | OSM 主校区校界 + Esri z18 航拍（已区分分教处，楼名 TBD） |
| 普宁校园 | 普宁市潮实高级中学 | 英歌山校区 | `PuningChaosShiHighSchool` | `51_PuningChaosShi_Gameplay` | `52_PuningChaosShi_Walk` | 校址/73亩与2024落成规模核实，建筑楼位规划估算 TBD |

## 3. 主菜单与地图选择 UI 流程
- **主菜单双核心入口**：首页清晰提供 **跑酷挑战（`BtnStart`）** 与 **校园漫步（`BtnWalk`）** 两大模式入口，以及 **校园地图（6所）**、**角色选择**、**收藏与探索纪录**、**游戏设置**、**退出游戏**。
- **分类筛选与模式切换**：进入选图界面后，顶部可一键切换 **跑酷挑战 / 校园漫步** 模式，并通过分类标签筛选 `全部校园 (6)` / `广东高校 (3)` / `揭阳校园 (2)` / `普宁校园 (1)`。
- **地图卡片信息**：每张地图卡片均展示 Unity URP 实景 16:9 预览图、学校与校区名、副标题、路线摘要与核验状态标签、跑酷本图最高分与漫步地标打卡进度（`已探索 X/N`）、解锁状态与支持模式标签。
- **全键鼠支持与实时 3D 舞台预览**：支持鼠标点击以及键盘 `方向键 / WASD` 切换校园、`Enter` 直接启动所选模式、`Esc` 返回；切换任一校园时，右侧实时 3D 展示台即时加载该校校门实景作为 Toto 角色背景。

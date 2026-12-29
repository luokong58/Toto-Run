# Toto 快跑 V2.1 — 统一活动系统、存档 v4 与四入口主菜单架构设计

最后更新：2026-12-27 ｜ 引擎版本：Unity 6 LTS (`6000.0.63f1`) + URP `17.0.3`

---

## 1. 架构目标与系统解耦原则

V2.1 在完整保留 V2.0 **无限跑酷（Runner）** 与 **六所真实校园漫步（Campus Walk）** 双玩法及全部历史数据的基础上，引入两项独立可玩的核心活动模式：**羽毛球（`BadmintonActivity`）** 与 **洪拳挑战（`HongQuanActivity`）**。

为避免将非校园场地玩法耦合进六所真实校园地理管线，V2.1 采用 **「双注册表平行解耦」** 架构：

| 业务域 | 资产定义（ScriptableObject） | 运行时管理器 | 适用玩法 | 数据与场景范围 |
|---|---|---|---|---|
| **真实校园地图域**（V2.0 保留） | `MapDefinition`（`Assets/_Toto/Scripts/World/MapDefinition.cs`） | `MapRegistry`（`Assets/_Toto/Scripts/Maps/MapRegistry.cs`） | 跑酷挑战 (`Runner`)、校园漫步 (`CampusWalk`) | 6 所独立真实校园 JSON、闭环路线、地标打卡、12 个校园运行时场景 |
| **独立活动域**（V2.1 新增） | `ActivityDefinition`（`Assets/_Toto/Scripts/Activities/ActivityDefinition.cs`） | `ActivityManager`（`Assets/_Toto/Scripts/Activities/ActivityManager.cs`） | 羽毛球 (`Badminton`)、洪拳挑战 (`HongQuan`) | 原创独立竞技场场景（`60_Badminton_Arena`、`70_HongQuan_Arena`）、专属物理/战斗仿真与奖励结算 |

两套管理器同级挂载于跨场景常驻单例 `GameSession`（`Assets/_Toto/Scripts/Core/GameSession.cs`，`DontDestroyOnLoad`）之下，互不依赖，从而保证：
1. 新增或修改活动模式时，**零改动**既有 6 校园地图、跑酷三车道算法与校园漫步探索逻辑；
2. 羽毛球馆与幻想武道演武场作为**原创活动场景**独立存在，绝不冒充任何未核实的真实校园建筑；
3. 四大玩法共享底层基础设施（统一 17 骨骼 / 49 动作 Toto 角色、6 套共享外观、统一 `AudioManager`、统一 `CampusLight` + `TotoVfxSystem`、统一 Save v4 持久化存档）。

### 1.1 运行时模块分层图

```mermaid
flowchart TD
    Boot["00_Bootstrap / GameBootstrap"] --> Session["GameSession 单例 (DontDestroyOnLoad)"]
    Session --> Save["SaveManager (SaveData Schema v4)"]
    Session --> MapReg["MapRegistry (6 所真实校园)"]
    Session --> ActMgr["ActivityManager (独立活动系统)"]
    Session --> Audio["AudioManager (3 BGM + 30 SFX)"]

    MapReg --> Runner["跑酷挑战 (6 校园 Gameplay 场景)"]
    MapReg --> Walk["校园漫步 (6 校园 Walk 场景)"]
    ActMgr --> Badm["羽毛球 (60_Badminton_Arena)"]
    ActMgr --> HQ["洪拳挑战 (70_HongQuan_Arena)"]

    Menu["01_MainMenu / MainMenuUI (四入口首页)"] --> MapReg
    Menu --> ActMgr
    Menu --> Save

    Shared["共享运行时层: TotoCharacterBuilder / TotoAnimatorDriver(49动作) / CampusLight / TotoVfxSystem"]
    Runner -.-> Shared
    Walk -.-> Shared
    Badm -.-> Shared
    HQ -.-> Shared
```

### 1.2 `GameSession.Awake()` 启动初始化顺序
1. 初始化 `SaveManager`（常规运行写入 `Application.persistentDataPath`；`-totoReview` 自动化验收模式下隔离至 `Application.temporaryCachePath/TotoQA/<guid>`，不污染用户正式存档）并调用 `Save.Load()` 完成加载与必要版本迁移；
2. 加载全局调参资源 `Resources/CampusGameConfig`（`CampusGameConfigSO`）；
3. 初始化 `MapRegistry.LoadAll(Save)` 并预热当前选中校园的 `CampusMapData`；
4. 初始化 `ActivityManager.LoadAll()` 加载并排序活动定义；
5. 挂载 `AudioManager`，调用 `ApplyAllSettings()` 同步音量、分辨率、全屏、画质档位与镜头抖动开关，启动默认主菜单 BGM。

---

## 2. 统一活动系统设计（`ActivityDefinition` + `ActivityManager`）

### 2.1 `ActivityDefinition` 数据契约
路径：`Assets/_Toto/Scripts/Activities/ActivityDefinition.cs`（菜单 `CreateAssetMenu: TotoRun/Activity Definition`）

| 字段 | 类型 | 说明 |
|---|---|---|
| `activityId` | `string` | 活动全局唯一标识（如 `"BadmintonActivity"`、`"HongQuanActivity"`） |
| `kind` | `ActivityKind` | 活动枚举（`Badminton = 0`，`HongQuan = 1`） |
| `displayName` | `string` | UI 展示名称（`"羽毛球"` / `"洪拳挑战"`） |
| `subtitle` | `string` | 场景与玩法副标题 |
| `description` | `string` | 活动说明文本（含原创场馆诚实声明） |
| `rulesSummary` | `string` | 操作键位与核心规则摘要 |
| `rewardsSummary` | `string` | 奖励、成就与限定外观解锁摘要 |
| `sceneName` | `string` | 目标 Unity 场景名 |
| `controllerTypeName` | `string` | 活动主场景控制器全限定类型名 |
| `previewImageResourcePath` | `string` | `Resources` 下 16:9 实景预览图路径（供 `ResolvePreviewTexture()` 懒加载） |
| `previewImage` | `Texture2D` | 直接绑定的预览图资源引用 |
| `unlockedByDefault` | `bool` | 是否默认解锁（V2.1 两项活动均为 `true`） |
| `unlockCost` | `int` | 预留扩展解锁消耗（当前为 `0`） |

### 2.2 V2.1 已注册活动清单
由编辑器自动化管线 `TotoEditorAssetBuilder.CreateActivityDefinitions()` 统一生成至 `Assets/_Toto/Resources/ActivityDefinitions/`，并在无资产环境下由 `ActivityManager.BuildFallbackDefaults()` 提供兜底默认配置：

| 资产文件 | `activityId` | `ActivityKind` | 运行场景 | 场景控制器 | 预览图资源 | 默认解锁 |
|---|---|---|---|---|---|---|
| `Activity_Badminton.asset` | `BadmintonActivity` | `Badminton (0)` | `60_Badminton_Arena` | `Toto.Runtime.BadmintonSceneController` | `ActivityPreviews/preview_badminton` | 是 |
| `Activity_HongQuan.asset` | `HongQuanActivity` | `HongQuan (1)` | `70_HongQuan_Arena` | `Toto.Runtime.HongQuanSceneController` | `ActivityPreviews/preview_hongquan` | 是 |

### 2.3 `ActivityManager` 生命周期与奖励结算接口
路径：`Assets/_Toto/Scripts/Activities/ActivityManager.cs`

| 职责 | 核心成员 / 方法 | 行为说明 |
|---|---|---|
| **注册与排序** | `LoadAll()` / `ActivityOrder` | 从 `Resources/ActivityDefinitions` 批量加载，按 `BadmintonActivity → HongQuanActivity` 规范排序；缺失时自动构建内存回退定义；默认选中首个活动，羽毛球默认难度初始化为 `2`（普通 AI） |
| **查询与选择** | `Find(id)`、`FindByKind(kind)`、`Select(id)`、`SelectedBadmintonDifficulty` | 支持按 ID 或枚举定位活动；维护羽毛球四档模式索引（`0=单人练习, 1=简单 AI, 2=普通 AI, 3=困难 AI`） |
| **启动与重置** | `Launch(id/kind)`、`RestartCurrentActivity()` | 统一复位 `IsActivityPaused = false`、`Time.timeScale = 1f`，通过 `SceneManager.LoadScene(def.sceneName)` 进入活动场景 |
| **统一暂停** | `SetPaused(bool paused, AudioManager audio)` | 同步冻结/恢复 `Time.timeScale` 与 `audio.SetBgmPaused(paused)` |
| **羽毛球奖励结算** | `GrantBadmintonRewards(...)` | 胜场车厘子奖励：`35 + difficulty × 20 + max(0, playerScore - aiScore) × 2`；败场保底奖励：`max(10, playerScore)`；转发至 `SaveManager.RecordBadmintonMatch(...)` 写入战绩、成就与战袍解锁 |
| **洪拳奖励结算** | `GrantHongQuanRewards(...)` | 击败 Boss 车厘子奖励：`80 + battleScore / 40`；未击败保底奖励：`max(15, battleScore / 120)`；转发至 `SaveManager.RecordHongQuanBattle(...)` 写入评级、招式、成就与武道服解锁 |

### 2.4 未来活动扩展规范
后续如需新增第三项校园/幻想活动（例如乒乓球、射箭、舞狮挑战），仅需 4 步即可接入，**无需改动跑酷、漫步与选图逻辑**：
1. 在 `ActivityKind` 枚举追加新活动枚举项并在 `ActivityManager.ActivityOrder` 注册顺序；
2. 创建独立场景与场景控制器脚本，通过 `TotoEditorAssetBuilder` 生成对应 `ActivityDefinition` 资产及 `Resources/ActivityPreviews/` 16:9 预览图；
3. 在 `SaveData` 新增活动子数据结构并递增 `CurrentSchemaVersion`（在 `FromJson` 保持无损向下兼容）；
4. 在 `MainMenuUI` 增加对应入口与纪录展示行。

---

## 3. 持久化存档 Schema v4 设计与无损迁移

路径：`Assets/_Toto/Scripts/Save/SaveData.cs`（命名空间 `Toto.Sim`，纯 C# 零 Unity 引擎依赖，支持离线单元测试与仿真回归）

### 3.1 存储位置与原子防损坏机制
- **正式路径**：`%USERPROFILE%\AppData\LocalLow\TotoRunTeam\Toto 快跑\toto_save.json`
- **原子写入流程**：先以 UTF-8（无 BOM）完整写入 `toto_save.json.tmp` → 若旧主文件存在则备份为 `toto_save.json.bak` → 删除旧主文件并将 `.tmp` 原子重命名为 `toto_save.json`；任何 I/O 异常都会清理残留 `.tmp`，避免半截 JSON 损坏主存档。
- **损坏自动恢复**：`SaveManager.Load()` 优先解析 `toto_save.json`，解析失败或文件为空时自动回退至 `toto_save.json.bak`（返回 `SaveLoadStatus.RecoveredFromBackup` 并修复主文件）；若均不存在则初始化全新合法 `SaveData`（`CreatedFresh`）。

### 3.2 V2.1 新增存档数据结构

#### （1）羽毛球战绩数据：`BadmintonSaveData`（JSON 键 `"badminton"`）
| 字段（C# / JSON） | 类型 | 默认值 | 说明 |
|---|---|---|---|
| `MatchesPlayed` / `matchesPlayed` | `int` | `0` | 累计完赛场次 |
| `Wins` / `wins` | `int` | `0` | 累计获胜场次 |
| `CurrentWinStreak` / `currentWinStreak` | `int` | `0` | 当前连胜场次（失利归零） |
| `BestWinStreak` / `bestWinStreak` | `int` | `0` | 历史最高连胜 |
| `BestScore` / `bestScore` | `int` | `0` | 单场最高得分 |
| `BestScoreDiff` / `bestScoreDiff` | `int` | `0` | 最大单场净胜分差 |
| `TotalSmashes` / `totalSmashes` | `int` | `0` | 累计扣杀次数 |
| `TotalPerfectHits` / `totalPerfectHits` | `int` | `0` | 累计「完美」时机击球次数 |
| `OutfitProgress` / `outfitProgress` | `int` | `0` | `toto_badminton` 战袍进度（`0..3`；胜场 `+2`，完赛 `+1`） |
| `UnlockedAchievements` / `unlockedAchievements` | `List<string>` | `[]` | 已解锁羽毛球成就：`初登羽球馆`、`羽球首胜`、`连胜三场`、`暴力扣杀王`、`困难大师` |

#### （2）洪拳挑战战绩数据：`HongQuanSaveData`（JSON 键 `"hongQuan"`）
| 字段（C# / JSON） | 类型 | 默认值 | 说明 |
|---|---|---|---|
| `ChallengesPlayed` / `challengesPlayed` | `int` | `0` | 累计挑战次数 |
| `BossDefeats` / `bossDefeats` | `int` | `0` | 击败蛮角牛头人 Boss 次数 |
| `BestScore` / `bestScore` | `int` | `0` | 历史最高战斗评分 |
| `BestRank` / `bestRank` | `string` | `""` | 最高评分对应评级（`S` / `A` / `B` / `C`） |
| `MaxCombo` / `maxCombo` | `int` | `0` | 历史最高连击数（HIT） |
| `TotalParries` / `totalParries` | `int` | `0` | 累计「沉桥格挡」成功化解次数 |
| `UnlockedMoves` / `unlockedMoves` | `List<string>` | 4 项基础招式 | 默认：`["工字冲拳", "铁桥双推掌", "沉桥格挡", "梅花步闪避"]`；击败 Boss 后追加 `"虎鹤双形四连击"` |
| `UnlockedAchievements` / `unlockedAchievements` | `List<string>` | `[]` | 已解锁洪拳成就：`初入演武场`、`降伏蛮角牛头人`、`洪拳连击高手`、`铁桥化劲大师`、`S级武道宗师` |
| `UnlockedRewards` / `unlockedRewards` | `List<string>` | `[]` | 击败 Boss 后记录 `"岭南洪拳武道服"` |

#### （3）设置项新增：羽毛球自定义键位（`GameSettingsData`，JSON 键 `"settings"`）
| 字段（C# / JSON） | 默认值 | 功能说明 | 校验保护 |
|---|---|---|---|
| `BadmKeyNormal` / `badmKeyNormal` | `"J"` | 常规击球 / 发球 | `EnsureValid()` 非空兜底 `"J"` |
| `BadmKeySmash` / `badmKeySmash` | `"K"` | 跃起扣杀 / 网前扑杀 | 非空兜底 `"K"` |
| `BadmKeyDrop` / `badmKeyDrop` | `"L"` | 网前轻吊 | 非空兜底 `"L"` |
| `BadmKeyClear` / `badmKeyClear` | `"U"` | 后场高远球 / 挑高球 | 非空兜底 `"U"` |
| `BadmKeyDash` / `badmKeyDash` | `"Space"` | 加速跨步 / 扑救冲刺 | 非空兜底 `"Space"` |

#### （4）共享角色外观清单（`CharacterSkins.All`，共 6 套）
| `Id` | 名称 | 解锁方式 |
|---|---|---|
| `toto_classic` | 经典 Toto | 默认解锁 |
| `toto_sport` | 田径 Toto | 100 车厘子 |
| `toto_scholar` | 学霸 Toto | 250 车厘子 + 2 警徽 |
| `toto_champion` | 车厘子冠军 Toto | 500 车厘子 + 5 警徽 |
| `toto_badminton` | 羽球战袍 Toto | 赢得任意 1 场羽毛球赛、或累积 `OutfitProgress >= 3` 自动免费解锁（亦支持 180 车厘子直购） |
| `toto_hongquan` | 洪拳宗师 Toto | 击败蛮角牛头人 Boss 自动免费解锁（亦支持 300 车厘子直购） |

### 3.3 `v0 / v1 / v2 / v3 → v4` 无损迁移矩阵
`SaveData.FromJson(string json, out bool migrated)` 严格支持所有历史版本的平滑升级，并拒绝未知高版本（`schemaVersion > 4` 抛出 `FormatException`）：

| 原存档版本 | 迁移处理逻辑 | 保留数据 | 新增字段初始化 | 写回行为 |
|---|---|---|---|---|
| **v0（早期原型）** | 读取旧键 `bestScore/highScore`、`maxDistance/bestDistance`、`cherries/stars/totalStars` | 最高分、最远距离、货币数 | 补齐默认角色、6 校园解锁、v3 漫步设置、v4 活动数据与羽球默认键位 | `Load()` 返回 `MigratedFromOlderVersion` 并自动写回 v4 |
| **v1（V1.0 海珠单校）** | 完整读取跑酷成绩、收藏与基础设置；若 `mapHighScores` 为空且 `highScore > 0`，自动将历史最高分回填至 `ZHKU_HAIZHU` | 100% 跑酷分数、车厘子、警徽、彩蛋、已购皮肤、音画设置 | 补齐其余 5 所校园默认解锁、`exploredLandmarks`、漫步镜头默认参数、空 `badminton`/`hongQuan` 及羽球默认键位 | 自动升级并原子保存为 v4 |
| **v2（双校园版）** | 完整读取海珠与揭东一中分图最高分与解锁列表 | 100% 既有双校园最高分与跑酷统计 | 补齐新增 4 所校园、`exploredLandmarks`、漫步镜头设置、`badminton`/`hongQuan` 及羽球默认键位 | 自动升级并原子保存为 v4 |
| **v3（V2.0 六校园漫步版）** | 完整读取 6 校园分图最高分、全部 `exploredLandmarks` 地标打卡清单、5 项漫步镜头设置 | 100% V2.0 跑酷 + 漫步探索 + 镜头设置 | 初始化空 `badminton`/`hongQuan` 对象及 5 项默认羽球键位（`J/K/L/U/Space`） | 自动升级并原子保存为 v4 |
| **v4（V2.1 当前版）** | 原生反序列化全部字段并执行 `EnsureValid()` 范围钳制 | 全部四玩法数据 | — | 返回 `LoadedPrimary` |

---

## 4. 四入口主菜单与场景路由架构

路径：`Assets/_Toto/Scripts/UI/MainMenuUI.cs`、`Assets/_Toto/Scripts/UI/CampusIcon.cs`

### 4.1 首页布局与四平行玩法入口
主菜单采用 **左控制面板 + 右实时 3D Toto 实景舞台** 布局：
- **顶栏（`TopBar`）**：展示 V2.1 品牌标识、当前选中校园副标题与全玩法聚合状态栏（`车厘子 | 跑酷最高 | 地标 X/N | 羽球胜 | 牛头人击败`）。
- **主入口区（`HomePanel`）**：四个视觉权重平行的核心玩法按钮，均配有 `CampusIcon` 纯矢量程序化图标（无外部 PNG 版权依赖）：
  1. **`跑酷挑战`（`BtnStart`，琥珀金）**：进入选图界面并切至 `PlayModeKind.Runner`；
  2. **`校园漫步`（`BtnWalk`，翠绿）**：进入选图界面并切至 `PlayModeKind.CampusWalk`；
  3. **`羽毛球`（`BtnBadminton`，天蓝）**：打开活动简介与难度选择面板（`ActivityIntroPanel`，`ActivityKind.Badminton`），右侧 3D 展示台即时切换为 `BadmintonAnimState.Idle` 持拍准备姿态；
  4. **`洪拳挑战`（`BtnHongQuan`，赤红）**：打开活动简介与战绩面板（`ActivityIntroPanel`，`ActivityKind.HongQuan`），右侧 3D 展示台即时切换为 `HongQuanAnimState.Stance` 四平马步架势。
- **紧凑 2×2 辅助功能网格**：`校园地图 (6)`、`角色外观 (6)`、`全模式纪录`、`游戏设置`，以及底部 `退出游戏`。

### 4.2 活动简介面板（`ActivityIntroPanel`）
为羽毛球与洪拳提供统一且专属化的入场前导界面，无需额外跳转场景即可完成信息确认与难度配置：
- **左侧**：16:9 Unity URP 实机渲染预览图（`preview_badminton` / `preview_hongquan`）；
- **右侧**：实时读取 Save v4 的活动战绩卡片（羽毛球展示场次/胜场/最高连胜/最佳得分/净胜分/累计扣杀/完美击球/战袍进度/成就；洪拳展示挑战次数/击败牛头人次数/最高分与评级/最大连击/铁桥格挡次数/已掌握招式/成就）；
- **中下部**：活动背景说明、键位与规则摘要、奖励说明；当活动为羽毛球时动态显示 4 档难度切换条（`单人练习` / `简单 AI` / `普通 AI` / `困难 AI`）；
- **快捷键**：支持 `Enter` 一键进入活动场景、`Esc` 返回主菜单首页。

### 4.3 V2.1 全工程 Unity 场景清单
由 `TotoEditorAssetBuilder` 与 `TotoBuildPipeline` 统一维护，全工程共注册 **30 个场景**（其中 **17 个为启用打包的运行时可玩场景**，**13 个为仅编辑器期使用的白模/地标/角色展示校验场景**）：

| 类别 | 场景清单 | 数量 | 打包进 Win64 |
|---|---|---|---|
| 启动与主菜单 | `00_Bootstrap`、`01_MainMenu` | 2 | 是 |
| 6 校园跑酷（Runner） | `11_HaizhuCampus_Gameplay`、`21_JiedongNo1_Gameplay`、`31_GDPolice_Jiahe_Gameplay`、`35_GDPolice_Binjiang_Gameplay`、`41_JieyangZhenli_Gameplay`、`51_PuningChaosShi_Gameplay` | 6 | 是 |
| 6 校园漫步（Campus Walk） | `13_HaizhuCampus_Walk`、`23_JiedongNo1_Walk`、`32_GDPolice_Jiahe_Walk`、`36_GDPolice_Binjiang_Walk`、`42_JieyangZhenli_Walk`、`52_PuningChaosShi_Walk` | 6 | 是 |
| **V2.1 独立活动场景** | `60_Badminton_Arena`（室内羽毛球馆）、`70_HongQuan_Arena`（凌云幻想演武场） | **2** | **是** |
| 自动化测试赛道 | `90_TestTrack` | 1 | 是 |
| 编辑器校验与展示场景 | 6 校 Blockout（6）+ 6 校 Landmarks（6）+ `20_Toto_Showcase`（1） | 13 | 否 |

---

## 5. 测试与性能基准状态

- **离线仿真与存档迁移测试**（`SimTests`）及 **Unity EditMode / PlayMode / 1080p 独立构建实机性能基准**：待 V2.1 实机测试后填入 `TEST_PLAN.md`。

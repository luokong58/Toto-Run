# Toto 快跑（TOTO RUN）V2.2 多校园探索、打卡洪拳 Boss 与校园羽毛球活动架构设计

**版本**：V2.2  
**更新日期**：2026-12-28  

---

## 一、V2.2 核心产品架构升级

V2.2 将游戏整合为**两大平级核心主模式**，主菜单取消独立的羽毛球与洪拳入口：

1. **跑酷挑战（Runner Mode）**：完整保留全部七所独立校园的三车道无限跑酷、动态难度、车厘子/警徽/护盾/磁铁/双倍道具、随机种子与分地图最高分。
2. **校园漫步（Campus Walk Mode）**：升级为开放式校园探索世界中心，串联：
   - 自由 8 方向行走 / 慢跑 / 跳跃 / 一三人称视角切换 / 拍照模式
   - 小地图 & 全屏校园地图（`M`）实时导航（含地标状态与青色羽毛球活动区入口）
   - **指定打卡点 + 独立洪拳牛头人 Boss 挑战**：每处打卡点均关联独立 `CheckpointDefinition` 与分层难度的牛头人 Boss
   - **校园体育羽毛球活动区**：每所校园体育馆/操场旁自动生成游戏化羽毛球活动入口，支持自由练习与 21 分制三档 AI 对战

---

## 二、七所独立校园地图清单与学校分组

地图选择界面按学校与地区清晰分类（`MapRegistry`）：

| 分组 | 地图 ID | 学校与校区 | 跑酷场景 | 漫步场景 |
|---|---|---|---|---|
| **仲恺双校区 (2)** | `ZHKU_HAIZHU` | 仲恺农业工程学院 · 海珠校区 | `11_HaizhuCampus_Gameplay` | `13_HaizhuCampus_Walk` |
| **仲恺双校区 (2)** | `ZhongkaiBaiyunCampus` | 仲恺农业工程学院 · 白云校区（广从八路1188号 / 东一门广新路388号） | `61_ZhongkaiBaiyun_Gameplay` | `62_ZhongkaiBaiyun_Walk` |
| **广警双校区 (2)** | `GuangdongPoliceCollege_Jiahe` | 广东警官学院 · 嘉禾校区 | `31_GDPolice_Jiahe_Gameplay` | `32_GDPolice_Jiahe_Walk` |
| **广警双校区 (2)** | `GuangdongPoliceCollege_Binjiang` | 广东警官学院 · 滨江校区 | `35_GDPolice_Binjiang_Gameplay` | `36_GDPolice_Binjiang_Walk` |
| **揭阳校园 (2)** | `JiedongNo1HighSchool` | 揭阳市揭东第一中学 | `21_JiedongNo1_Gameplay` | `23_JiedongNo1_Walk` |
| **揭阳校园 (2)** | `JieyangZhenliMiddleSchool` | 揭阳市真理中学（主校区） | `41_JieyangZhenli_Gameplay` | `42_JieyangZhenli_Walk` |
| **普宁校园 (1)** | `PuningChaosShiHighSchool` | 普宁市潮实高级中学 | `51_PuningChaosShi_Gameplay` | `52_PuningChaosShi_Walk` |

> **真实性红线**：仲恺白云校区（广从八路1188号与东一门广新路388号为同一校区两处入口/登记地址）作为单一独立校区构建，与海珠校区完全隔离；七所校园建筑资产、道路、地标、打卡进度与活动点各自独立，互不混用。

---

## 三、打卡点与分层洪拳 Boss 系统

### 3.1 数据驱动结构（零硬编码）

- `Assets/_Toto/Scripts/Checkpoints/CheckpointDefinition.cs` (`Toto.Sim`)：
  - `CheckpointDefinition`：`CheckpointId`、`MapId`、`DisplayName`、`Category`、`Description`、`PosX/PosZ`、`InteractionRadius`、`Boss` (`BossEncounterConfig`)、`FirstClearReward`、`RepeatReward`。
  - `CampusCheckpointCatalog.BuildForMap(CampusMapData)`：对任意校园自动从已核实校门、地标、代表性校舍与操场/广场生成安全室外打卡点，并自动递增分配 4 个 Boss 难度梯队（最后一处固定为最终 Boss）：

| 难度梯队 | 视觉涂装变体 | 生命值 | 技能解锁与节奏特征（预警时间恒 ≥ 0.55s） | 首通奖励 | 重复奖励 |
|---|---|---|---|---|---|
| **普通 Boss** (`Normal`) | 经典青铜红甲 (`Variant 0`) | 420 | 横扫挥击 + 重击砸地 + 稳健格挡 | +65 车厘子 | +15 车厘子 |
| **精英 Boss** (`Elite`) | 钴蓝玄钢甲 (`Variant 1`) | 510 | 解锁蛮角冲撞 + 连环狂击 | +95 车厘子 | +22 车厘子 |
| **高级 Boss** (`Advanced`) | 赤焰战纹甲 (`Variant 2`) | 580 | 全五式技能 + 震地践踏 + 更快节奏 | +130 车厘子 | +30 车厘子 |
| **最终 Boss** (`Final`) | 玄金霸主甲 (`Variant 3`) | 650 | 三阶段全技宗师 · 冲撞/震地/连段组合 | +200 车厘子 | +45 车厘子 |

> 通过技能解锁与攻防节奏（而非无规则堆积血量/秒杀伤害）构建层次难度，且全部预警时长严格保证 `≥ MinWarningDuration (0.55s)`。

### 3.2 打卡与副场景往返流程

1. 玩家在校园漫步中接近打卡点 → HUD 显示地标名称、守关牛头人名称/梯队与挑战状态。
2. 按 `F` 打卡 → 播放互动动作、保存打卡状态，弹出界面显示：
   - **「发现校园地标」** / **「打卡成功！」** / **「发现强大的牛头人！」**
   - 按钮：**「挑战 Boss」**（进入独立副场景 `81_HongQuanBossArena.unity`，不破坏校园实景建筑与道路） / **「暂时离开」**。
3. 战斗结束或暂停选择**「返回校园漫步」** → `CampusActivityManager` 自动重载原校园漫步场景并将 Toto 精确恢复至进入战斗前的 `(ReturnPosition, ReturnYaw)`，弹出奖励提示；若击败本校园最后一处打卡点 Boss，则弹出**「校园探索完成！」**庆祝界面。

---

## 四、校园羽毛球活动区整合

- `Assets/_Toto/Scripts/CampusActivities/CampusActivityDefinition.cs` (`Toto.Sim`)：
  - `CampusActivityCatalog.BuildBadmintonZoneForMap(CampusMapData)` 自动为每所校园在体育馆或田径运动场/球场旁的安全室外步行道路生成**游戏化校园羽毛球活动区**（3D 青色发光光柱 + 旋转羽球标识 + 小地图/全屏地图青色标记）。
  - 界面文字明确标注为**游戏化体育活动入口（进入原创 3D 室内羽毛球馆，不冒充真实校舍内部）**。
- 接近活动区显示**「发现羽毛球活动！」**，按 `F` 弹出入口界面提供：**自由练习**、**AI 对战**（简单/普通/困难）、**返回校园漫步**。
- 赛后结算与暂停菜单均提供**继续练习**、**再打一局**、**返回校园漫步**（精确恢复原校园位置），成绩与跑酷/打卡进度分别持久化保存。

---

## 五、统一存档架构（Schema Version 5）

- `Assets/_Toto/Scripts/Save/SaveData.cs`（`CurrentSchemaVersion = 5`）：
  - 保留全部跑酷、皮肤、7 校最高分、漫步地标、羽毛球与洪拳战绩，无损自动迁移 `v0/v1/v2/v3/v4 → v5`。
  - 新增 `CheckpointSaveData`（按地图记录 `CheckedInIds`、`ChallengedBossIds`、`DefeatedBossIds`、`BossBestScores`、`CompletedCampuses`）与 `HongQuan.UnlockedBossCodex`（Boss 图鉴）。
  - 严格采用临时文件 + `.bak` 备份原子写入，存放于 `Application.persistentDataPath`。

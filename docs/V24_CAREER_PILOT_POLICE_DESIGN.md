# Toto 快跑（TOTO RUN）V2.4 — 飞行员与警官职业玩法扩展设计文档

**版本**：V2.4.0  
**架构定位**：**校园漫步（Campus Walk）开放世界内的统一职业活动扩展**（严守主菜单仅保留「跑酷挑战」与「校园漫步」两大入口，绝不将飞行员/警官/羽毛球/洪拳提升为并列主菜单模式）。

---

## 1. 统一职业角色系统（`Scripts/CampusWalk/Careers/`）

| 文件 | 职责 |
|---|---|
| `CareerDefinition.cs` | 定义五大职业身份：`Default`（默认校园探索）、`Pilot`（王牌飞行员）、`PoliceOfficer`（铁血警官）、`BadmintonPlayer`（羽球健将）、`HongQuanFighter`（洪拳武者）及对应制服色调、配饰列表、默认动画状态。 |
| `CareerCostumeController.cs` | **原地换装与骨骼挂点装配**：严禁销毁或重建 Toto 角色，直接复用已有 `TotoRigRefs` 骨骼、网格与 Animator；原地切换 `Shirt`/`Shorts`/`Shoes`/`Star` 材质，并将 `Gear_PilotSunglasses`、`Gear_PilotCap`、`Gear_PilotEpaulettes`、`Gear_PoliceCap`、`Gear_PoliceBadgeBelt`、`Gear_PoliceBlaster` 等配饰挂接至 `Head`/`Chest`/`RightHand` 骨骼。退出活动时自动调用 `RestoreDefault()` 还原默认校园服装。 |
| `CareerAnimationController.cs` | 驱动 Toto 同一套 Animator 上新增的 13 组职业骨骼动作（飞行员 `49..55`、警官 `56..61`），无缝复用既有跑步/跳跃/互动状态。 |
| `TotoCareerSystem.cs` | 统一职业状态协调器，与 `CampusActivityManager` 联动，进入活动自动切换职业，返回校园漫步自动恢复 `CareerRole.Default`。 |

### 标志性职业形象
- **飞行员 Toto（Pilot）**：标志性**航空飞行员墨镜**（`Gear_PilotSunglasses`）、纯白航空衬衫与藏青长裤、四道金杠机长肩章、红色领带与金翼徽章、机长大檐帽（`Gear_PilotCap`）。
- **警官 Toto（PoliceOfficer）**：原创卡通藏蓝警官制服、大檐警帽（`Gear_PoliceCap`）、原创金色五角星警徽与战术腰带（`Gear_PoliceBadgeBelt`）、风格化卡通战术电击枪（`Gear_PoliceBlaster`）。**严禁复制任何真实公安机关或警务机构标识**。

---

## 2. 飞行员体验玩法（`Scripts/CampusWalk/Pilot/` · 场景 `82_PilotFlightActivity.unity`）

### 2.1 校园入口与诚实边界
- 每所校园漫步场景内置明显标注为**游戏化虚构入口**的「天翔飞行体验馆（航空停机坪）」，绝不冒充任何真实学校建筑。
- 玩家靠近后按 `F` 弹出 `PilotEntryModal`，可任选 **A–F 六大飞行任务**、切换 **新手辅助 / 进阶拟真** 飞控模式、切换已解锁机型（`天翔教练机` / 完成 3 次解锁 `天翔 730 客机`）。
- 结束后通过 `CampusActivityManager` 自动还原默认校园服装并精确回到进入前的校园坐标与朝向。

### 2.2 3D 卡通飞机与可观察驾驶舱（`ArtSource/TrainerAircraft.blend`）
- 独立建模并导出为模块化组件：`Aircraft_Fuselage`（机身）、`Aircraft_Wings`（含副翼/翼尖灯机翼）、`Aircraft_Tail`（垂直与水平尾翼）、`Aircraft_Propeller`（随油门旋转三叶螺旋桨）、`Aircraft_CanopyGlass`（半透明座舱罩）、`Aircraft_CockpitInterior`（含多表盘仪表台、油门杆、飞行座椅的**可观察内部驾驶舱**）、`Aircraft_Yoke`（随俯仰滚转联动的操纵杆）、`Aircraft_LandingGear`（可随 `G` 键收放的前三点起落架）、`Aircraft_SkyRing`（发光空中穿环标记）。
- 天翔航空岛独立机场包含 1200 米跑道、起降标线、空管塔台、机库、风向袋、环岛海面与云层。

### 2.3 游戏化空气动力学飞行物理（`FlightPhysicsModel.cs`）
- 实时模拟：推力（Thrust）、升力（Lift，随空速平方与迎角变化，支持失速抑制与新手自动改平）、重力（Gravity）、诱导与寄生阻力（Drag，受起落架收放影响）、地面滑跑转向与刹车、俯仰/滚转/偏航角速度阻尼，实现真实滑行、起飞离地、爬升、巡航、下降与平稳着陆（绝非固定轨道播放动画）。
- 键位：`W/S` 油门、`A/D` 转向/偏航、`↑/↓` 俯仰、`←/→` 滚转、`G` 收放起落架、`Space` 刹车/互动、`鼠标` 自由观察驾驶舱、`V/C` 切换视角（第三人称追尾 / 驾驶舱第一人称 / 翼侧机长特写）、`Esc` 暂停。

### 2.4 六大飞行任务与评分（`FlightMissionManager.cs`）
- **A. 起飞训练** → **B. 航线检查点** → **C. 穿越空中环形标记** → **D. 指定航线飞行** → **E. 平稳着陆** → **F. 完整飞行任务**（起飞→航线→穿环→平稳着陆全流程）。
- 六维评分：起飞表现、航线完成度、检查点/穿环通过率、飞行稳定性、着陆平稳度、任务耗时；结算写入 `PilotSaveData`（车厘子、飞行徽章、解锁 `skywing_jetliner` 与飞行制服装饰）。

---

## 3. 警官巡逻与逮捕玩法（`Scripts/CampusWalk/Police/` · 场景 `83_PolicePatrolActivity.unity`）

### 3.1 校园入口与诚实边界
- 优先在**广东警官学院嘉禾校区**与**广东警官学院滨江校区**正门广场配置「警官学院警务训练中心」，其余五所校园提供明确标注为「校园警务特训演练站（纯虚构剧情）」的入口，**绝不暗示任何真实学校发生犯罪事件**。
- 所有演练嫌犯与市民均为原创虚构卡通 3D NPC（`ArtSource/SuspectNPC.blend`，17 骨骼 + 8 组动作，支持隐藏/显示蒙面头套区分虚构演练嫌犯与无辜市民）。

### 3.2 六大警务任务与巡逻/调查/追逐/逮捕系统
- 任务类型：**A. 校园巡逻**、**B. 失窃物品调查**、**C. 寻找任务目标**、**D. 追踪虚构罪犯**、**E. 战术逮捕任务**、**F. 完整警务特训（完成后返回警务训练中心）**。
- 嫌犯 6 状态 AI（`SuspectNPCController.cs`）：`Idle → Patrol → Alert → Escape → Surrender → Arrested`，支持不同速度档位与沿预设路点逃逸。
- **风格化卡通战术交火**：警官 Toto 可使用 `左键/J` 发射卡通战术电击脉冲弹，闪避嫌犯发射的警示能量弹，附带火花、受击闪白与硬直反馈（无写实血腥、无残酷处决）。
- **严格三条件 `F` 互动逮捕（`ArrestInteraction.cs`）**：仅当 ① 已收集足够线索正确识别目标、② 进入逮捕交互范围、③ 目标处于可逮捕/投降或震撼硬直状态时方可按 `F` 播放卡通逮捕动作。**对无辜普通 NPC 按 `F` 逮捕将严格拦截并弹出警告、扣除误抓评级分**。
- 评级维度：目标识别准确度、任务完成时间、线索收集程度、零误抓记录、成功完成任务；奖励警官徽章、车厘子、专属警服配饰、成就与称号，写入 `PoliceSaveData`。

---

## 4. 存档架构升级（Schema v6）
- `SaveData.CurrentSchemaVersion = 6`，新增 `PilotSaveData` 与 `PoliceSaveData` 两个独立存档子块。
- 兼容无损迁移 `v0 / v1 / v2 / v3 / v4 / v5 → v6`，不覆盖任何跑酷、七校漫步、地标打卡、洪拳 Boss 图鉴或羽毛球既有数据，继续沿用 `.tmp` 原子写入与 `.bak` 损坏自动恢复。

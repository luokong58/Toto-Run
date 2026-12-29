# 海珠校区地图核验报告（MAP_VERIFICATION）

核验日期：2026-12-26  
核验脚本：`Assets/_Toto/Maps/Haizhu/Traced/build_haizhu_map.py`  
核验输出图：
- 官方总平面真值叠加图：`Assets/_Toto/Maps/Haizhu/Traced/overlay_on_official_plan.png`
- 真北米制俯视核验图：`Assets/_Toto/Maps/Haizhu/Traced/topdown_campus_verified.png`
- Unity 3D 白模与地标实机核验图：
  - `Assets/_Toto/Maps/Haizhu/Traced/unity_blockout_topdown.png`（Unity 6 URP 顶视核验）
  - `Assets/_Toto/Maps/Haizhu/Traced/unity_landmarks_gate_view.png`（Unity 6 URP 海珠正门→雕像广场→圆形穹顶行政楼实景视角）
  - `Assets/_Toto/Maps/Haizhu/Traced/unity_toto_cherry_preview.png`（Unity 6 URP Toto 主角与 3D 车厘子/障碍物实景）

---

## 1. 坐标系、尺度与方向核验

- **坐标系**：局部平面直角坐标系，单位米（m），`+X` 正东，`+Z` 正北（真北朝上）。
- **投影原点**：`LAT0 = 23.108704°N, LON0 = 113.276283°E`（海珠校区北/南区包围盒中心），`KX = 102,273.0 m/deg`，`KZ = 111,195.1 m/deg`。
- **与官方规划总平面（`jjc_plan_A.jpg`）配准结果**：
  - 选用 9 个全校分布控制点（北门、西南门/正门、廖仲恺先生像、图书馆、英东实验楼、教学楼1、廖仲恺何香凝纪念馆、历史建筑四合院、400m 田径场中心）进行最小二乘相似变换拟合：
    - 比例尺：`2.9188 px/m`（`0.3426 m/px`）
    - 官方规划图旋转角：**`0.26°`**（即官方平面图本身近乎严格真北朝上）
    - 全校 550m 跨度 9 点配准均方根误差（RMS）：**`5.87 m`**（差异主要源于 2025 规划总平面中局部拟建/扩建调整与 OSM 现状轮廓的细微偏移）。
  - 人工目视检查 `overlay_on_official_plan.png`：青色校园边界红线、绿色已核实建筑轮廓、红色西南门/北门位置与官方总平面高度吻合。

---

## 2. 分对象核验清单（已核实 vs 待核实 TBD）

### 2.1 校园边界与校门

| ID | 名称 | 类型 | 资料来源 | 是否核实 | 置信度 | 说明 |
|---|---|---|---|---|---|---|
| `HZ_BOUNDARY` | 海珠校区北区边界 | boundary | `SRC_OSM+SRC_JJC_PLAN` | 是 | 高 | 严格区分校内外，与官方红线重合 |
| `HZ_GATE_SW` | 海珠校区正门(西南门) | gate | `SRC_JJC_PLAN+SRC_YJS_14514+SRC_NEWS_XYFG+SRC_OSM` | 是 | 高 | 仲恺路501号，弧形岭南红瓦门楼 |
| `HZ_GATE_NORTH` | 北门(北出入口) | gate | `SRC_JJC_PLAN+SRC_YJS_14514+SRC_OSM` | 是 | 高 | 紧邻校外滨江中路与珠江，作北边界与远景地标 |
| `HZ_GATE_SOUTH_CAMPUS` | 南区主要出入口 | gate | `SRC_JJC_PLAN+SRC_OSM` | 是 | 中 | 位于仲恺路南侧，仅作背景展示 |

### 2.2 核心已核实建筑与地标（共 36 栋已核实 + 23 栋 TBD）

| ID | 名称 | 类型 | 高度(m) | 高度性质 | 资料来源 | 核实状态 | 置信度 |
|---|---|---|---|---|---|---|---|
| `HZ_BUILDING_ADMIN` | 行政楼 | admin | 28.0 | 估算(8F实拍) | `SRC_JJC_PLAN+SRC_OSM+SRC_NEWS_XYFG` | 已核实 | 高 |
| `HZ_BUILDING_TEACHING_01` | 教学楼1 | teaching | 22.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM+SRC_YJS_14514` | 已核实 | 高 |
| `HZ_BUILDING_LIBRARY` | 图书馆 | library | 22.8 | 官方规划标高 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_SCIENCE` | 科学楼 | lab | 18.0 | 估算 | `SRC_OSM+SRC_JJC_PLAN` | 已核实 | 中 |
| `HZ_BUILDING_YINGDONG` | 英东实验楼 | lab | 22.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_SHUANGQING` | 双清楼(何香凝旧居艺术展览馆) | other | 12.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_MEMORIAL_HALL` | 廖仲恺何香凝纪念馆 | other | 10.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_SIHEYUAN` | 历史建筑四合院 | other | 9.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_ART_COLLEGE` | 何香凝艺术设计学院 | teaching | 24.0 | 官方规划(6F) | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_CANTEEN_N` | 北区食堂 | canteen | 10.2 | 官方规划标高 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_TEACHING_02` | 教学楼2(规划位) | teaching | 22.8 | 官方规划标高 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_GUESTHOUSE` | 仲恺招待所 | other | 15.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_FACULTY_N01..E06` | 教工住宅群（15 栋） | dorm | 18~51 | 估算(含17层) | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 中~高 |
| `HZ_BUILDING_DORM_07` / `08` | 7幢/8幢学生宿舍 | dorm | 20.0 | 估算 | `SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_BLDG_32` | 32幢 | other | 18.0 | 估算 | `SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_GYM` | 体育馆(篮球馆) | sports | 24.0 | 官方规划标高 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_LOGISTICS_01/02` | 后勤用房1/2(规划位) | other | 22.8/13.5 | 官方规划标高 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_STAGE` | 田径场看台/舞台 | sports | 6.0 | 估算 | `SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_CERAMICS` | 陶艺室 | lab | 10.0 | 估算 | `SRC_OSM` | 已核实 | 中 |
| `HZ_BUILDING_SOUTH_DORM_D` | 南区宿舍楼D | dorm | 24.0 | 估算 | `SRC_JJC_PLAN+SRC_OSM` | 已核实 | 高 |
| `HZ_BUILDING_TBD_01` ~ `TBD_23` | **TBD（23 栋未核实独立名称建筑）** | unknown/dorm | 18.0 | 估算 | `SRC_OSM` | **未核实** | 低 |

### 2.3 校外要素严格隔离

`OFF_ROAD_ZHONGKAI_N`（仲恺路）、`OFF_ROAD_BINJIANG_E/W`（滨江中路）、`OFF_ROAD_SUSHE`（素社直街）、`OFF_ROAD_DONGXIAO`（东晓路）、`OFF_RIVER_PEARL`（珠江前航道）全部独立归入 `offCampus` 层，**严禁作为校内跑道或可行走区域**。

---

## 3. 尚未核实/已知局限项（诚实声明）

1. **教学楼位置示意图 PDF**：`yjs_14514` 附件 1 未绕过下载接口，教学楼 1 内部教室分区与出入口细节当前按官方规划总平面和 OSM 轮廓建模，标记为待用户可选补充（不阻断游戏运行）。
2. **23 栋 `TBD` 建筑**及标注 `heightEstimated: true` 的建筑实际竣工高度，目前均为合理估算值，未编造楼名。
3. **Unity 6 俯视白模与实景对照**：已在 Unity 6.0.63f1 LTS 下完成 `10_HaizhuCampus_Blockout.unity` 与 `12_HaizhuCampus_Landmarks.unity` 实机渲染核验；二维精确配准以 `overlay_on_official_plan.png`（RMS=5.87m）为准。

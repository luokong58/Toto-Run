# Toto 快跑 V2.0 — 校园漫步（Campus Walk）系统设计文档

## 1. 模式定位
**校园漫步（Campus Walk Mode）** 是与传统无限跑酷（Runner Mode）严格平行的独立 3D 第三人称校园自由探索玩法。玩家不再受限于三车道自动奔跑或躲避障碍，而是操控 Toto 在 6 所真实校园的 3D 场景中自由行走、慢跑、切换观察视角、打卡校园地标、使用小地图/全屏地图导航并进入拍照模式留念。

## 2. 控制器解耦架构
- **共享资产**：统一的 17 骨骼 Toto 3D 角色模型（`ArtSource/Toto.blend` → `Assets/_Toto/Art/Toto.fbx`）、6 表情 BlendShape、材质与 17 组动画（10 组跑酷动画 + 7 组漫步动画 `Walk / Jog / TurnLeft / TurnRight / Interact / LookAround / PhotoPose`），由统一驱动器 `TotoAnimatorDriver.cs` 控制。
- **独立控制器**：
  - `TotoPlayerController.cs` + `RunnerCameraController.cs`：仅负责跑酷模式的三车道切换、跳跃、滑铲与赛道跟随镜头。
  - `CampusWalkController.cs` + `CampusWalkCamera.cs`：仅负责校园漫步模式的 `CharacterController` 八方向自由移动、步行/慢跑切换、单次跳跃、校园围墙与建筑碰撞防护、鼠标轨道观察镜头与一/三人称切换。

## 3. 操作与物理约束
| 按键 | 功能 | 说明 |
|---|---|---|
| `W / A / S / D` | 八方向移动 | 相对当前摄像机水平朝向平滑加减速与转向 |
| `Shift` | 慢跑切换 | 步行 `3.6 m/s` / 慢跑 `7.0 m/s`，分别驱动 `Walk` 与 `Jog` 动画 |
| `Space` | 跳跃 | 单次跳跃（起跳/下落/落地完整状态，禁止空中二段或无限叠加跳跃） |
| 鼠标拖动 / `Q` `E` | 旋转镜头 | 水平 360° 环绕与俯仰角限制（`-18° ~ 68°`），支持滚轮缩放距离 |
| `C` | 切换视角 | 第三人称跟随视角 ⇄ 第一人称观察视角（第一人称隐藏自身网格防穿模） |
| `M` | 校园全屏地图 | 切换全屏矢量导览图，查看已核实/TBD建筑、当前位置并点击设定导航目标 |
| `F` | 互动 / 地标打卡 | 靠近地标时弹出资料简介并完成探索打卡，写入本地存档 |
| `P` | 拍照模式 | 隐藏 HUD、定格 `PhotoPose`、自由调整角度/距离/高度与景深开关，`Space` 保存 PNG |
| `Esc` | 暂停菜单 | 冻结移动与镜头，可调整镜头设置、直接切换至本校园跑酷模式或返回主菜单 |

- **防穿墙与室内边界**：所有建筑外墙（`CampusArt.Architecture`）与校园边界围墙（`CampusBlockoutBuilder.BuildCampusBoundaryWalls`）均挂载实体 `BoxCollider`（Layer 26），同时 `CampusWalkController.EnforceCampusBoundary()` 执行多边形内外双重安全校验；首版室外区域优先，不允许穿透外墙进入未经核实的建筑内部。
- **防镜头穿模**：`CampusWalkCamera` 使用 `Physics.SphereCast` 对 Layer 26（建筑墙体、围墙与树干）实时防碰撞拉近，避免镜头穿入建筑实体。

## 4. 校园探索、打卡、导航与拍照子系统
- **`LandmarkExplorationSystem.cs`**：依据每张校园 JSON 自动生成室外安全探索点（校门、纪念地标、已核实建筑入口外侧、操场/广场/湖景），并在 3D 场景生成脉冲光柱与状态标识（未探索金色 / 已打卡翠绿色 / 导航目标天蓝色光束）。
- **`CampusMapNavigator.cs`**：按校园真实坐标实时栅格化 `512×512` 俯视导航底图，视觉上明确区分**蓝色（已核实名称建筑）**与**米色（航拍/规划待核名 TBD 建筑）**，为右上角小地图与 `M` 全屏地图提供精确坐标映射。
- **`PhotoModeController.cs`**：支持 URP Gaussian 景深开关，本地离线保存 PNG 至 `用户文档/TotoRun/Screenshots/`（不上传任何图片）。
- **存档 v3（`SaveData.cs`）**：在无损兼容 v0/v1/v2 存档的前提下，新增按校园独立保存的 `exploredLandmarks` 打卡清单以及 5 项漫步镜头设置（`mouseSensitivity`、`invertCameraY`、`walkCameraDistance`、`walkCameraSpeed`、`cameraShakeEnabled`）。

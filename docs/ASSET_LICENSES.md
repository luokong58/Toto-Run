# 素材来源与许可清单（ASSET_LICENSES — V2.4.1）

最后更新：2026-12-28

本清单记录 Toto 快跑 V2.4.1 全部 3D 模型、着色器、地图矢量、参考影像、音频、代码与工具链来源和许可。独立 Windows 游戏包（`TotoRun-Win64.zip`）不包含任何开发期参考照片、Esri 航拍原图、用户原图、字体文件或 Blender 安装器。

| 类别 | 资产路径 | 来源 | 许可协议 | 打入 Win64 独立包 | 备注 |
|---|---|---|---|---|---|
| 角色参考图 | `frames.zip`（只读零改动）、`Reference/Toto/frames/000..029.png` | 用户提供 | 用户自有参考素材 | **否** | SHA-256 校验零改动 |
| Toto 3D 正式模型（62 动作） | `ArtSource/Toto.blend`、`Assets/_Toto/Art/Toto.fbx`、`Tools/Art/toto.py` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 17 骨骼、6 表情、62 组动作（含 7 飞行员 + 6 警官） |
| 3D 教练机、客机与天翔机场 | `ArtSource/TrainerAircraft.blend`、`Assets/_Toto/Art/Pilot/TrainerAircraft.fbx`、`Tools/Art/aircraft.py` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 9 网格含可观察 6 仪表驾驶舱、透明玻璃罩、操纵杆、螺旋桨与起落架 |
| 飞行员与警官穿戴配饰 | `ArtSource/CareerGear.blend`、`Assets/_Toto/Art/Careers/CareerGear.fbx`、`Tools/Art/career_gear.py` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 11 网格（墨镜、机长帽、肩章、原创星徽警帽、腰带、战术电击枪、手铐等，无真实机构标识） |
| 虚构演练嫌犯与市民 NPC | `ArtSource/SuspectNPC.blend`、`Assets/_Toto/Art/Police/SuspectNPC.fbx`、`Tools/Art/suspect_npc.py` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 17 骨骼、3 蒙皮网格、8 组骨骼动作 |
| 原创牛头人 Boss（17 动作） | `ArtSource/Minotaur.blend`、`Assets/_Toto/Art/HongQuan/Minotaur.fbx`、`Tools/Art/minotaur.py` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 22 骨骼、3 蒙皮网格、4 档涂装变体 |
| 室内羽毛球馆与幻想演武场 | `ArtSource/BadmintonArena.blend`、`ArtSource/HongQuanArena.blend` 及对应 `.fbx` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 原创游戏化场馆，不冒充真实学校设施 |
| 7 所校园建筑与校园套件 | `ArtSource/{CampusKit,Haizhu,ZhongkaiBaiyun,JiedongNo1,GDPolice_Jiahe,GDPolice_Binjiang,JieyangZhenli,PuningChaosShi}.blend` | 本项目 Blender 4.5.9 LTS 原创 | 项目自有原创 | 是（烘焙 Prefab） | 校门以原创星形替代校徽；7 校严格独立 |
| 自定义 URP 17 着色器 | `Assets/_Toto/Art/{ToonLit,Day,Pond}.shader` | 本项目原创 HLSL 编写 | 项目自有原创 | 是 | 零外部着色器插件依赖 |
| 音乐与音效（45 个 WAV） | `Assets/_Toto/Resources/Audio/*.wav`（`Tools/generate_audio.py`） | 本项目原创算法合成 | 项目自有原创 | 是 | 5 首循环 BGM + 40 个跑酷/羽球/洪拳/飞行/警务/UI 音效；零第三方版权曲 |
| 地图地理矢量（7 所校园） | `Assets/_Toto/Maps/**/Source/osm_*.json` → `*_campus.json` | OpenStreetMap (Overpass API) | **ODbL 1.0**（© OpenStreetMap contributors） | 仅简化 JSON | 保留 OpenStreetMap 官方署名 |
| 航拍与官网风光参考 | `esri_aerial*.jpg`、`jjc_plan_*.jpg`、`news_xyfg_*.jpg`、`official_*.html` | Esri World Imagery / 公开校方官网信息 | 仅限开发期地理核验参考 | **否** | 严禁作为游戏贴图或随独立包分发 |
| 简体中文字体 | 运行时读取 Windows 系统字体（微软雅黑 / 黑体） | Windows 操作系统内置 | OS 动态调用 | **否** | 零第三方字体版权风险 |
| 本地 GPU 计时插件（仅 QA） | `Tools/Art/GpuClock.cpp` → `TotoGpuClock.dll` | 本项目原创 C++ | 项目自有原创 | 是（仅 `-totoReview` 调用） | 只读 D3D11 时间戳查询，无联网 |
| 引擎与框架 | Unity 6.0.63f1 LTS、URP 17.0.3、Input System、uGUI、Test Framework | Unity Technologies | Unity Editor / Runtime License | 运行时随引擎构建 | 用户运行游戏无需 Unity 编辑器 |

室内区域还包括 `ArtSource/Interiors/` 的 8 份 Blender 工程和 85 份 FBX。逐校记录见 `Assets/_Toto/Reference/`。原始照片、临时下载文件及原角色参考图均不进入公开仓库。地图数据包含 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) 的贡献，适用 ODbL 1.0。公开源码未另行指定开源许可证。

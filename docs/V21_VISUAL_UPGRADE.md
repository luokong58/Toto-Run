# Toto 快跑 V2.1 — URP 17 风格化渲染管线与视效升级说明

最后更新：2026-12-27 ｜ 渲染管线：Unity 6 LTS (`6000.0.63f1`) + Universal Render Pipeline (`URP 17.0.3`)

---

## 1. 升级总览

V2.1 在保持低模卡通性能高帧率基因的前提下，对全工程（6 所真实校园跑酷/漫步 + 室内羽毛球馆 + 凌云幻想演武场）进行了系统性渲染与视觉表现升级，将 V2.0 的基础 `URP/Lit` + Neutral 色调映射全面推进至 **「软卡通阶梯光影（Soft-Cel）+ 日光菲涅尔边缘高光（Fresnel Rim）+ ACES 电影色调映射 + HDR 辉光 + 场景专属氛围特效」** 体系。

| 升级维度 | V2.0 基线 | V2.1 升级实现 | 核心源文件 |
|---|---|---|---|
| 主表面着色器 | `Universal Render Pipeline/Lit` | 原创 **`Toto/ToonLit`**（软卡通阶梯受光 + 边缘高光 + SRP Batcher 全兼容） | `Assets/_Toto/Art/ToonLit.shader`、`ProceduralMeshUtil.cs`、`ArtBake.cs` |
| 天空盒着色器 | 基础双色渐变云天空 | 升级 **`Toto/Day`**（真实太阳圆盘 + 双层大气米氏光晕 + 地平线暖光 + 3 层漂浮云） | `Assets/_Toto/Art/Day.shader` |
| 水体着色器 | 简化波纹池水 | 升级 **`Toto/Pond`**（三层动态波纹解析法线 + 湖底焦散 + 菲涅尔天光反射 + 阳光钻闪 + 岸边浪沫，兼容池塘与大型湖泊） | `Assets/_Toto/Art/Pond.shader` |
| 色调映射与后处理 | Neutral Tonemapping + 轻 Bloom | **ACES Filmic** 色调映射 + **HDR Bloom** + 白平衡 + 对比度/饱和度分级 + 柔边暗角 | `Assets/_Toto/Scripts/World/CampusLight.cs` |
| 抗锯齿与阴影管线 | 最高 2× MSAA（高画质）/ 2 级阴影级联 | 高/极致档升级 **4× MSAA + FXAA**、**4 级软阴影级联**、全档位 `supportsHDR = true` | `CampusLight.Quality()`、`TotoURPAsset.asset` |
| 场景光照预设 | 单一 `Day` 日光预设 | 三套场景级光照与天空预设：**`Day`** / **`BadmintonHall`** / **`HongQuanDojo`** | `Assets/_Toto/Scripts/World/CampusLight.cs` |
| 战斗与运动特效 | 角色基础光环 | 新增统一池化 **`TotoVfxSystem`**（拳风/挥拍弧光、冲击波、星火、格挡护盾、烟尘、胜利礼花） | `Assets/_Toto/Scripts/VFX/TotoVfxSystem.cs` |
| 环境氛围系统 | 无 | 新增零每帧 GC 的 **`CampusAtmosphereFx`**（校园花瓣金尘 / 球馆 8 束体积光柱 / 演武场 8 座火盆星火） | `Assets/_Toto/Scripts/VFX/CampusAtmosphereFx.cs` |
| 全局共享色板图集 | 48 色板 | 扩展至 **64 色板**（完整填满 8×8 `Campus_Albedo` & `Campus_MetalSmooth` 图集，新增羽球与洪拳专属色） | `Tools/Art/studio.py` → `Assets/_Toto/Art/Swatches.json` |

---

## 2. 核心自定义着色器管线

### 2.1 `Toto/ToonLit`（风格化软卡通 + 边缘高光着色器）
路径：`Assets/_Toto/Art/ToonLit.shader`

- **SRP Batcher 全兼容三通道设计**：`ForwardLit`、`ShadowCaster` 与 `DepthOnly` 共享完全一致的 `HLSLINCLUDE` `CBUFFER_START(UnityPerMaterial)`，确保 Unity 6 URP 17 下零合批中断；同步支持 `ProceduralMeshUtil.GetMaterial` 显式关闭旧版 `enableInstancing` 以避免同材质变色合批冲突。
- **核心光照模型**：
  1. **软卡通阶梯受光（Soft-Cel Wrap）**：对主光法线夹角执行 `smoothstep(-0.14, 0.24, NdotL) * lerp(0.32, 1.0, atten)`，亮面呈现通透暖阳质感，暗面融合可调冷暖阴影色 `_ShadowTint` 与环境光遮蔽 `_OcclusionMap`，告别发灰死黑；
  2. **半球环境补光**：采样 `SampleSH(N) * albedo * 0.44 * occlusion`，衔接三段式天顶/地平/地面环境光；
  3. **动画感阶梯高光带**：使用 `smoothstep(0.28, 0.58, pow(NdotH, lerp(10, 96, smoothness)))` 生成利落干净的高光色带，并随 `_Metallic` 自动在主光色与材质金属高光色间插值；
  4. **日光菲涅尔边缘高光（Rim Highlight）**：计算 `pow(1 - NdotV, _RimPower) * _RimStrength`，由主光受光与阴影遮罩共同加权（`_RimStrength` 在角色/建筑/前景道具取 `0.34–0.42`，在道路/地面取 `0.20–0.28` 防泛白），大幅增强角色轮廓与场地立体层次；
  5. **完整特性支持**：支持 `_METALLICSPECGLOSSMAP`、切线空间 `_NORMALMAP`（缺失切线时自动构建正交基防黑面）、`_OCCLUSIONMAP`、`[HDR] _EmissionColor` + `_EmissionMap`、多光源 `_ADDITIONAL_LIGHTS`（驱动室内羽毛球馆顶灯与演武场火盆点光）以及 `_SURFACE_TYPE_TRANSPARENT` 透明混合（用于护盾罩等半透资产，附带菲涅尔边缘透明度增强）。

### 2.2 `Toto/Day`（大气太阳圆盘与漂浮云天空盒）
路径：`Assets/_Toto/Art/Day.shader`

- **天空渐变**：以 `pow(saturate(dir.y), 0.58)` 平滑混合 `_Horizon` 与 `_Zenith`，支持三种预设动态覆写材质实例；
- **太阳圆盘与米氏大气散射光晕**：依据实时主光方向 `_SunDir` 渲染双层光晕（宽散射 `pow(sunDot, 9) * 0.42` + 紧光环 `pow(sunDot, 64) * 0.65`）与高亮太阳圆盘（`smoothstep(0.9965, 0.9992, sunDot) * 1.65`，自然触发 HDR Bloom），并叠加地平线暖光散射；
- **动态漂浮云层**：采用 3 频段值噪声（`0.60 / 0.26 / 0.14`）随 `_Time.y` 缓速平流，按 `_CloudShadow` 与 `_CloudTint` 及太阳朝向勾勒向阳亮边。

### 2.3 `Toto/Pond`（闪耀焦散水体着色器）
路径：`Assets/_Toto/Art/Pond.shader`

- **多场景双模式自适应（`isBasin`）**：通过片元 UV 导数自动区分海珠校区莲花池的径向岸线 UV（`uv.x ∈ [0, 1], uv.y = 0`）与嘉禾校区双湖泊等大面积世界坐标湖面（`uv = worldPos.xz * 0.25`），无需拆分材质或两套 Shader；
- **三层动态波纹与解析法线**：叠加三组不同尺度/方向的滚动正弦波（`uvA / uvB / uvC`），实时解析求导得到扰动法线 `N`，驱动高精度的菲涅尔天空反射（`_FresnelPower = 2.8`）与随 URP 主光方向的阳光高光；
- **水下焦散与钻石波光**：结合波层相位生成水下翠绿焦散纹路，在波峰叠加哈希散列（`Hash21`）高频闪烁的钻石日光点（`sparklePeak`）；
- **岸线浪沫与湿石 AO**：池塘模式沿动态拍岸曲线渲染双层白沫带与石沿暗角遮蔽（`copingAO`）；大湖泊模式在波峰生成细腻白浪，并与 URP 线性雾无缝混合。

---

## 3. 画质分级、阴影与 ACES/HDR 后处理管线

由 `CampusLight.Quality(int q)` 动态克隆并管理运行时 `UniversalRenderPipelineAsset`（默认模板位于 `Assets/_Toto/Settings/TotoURPAsset.asset`），与设置面板四档画质一一对应：

| 画质档位 | 渲染比例 | MSAA | 相机后处理抗锯齿 | 阴影距离 | 阴影级联 | HDR | 后处理 Volume | 实时反射探针 | LOD Bias |
|---|---:|---:|---|---:|---:|:---:|:---:|:---:|---:|
| `0` 流畅（低） | `0.85` | `1×`（关） | None | `30 m` | 2 级 | 开 | 关 | 关 | `0.65` |
| `1` 平衡（中） | `1.00` | `2×` | None | `52 m` | 2 级 | 开 | 开 | 关 | `0.90` |
| `2` 精致（高） | `1.00` | **`4×`** | **FXAA** | `75 m` | **4 级软影** | 开 | 开 | 开（128px 分帧） | `1.15` |
| `3` 极致（Ultra） | `1.00` | **`4×`** | **FXAA** | `105 m` | **4 级软影** | 开 | 开 | 开（128px 分帧） | `1.50` |

**全局后处理栈配置（`CampusLight.ApplyPostProcessing`）**：
- **Tonemapping**：统一升级为 **`TonemappingMode.ACES`**（Filmic 电影级曲线，高光自然滚落不死白，暗部色彩饱满）；
- **Bloom**：HDR 泛光统一采用 `scatter = 0.64`，阈值与强度按三套场景预设分别标定，让太阳圆盘、LED 顶灯、拳风弧光、羽球扣杀与火盆火星产生通透辉光；
- **ColorAdjustments**：统一微提曝光 `postExposure = +0.08`，按场景微调对比度与饱和度；
- **WhiteBalance & Vignette**：按需微调色温与 `smoothness = 0.45` 轻柔暗角，聚焦角色与竞技主体。

---

## 4. 三套场景光照与氛围预设（`CampusLight`）

| 参数项 | `Day`（6 校园跑酷 / 漫步 / 主菜单） | `BadmintonHall`（室内羽毛球馆） | `HongQuanDojo`（凌云幻想演武场） |
|---|---|---|---|
| **主光颜色 / 强度** | 暖晴日光 `(1.0, 0.965, 0.89)` / `1.32` | 清亮赛馆顶光 `(0.98, 0.99, 1.0)` / `1.38` | 史诗夕阳金光 `(1.0, 0.80, 0.52)` / `1.55` |
| **主光角度 / 影强** | `(44°, -32°, 0°)` / `0.72` | `(58°, -24°, 0°)` / `0.60` | `(26°, -38°, 0°)` / `0.78` |
| **天空盒配色** | 晴蓝天顶 → 柔白天际 | 深海蓝穹顶 → 沉稳钢蓝（高对比衬托白羽球） | 暮紫天顶 → 熔橙晚霞 + 暖金云边 |
| **附加场景点光源** | — | 4 盏顶棚赛场泛光灯 `StadiumLight_NW/NE/SW/SE`（`y=8.8 m`，强度 `14`，范围 `22 m`） | 4 盏演武台四角火盆暖橙光 `DojoBrazier_0..3`（`R=14.2 m, y=4.6 m`，强度 `18`，范围 `18 m`） |
| **线性雾起止距离** | `42 – 210 m`（清透天蓝） | `24 – 78 m`（深蓝灰空间层次） | `26 – 120 m`（暖橙夕雾） |
| **后处理调色** | 对比 `12` / 饱和 `14` / 色温 `+2` | 对比 `14` / 饱和 `16` / 色温 `0` | 对比 `18` / 饱和 `18` / 色温 `+8` |
| **Bloom / Vignette** | 阈值 `0.98` / 强度 `0.28` / 暗角 `0.14` | 阈值 `0.92` / 强度 `0.38` / 暗角 `0.18` | 阈值 `0.88` / 强度 `0.46` / 暗角 `0.22` |
| **自动挂载氛围系统** | `CampusAtmosphereFx.SpawnCampusPetals`（仅 PlayMode） | `CampusAtmosphereFx.SpawnStadiumLightBeams` | `CampusAtmosphereFx.SpawnDojoEmbers` |

---

## 5. 战斗与运动特效系统（`TotoVfxSystem`）

路径：`Assets/_Toto/Scripts/VFX/TotoVfxSystem.cs`

`TotoVfxSystem` 为 V2.1 羽毛球与洪拳模式提供统一的高对比度卡通几何特效池，采用 URP Unlit Additive 双面材质、纯程序化缓存基础网格（零外部贴图依赖），由单个 `Update` 统一驱动物理重力、旋转、二次缓动缩放与渐隐回收：

| 接口方法 | 几何原语与动画机制 | 典型应用场景 |
|---|---|---|
| `SpawnShockwave` | 28 段环形网格（`VfxRing`）水平/定向高速扩张 + 自旋 | 羽毛球完美扣杀气浪、牛头人重击/震地践踏、洪拳重击与四连终结 |
| `SpawnSlashArc` | 14 段月牙刀光弧面（`VfxSlashArc`）沿出招朝向前冲扫掠 | 洪拳轻/重拳风、铁桥掌风、牛头人横扫弧光、羽球挥拍斩影 |
| `SpawnHitSparks` | 中心爆闪球 + 多向重力拖尾棱柱星火（`VfxSpark`） | 拳掌命中、破防爆裂、羽球甜区击球火花 |
| `SpawnBlockShield` | 玉金双色旋转半透光球 + 竖直扩展格挡冲击环 + 迸射星火 | 洪拳「沉桥格挡」与「完美铁桥格挡」护盾反馈 |
| `SpawnDustBurst` | 贴地尘环 + 6 朵径向外扩轻浮卡通尘球 | 四平马步落桩、梅花步闪避、羽球跨步扑救、Boss 冲撞与砸地 |
| `SpawnVictoryBurst` | 地面金环 + 28 束金/红/青/绿四色抛物线上升礼花 | 赢得羽毛球赛或击败蛮角牛头人时的凯旋庆典 |

---

## 6. 轻量化场景氛围系统（`CampusAtmosphereFx`）

路径：`Assets/_Toto/Scripts/VFX/CampusAtmosphereFx.cs`

所有纹理（64×64 花瓣、64×64 软光球、64×128 体积光束渐变条纹）、网格与材质均以静态字段**单次生成并跨场景缓存复用**，确保运行期**零每帧 GC 分配**且设计目标渲染开销低于 `0.15 ms`：

| 氛围入口方法 | 挂载场景 | 视觉构成与合批优化 |
|---|---|---|
| `SpawnCampusPetals` | 6 校园跑酷 / 漫步（跟随 `TotoPlayer` / `TotoWalkPlayer` 偏移 `(0, 3.6, 3.8)`） | 双粒子系统：`BlossomPetals`（上限 42 片岭南粉白花瓣，3D 翻滚 + 噪声微风）与 `GoldenSunMotes`（上限 34 颗暖金日光尘埃，Additive 柔闪） |
| `SpawnStadiumLightBeams` | 室内羽毛球馆（`60_Badminton_Arena`） | 8 组顶棚 LED 灯位（`x = ±4.8 m, z = ±1.8 / ±5.4 m, y = 9.2 m`）向球场中线斜射的**双壳羽化体积光锥**（`Atmos_VolumetricCone` 内核 + 外晕）+ LED 灯盘光晕 + 28 颗场馆悬浮空气微尘（`StadiumAirMotes`），营造大赛转播级舞台光束感 |
| `SpawnDojoEmbers` | 凌云幻想演武场（`70_HongQuan_Arena`） | **仅 3 个 Draw Call** 实现全八角演武场火盆氛围：① 合批 8 座石火盆十字交叉火焰光晕（`BrazierFireHalos`，1 DC）；② 单合批 8 火盆三角盘网格发射器喷涌 HDR 橙金上升火烬（`BrazierFlameEmbers`，上限 112 颗，1 DC）；③ 演武台全场飘散的夕阳线香金粉（`ArenaIncenseSparks`，上限 44 颗，1 DC） |

---

## 7. 测试与性能基准状态

- **V2.1 升级后的 `Toto/ToonLit`、`Toto/Day`、`Toto/Pond` 编译校验、6 校园与双活动场景 1080p 4× MSAA 实机帧率与 `CampusAtmosphereFx` 实测 GPU 耗时**：待 V2.1 实机测试后填入 `TEST_PLAN.md`。

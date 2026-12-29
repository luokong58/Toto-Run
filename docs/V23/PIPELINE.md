# 校园室内外制作与复测

## 从工程开始

用 Unity 6000.0.63f1 打开含 Assets、Packages、ProjectSettings 的工程根目录。渲染由 URP 处理。从 [00_Bootstrap](../../Assets/_Toto/Scenes/00_Bootstrap.unity) 进入游戏，再选校园漫步。跑酷保留旧关卡。七个 Walk 场景按地图 ID 构建室外，载入附近室内。羽毛球与洪拳的独立活动场景由漫步里的交互触发。

[七个预览场景](../../Assets/_Toto/Art/Interiors/Preview) 将每校模型分开展示，方便检查组装、材质和碰撞体。游戏中的入口位置、门扇、路面、导视文字、补光和活动状态由运行时装配。完整交互请从启动场景进入。模型在 [FBX 目录](../../Assets/_Toto/Art/Interiors)，[Blender 源文件](../../ArtSource/Interiors) 包含七个校区与一套可复用家具。编辑源文件前保留自己的修改，脚本重新生成时会写回同名文件。

## 工程审计和建模顺序

1. 保留既有 206 个建筑编号、校界、道路、水面、跑酷路线、校门和外观资产。北区食堂旧轮廓包含海珠教学楼 2 的西翼，两处重复外墙会挡住入口。本版按原有共边拆分游戏轮廓，整体外边界不变。海珠南区位于当前校界外，未开放。对接入口前，原有连续外墙和碰撞会阻挡通行，户外地标只看平面距离，楼上楼下可能被误判成同一点。
2. 先检查白云校门与道路，制作图书馆、教学楼、食堂、球馆等首批空间，验证活动与回程。随后按海珠、揭东、嘉禾、滨江、真理、潮实的顺序生成。校区共用结构生成逻辑和家具库，入口几何、尺寸、配色、厅室用途、门位与导览数据逐项配置。部分宿舍等采用相同模块。
3. 布局脚本在已知地块上尝试放置可行走的游戏空间，排除其他建筑和水面。六个独立创作馆不依赖真实入口。警校原建筑仅保留外观，两个校区各开放一个虚构展馆和一个球馆。普通实验楼只展示公共展陈与教学实验室外观。宿舍仅提供公共活动区。
4. [路径求解](../../Tools/Interiors/paths.py) 在游戏可走范围寻找入口附近的道路，合并可直达的路径段。I 导览给出方向、距离和室内提示，沿铺装步道行走时提示下一处转弯方向。室内按 0.2 米网格从目的地反向搜索，保留约 0.46 米通行净距，排除墙、家具、楼梯空洞及中庭。小地图用金色点线显示路线，跨层先引导至对应楼梯口。「到门外」为可选的快速定位。路线数据见 [lanes.txt](QA/lanes.txt)。
5. [资源清单](../../Assets/_Toto/Resources/Interiors) 将校区与建筑 ID 对齐。米为单位，正门中心是局部原点，Unity 的 x 向右，z 朝室内，y 向上。楼层间距 4.05 米。入口在外墙着色器中开孔，同步以分段碰撞替换整面阻挡。楼梯用可见踏步与连续坡面碰撞，扶手末端与平台边缘对齐。
6. 以地图、建筑和楼层区分打卡点。近距离同时检查高度和当前建筑，避免隔层互动。活动返回时先恢复位置对应的房间，再让角色继续移动。I 导览可查看目标层的打卡及擂台状态。

## 参考资料与取帧

[分校登记](../../Assets/_Toto/Reference/CAMPUS_MEDIA_REFERENCE.md) 收录链接、日期、可信范围和排除原因。每校六份 Markdown 记录配套一个 media.json。原地图中的 TBD 只表示待核轮廓。L1 保留外观，L2 具备主要室内公共区，L3 在开放区域内含家具、灯光和装饰。等级仅描述游戏内建模范围。开放层数与真实层数分开记录。

对已合法取得、允许提取及参考的本地材料，先人工观看，核实校区、楼名、楼层、拍摄方向、遮挡和隐私。需要可确认地点的连续动线，入口、楼梯上下端和房间门向分别交叉核对。只有单一角度时，记录可见部分。白云图书馆仍需标注楼层的公开实拍或经授权平面图。不得把海珠馆的楼层资料套用到白云馆。禁止收集或推演受限区域、安防或门禁细节。

七张地图有各自的[空白清单](Intake)。可直接复制[白云图书馆清单](Intake/ZhongkaiBaiyun.json)到本地资料目录。请保留原版空表，填好的文件须与原始材料一同存于工程外。布尔值需经人工复核后逐项填写，source、date、permissionRecord 记录出处、日期与实际许可凭据的内部编号。不要在许可编号中填入个人隐私。脚本仅读取清单目录内的相对路径。下面是静态照片示例。

```json
{
  "campus": "ZhongkaiBaiyun",
  "media": [{
    "building": "BY_BLDG_LIBRARY",
    "campusId": "ZhongkaiBaiyunCampus",
    "localFile": "photo.jpg",
    "source": "", "date": "", "permissionRecord": "",
    "allowExtraction": false, "allowReference": false,
    "reviewed": [{
      "still": true, "view": "",
      "visible": false, "campusConfirmed": false, "publicOnly": false, "privacyClear": false
    }]
  }]
}
```

视频记录将 still 设为 false，按实际观看的每段起止秒填写 start 和 end，右边界不含在内。取景方向或空间变化时另起一段，同一条目内的时间区间不能重叠。画面中楼层号写入 floorLabel，指示牌或连续动线依据写入 levelEvidence。未定位楼层的片段两项留空，不能用来确定楼层布局。警校仅限有授权的公开展览，另须填 scope 为 authorized-public-exhibition。可见观察项依次记录在 structure、entrance、levels、corridor、stairs、lift、room、openings、ceiling、floor、walls、light、furniture、facilities、connections。floor 指地面材质。未能核实的字段留空。人工审核承担地点、遮挡、权利及隐私判断，程序不会自动判定素材是否合法。

每次使用独立的清单文件名，便于分批保管。输出中的 segments.html 区分人工观看的区间和实际选中画面的时间，按片段列出 15 项观察结果。没有合格画面的区间会明确注明，不自动补帧。未获分发许可的报告与画面不能随工程发布。白云图书馆的实际核实进度只看[逐层核实记录](BY_LIBRARY.md)，合成测试不计入。

用 `python Tools/Interiors/reconstruction.py 路径/manifest.json` 运行。视频按 PTS 取相对时间，候选间隔至少 0.5 秒。剔除短边小于 300 像素、拉普拉斯方差低于 64 或在同楼同视角下与已选灰度缩略图差值过小的画面。输出在 Logs/Interiors/Evidence 下，sequence.json 保存时间、画面摘要、来源、观察项、拒绝计数。该目录不进入游戏和 ZIP。需要人工复查后再把确证的形状转成 Blender 模型。未进行无依据的摄影测量或神经重建。

## 重建与复测

制作时使用 Blender 4.5.9 LTS、Python 3.12、NumPy 2.5.5、OpenCV 5.1.0、PyAV 19.1.0。游玩无需这些软件。Blender 不随压缩包分发。下列 PowerShell 命令在工程根目录运行，先把 $blender 指向本机已授权使用的 Blender 可执行文件。

```powershell
python Tools/Interiors/reconstruction.py --test
& $blender -b --factory-startup --python-exit-code 1 -P Tools/Art/campus.py
& $blender -b --factory-startup --python-exit-code 1 -P Tools/Interiors/workshop.py
foreach ($n in 0..6) {
    python Tools/Interiors/layout.py ($n+1) $n
    if ($LASTEXITCODE -ne 0) { throw "Layout failed" }
    & $blender -b --factory-startup --python-exit-code 1 -P Tools/Interiors/architecture.py -- $n
    if ($LASTEXITCODE -ne 0) { throw "Model failed" }
}
python Tools/Interiors/paths.py > Logs/Interiors/lanes.txt
python Tools/Interiors/irradiance.py
& $blender -b --factory-startup --python-exit-code 1 -P Tools/Interiors/verify_sources.py
& .\Tools\Interiors\stage.ps1 Bake
& .\Tools\Interiors\stage.ps1 TestAll
& .\Tools\Build-Unity.ps1
# 使用 Builds/Win64/TotoRun.exe -insideReview 完成实际走查后再收集
python Tools/Interiors/collect.py
python Tools/Interiors/package.py
```

只需重打包现有模型时可从 Unity 的 Toto / V2.3 / Rebuild public interiors 及 Build Windows 开始。批处理脚本使用项目 Logs/MergedStage 的增量工作副本。首次重建新模型时先执行一次 `stage.ps1 Bake`。TestAll 依次启动 EditMode、PlayMode、模型装配和 Windows 走查。上述命令依赖有效的本机 Unity 许可。正式项目内调整生成算法前请先单独保存手工修改。

## 渲染与测试边界

- 结构、玻璃、分层家具及入口按网格组装。第一套 UV 读取原创调色板，第二套记录顶点照度和灯条标记。512 像素线性数据图的红、绿通道分别记录两层灯位场与地面接触遮蔽。该近似烘焙未求解多次光线反弹。室内叠加局部补光和渐变曝光，玻璃沿用工程材质。
- [流式加载](../../Assets/_Toto/Scripts/Interiors/CampusInteriorStreamingSystem.cs) 通常在距入口 58 米内异步请求，离开 78 米后撤销。独立馆对应 96 米与 116 米。52 米外隐藏细部，室内根据楼板、楼梯和中庭剔除被遮挡楼层。这是按距离和分区控制的细节层级与遮挡剔除。快速定位及活动返回可触发预载或同步恢复。
- [Windows 走查脚本](../../Assets/_Toto/Scripts/Interiors/InteriorReview.cs) 仅由 -insideReview 参数启用。起点放在每个入口相邻道路，随后模拟行走、物理碰撞、开关门、上下楼、进入房间及返回。不同场地之间重新定位。活动检查覆盖入口和退出，未逐场打完比赛。相机仅抽测路径及指定方向。点击检查调用按钮事件，不能覆盖所有显示缩放和鼠标环境。
- [性能报告](PERFORMANCE.md) 给出硬件、测量方法、分位数与最长帧。每个校园的采样只代表对应路线。参考片提取自测用程序合成的条纹视频，结果不属于校园影像证据。
- 完整包保留运行、编辑和重建室内所需的工程、模型、脚本和实测数据。原工程的第三方照片、底图、对照图、网页、未授权原始帧、编辑器缓存及工具软件不随包分发。重新追溯早期室外底图须另行核对原始资料许可。

## 合并版发布

统一使用 `Builds/Win64` 下的构建。`Logs/MergedStage` 仅供独立烘焙和测试。详见[构建步骤](../../README.md)与[实测记录](../Merged/README.md)。

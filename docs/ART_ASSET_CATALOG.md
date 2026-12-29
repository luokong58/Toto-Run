# 资产目录

A–B 阶段清单见 ART_AUDIT.md。原始资料留在开发环境中。此处的截图展示海珠校区建模阶段的结果。新增可编辑源保存在 ArtSource，重建脚本在 Tools/Art。

## C · 主角
ArtSource/Toto.blend → Assets/_Toto/Art/Toto.fbx → Resources/Art/Toto.prefab，另存 Prefabs/Characters/Toto_Classic.prefab。三层蒙皮为 Portrait、Expression、Uniform。17 骨，6 个相对形变，默认中性，Happy、Surprise、Tired、Hit、Celebrate 与 Blink。动作存放在 Blender Action 及 Resources/Animations/Motion_*.anim，接入 Toto_Animator.controller。旧动画仍保留。跑速达到 16 m/s 开始 Sprint。非纪录撞击约 0.32 s 后进入 Death，破纪录时进入 Celebrate。

## D · 海珠建筑
ArtSource/Haizhu.blend 为世界米制坐标。Haizhu.fbx 按名称存局部网格，Unity 用原 JSON 的各顶点算术均值定位，门用原中心与朝向。规划位仅代表原始地图记录。平面图和楼名依据见 [来源台账](MAP_REFERENCE_LOG.md)，[官方规划总平面](https://jjc.zhku.edu.cn/info/1163/3408.htm)。外观核实独立于位置核实。西南门按照片建弧廊、阶檐、双层瓦顶、门柱和门岗，金星为原创标记。北门和南区口仅为入口体量示意。行政楼按实拍处理弧形窗带、塔顶、外机、窗框、雨棚、护栏和入口，局部尺寸为美术估算。铜像为按实拍外廓制作的静态铜色衣褶人物和基座，肖像、铭文与细节仍待雕塑师核定。纪念碑按照片细化阶座和收分。无校徽、校名纹理及官方照片贴图。

补充对照[海珠校区图书馆](https://news.zhku.edu.cn/info/1050/2802.htm)、[海珠校区英东楼](https://news.zhku.edu.cn/info/1050/2810.htm)、[廖仲恺何香凝纪念馆](https://news.zhku.edu.cn/info/1050/2923.htm)、[廖仲恺先生纪念碑](https://news.zhku.edu.cn/info/1050/2921.htm)。照片仅支持画面中可见的构件、色调和节奏。非实测尺寸，背立面、分间数量和入口朝向仍需现场校核。

|原始 ID|地图名|高度 m|外观依据|Unity 展示|
|---|---|---:|---|---|
|HZ_BUILDING_YINGDONG|英东实验楼|22.0 估|成组横窗与绿色山墙，三档 LOD|[截图](QA/Buildings/HZ_BUILDING_YINGDONG.png)|
|HZ_BUILDING_TEACHING_01|教学楼1|22.0 估|已知首层架空，上层体量待核|[截图](QA/Buildings/HZ_BUILDING_TEACHING_01.png)|
|HZ_BUILDING_ADMIN|行政楼|28.0 估|实拍方向建模，三档 LOD|[截图](QA/Buildings/HZ_BUILDING_ADMIN.png)|
|HZ_BUILDING_SCIENCE|科学楼|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_SCIENCE.png)|
|HZ_BUILDING_LIBRARY|图书馆|22.8|西侧白色外墙、斜撑与入口，三档 LOD|[截图](QA/Buildings/HZ_BUILDING_LIBRARY.png)|
|HZ_BUILDING_BLDG_32|32幢|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_BLDG_32.png)|
|HZ_BUILDING_SHUANGQING|双清楼(何香凝旧居艺术展览馆)|12.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_SHUANGQING.png)|
|HZ_BUILDING_STAGE|田径场看台/舞台|6.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_STAGE.png)|
|HZ_BUILDING_TBD_01|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_02|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_LOGISTICS_02|后勤用房2(规划位)|13.5|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_LOGISTICS_02.png)|
|HZ_BUILDING_TBD_03|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_04|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_05|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_CERAMICS|陶艺室|10.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_CERAMICS.png)|
|HZ_BUILDING_TBD_06|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_DORM_07|7幢学生宿舍|20.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_DORM_07.png)|
|HZ_BUILDING_DORM_08|8幢学生宿舍|20.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_DORM_08.png)|
|HZ_BUILDING_TBD_07|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_08|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_ART_COLLEGE|何香凝艺术设计学院|24.0|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_ART_COLLEGE.png)|
|HZ_BUILDING_TBD_09|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_MEMORIAL_HALL|廖仲恺何香凝纪念馆|10.0 估|两层百叶窗与柱廊，三档 LOD|[截图](QA/Buildings/HZ_BUILDING_MEMORIAL_HALL.png)|
|HZ_BUILDING_TBD_10|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_CANTEEN_N|北区食堂|10.2|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_CANTEEN_N.png)|
|HZ_BUILDING_TEACHING_02|教学楼2(规划位)|22.8|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_TEACHING_02.png)|
|HZ_BUILDING_GUESTHOUSE|仲恺招待所|15.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_GUESTHOUSE.png)|
|HZ_BUILDING_FACULTY_N04|教工住宅(北04)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_N04.png)|
|HZ_BUILDING_FACULTY_N03|教工住宅(北03)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_N03.png)|
|HZ_BUILDING_FACULTY_W05|教工住宅(西05)|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_W05.png)|
|HZ_BUILDING_FACULTY_W04|教工住宅(西04)|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_W04.png)|
|HZ_BUILDING_FACULTY_W03|教工住宅(西03)|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_W03.png)|
|HZ_BUILDING_FACULTY_W02|教工住宅(西02)|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_W02.png)|
|HZ_BUILDING_FACULTY_W01|教工住宅(西01)|18.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_W01.png)|
|HZ_BUILDING_FACULTY_N01|教工住宅(17层)|51.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_N01.png)|
|HZ_BUILDING_FACULTY_N02|教工住宅17|24.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_N02.png)|
|HZ_BUILDING_FACULTY_E05|教工住宅(东05)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_E05.png)|
|HZ_BUILDING_FACULTY_E06|教工住宅(东06)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_E06.png)|
|HZ_BUILDING_FACULTY_E03|教工住宅(东03)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_E03.png)|
|HZ_BUILDING_FACULTY_E04|教工住宅(东04)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_E04.png)|
|HZ_BUILDING_FACULTY_E02|教工住宅(东02)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_E02.png)|
|HZ_BUILDING_FACULTY_E01|教工住宅(东01)|21.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_FACULTY_E01.png)|
|HZ_BUILDING_LOGISTICS_01|后勤用房1(规划位)|22.8|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_LOGISTICS_01.png)|
|HZ_BUILDING_GYM|体育馆(篮球馆)|24.0|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_GYM.png)|
|HZ_BUILDING_TBD_11|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_12|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_SOUTH_DORM_D|南区宿舍楼D|24.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_SOUTH_DORM_D.png)|
|HZ_BUILDING_TBD_13|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_14|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_15|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_16|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_17|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_18|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_19|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_20|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_21|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_22|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_TBD_23|TBD|18.0 估|轮廓白模，待核立面|见俯视|
|HZ_BUILDING_SIHEYUAN|历史建筑四合院|9.0 估|轮廓白模，待核立面|[截图](QA/Buildings/HZ_BUILDING_SIHEYUAN.png)|

## E–F · 设施与玩法资产
ArtSource/CampusKit.blend → Assets/_Toto/Art/CampusKit.fbx。各自使用局部原点，按资产名导出同名网格。树有近、远两级，其他小件使用按屏幕占比剔除。路线、次级道路、广场、地面与围墙依照现有地图在 Unity 中铺设。街具与景观植物为艺术布置，非现场测绘点。可见变体保留既有碰撞与收益。轮胎、行李箱、清洁车属于 Cart 通道阻挡类，星星与金车厘子同值，星形加成沿用 CherryBoost。

## G–H · 材质与界面
编辑器通过 Swatches.json 建立 URP 材质。道具与环境共享 Campus_Albedo 和金属光滑度图，Prize 用相同 UV 的发光图。棉布、沥青、地砖、草地采用可再生纹理。场景运行时添加日光、环境色、反射探针、轻辉光与 Neutral 色调映射。UI 由 MainMenuUI、GameplayUIController 与 UiBuilderUtil 生成，设置页可关闭镜头震动。

运行时障碍与收集物由对象池加载。地面网格、围墙、广场与标志体在 Unity 生成，未作为 Blender 单品导出。中心池塘沿原图 19 个点生成。GardenPond.cs 绘制池边石沿、芦苇、浮叶和花瓣，Pond.shader 实现近岸渐变与流动波纹。绿化和池沿细节属于美术设计。

### 可实例化预制体

- [Aura_Boost](../Assets/_Toto/Resources/Art/Aura_Boost.prefab)
- [Aura_Bubble](../Assets/_Toto/Resources/Art/Aura_Bubble.prefab)
- [Aura_Magnet](../Assets/_Toto/Resources/Art/Aura_Magnet.prefab)
- [Aura_Shield](../Assets/_Toto/Resources/Art/Aura_Shield.prefab)
- [Campus_Bed](../Assets/_Toto/Resources/Art/Campus_Bed.prefab)
- [Campus_Bench](../Assets/_Toto/Resources/Art/Campus_Bench.prefab)
- [Campus_Bin](../Assets/_Toto/Resources/Art/Campus_Bin.prefab)
- [Campus_Board](../Assets/_Toto/Resources/Art/Campus_Board.prefab)
- [Campus_Bush](../Assets/_Toto/Resources/Art/Campus_Bush.prefab)
- [Campus_Drain](../Assets/_Toto/Resources/Art/Campus_Drain.prefab)
- [Campus_Grass](../Assets/_Toto/Resources/Art/Campus_Grass.prefab)
- [Campus_Lamp](../Assets/_Toto/Resources/Art/Campus_Lamp.prefab)
- [Campus_Leaves](../Assets/_Toto/Resources/Art/Campus_Leaves.prefab)
- [Campus_Podium](../Assets/_Toto/Resources/Art/Campus_Podium.prefab)
- [Campus_Pot](../Assets/_Toto/Resources/Art/Campus_Pot.prefab)
- [Campus_Rack](../Assets/_Toto/Resources/Art/Campus_Rack.prefab)
- [Campus_Rail](../Assets/_Toto/Resources/Art/Campus_Rail.prefab)
- [Campus_Sign](../Assets/_Toto/Resources/Art/Campus_Sign.prefab)
- [Campus_Traffic](../Assets/_Toto/Resources/Art/Campus_Traffic.prefab)
- [Campus_Tree0](../Assets/_Toto/Resources/Art/Campus_Tree0.prefab)
- [Campus_Tree1](../Assets/_Toto/Resources/Art/Campus_Tree1.prefab)
- [Campus_Tree2](../Assets/_Toto/Resources/Art/Campus_Tree2.prefab)
- [Campus_Tree3](../Assets/_Toto/Resources/Art/Campus_Tree3.prefab)
- [HZ_BUILDING_ADMIN](../Assets/_Toto/Resources/Art/HZ_BUILDING_ADMIN.prefab)
- [HZ_BUILDING_ART_COLLEGE](../Assets/_Toto/Resources/Art/HZ_BUILDING_ART_COLLEGE.prefab)
- [HZ_BUILDING_BLDG_32](../Assets/_Toto/Resources/Art/HZ_BUILDING_BLDG_32.prefab)
- [HZ_BUILDING_CANTEEN_N](../Assets/_Toto/Resources/Art/HZ_BUILDING_CANTEEN_N.prefab)
- [HZ_BUILDING_CERAMICS](../Assets/_Toto/Resources/Art/HZ_BUILDING_CERAMICS.prefab)
- [HZ_BUILDING_DORM_07](../Assets/_Toto/Resources/Art/HZ_BUILDING_DORM_07.prefab)
- [HZ_BUILDING_DORM_08](../Assets/_Toto/Resources/Art/HZ_BUILDING_DORM_08.prefab)
- [HZ_BUILDING_FACULTY_E01](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_E01.prefab)
- [HZ_BUILDING_FACULTY_E02](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_E02.prefab)
- [HZ_BUILDING_FACULTY_E03](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_E03.prefab)
- [HZ_BUILDING_FACULTY_E04](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_E04.prefab)
- [HZ_BUILDING_FACULTY_E05](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_E05.prefab)
- [HZ_BUILDING_FACULTY_E06](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_E06.prefab)
- [HZ_BUILDING_FACULTY_N01](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_N01.prefab)
- [HZ_BUILDING_FACULTY_N02](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_N02.prefab)
- [HZ_BUILDING_FACULTY_N03](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_N03.prefab)
- [HZ_BUILDING_FACULTY_N04](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_N04.prefab)
- [HZ_BUILDING_FACULTY_W01](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_W01.prefab)
- [HZ_BUILDING_FACULTY_W02](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_W02.prefab)
- [HZ_BUILDING_FACULTY_W03](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_W03.prefab)
- [HZ_BUILDING_FACULTY_W04](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_W04.prefab)
- [HZ_BUILDING_FACULTY_W05](../Assets/_Toto/Resources/Art/HZ_BUILDING_FACULTY_W05.prefab)
- [HZ_BUILDING_GUESTHOUSE](../Assets/_Toto/Resources/Art/HZ_BUILDING_GUESTHOUSE.prefab)
- [HZ_BUILDING_GYM](../Assets/_Toto/Resources/Art/HZ_BUILDING_GYM.prefab)
- [HZ_BUILDING_LIBRARY](../Assets/_Toto/Resources/Art/HZ_BUILDING_LIBRARY.prefab)
- [HZ_BUILDING_LOGISTICS_01](../Assets/_Toto/Resources/Art/HZ_BUILDING_LOGISTICS_01.prefab)
- [HZ_BUILDING_LOGISTICS_02](../Assets/_Toto/Resources/Art/HZ_BUILDING_LOGISTICS_02.prefab)
- [HZ_BUILDING_MEMORIAL_HALL](../Assets/_Toto/Resources/Art/HZ_BUILDING_MEMORIAL_HALL.prefab)
- [HZ_BUILDING_SCIENCE](../Assets/_Toto/Resources/Art/HZ_BUILDING_SCIENCE.prefab)
- [HZ_BUILDING_SHUANGQING](../Assets/_Toto/Resources/Art/HZ_BUILDING_SHUANGQING.prefab)
- [HZ_BUILDING_SIHEYUAN](../Assets/_Toto/Resources/Art/HZ_BUILDING_SIHEYUAN.prefab)
- [HZ_BUILDING_SOUTH_DORM_D](../Assets/_Toto/Resources/Art/HZ_BUILDING_SOUTH_DORM_D.prefab)
- [HZ_BUILDING_STAGE](../Assets/_Toto/Resources/Art/HZ_BUILDING_STAGE.prefab)
- [HZ_BUILDING_TBD_01](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_01.prefab)
- [HZ_BUILDING_TBD_02](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_02.prefab)
- [HZ_BUILDING_TBD_03](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_03.prefab)
- [HZ_BUILDING_TBD_04](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_04.prefab)
- [HZ_BUILDING_TBD_05](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_05.prefab)
- [HZ_BUILDING_TBD_06](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_06.prefab)
- [HZ_BUILDING_TBD_07](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_07.prefab)
- [HZ_BUILDING_TBD_08](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_08.prefab)
- [HZ_BUILDING_TBD_09](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_09.prefab)
- [HZ_BUILDING_TBD_10](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_10.prefab)
- [HZ_BUILDING_TBD_11](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_11.prefab)
- [HZ_BUILDING_TBD_12](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_12.prefab)
- [HZ_BUILDING_TBD_13](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_13.prefab)
- [HZ_BUILDING_TBD_14](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_14.prefab)
- [HZ_BUILDING_TBD_15](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_15.prefab)
- [HZ_BUILDING_TBD_16](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_16.prefab)
- [HZ_BUILDING_TBD_17](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_17.prefab)
- [HZ_BUILDING_TBD_18](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_18.prefab)
- [HZ_BUILDING_TBD_19](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_19.prefab)
- [HZ_BUILDING_TBD_20](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_20.prefab)
- [HZ_BUILDING_TBD_21](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_21.prefab)
- [HZ_BUILDING_TBD_22](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_22.prefab)
- [HZ_BUILDING_TBD_23](../Assets/_Toto/Resources/Art/HZ_BUILDING_TBD_23.prefab)
- [HZ_BUILDING_TEACHING_01](../Assets/_Toto/Resources/Art/HZ_BUILDING_TEACHING_01.prefab)
- [HZ_BUILDING_TEACHING_02](../Assets/_Toto/Resources/Art/HZ_BUILDING_TEACHING_02.prefab)
- [HZ_BUILDING_YINGDONG](../Assets/_Toto/Resources/Art/HZ_BUILDING_YINGDONG.prefab)
- [HZ_GATE_NORTH](../Assets/_Toto/Resources/Art/HZ_GATE_NORTH.prefab)
- [HZ_GATE_SOUTH_CAMPUS](../Assets/_Toto/Resources/Art/HZ_GATE_SOUTH_CAMPUS.prefab)
- [HZ_GATE_SW](../Assets/_Toto/Resources/Art/HZ_GATE_SW.prefab)
- [Obstacle_Bar](../Assets/_Toto/Resources/Art/Obstacle_Bar.prefab)
- [Obstacle_Barricade](../Assets/_Toto/Resources/Art/Obstacle_Barricade.prefab)
- [Obstacle_Bike](../Assets/_Toto/Resources/Art/Obstacle_Bike.prefab)
- [Obstacle_Cart](../Assets/_Toto/Resources/Art/Obstacle_Cart.prefab)
- [Obstacle_CleaningCart](../Assets/_Toto/Resources/Art/Obstacle_CleaningCart.prefab)
- [Obstacle_Cone](../Assets/_Toto/Resources/Art/Obstacle_Cone.prefab)
- [Obstacle_Dummy](../Assets/_Toto/Resources/Art/Obstacle_Dummy.prefab)
- [Obstacle_Fence](../Assets/_Toto/Resources/Art/Obstacle_Fence.prefab)
- [Obstacle_Hurdle](../Assets/_Toto/Resources/Art/Obstacle_Hurdle.prefab)
- [Obstacle_Suitcase](../Assets/_Toto/Resources/Art/Obstacle_Suitcase.prefab)
- [Obstacle_Tire](../Assets/_Toto/Resources/Art/Obstacle_Tire.prefab)
- [Pickup_Badge](../Assets/_Toto/Resources/Art/Pickup_Badge.prefab)
- [Pickup_Cherry](../Assets/_Toto/Resources/Art/Pickup_Cherry.prefab)
- [Pickup_CherryBoost](../Assets/_Toto/Resources/Art/Pickup_CherryBoost.prefab)
- [Pickup_GoldCherry](../Assets/_Toto/Resources/Art/Pickup_GoldCherry.prefab)
- [Pickup_HiddenEgg](../Assets/_Toto/Resources/Art/Pickup_HiddenEgg.prefab)
- [Pickup_Magnet](../Assets/_Toto/Resources/Art/Pickup_Magnet.prefab)
- [Pickup_Shield](../Assets/_Toto/Resources/Art/Pickup_Shield.prefab)
- [Pickup_Special](../Assets/_Toto/Resources/Art/Pickup_Special.prefab)
- [Pickup_Star](../Assets/_Toto/Resources/Art/Pickup_Star.prefab)
- [Toto](../Assets/_Toto/Resources/Art/Toto.prefab)
- [HZ_LM_MONUMENT](../Assets/_Toto/Resources/Art/HZ_LM_MONUMENT.prefab)
- [HZ_LM_STATUE](../Assets/_Toto/Resources/Art/HZ_LM_STATUE.prefab)

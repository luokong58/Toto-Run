# Toto 快跑 V2.4.1 · 校园内外

七张地图开放 84 处游戏建筑或独立展馆，合计 156 个分层打卡点、374 组活动门。原地图 206 个轮廓中有 128 个仍为 L1。开放区域是原创游戏设计，均未核实真实逐层布局。

选择校园漫步后按 I 查看开放建筑，选择“到门外”，按 E 开门。WASD 移动，C 在第一和第三人称间切换，P 拍照。靠近门厅或二楼打卡点按 F，可从弹窗进入幻想擂台。去羽球馆球网前按 F 开始比赛。两项活动退出后返回校园。

|校区|原有轮廓|开放区|其中独立创作馆|分层打卡|逐楼记录|
|---|---|---|---|---|---|
|[仲恺农业工程学院白云校区](../../Assets/_Toto/Reference/ZhongkaiBaiyun/CAMPUS_BUILDING_LIST.md)|65|39|0|76|[检查](../../Assets/_Toto/Reference/ZhongkaiBaiyun/CAMPUS_VERIFICATION.md)|
|[仲恺农业工程学院海珠校区](../../Assets/_Toto/Reference/HaizhuCampus/CAMPUS_BUILDING_LIST.md)|59|16|0|29|[检查](../../Assets/_Toto/Reference/HaizhuCampus/CAMPUS_VERIFICATION.md)|
|[揭阳市揭东第一中学](../../Assets/_Toto/Reference/JiedongNo1/CAMPUS_BUILDING_LIST.md)|20|14|1|26|[检查](../../Assets/_Toto/Reference/JiedongNo1/CAMPUS_VERIFICATION.md)|
|[广东警官学院嘉禾校区](../../Assets/_Toto/Reference/GDPoliceJiahe/CAMPUS_BUILDING_LIST.md)|22|2|2|3|[检查](../../Assets/_Toto/Reference/GDPoliceJiahe/CAMPUS_VERIFICATION.md)|
|[广东警官学院滨江校区](../../Assets/_Toto/Reference/GDPoliceBinjiang/CAMPUS_BUILDING_LIST.md)|29|2|2|3|[检查](../../Assets/_Toto/Reference/GDPoliceBinjiang/CAMPUS_VERIFICATION.md)|
|[揭阳市真理中学主校区](../../Assets/_Toto/Reference/JieyangZhenli/CAMPUS_BUILDING_LIST.md)|4|5|1|8|[检查](../../Assets/_Toto/Reference/JieyangZhenli/CAMPUS_VERIFICATION.md)|
|[普宁市潮实高级中学](../../Assets/_Toto/Reference/PuningChaosShi/CAMPUS_BUILDING_LIST.md)|7|6|0|11|[检查](../../Assets/_Toto/Reference/PuningChaosShi/CAMPUS_VERIFICATION.md)|

[浏览 84 处实机截图](TOUR.html) · [影像来源及授权登记](../../Assets/_Toto/Reference/CAMPUS_MEDIA_REFERENCE.md) · [白云馆逐层证据](BY_LIBRARY.md) · [制作与复测](PIPELINE.md) · [性能记录](PERFORMANCE.md)

## 检查范围

本页统计 Windows 独立版。编辑器许可限制及第二轮 MSI 验证见[合并版测试记录](../Merged/README.md)。

**最终 Windows 独立版走查**

DONE checks=2247 failures=0

[逐项记录](QA/checks.txt) · [源模型对照](QA/geometry.txt) · [导览](QA/BY_BLDG_LIBRARY_map.png) · [图书馆入口](QA/BY_BLDG_LIBRARY_door.png) · [阅览区](QA/BY_BLDG_LIBRARY_reading.png) · [课堂](QA/BY_BLDG_TEACHING_D_room.png) · [球馆](QA/BY_BLDG_GYM_court.png) · [海珠陶艺展廊](QA/HZ_BUILDING_CERAMICS_gallery.png) · [普宁分区](QA/PuningZones.png) · [室内路线](QA/PuningRoute.png) · [餐厅](QA/PuningDining.png) · [礼堂](QA/PuningAuditorium.png)

测试使用独立存档。Windows 检查每个开放区与相邻道路的往返，按选定路线穿过房门，双层场地测试上下楼，门厅环绕 12 个方向进行视线检测，另测贴门时让出视野和离开后的角色显示。七张地图分别测试导览翻页、房间指引、楼上地图与拍照模式、洪拳与羽毛球的入口、活动场景加载和原位返回。未对所有角落、跳跃角度或所有硬件作无穿模保证。

## 存档和跑酷模拟

[独立 C# 模拟结果](QA/Sim84.txt) 中的分层打卡测试读取七个校区的游戏 JSON，使用临时存档，逐点模拟首次及重复打卡、写入 Boss 胜利和最高分、重新读盘。另验已有室外打卡、跑酷记录、羽球和第 6 版存档字段。模拟直接调用存档逻辑，未逐场操作战斗。

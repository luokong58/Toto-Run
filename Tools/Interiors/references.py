"""Build the offline reference register. Nothing is scraped, copied into a texture or fetched here."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/_Toto/Reference'
schools=['ZhongkaiBaiyun','HaizhuCampus','JiedongNo1','GDPoliceJiahe','GDPoliceBinjiang','JieyangZhenli','PuningChaosShi']
ids=['ZhongkaiBaiyunCampus','ZHKU_HAIZHU','JiedongNo1HighSchool','GuangdongPoliceCollege_Jiahe','GuangdongPoliceCollege_Binjiang','JieyangZhenliMiddleSchool','PuningChaosShiHighSchool']
def maps():
    d={}
    for p in (ROOT/'Assets/_Toto/Resources/Maps').rglob('*campus.json'):
        data=json.loads(p.read_text('utf-8-sig'))
        d[data['campusId']]=data
    for key,ident in zip(schools,ids):yield key,d[ident]
refs={
'ZhongkaiBaiyun':[
('BY01','2023-09-11','https://news.zhku.edu.cn/info/1004/66221.htm','官方转载 · 图书馆启用','图书馆','核实七层、14个书库阅览区、43间研修室、2个学术报告厅及橙白色、中庭、二楼电子借阅机。没有逐层平面依据。原图未成功加载。'),
('BY02','2025-10-10','https://tyb.zhku.edu.cn/info/1167/3464.htm','官方图集 · 场馆','体育馆','可核霍英东体育馆及室外场地名称，球场内部按游戏设计。'),
('BY03','2026-08-06','https://jjc.zhku.edu.cn/info/1169/3894.htm','官方 · 二期验收','教学实验楼、体育馆、学生活动中心','项目类型及范围，未据此推断房间。'),
('BY04','待核','https://news.zhku.edu.cn/gyzk/xyfg.htm','校方图集 · 白云条目','图书馆、校门、行政楼','有校区标注的外观及内景条目，待多角度补证。'),
('BY05','2021-09-13','https://www.bilibili.com/video/BV1uv411w7e8/','视频候选 · 欢迎了解白云校区','全景','片长 01:15。仅在 00:01 单个瞬间见「礼堂」文字、局部弧面及绿植，登录提示遮挡，无法确认建筑。无有效连续片段。原页禁止未经授权转载。拍摄发布早于新馆启用，排除。'),
('BY06','2024-08-29','https://news.zhku.edu.cn/info/1003/107683.htm','官方报道 · 研学实访','图书馆','可核柱面展示、绿色 T 形台灯等公共陈设。无逐层定位。'),
('BY07','2024-05-08','https://news.zhku.edu.cn/info/1050/95583.htm','官方照片 · 白云校区图书馆内景','图书馆','已核照片标注。见白色横栏、暖木阶梯陈设、细边条及圆弧形悬挑底部。只参考可见造型，未取得尺度及逐层关系。原工程图集的第 06 张按照片标题归入白云，排除海珠。'),
('BY08','2024-05-08','https://news.zhku.edu.cn/info/1050/95573.htm','校方图集 · 图书馆外观','图书馆','外观页索引。不能用于推断内部。'),
('BY09','2025-06-19','https://news.zhku.edu.cn/info/1002/141273.htm','官方 · 毕业典礼','图书馆','仅核实一楼有报告厅。未据此推断位置、数量或通道。'),
('BY10','2026-07-18','https://app.gaokaozhitongche.com/newsguide/h/YGJDM18X','暑假开放安排转载 · 白云条目','图书馆','一楼自习室的功能佐证。无布局图。'),
('BY11','2026-10-16','https://news.zhku.edu.cn/info/1004/179343.htm','校方转载 · 羊城晚报校馆报道','图书馆','文字佐证梯田式层次、绿色台灯和书墙。文中提及视频，未取得可核实连续画面。'),
('BY12','待核','https://news.zhku.edu.cn/info/1004/179353.htm','校方报道关联页索引','图书馆','关联条目不能读取。未采用。'),
('BY13','2023-09-26','https://wlzx.zhku.edu.cn/info/1089/1859.htm','校方 · 多媒体课室更新','教学楼D','D 栋课室设备更新，报道列出智慧屏、投影、音箱、班牌。用于普通公开教学环境的美术设计，未分配到实际楼层。'),
('BY14','2024-04-12','https://hxhg.zhku.edu.cn/info/1028/4382.htm','校方 · 院庆活动公告','教学楼D','D 栋架空层展览及二楼活动的文字依据，不支持复原教室位置。'),
('BY15','2024-04-28','https://news.zhku.edu.cn/info/1004/94163.htm','校方转载 · 广东教育馆舍报道','图书馆','印证两馆面积区别和新馆橙白色调，不提供楼层布局。'),
('BY16','2024-04-28','https://news.zhku.edu.cn/info/1004/94243.htm','校方转载 · 寄语陈列','图书馆','二楼大厅曾设捐书寄语陈列。报道对柜面数的表述有出入，不采用数量与位置。'),
('BY17','2024-09-30','https://news.zhku.edu.cn/info/1075/111563.htm','校方 · 专题展','图书馆','可核当年二楼曾办短期展，无法由此确认常设展厅或楼层连接。'),
('BY18','2025-09-23','https://news.zhku.edu.cn/info/1074/148393.htm','校方 · 培训开班','图书馆','二楼曾有教职工活动空间。开放条件与具体布局不明，不据此增设参观区域。'),
('BY19','待核','https://v.eol.cn/video/detail?videoid=53205','视频候选 · 中国教育在线校庆报道关联页','图书馆','公开播放器访问超时。未能观看，未下载，无时间码。未将校庆活动推定为室内导览。')],
'HaizhuCampus':[
('HZ01','2025-07-21','https://jjc.zhku.edu.cn/info/1163/3408.htm','校方总平面','全校','用于既有建筑占地配准，未提供室内平面。'),
('HZ02','待核','https://news.zhku.edu.cn/gyzk/xyfg.htm','官方图集 · 海珠条目','校门、行政楼','沿用项目已核外观，不使用白云内景。'),
('HZ03','待核','https://yjs.zhku.edu.cn/info/1191/14514.htm','官方 · 考点说明','教学楼1','可核架空层，教室布置待核。'),
('HZ04','待核','https://news.zhku.edu.cn/info/1050/2802.htm','校方图片 · 图书馆','图书馆','沿用工程西立面依据。'),
('HZ05','待核','https://news.zhku.edu.cn/info/1050/2810.htm','校方图片 · 英东楼','英东实验楼','沿用外观，未据此推定内部。'),
('HZ06','待核','https://news.zhku.edu.cn/info/1050/2923.htm','校方图片 · 纪念馆','纪念馆','仅外观。'),
('HZ07','2026-07-18','https://app.gaokaozhitongche.com/newsguide/h/YGJDM18X','暑假开放安排转载 · 海珠条目','图书馆','只佐证三楼电子阅览室及研修室的功能。游戏未开放第三层。'),
('HZ08','待核','https://www.bilibili.com/video/BV1zX4y1Z7Mg/','视频候选 · 学校介绍','校园概貌','索引同时提及多个校区。未能观看核实，排除。'),
('HZ09','2023-09-26','https://wlzx.zhku.edu.cn/info/1089/1859.htm','校方 · 课室设备更新海珠条目','教学楼1','报道明确海珠教学楼更新多媒体设备，未指定规划教学楼 2。'),
('HZ10','2021-11-10','https://news.zhku.edu.cn/info/1003/56233.htm','校方 · 艺术设计展','教学楼1','明确海珠教学楼架空层曾举办设计展，不据此推测内部房间布局。'),
('HZ11','2024-04-28','https://ysxy.zhku.edu.cn/info/1121/3172.htm','校方 · 参观校外双清楼','同名异址','文中地点为海珠区龙溪新街，不能认定为校内轮廓。排除其展陈和阁楼安排。')],
'JiedongNo1':[
('JD01','待核','https://www.gdjdedu.net/school/2009/6/09613174476103.html','项目校方来源索引','全校','沿用既有登记，网页可用性与楼层待核。'),
('JD02','待核','https://www.yuedong.cc/News/57569.html','地方报道索引','全校','页面未能读取，未用于推定室内。已排除揭阳一中和揭东第一初级中学。'),
('JD03','2020-08-31','https://cs.ymkymk.cn/xuexiao/3868.html','地方学校介绍索引','全校','仅供名称核对，未提供获授权的内景和楼层图。'),
('JD04','待核','https://www.gdjdyz.com/portal/default/login','校园门户入口','全校','登录页面，未进入、未取图。')],
'GDPoliceJiahe':[
('JH01','待核','https://www.gdppla.edu.cn/','学校主页索引','公开区域','未核到带明确许可的公共室内图。'),
('JH02','2019-02-04','https://www.sohu.com/a/293282087_751392','公开校园介绍','食堂','介绍含食堂，未据此定位任何内部设施。'),
('JH03','待核','https://www.bilibili.com/video/BV1uB4y1q72D/','视频候选 · 毕业回顾','校园概貌','未能播放，不采用。')],
'GDPoliceBinjiang':[
('BJ01','待核','https://www.gdppla.edu.cn/','学校主页索引','公开区域','未核到可用公共空间平面，不采用嘉禾素材。'),
('BJ02','待核','https://huacheng.gz-cmc.com/pages/2023/10/26/7899a7c69dba4c2e8d66b574f54e0e55.html','校园巡展报道索引','公共展览','未能读取，校区未核，排除。')],
'JieyangZhenli':[
('ZL01','待核','https://static.nfnews.com/content/202612/01/c13040804.html','地方新闻索引','全校','报道未能打开，排除分教处混用。'),
('ZL02','待核','https://www.bilibili.com/video/BV11X4y1o7Lu/','视频候选 · 回校记录','全校','未能播放，校址未核，不采用。'),
('ZL03','待核','https://www.bilibili.com/video/BV1r6421Z7eq/','视频候选 · 百年老校','全校','未能打开核对，不采用。'),
('ZL04','2025-01-03','https://jjjc.jyrongcheng.gov.cn/index/index/detail?ID=1750','榕城区公开报道 · 学生食堂','食堂综合楼','确认食堂综合楼项目当时正在建设。位置、校区分部、竣工状态和室内情况均未核。餐厅项目只作游戏功能参考。')],
'PuningChaosShi':[
('PN01','2024-07-27','https://static.nfnews.com/content/202407/27/c9161512.html','南方+ · 落成报道','全校','确认教学综合楼和生活建筑等功能，资料不足以确定实际位置。'),
('PN02','2024-07-31','https://ep.ycwb.com/epaper/ywdf/h5/html5/2024-07/31/content_639_659917.htm','羊城晚报 · 落成','全校','沿用原工程规模依据，只作体量参照。'),
('PN03','待核','https://www.eol.cn/guangdong/gdjc/202412/t20241230_2649009.shtml','公开讲座报道索引','报告厅','待核图像，不据此设计教室。'),
('PN04','待核','https://www.douyin.com/video/7499314406091558159','视频候选 · 普宁市潮实高级中学校园随拍','全校','仅检索到索引。无可核实的播放画面，不采用。'),
('PN05','待核','https://career.bnuzh.edu.cn/index.php/web/Index/company-info?id=489','高校就业平台 · 学校单位简介','体育馆兼礼堂及食堂','与 PN02 相互印证合用功能，不提供分翼位置或室内动线。')]}
def build():
    root=['# V2.3 校园影像索引','按校区分库，链接指向原发布页。仅对已取得授权的本地原片执行取帧。未能观看的候选不记录时间码。','']
    for key,data in maps():
        folder=OUT/key
        folder.mkdir(exist_ok=True,parents=True)
        title=data['name']
        queries=[title+' '+q for q in ['校园风光 官方 开放日','航拍 校园宣传片','校园漫步 生活实拍 B站 抖音','教学楼内部 公开教室','图书馆内部','食堂 就餐大厅','体育馆 公开比赛','宿舍公共区','实验楼 公共展览']]
        if key.startswith('GDPolice'):queries=queries[:3]+[title+' 公开展览 校园开放日']
        db=dict(school=title,id=data['campusId'],reviewDate='2026-12-28',searchTasks=queries,media=[],buildings=[])
        lines=['# '+title+' · 影像登记','', '2026-12-28 检索。照片与片段仅登记出处，没有取得复制、再发布或商用许可。校区、画面与授权分别核实。','', '|编号|发布日期|来源|对象|结论|','|---|---|---|---|---|']
        for code,date,url,origin,target,note in refs[key]:
            db['media'].append(dict(code=code,date=date,url=url,source=origin,target=target,note=note,license='仅引用链接，未获素材授权',timecodes=[],excludedInstant='00:01' if code=='BY05' else None,verifiedInteriorClip=False))
            lines.append(f'|{code}|{date}|[{origin}]({url})|{target}|{note}|')
        for b in data['buildings']:
            matches=[item['code'] for item in db['media'] if '视频候选' not in item['source'] and (item['target']=='全校' or b['name'] in item['target'] or item['target'] in b['name'])]
            db['buildings'].append(dict(id=b['id'],school=title,campus=data['campusId'],name=b['name'],records=matches,locationSource=b.get('source','既有地图'),levelPlans=[],videoClips=[],license='无素材复用许可',confidence='位置有原图记录' if b.get('verified') else '位置或名称待核',verification='无经核实的逐层室内测绘'))
        lines+=['','## 检索任务与排除原则','']+['- '+q for q in queries]+['','先按学校与校区检索官方公开资料，再查公开视频和公开报道。检索任务不代表找到了对应资料。未核校址、混校、私人房间、无授权素材以及敏感设施均不作空间依据。没有看到可核实的连续画面，故时间戳列表为空。','', '各建筑的关联编号、日期、校区和许可见同目录 [media.json](media.json) 和 [授权记录](CAMPUS_ASSET_LICENSES.md)。校园级候选视频只列于上表，待取得合法片源与可核校区、建筑和楼层的连续画面再分段。']
        (folder/'media.json').write_text(json.dumps(db,ensure_ascii=False,indent=2),encoding='utf8')
        (folder/'CAMPUS_MEDIA_REFERENCE.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
        root.append(f'- [{title}]({key}/CAMPUS_MEDIA_REFERENCE.md) · {len(data["buildings"])} 个轮廓')
    (OUT/'CAMPUS_MEDIA_REFERENCE.md').write_text('\n'.join(root)+'\n',encoding='utf8')
if __name__=='__main__':build()

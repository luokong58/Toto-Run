"""Publish reference scope, in-engine geometry and release measurements without source imagery."""
from references import *
import re, math, statistics, csv
from collections import Counter
from pathlib import Path
from hashlib import sha256
DOC=ROOT/'docs/V23'
QA=DOC/'QA'
LOG=ROOT/'Logs/Interiors'
DATA=ROOT/'Assets/_Toto/Resources/Interiors'
ART=ROOT/'Assets/_Toto/Art/Interiors'
def save(file,lines):
    file.parent.mkdir(parents=True,exist_ok=True)
    file.write_text('\n'.join(lines)+'\n',encoding='utf8')
def grid(cols,rows):
    return ['','|'+cols+'|','|'+'---|'*(cols.count('|')+1)]+['|'+'|'.join(str(v).replace('|','/').replace('\n',' ') for v in row)+'|' for row in rows]+['']
def rooms(s):
    return '、'.join(str(i)+'F '+ ' / '.join(r['label'] for r in s['rooms'] if r['floor']==i) for i in range(1,s['floors']+1))
def sha(file):
    with file.open('rb') as f:return __import__('hashlib').file_digest(f,'sha256').hexdigest()
notes=['中庭与橙白配色据 BY01。白色栏杆、木色阶梯陈列和圆弧装饰参考 BY07 可见部分，柱面陈设与台灯参考 BY06。现实图书馆为七层，设 14 个书库阅览区、43 间研修室和两座学术报告厅。游戏只开放两个原创楼层，其余五层没有补造。BY09 和 BY10 仅佐证一楼报告厅与自习室的功能，BY01 记载二楼电子借阅机。没有把单独的功能描述当作平面布局。教学、食堂和公寓公共区均未获楼层图。','图书馆与英东楼参考项目原外观记录。教学楼按狭长轮廓调整楼梯，球场设训练篮架。北区食堂的旧轮廓包含教学楼 2 的占地，沿现有共边拆分约 623.8 平方米的重叠区域。外边界未变。陶艺展廊仅展出原创器皿，迎宾茶廊仅开放公共厅。海珠未采用白云的楼层或图像。HZ07 仅记载三楼电子阅览室与研修室，本版未制作第三层。','教学楼进深较短，采用缩短梯段及侧墙入口。风雨礼堂保留圆形外轮廓，内部增设舞台和观众席，羽球比赛位于独立创作馆。思源楼的游戏餐饮功能未获实拍证实。','原有建筑不开门。开放日展览与球馆设置在原创游戏展区，入口、色彩和空间关系均属创作。','原建筑保持外观。原创展览亭与运动场馆使用独立落位和配色，不与嘉禾混用影像。','原工程定位待核的建筑仅作为创作载体，教学空间与文化馆采用不同深度。ZL04 记载食堂项目建设，榕荫餐厅在第四个游戏地块内，位置和布局均为创作。独立羽球馆为创作。','沿用概念性占地。PN02 与 PN05 均提及体育馆兼礼堂及食堂。游戏设置中间羽球场、左翼餐厅和右翼礼堂。三者相对位置没有实拍依据。教学区、活动厅和公寓公共区均为功能示意，实际用途和门向需校方材料确认。']
def main():
    build()
    checks=(QA/'checks.txt').read_text('utf8')
    bake=(QA/'import.txt').read_text('utf-8-sig',errors='replace')
    overview=[];all_sites=[];metrics=[];levels=Counter()
    for i,(key,data) in enumerate(maps()):
        folder=OUT/key;campus=data['campusId'];title=data['name']
        db=json.loads((folder/'media.json').read_text('utf8'))
        sites=json.loads((DATA/(campus+'.json')).read_text('utf8'))['sites']
        all_sites+=sites
        lookup={s['id']:s for s in sites}
        for s in sites:
            if s['edge']<0:
                db['buildings'].append(dict(id=s['id'],school=title,campus=campus,name=s['title'],records=[],locationSource='独立游戏设计',levelPlans=[],videoClips=[],license='本项目原创',confidence='非实景对象',verification='纯创作'))
        listing=[];coverage=[];entries=[];detail=[];qa=[];evidence=[]
        for b in db['buildings']:
            bid=b['id'];s=lookup.get(bid);name=b['name']
            grade='L3' if s else 'L1'
            levels[grade]+=1
            if i==0:
                extra={'BY_BLDG_LIBRARY':['BY01','BY04','BY06','BY07','BY08'],'BY_BLDG_ADMIN':['BY04'],'BY_BLDG_GYM':['BY02','BY03'],'BY_BLDG_HEHONGSHEN_A':['BY03'],'BY_BLDG_HEHONGSHEN_B':['BY03'],'BY_BLDG_TEACHING_D':['BY03','BY13','BY14'],'BY_BLDG_STUDENT_CENTER':['BY03']}
                b['records']=sorted(set(b['records']+extra.get(bid,[])))
            if i==1:
                extra={'HZ_BUILDING_YINGDONG':'HZ05','HZ_BUILDING_MEMORIAL_HALL':'HZ06','HZ_BUILDING_LIBRARY':'HZ04'}
                if bid in extra:b['records']=sorted(set(b['records']+[extra[bid]]))
            if bid=='HZ_BUILDING_SHUANGQING':b['records'].append('HZ11')
            if bid=='ZL_BUILDING_TBD_04':b['records'].append('ZL04')
            if i in [3,4] and 'TBD' in bid:
                name='原地图待核外观 '+bid.split('_')[-1]
                b['name']=name
            codes=b['records']
            pic=[c for c in codes if c in ['BY02','BY04','BY07','BY08','HZ02','HZ04','HZ05','HZ06']]
            video='无已核片段'
            imgs='BY07 已核内景，另有图集索引' if 'BY07' in pic else ('、'.join(pic)+' 索引待核' if pic else '未确认')
            status='公共区原创，实际布局未核' if s else '只留外观，全部室内未核'
            if not s:
                if i in [3,4]: status='仅外观，未记录实际内部'
                elif bid=='HZ_BUILDING_SHUANGQING':status='同名异址 HZ11 已排除，内部未核'
                elif '教工住宅' in name or '教师宿舍' in name:status='住宅不开放，未采集内部资料'
                elif bid=='HZ_BUILDING_SOUTH_DORM_D':status='在当前北区漫步边界外，内部未核'
                elif 'TBD' in bid:status='轮廓用途或楼名待核，内部未核'
            if s and 'TBD' in bid:status='游戏创作，楼名、功能位置及实际内部未核'
            if s and s['edge']<0:status='原创，不对应真实建筑'
            b.update(detailLevel=grade,modelledFloors=s['floors'] if s else 0,spaces=s['rooms'] if s else [],
                     imageSourceCodes=pic,unverified=status,interiorVideoVerified=False,interiorPlanVerified=False)
            listing.append((bid,name,grade,s['floors'] if s else 0,rooms(s) if s else '无',status))
            coverage.append((bid,imgs,video,'未取得','无',grade,status))
            evidence.append((bid,'、'.join(codes) or '无直接出处',b['locationSource'],b['license']))
        (folder/'media.json').write_text(json.dumps(db,ensure_ascii=False,indent=2),encoding='utf8')
        for s in sites:
            bid=s['id']; label=s['title']
            vertices=re.search(r'\[Public\] '+re.escape(bid)+r' v=(\d+)',bake).group(1)
            detail.append((bid,vertices,len(s['boxes']),len(s['doors']),len(s['lights']),len(s['signs'])))
            hall='中央球场，入口左翼餐厅，右翼礼堂' if bid=='PNCS_BUILDING_TBD_03' else '单层球场' if s['kind']=='gym' else '单层纵向展廊' if s['kind']=='promenade' else '单层就餐区及取餐窗口' if s['kind']=='foodhall' else '单层观众席及舞台' if s['kind']=='theatre' else f"左梯 {s['ascentStart']:.2f} 至 {s['ascentEnd']:.2f} 米，走廊至 {s['corridor']:.2f} 米"
            entries.append((bid,label,f"{s['width']} × {s['depth']}",hall,rooms(s)))
            hits=[line for line in checks.splitlines() if line.startswith(('PASS '+bid+' ','FAIL '+bid+' '))]
            assert hits and any('back to road' in x for x in hits),bid
            qa.append((bid,len(hits),sum(x.startswith('FAIL') for x in hits),f'[FBX](../../Art/Interiors/{bid}.fbx)',f'[场景](../../Art/Interiors/Preview/{campus}.unity)'))
        def report(name,heading,body):
            save(folder/('CAMPUS_'+name+'.md'),['# '+title+' · '+heading,'',notes[i],'']+body)
        report('BUILDING_LIST','建筑清单',['L1 只含既有外观或概念轮廓，部分名称与位置仍待核。L2 指室内主要公共空间。L3 指已制作的开放范围具有家具、灯光和装饰。等级描述游戏工作量，不能据此认定整楼完成或达到实测精度。']+grid('编号|原图名称或创作区|精度|开放层数|房间或分区|核实边界',listing))
        report('INTERIOR_LAYOUT','可走空间',['以下为游戏局部尺寸。以正门为原点，纵向正值朝内。门外步道接校内道路，E 操作门扇，I 显示分层导览。双层区层高 4.05 米。卫生间及实验教学区只做公共入口或外观，未设计内部。未采用无证据的电梯厅。']+grid('编号|导览名|宽 × 深（米）|连接方式|开放空间',entries)+[f'[游戏布局与碰撞数据](../../Resources/Interiors/{campus}.json)'])
        report('RECONSTRUCTION_REPORT','建模与重建',['根据地图轮廓和可辨认的建筑用途设置游戏入口。独立亭馆仅检查游戏场地净空。Blender 自建家具、墙地、梁、门窗、扶手及场馆桁架，按结构、陈设、玻璃分层合并。面法线重算，首套 UV 采样调色板，第二套存静态照度，另烘焙地面接触遮蔽。碰撞代理不含两个活动门扇各自的盒体。','', '无可复用定标多视角素材。没有执行摄影测量，也没有依据单张画面推演遮挡区。下列顶点数来自 Unity 导入，按预制件引用的分层网格累加。']+grid('编号|顶点|静态碰撞代理|双扇门|灯位|导视牌',detail)+[f'[可编辑源文件](../../../../ArtSource/Interiors/{key}.blend)'])
        report('ASSET_LICENSES','素材与使用边界',['原地图的地理依据沿用既有记录，具体出处见 [影像登记](CAMPUS_MEDIA_REFERENCE.md)。包括 © OpenStreetMap contributors，按 [ODbL](https://www.openstreetmap.org/copyright) 标注。图片与视频未获得提取、复制或分发授权。以下授权列描述原始参考材料。新室内模型、摆件、接触阴影和地面引导均在本工程内创作，未导入网络照片、视频帧或第三方三维模型。','', '未使用校徽、人脸、个人物品、宿舍私密空间及受限场所细节。原有地图基础数据的发布权限需随原工程一并复核。']+grid('建筑|影像索引|已有定位依据|参考材料许可',evidence))
        report('VERIFICATION','核实与实测',['“未取得”指没有可核验的建筑内景视频。候选校园视频未能逐帧观看，不能据此为某栋楼认定实拍。未列入室内平面图的校区总图仅支持外部位置。']+grid('建筑|官方照片|社交视频|室内视频|室内平面图|模型级别|未核实内容',coverage)+['## Windows 独立版通行检查','', '从入口相邻道路行走到门口，检查关门阻挡、开门、打卡范围、环视、各层房间或球场和原路返回。双层区另测楼梯和平台转弯。自动测试仅覆盖列出的路径。']+grid('建筑|检查数|失败数|网格|Unity 预览',qa)+['[逐项记录](../../../../docs/V23/QA/checks.txt)'])
        count=sum(s['floors'] for s in sites)
        overview.append((f'[{title}](../../Assets/_Toto/Reference/{key}/CAMPUS_BUILDING_LIST.md)',len(data['buildings']),len(sites),sum(s['edge']<0 for s in sites),count,f'[检查](../../Assets/_Toto/Reference/{key}/CAMPUS_VERIFICATION.md)'))
        for mode in ['outdoor','entry','indoor']:
            path=QA/(campus+'_'+mode+'.csv')
            with path.open() as f:xs=sorted(float(r['ms']) for r in csv.DictReader(f))
            metrics.append((title,{'outdoor':'室外出生点','entry':'开门走入门厅','indoor':'首个开放区门厅'}[mode],len(xs),round(1000/statistics.mean(xs),1),round(xs[int(len(xs)*.95)],2),round(xs[int(len(xs)*.99)],2),round(xs[-1],2)))
    print('Grades',levels,'sites',len(all_sites),'floors',sum(s['floors'] for s in all_sites))
    editor_note='本页统计 Windows 独立版。编辑器许可限制及第二轮 MSI 验证见[合并版测试记录](../Merged/README.md)。'
    n=sum(s['floors'] for s in all_sites)
    total=sum(len(s['doors']) for s in all_sites)
    summary=['# Toto 快跑 V2.4.1 · 校园内外','',f'七张地图开放 {len(all_sites)} 处游戏建筑或独立展馆，合计 {n} 个分层打卡点、{total} 组活动门。原地图 206 个轮廓中有 {levels["L1"]} 个仍为 L1。开放区域是原创游戏设计，均未核实真实逐层布局。','', '选择校园漫步后按 I 查看开放建筑，选择“到门外”，按 E 开门。WASD 移动，C 在第一和第三人称间切换，P 拍照。靠近门厅或二楼打卡点按 F，可从弹窗进入幻想擂台。去羽球馆球网前按 F 开始比赛。两项活动退出后返回校园。']+grid('校区|原有轮廓|开放区|其中独立创作馆|分层打卡|逐楼记录',overview)+['[浏览 84 处实机截图](TOUR.html) · [影像来源及授权登记](../../Assets/_Toto/Reference/CAMPUS_MEDIA_REFERENCE.md) · [白云馆逐层证据](BY_LIBRARY.md) · [制作与复测](PIPELINE.md) · [性能记录](PERFORMANCE.md)','', '## 检查范围','',editor_note,'','**最终 Windows 独立版走查**','',checks.strip().splitlines()[-1],'','[逐项记录](QA/checks.txt) · [源模型对照](QA/geometry.txt) · [导览](QA/BY_BLDG_LIBRARY_map.png) · [图书馆入口](QA/BY_BLDG_LIBRARY_door.png) · [阅览区](QA/BY_BLDG_LIBRARY_reading.png) · [课堂](QA/BY_BLDG_TEACHING_D_room.png) · [球馆](QA/BY_BLDG_GYM_court.png) · [海珠陶艺展廊](QA/HZ_BUILDING_CERAMICS_gallery.png) · [普宁分区](QA/PuningZones.png) · [室内路线](QA/PuningRoute.png) · [餐厅](QA/PuningDining.png) · [礼堂](QA/PuningAuditorium.png)','', '测试使用独立存档。Windows 检查每个开放区与相邻道路的往返，按选定路线穿过房门，双层场地测试上下楼，门厅环绕 12 个方向进行视线检测，另测贴门时让出视野和离开后的角色显示。七张地图分别测试导览翻页、房间指引、楼上地图与拍照模式、洪拳与羽毛球的入口、活动场景加载和原位返回。未对所有角落、跳跃角度或所有硬件作无穿模保证。']
    if (QA/'Sim84.txt').is_file():
        summary+=['', '## 存档和跑酷模拟', '', '[独立 C# 模拟结果](QA/Sim84.txt) 中的分层打卡测试读取七个校区的游戏 JSON，使用临时存档，逐点模拟首次及重复打卡、写入 Boss 胜利和最高分、重新读盘。另验已有室外打卡、跑酷记录、羽球和第 6 版存档字段。模拟直接调用存档逻辑，未逐场操作战斗。']
    from tour import render
    render(DOC)
    save(DOC/'README.md',summary)
    times=[float(t) for t in re.findall(r'ready ms=([\d.]+).*?warm=False',checks)]
    save(DOC/'PERFORMANCE.md',['# Windows 实测','',checks.splitlines()[0],'','在隐藏的 Windows x64 独立版中，使用相机渲染 1920 × 1080 目标并同步读回一个像素，关闭垂直同步。每校室外出生点和首个开放区门厅各预热 25 帧，随后旋转观察。另在首个开放区提前加载后，从门外 4.94 米处开始连续 220 帧模拟步行、开门、入厅，移动按每帧 1/60 秒更新。按总帧数除以总耗时计算吞吐。此数据包括脚本及渲染，不含桌面呈现、校区切换和截图编码，不能保证所有机器和完整跑图均达到 60 FPS。']+grid('校区|场景|帧数|平均 FPS|P95 ms|P99 ms|最大 ms',metrics)+[f'另有 {len(times)} 次未驻留建筑的异步准备记录。从走到门外到确认资源就绪的额外等待中位数 {statistics.median(times):.1f} ms，最长 {max(times):.1f} ms。该值包括等候资源与轮询，不能当作单帧卡顿。未清操作系统磁盘缓存。','', '原始帧时间见 QA 下的 21 个 CSV。入场位置、热加载标志、驻留数和成败见 [日志](QA/checks.txt)。'])
if __name__=='__main__':main()

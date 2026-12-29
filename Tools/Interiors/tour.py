"""Generate a local player screenshot index from the freshly collected QA pass."""
from html import escape
import json
from references import ROOT, maps

STYLE="""*{box-sizing:border-box}html{scroll-padding-top:10rem}
body{margin:0;background:#f6f4ec;color:#112f31;font:16px/1.6 'Microsoft YaHei',sans-serif}
header{color:#f9faf3;background:#103e3d;padding:2.6rem 0 2rem}
.wrap{width:min(1330px,93%);margin:auto}h1,h2,h3,p{margin:0}h1{font-size:clamp(30px,4vw,58px);line-height:1.35;letter-spacing:.02em;margin:8px 0}
header strong{color:#fcd06b;font:700 14px Consolas,monospace;letter-spacing:.16em}header p{color:#dcece3}
nav{position:sticky;top:0;background:#fffcf6f7;z-index:2;border-bottom:1px solid #d6ddd6}
nav .wrap,aside,.links{display:flex;flex-wrap:wrap;align-items:center;gap:8px;padding:.75rem 0}
nav a,button,input,select,.links a{font:inherit;border:1px solid #cbd7ce;border-radius:7px;background:white;color:#13544e;padding:.32rem .7rem;text-decoration:none}
nav a:hover,button:hover,.links a:hover{background:#165951;color:white}
input{min-width:145px;width:15em;max-width:100%}button,select{cursor:pointer}a{color:#116b63;text-underline-offset:.18em}
aside span{margin-left:auto}section{padding:1.6rem 0;border-top:2px solid #b2c0b6}
h2{font-size:clamp(20px,2.4vw,30px);line-height:1.4}em{font-style:normal;font-weight:600;color:#945324;font-size:15px}
h3{font-size:19px;line-height:1.4;margin:0 0 .6rem}p,small{font-size:14px;color:#45645d}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(100%,345px),1fr));gap:18px}
article{border:1px solid #d6ddd6;border-radius:12px;overflow:hidden;background:#fff;display:flex;flex-direction:column}
[hidden]{display:none!important}img{display:block;width:100%;height:auto;aspect-ratio:16/9;background:#e2e7e2}
article div{padding:15px 16px 12px}article span{padding:0 14px 15px;display:flex;flex-wrap:wrap;gap:4px 14px;font-size:14px;margin-top:auto}
article small{display:block;margin-top:.45rem;font-size:12px}article b{margin-right:8px;color:#157269}
footer{padding:1rem 0 3rem}footer a{margin-right:1.4em}aside{padding:1.4rem 0}
@media(max-width:850px){nav .wrap{overflow:auto;flex-wrap:nowrap;white-space:nowrap}aside{gap:.5rem}nav a{font-size:14px}}
@media print{nav,aside{display:none}article{break-inside:avoid}.grid{grid-template-columns:1fr 1fr}}"""
SCRIPT="""const q=document.querySelector('input'), kind=document.querySelector('select');
function filter(){
  const term=q.value.trim().toLowerCase(); let count=0;
  for(const s of document.querySelectorAll('section')){
    let n=0;
    for(const a of s.querySelectorAll('article')){
      a.hidden=(kind.value&&a.dataset.type!=kind.value)||!(s.dataset.school+' '+a.textContent+' '+a.id).toLowerCase().includes(term);
      if(!a.hidden)n++;
    }
    count+=n; s.hidden=n===0;
    s.querySelector('em').textContent=n+' 处开放区';
    const nav=document.querySelector('nav a[href="#'+s.id+'"]');nav.hidden=s.hidden;
  }
  document.querySelector('output').textContent=count?('共 '+count+' 处'):'没有匹配的开放区，请清除筛选';
}
q.oninput=kind.onchange=filter;
document.querySelector('button').onclick=()=>{q.value=kind.value='';filter();q.focus()};filter();"""
def render(doc):
    short=['仲恺白云','仲恺海珠','揭东一中','警院嘉禾','警院滨江','揭阳真理','普宁潮实']
    classes=dict(library='图书馆',lounge='公寓公共区',school='教学',club='公共活动',gym='体育',dining='餐饮',gallery='展览',promenade='展览',foodhall='餐饮',theatre='礼堂')
    labels=dict(reading='阅览区',room='一楼房间',gallery='前厅',rear='后厅',stage='舞台',court='羽球场',door='入口',lobby='门厅',map='室内导览',upper='二层',photo='拍照模式')
    extras={'BY_BLDG_LIBRARY':[('BaiyunAtrium','中庭')],'PNCS_BUILDING_TBD_03':[('PuningZones','馆内分区'),('PuningRoute','室内路线'),('PuningDining','餐厅'),('PuningAuditorium','礼堂')]}
    qa=doc/'QA'
    captures={p.stem for p in qa.glob('*.png')}
    used=set()
    def shot(stem,label):
        assert stem in captures,stem
        used.add(stem)
        return f'<a href="QA/{stem}.png">{label}</a>'
    nav=[];content=[];total=0;floors=0;rooms=0
    for i,(key,d) in enumerate(maps()):
        campus=d['campusId']
        school=escape(d['name'])
        reg=ROOT/'Assets/_Toto/Reference'/key
        plans=json.loads((ROOT/'Assets/_Toto/Resources/Interiors'/(campus+'.json')).read_text('utf8'))['sites']
        records={r['id']:r for r in json.loads((reg/'media.json').read_text('utf8'))['buildings']}
        nav.append(f'<a href="#{key}">{short[i]}</a>')
        content.append(f'<section id="{key}" data-school="{short[i]} {school}"><h2>{school}　<em>{len(plans)} 处开放区</em></h2><div class="links">')
        for report,name in [('BUILDING_LIST','全楼清单'),('INTERIOR_LAYOUT','室内布局'),('MEDIA_REFERENCE','影像出处'),('VERIFICATION','核实记录'),('ASSET_LICENSES','素材授权'),('RECONSTRUCTION_REPORT','重建记录')]:
            content.append(f'<a href="../../Assets/_Toto/Reference/{key}/CAMPUS_{report}.md">{name}</a>')
        for suffix,name in [('CheckIn','打卡'),('Arena','洪拳擂台'),('Match','羽球活动')]:
            content.append(shot(campus+'_'+suffix,name))
        content.append('</div><div class="grid">')
        for p in plans:
            ident=p['id'];title=escape(p['title'])
            total+=1;floors+=p['floors'];rooms+=len(p['rooms'])
            r=records[ident]
            pics=[(ident+'_'+tag,text) for tag,text in labels.items() if ident+'_'+tag in captures]
            pics+=extras.get(ident,[])
            first=pics[0][0]
            content.append(f'<article id="{ident}" data-type="{classes[p["kind"]]}"><a href="QA/{first}.png"><img loading="lazy" width="1920" height="1080" src="QA/{first}.png" alt="{short[i]} {title} · {pics[0][1]}"></a><div><h3>{title}</h3>')
            for z in range(1,p['floors']+1):
                desc=' · '.join(escape(b['label']) for b in p['rooms'] if b['floor']==z)
                content.append(f'<p><b>{z}F</b>{desc}</p>')
            content.append(f'<small>{escape(r["unverified"])}</small></div><span>')
            content.extend(shot(*pic) for pic in pics)
            content.append('</span></article>')
        content.append('</div></section>')
    assert captures==used,captures-used
    opts=''.join(f'<option>{opt}</option>' for opt in dict.fromkeys(classes.values()))
    html=f"""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Toto 快跑 · 校园漫步实机图册</title>
<style>{STYLE}</style><header><div class="wrap"><strong>TOTO RUN　/　V2.4.1　　WINDOWS　1920 × 1080</strong>
<h1>校园漫步实机图册</h1><p>七张地图 · {total} 处开放区 · {floors} 个分层打卡点 · {rooms} 个房间或功能分区 · {len(used)} 张实机截图</p>
<p>点击图片查看原图。室内为游戏创作。白云图书馆仅开放两层，警院两校区只开放虚构场馆。请勿用于现实导航。</p></div></header>
<nav><div class="wrap">{''.join(nav)}</div></nav><main class="wrap"><aside><input type="search" aria-label="搜索" placeholder="输入校名、建筑或房间"><select aria-label="场馆用途"><option value="">全部用途</option>{opts}</select><button>清除筛选</button><output aria-live="polite"></output><span><a href="BY_LIBRARY.md">白云馆逐层证据</a>　<a href="PERFORMANCE.md">性能记录</a></span></aside>
{''.join(content)}<footer><a href="#top">回到顶部</a><a href="../PLAY.txt">操作说明</a><a href="QA/checks.txt">实测日志</a><a href="README.md">交付说明</a></footer></main><script>{SCRIPT}</script></html>"""
    (doc/'TOUR.html').write_text(html,encoding='utf8')
    print('Gallery',total,'sites',len(used),'captures')
if __name__=='__main__':render(ROOT/'docs/V23')

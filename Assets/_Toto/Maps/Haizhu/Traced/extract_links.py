import re, sys
p = sys.argv[1]
t = open(p, encoding='utf-8', errors='replace').read()
t = re.sub(r'<script[\s\S]*?</script>', '', t)
m = re.search(r'v_news_content[\s\S]*?(?=<div id="div_vote|$)', t)
seg = m.group(0)[:20000] if m else t
for s in re.findall(r'(?:src|href)="([^"]+\.(?:jpg|jpeg|png|gif|JPG|PNG|pdf))"', t):
    print('IMG', s)
txt = re.sub(r'<[^>]+>', ' ', seg)
txt = re.sub(r'&nbsp;', ' ', txt)
txt = re.sub(r'\s+', ' ', txt)
print('TEXT', txt[:4000])

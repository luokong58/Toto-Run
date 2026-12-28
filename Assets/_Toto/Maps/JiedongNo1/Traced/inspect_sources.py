import json, math
from pathlib import Path
from PIL import Image, ImageDraw

src = Path('Assets/_Toto/Maps/JiedongNo1/Source')
traced = Path('Assets/_Toto/Maps/JiedongNo1/Traced')
meta = json.loads((src / 'esri_aerial_meta.json').read_text(encoding='utf8'))
osm = json.loads((src / 'osm_jiedong_no1.json').read_text(encoding='utf8'))

LAT0 = 23.584018
LON0 = 116.429307
KZ = 111195.1
KX = 111195.1 * math.cos(math.radians(LAT0))

z = meta['zoom']
n = 2 ** z
half = meta['grid'] // 2
x0_tile = meta['cx'] - half
y0_tile = meta['cy'] - half

def latlon_to_px(lat, lon):
    xt = (lon + 180.0) / 360.0 * n
    lat_r = math.radians(lat)
    yt = (1.0 - math.log(math.tan(lat_r) + 1.0 / math.cos(lat_r)) / math.pi) / 2.0 * n
    return (xt - x0_tile) * 256.0, (yt - y0_tile) * 256.0

def latlon_to_xz(lat, lon):
    return (lon - LON0) * KX, (lat - LAT0) * KZ

def xz_to_px(x, z):
    return latlon_to_px(LAT0 + z / KZ, LON0 + x / KX)

nodes = {e['id']: (e['lat'], e['lon']) for e in osm['elements'] if e['type'] == 'node'}
ways = [e for e in osm['elements'] if e['type'] == 'way']

img = Image.open(src / 'esri_aerial_z18.jpg').convert('RGBA')
overlay = Image.new('RGBA', img.size, (0, 0, 0, 0))
draw = ImageDraw.Draw(overlay)

for gx in range(-250, 275, 25):
    p1 = xz_to_px(gx, -250)
    p2 = xz_to_px(gx, 275)
    col = (255, 255, 0, 120) if gx % 50 == 0 else (255, 255, 255, 45)
    draw.line([p1, p2], fill=col, width=1)
    if gx % 50 == 0:
        px, _ = xz_to_px(gx, 240)
        draw.text((px + 2, 14), f'x={gx}', fill=(255, 255, 0, 240))
for gz in range(-225, 275, 25):
    p1 = xz_to_px(-250, gz)
    p2 = xz_to_px(275, gz)
    col = (255, 255, 0, 120) if gz % 50 == 0 else (255, 255, 255, 45)
    draw.line([p1, p2], fill=col, width=1)
    if gz % 50 == 0:
        _, py = xz_to_px(-200, gz)
        draw.text((8, py + 2), f'z={gz}', fill=(255, 255, 0, 240))

# Also draw a secondary rotated local campus frame? First inspect raw OSM ways!
for w in ways:
    tags = w.get('tags', {})
    pts_ll = [nodes[nid] for nid in w.get('nodes', []) if nid in nodes]
    if len(pts_ll) < 2:
        continue
    pts_px = [latlon_to_px(la, lo) for la, lo in pts_ll]
    pts_xz = [latlon_to_xz(la, lo) for la, lo in pts_ll]
    xs = [p[0] for p in pts_xz]
    zs = [p[1] for p in pts_xz]
    name = tags.get('name', '')
    wid = w['id']
    if wid == 1313402976:
        draw.polygon(pts_px, outline=(255, 40, 40, 255), width=3)
        print(f'BOUNDARY way {wid}: {len(pts_xz)} pts, x[{min(xs):.1f},{max(xs):.1f}], z[{min(zs):.1f},{max(zs):.1f}]')
        for idx, (x, z) in enumerate(pts_xz[:-1]):
            print(f'   v{idx}: ({x:.2f}, {z:.2f})')
    elif tags.get('building'):
        draw.polygon(pts_px, fill=(0, 200, 255, 70), outline=(0, 240, 255, 255), width=2)
        cx_p = sum(p[0] for p in pts_px) / len(pts_px)
        cy_p = sum(p[1] for p in pts_px) / len(pts_px)
        draw.text((cx_p - 26, cy_p - 6), f'{wid}', fill=(255, 255, 255, 255))
        print(f'BUILDING way {wid} name={name!r} tags={tags} n={len(pts_xz)} x[{min(xs):.1f},{max(xs):.1f}] z[{min(zs):.1f},{max(zs):.1f}]')
        if len(pts_xz) <= 12:
            print('   pts:', [(round(x, 1), round(z, 1)) for x, z in pts_xz[:-1]])
    elif tags.get('highway'):
        draw.line(pts_px, fill=(255, 160, 40, 220), width=2)
        if max(xs) > -260 and min(xs) < 260 and max(zs) > -240 and min(zs) < 280:
            hw = tags.get('highway')
            print(f'ROAD way {wid} name={name!r} hw={hw} n={len(pts_xz)} x[{min(xs):.1f},{max(xs):.1f}] z[{min(zs):.1f},{max(zs):.1f}]')
    elif tags.get('leisure') or tags.get('sport') or tags.get('amenity'):
        if max(xs) > -240 and min(xs) < 240 and max(zs) > -220 and min(zs) < 260:
            draw.polygon(pts_px, outline=(80, 255, 120, 220), width=2)
            print(f'AREA way {wid} name={name!r} tags={tags} x[{min(xs):.1f},{max(xs):.1f}] z[{min(zs):.1f},{max(zs):.1f}]')

# Also print nodes with names inside campus bbox
for e in osm['elements']:
    if e['type'] == 'node' and 'tags' in e:
        x, z = latlon_to_xz(e['lat'], e['lon'])
        if -240 <= x <= 240 and -220 <= z <= 270:
            print(f'NODE {e["id"]} ({x:.1f},{z:.1f}) tags={e["tags"]}')

out = Image.alpha_composite(img, overlay).convert('RGB')
out.save(traced / 'diagnostic_osm_grid_on_aerial.png')
print('Saved diagnostic_osm_grid_on_aerial.png')

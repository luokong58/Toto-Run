from pathlib import Path
import json, collections
d = json.load(open(str(Path(__file__).resolve().parents[1] / 'Source/osm_overpass_campus.json'), encoding='utf-8'))
els = d['elements']
print('n', len(els), d.get('osm3s', {}).get('timestamp_osm_base'))
c = collections.Counter()
for e in els:
    t = e.get('tags', {})
    k = next((k for k in ('amenity','building','highway','leisure','landuse','natural','waterway','barrier','entrance') if k in t), 'other')
    c[(e['type'], k)] += 1
print(c)
for e in els:
    t = e.get('tags', {})
    if t.get('amenity') in ('university','college') or 'name' in t:
        b = e.get('bounds')
        print(e['type'], e['id'], {k: v for k, v in t.items() if k in ('name','amenity','building','highway','leisure','building:levels','height','barrier','entrance','name:en')}, b if b else (e.get('lat'), e.get('lon')))

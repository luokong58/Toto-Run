"""Project OSM Overpass result to local meters and print a compact summary.
Local frame: +X east, +Z north, equirectangular around (LAT0, LON0)."""
from pathlib import Path
import json, math, sys
SRC = str(Path(__file__).resolve().parents[1] / 'Source/osm_overpass_campus.json')
LAT0 = 23.108704   # centre of union bbox of OSM campus ways 514923172 + 601088024
LON0 = 113.276283
R = 6371008.8
KX = math.radians(1) * R * math.cos(math.radians(LAT0))
KZ = math.radians(1) * R

def proj(lat, lon):
    return ((lon - LON0) * KX, (lat - LAT0) * KZ)

def load():
    d = json.load(open(SRC, encoding='utf-8'))
    out = []
    seen = set()
    for e in d['elements']:
        key = (e['type'], e['id'])
        if key in seen:
            continue
        seen.add(key)
        if e['type'] == 'way' and 'geometry' in e:
            e['xy'] = [proj(p['lat'], p['lon']) for p in e['geometry']]
        elif e['type'] == 'node':
            e['xy'] = [proj(e['lat'], e['lon'])]
        elif e['type'] == 'relation':
            e['xy'] = []
            for m in e.get('members', []):
                if m.get('role') == 'outer' and 'geometry' in m:
                    e['xy'] += [proj(p['lat'], p['lon']) for p in m['geometry']]
        out.append(e)
    return out

if __name__ == '__main__':
    print('KX m/deg lon', KX, 'KZ m/deg lat', KZ)
    for e in load():
        t = e.get('tags', {})
        xy = e.get('xy', [])
        if not xy:
            continue
        xs = [p[0] for p in xy]; zs = [p[1] for p in xy]
        keys = {k: v for k, v in t.items() if k in ('name', 'amenity', 'building', 'highway', 'leisure', 'landuse', 'natural', 'barrier', 'entrance', 'building:levels', 'height', 'sport', 'service', 'access', 'waterway', 'surface', 'water')}
        print(e['type'][0], e['id'], keys, 'n=%d x[%.0f,%.0f] z[%.0f,%.0f]' % (len(xy), min(xs), max(xs), min(zs), max(zs)))

"""Write houses.json, cars.json and PROVENANCE.json for the Tripo families from tools/tripo/plan.json and the
Blender report (tools/tripo/process.py writes it).

    python3 tools/tripo/facts.py <work>/report.json
"""
import json
import pathlib
import sys

REPO = pathlib.Path(__file__).resolve().parents[2]
report = json.loads(pathlib.Path(sys.argv[1]).read_text())
plan = json.loads((REPO / 'tools/tripo/plan.json').read_text())
made = json.loads((REPO / 'tools/tripo/made.json').read_text())
v1 = json.loads((REPO / 'assets/game/houses/v1/houses.json').read_text())
judged = json.loads((REPO / 'tools/tripo/judged.json').read_text())

houses = []
for name, spec in plan['houses'].items():
    r = report[name]
    houses.append({'name': 'tripo-' + name, 'size': 'compact' if spec['width'] < 17 else 'standard', 'roof': made[name]['roof'],
                   'storeys': made[name]['storeys'], 'turnChecked': True, 'off': judged['houses']['tripo-' + name]['off'], 'lod0': r['lod0'], 'lod1': r['lod1'],
                   'width': r['width'], 'depth': r['depth'], 'height': r['height'], 'palms': []})
out = REPO / 'assets/game/houses/tripo-v1'
out.mkdir(parents=True, exist_ok=True)
(out / 'houses.json').write_text(json.dumps({
    'schema': 2,
    'axes': v1['axes'],
    'note': 'SD-172 Tripo houses. Their colours are in their own textures, so the palettes and roof tints (copied from v1 '
            'so this source can stand alone) change nothing on them. turnChecked: tools/tripo turned each one to the '
            'garage-at-+X, street-at--Z rule and checked it in pictures, as the model has no named garage door.',
    'sizes': v1['sizes'], 'palettes': v1['palettes'], 'roofTints': v1['roofTints'], 'variants': houses}, indent=1) + '\n')

cars = []
for name, spec in plan['cars'].items():
    r = report[name]
    cars.append({'name': 'tripo-' + name, 'kind': made[name]['kind'], 'lod0': r['lod0'], 'lod1': r['lod1'],
                 'width': r['width'], 'length': r['depth'], 'height': r['height'], 'off': judged['cars']['tripo-' + name]['off']})
cout = REPO / 'assets/game/cars/tripo-v1'
cout.mkdir(parents=True, exist_ok=True)
(cout / 'cars.json').write_text(json.dumps({
    'schema': 1, 'axes': 'Unity after glTFast: +Z forward (the nose), +Y up; origin at the footprint centre on the ground',
    'cars': cars}, indent=1) + '\n')

for folder, keys in ((out, [k for k in made if k.startswith('h')]), (cout, [k for k in made if k.startswith('c')])):
    (folder / 'PROVENANCE.json').write_text(json.dumps({
        'source': 'Tripo Studio (tripo3d.ai), Paul\'s own account, through the Tripo MCP connector',
        'made': '2026-12-28', 'by': 'Claude, for SD-172',
        'owner': 'Paul, December 28, 2026: "Houses and cars in tripio"; December 27: "im not selling this so they are ok in the repo"',
        'pipeline': 'text to model (HD v3.5, PBR, 2K, de-lit), exported GLB, fetched by .github/workflows/tripo-relay.yml, '
                    'turned, trimmed, sized and given a far level by tools/tripo/process.py in Blender 4.3, written by tools/tripo/export.py',
        'models': {('tripo-' + k): made[k] for k in keys}}, indent=1) + '\n')
print('wrote', len(houses), 'houses and', len(cars), 'cars')

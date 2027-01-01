"""Local, optional CC0 intake for the six-lot street. No keys, accounts or uploads.
Powered by Poly Haven. Only geometry, UVs and material maps enter the converter.
"""
import hashlib
import json
import pathlib
import subprocess
import sys
import urllib.request

SOURCES = {
    'shrub_02': 'Alpha',
    'periwinkle_plant': 'opacity',
    'island_tree_01': 'leaves_alpha',
}


def fetch(url, dest, expected='', size=0):
    if dest.exists():
        data = dest.read_bytes()
    else:
        req = urllib.request.Request(url, headers={'User-Agent': 'SpaceDragonLocal/1.0 private offline preview'})
        with urllib.request.urlopen(req, timeout=45) as response:
            data = response.read(64 << 20)
    if size and (len(data) != size or hashlib.md5(data).hexdigest() != expected):
        raise ValueError(f'Inconsistent source for {dest.name}')
    if not dest.exists():
        dest.write_bytes(data)
    return data


def download(target):
    target.mkdir(exist_ok=True, parents=True)
    for asset, alpha in SOURCES.items():
        manifest = json.loads(fetch('https://api.polyhaven.com/files/' + asset, target / (asset + '.json')))
        gltf = manifest['gltf']['1k']['gltf']
        files = [gltf, manifest[alpha]['1k']['png']]
        files.extend(source for name, source in gltf['include'].items() if name.endswith('.bin') or '_diff_' in name)
        for item in files:
            url = item['url']
            if not url.startswith('https://dl.polyhaven.org/file/ph-assets/Models/'):
                raise ValueError('Expected an official model file')
            path = target / url.split('/')[-1]
            if path.suffix not in {'.gltf', '.bin', '.jpg', '.png'}:
                raise ValueError('Unexpected asset type')
            fetch(url, path, item['md5'], item['size'])
        stem = asset + ('_leaves' if asset.startswith('island') else '')
        out = target / (stem + '.png')
        if not out.exists():
            subprocess.run(['ffmpeg', '-v', 'error', '-n', '-nostdin',
                            '-i', str(target / (stem + '_diff_1k.jpg')),
                            '-i', str(target / files[1]['url'].split('/')[-1]),
                            '-filter_complex', '[0:v]format=rgb24[d];[1:v]format=gray[a];[d][a]alphamerge,format=rgba',
                            '-frames:v', '1', str(out)], check=True)
        print(asset, out.stat().st_size, flush=True)


if __name__ == '__main__':
    download(pathlib.Path(sys.argv[1]))

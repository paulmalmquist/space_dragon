"""Project DEW turf into the existing Chapter One ground pages. Local bake only."""
from io import BytesIO
from pathlib import Path
import hashlib
import struct
import sys
import numpy as np
from PIL import Image, ImageFilter
from flight_homes import DATA, groups


def maps(path):
    print('Turf', hashlib.sha256(path.read_bytes()).hexdigest())
    with path.open('rb') as f:
        assert struct.unpack('<4sf', f.read(8)) == (b'SDT1', 12.)
        result = []
        for size in (3072, 1536):
            image = Image.open(BytesIO(f.read(struct.unpack('<I', f.read(4))[0])))
            assert image.size == (size, size)
            result.append(image.convert('RGB'))
        assert not f.read(1)
    return result


def bake(src, out):
    assert out.resolve() != DATA.resolve()
    out.mkdir(exist_ok=True, parents=True)
    turf, normal = maps(src)
    for name in ['yard_ground', 'town_near']:
        yard = name == 'yard_ground'
        original = Image.open(DATA/(name+'_c.jpg')).convert('RGB')
        size = 2048
        rgb = np.asarray(original.resize((size,size), Image.Resampling.BICUBIC), dtype=np.float32)
        r,g,b = rgb.transpose(2,0,1)
        # Isolate grass by chroma. Keep the existing paving, roads, paths,
        # planting beds and baked lighting UVs. Soften at the atlas seams.
        mask = np.clip((g-b-15)/19,0,1) * np.clip((g-r+(12 if yard else -1))/12,0,1)
        mask *= np.clip((g-36)/28,0,1)
        m = Image.fromarray(np.rint(mask*255).astype('uint8'))
        edge = m.filter(ImageFilter.MinFilter(9 if yard else 3))
        edge = np.maximum(mask-np.asarray(edge.filter(ImageFilter.GaussianBlur(2 if yard else .65)))/255,0)
        # Twelve metres per repeat. The yard atlas has approximately 126
        # texels per metre. Downsample distant turf before tiling to avoid aliasing.
        tile = round(size*12/(16.25 if yard else 860))
        color = np.asarray(turf.resize((tile,tile),Image.Resampling.LANCZOS), dtype=np.float32)
        relief = np.asarray(normal.resize((tile,tile)), dtype=np.float32)/127.5-1
        color *= (1 + .18*relief[:,:,0] - .12*relief[:,:,1])[:,:,None]
        repeat = (size+tile-1)//tile
        grass = np.tile(color, (repeat,repeat,1))[:size,:size]
        # Retain site-specific shade. Seat the grass just below the paving
        # with a narrow darker verge, without moving the path or its lights.
        grass *= (np.clip(g/92,.65,1.25)**.48)[:,:,None]
        weight = mask[:,:,None]*(.85 if yard else .56)
        output = (rgb*(1-weight) + grass*weight)*(1-(.29 if yard else .17)*edge[:,:,None])
        print(name, 'coverage', mask.mean(), 'tile', tile)
        Image.fromarray(output.clip(0,255).astype('uint8')).save(out/(name+'_c.jpg'),quality=95,subsampling=0)


if __name__ == '__main__':
    bake(*map(Path,sys.argv[1:]))

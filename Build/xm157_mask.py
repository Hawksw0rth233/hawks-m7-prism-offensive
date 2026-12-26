from pathlib import Path
from zipfile import ZipFile
from PIL import Image
import numpy as np
import sys

# Bake the bronze atlas once. R selects primary paint, G is print, B carries shading.
with ZipFile(sys.argv[1]) as archive:
    source = Image.open(archive.open("XM157/PBR/XM157_BaseColor.png")).convert("RGB")
assert source.size == (4096,4096)
data = np.empty((4096,4096,3), np.uint8)
for y in range(0,4096,128):
    r,g,b = np.array(source.crop((0,y,4096,y+128)),dtype=np.int16).transpose(2,0,1)
    primary = np.clip((r-b-26)/10,0,1)
    ink = np.clip((b-96)/65,0,1) * np.clip((24-abs(r-b))/14,0,1)
    # Black markings on the two warning plates.
    x = np.arange(4096)[None,:] * 700/4096
    v = np.arange(y,y+128)[:,None] * 700/4096
    plates = ((x>469)&(x<565)&(v>294)&(v<319)) | ((x>585)&(x<682)&(v>321)&(v<362))
    ink = np.maximum(ink, plates*np.clip((96-g)/48,0,1))
    data[y:y+128] = np.stack((primary*255, ink*255, g),axis=-1)
Image.fromarray(data).save(Path(__file__).resolve().parents[1]/"Unity/Assets/Prism/Xm157Mask.png")

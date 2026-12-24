"""Create the original Level 2 shutdown pickup icon (32 px)."""
from pathlib import Path
import re
import struct
import uuid
import zlib

root = Path(__file__).resolve().parents[1]
path = root / 'Assets/Art/Level2/Generated/ShutdownCell.png'
colors = {
    'edge': (29, 36, 49, 255), 'shell': (67, 87, 103, 255),
    'light': (143, 173, 181, 255), 'core': (51, 226, 203, 255),
    'glow': (186, 255, 224, 255), 'dark': (35, 55, 68, 255),
}
rows = []
for y in range(32):
    row = bytearray([0])
    for x in range(32):
        dx, dy = abs(x - 15.5), abs(y - 15.5)
        octagon = max(dx, dy) + min(dx, dy) * .42
        radius = (dx * dx + dy * dy) ** .5
        color = (0, 0, 0, 0)
        if octagon < 13: color = colors['edge']
        if octagon < 11: color = colors['shell']
        if 9 < octagon < 11 and y < 16: color = colors['light']
        if radius < 7: color = colors['dark']
        if radius < 5: color = colors['core']
        if radius < 2.5: color = colors['glow']
        if 5 <= dx <= 9 and dy < 1: color = colors['core']
        row.extend(color)
    rows.append(row)

def chunk(kind, data):
    return struct.pack('!I', len(data)) + kind + data + struct.pack('!I', zlib.crc32(kind + data) & 0xffffffff)

path.write_bytes(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('!2I5B', 32, 32, 8, 6, 0, 0, 0))
                 + chunk(b'IDAT', zlib.compress(b''.join(rows))) + chunk(b'IEND', b''))
meta = Path(str(path) + '.meta')
if not meta.exists():
    template = (root / 'Assets/Art/Level2/Generated/FastRunner.png.meta').read_text(encoding='utf-8-sig')
    template = re.sub(r'(?m)^guid: [0-9a-f]+', 'guid: ' + uuid.uuid5(uuid.NAMESPACE_URL, 'level2/ShutdownCell').hex, template, count=1)
    template = re.sub(r'(?m)^(\s*spriteID:) [0-9a-f]+', r'\g<1> ' + uuid.uuid5(uuid.NAMESPACE_URL, 'level2/ShutdownCell/sprite').hex, template)
    meta.write_text(template, encoding='utf-8')

for asset in ('Assets/Scripts/Level/ShutdownPickup.cs',
              'Assets/Scripts/Player/ShutdownTargeting.cs',
              'Assets/Scripts/Level/Editor/Level2ShutdownSetup.cs'):
    meta = Path(str(root / asset) + '.meta')
    if meta.exists():
        continue
    template = (root / 'Assets/Scripts/Level4/Editor/Level4SetupWizard.cs.meta').read_text(encoding='utf-8-sig')
    template = re.sub(r'(?m)^guid: [0-9a-f]+', 'guid: ' + uuid.uuid5(uuid.NAMESPACE_URL, asset).hex, template, count=1)
    meta.write_text(template, encoding='utf-8')

"""Generate the original Level 2 pixel sprites using only the Python standard library."""
from pathlib import Path
import struct
import zlib

ROOT = Path(__file__).resolve().parents[1]


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.p = [[(0, 0, 0, 0) for _ in range(w)] for _ in range(h)]

    def rect(self, x1, y1, x2, y2, color):
        rgb = tuple(bytes.fromhex(color.lstrip('#'))) + (255,)
        for y in range(max(0, y1), min(self.h, y2 + 1)):
            for x in range(max(0, x1), min(self.w, x2 + 1)):
                self.p[y][x] = rgb

    def poly(self, points, color):
        rgb = tuple(bytes.fromhex(color.lstrip('#'))) + (255,)
        for y in range(self.h):
            for x in range(self.w):
                inside = False
                j = len(points) - 1
                for i, (xi, yi) in enumerate(points):
                    xj, yj = points[j]
                    if (yi > y + .5) != (yj > y + .5) and x + .5 < (xj-xi)*(y+.5-yi)/(yj-yi)+xi:
                        inside = not inside
                    j = i
                if inside:
                    self.p[y][x] = rgb

    def save(self, path):
        def chunk(kind, data):
            return struct.pack('!I', len(data)) + kind + data + struct.pack('!I', zlib.crc32(kind + data) & 0xffffffff)
        raw = b''.join(b'\0' + bytes(v for pixel in row for v in pixel) for row in self.p)
        png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('!2I5B', self.w, self.h, 8, 6, 0, 0, 0))
        png += chunk(b'IDAT', zlib.compress(raw)) + chunk(b'IEND', b'')
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(png)


art = ROOT / 'Assets/Art/Level2/Generated'
ink, dark, metal, light, orange, glow = '202532', '424958', '687787', 'a8b8bf', 'f07835', 'ffcf64'
c = Canvas(32, 32)
# Narrow body and swept side pods distinguish the runner at a glance.
c.poly([(16,2),(22,8),(24,19),(21,27),(16,30),(11,27),(8,19),(10,8)], ink)
c.poly([(16,4),(20,9),(21,20),(18,27),(14,27),(11,20),(12,9)], metal)
c.poly([(16,5),(19,10),(19,16),(13,16),(13,10)], orange)
c.rect(14,10,17,12,glow)
c.poly([(9,8),(5,11),(3,22),(5,27),(9,26),(11,15)], ink)
c.poly([(8,10),(6,13),(5,22),(6,24),(8,23),(9,15)], orange)
c.poly([(23,8),(27,11),(29,22),(27,27),(23,26),(21,15)], ink)
c.poly([(24,10),(26,13),(27,22),(26,24),(24,23),(23,15)], orange)
c.rect(13,19,18,20,dark); c.rect(14,22,17,23,light)
c.save(art / 'FastRunner.png')

c = Canvas(32, 32)
c.rect(2,2,29,5,ink); c.rect(2,5,3,28,ink); c.rect(28,5,29,28,ink)
c.rect(4,3,27,4,metal); c.rect(3,6,4,27,metal); c.rect(27,6,28,27,metal)
c.rect(5,3,10,3,glow); c.rect(21,3,26,3,glow)
c.rect(2,27,4,29,dark); c.rect(27,27,29,29,dark)
c.save(art / 'DoorFrame.png')

c = Canvas(12, 22)
c.rect(0,0,11,21,ink); c.rect(1,1,10,20,metal); c.rect(2,2,9,19,dark)
c.rect(3,3,8,4,light); c.rect(3,16,8,17,light)
for y in (7,10,13):
    c.rect(3,y,8,y,orange)
c.rect(10,8,10,13,glow)
c.save(art / 'DoorPanel.png')

c = Canvas(24, 24)
c.poly([(12,1),(23,22),(1,22)], ink)
c.poly([(12,3),(21,20),(3,20)], glow)
c.poly([(11,8),(14,8),(13,15),(11,15)], ink)
c.rect(11,17,13,18,ink)
c.save(ROOT / 'Assets/Resources/Level2/EnemyWarning.png')

# Keep Unity import settings stable when the generated art is shared with teammates.
if __name__ == '__main__':
    import re
    import uuid

    def guid(label):
        return uuid.uuid5(uuid.NAMESPACE_URL, 'mechanical-awakening/level2/' + label).hex

    def write_meta(asset, template, sprite=False):
        meta = Path(str(ROOT / asset) + '.meta')
        if meta.exists():
            return
        content = (ROOT / template).read_text(encoding='utf-8-sig')
        content = re.sub(r'(?m)^guid: [0-9a-f]+', 'guid: ' + guid(asset), content, count=1)
        if sprite:
            content = re.sub(r'(?m)^(\s*spriteID:) [0-9a-f]+', r'\g<1> ' + guid(asset + '/sprite'), content)
            content = re.sub(r'spritePixelsToUnits: \d+', 'spritePixelsToUnits: 32', content)
            content = content.replace('textureCompression: 1', 'textureCompression: 0')
        meta.write_text(content, encoding='utf-8')

    for path in ('Assets/Art/Level2/Generated/FastRunner.png',
                 'Assets/Art/Level2/Generated/DoorFrame.png',
                 'Assets/Art/Level2/Generated/DoorPanel.png',
                 'Assets/Resources/Level2/EnemyWarning.png'):
        write_meta(path, 'Assets/Art/Level2/door_house.png.meta', True)
    for path in ('Assets/Art/Level2/Generated', 'Assets/Resources/Level2', 'Assets/Scripts/Level/Editor'):
        write_meta(path, 'Assets/Scripts/Level4/Editor.meta')
    for path in ('Assets/Scripts/Level/SlidingDoor.cs', 'Assets/Scripts/Level/Editor/Level2Setup.cs'):
        write_meta(path, 'Assets/Scripts/Level4/Editor/Level4SetupWizard.cs.meta')

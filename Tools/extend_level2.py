"""Extend the original Level2 scene east by 19 cells. Run once on the original scene."""
from pathlib import Path
from collections import Counter
import re

path = Path(__file__).resolve().parents[1] / 'Assets/Scenes/Level2.unity'
source = path.read_text(encoding='utf-8-sig')
blocks = re.split(r'(?=--- !u!)', source)
def block_id(block):
    match = re.match(r'--- !u!\d+ &(\d+)', block)
    return int(match.group(1)) if match else None

def get(number):
    return next(b for b in blocks if block_id(b) == number)

if 'm_Size: {x: 38, y: 12}' not in get(1121143253):
    raise SystemExit('Map bounds have changed. No scene changes made.')

tile_pattern = re.compile(r'(?m)^  - first: \{x: (-?\d+), y: (-?\d+), z: 0\}\n(?:    .*\n)+')
indices = {'m_TileAssetArray': 'm_TileIndex', 'm_TileSpriteArray': 'm_TileSpriteIndex',
           'm_TileMatrixArray': 'm_TileMatrixIndex', 'm_TileColorArray': 'm_TileColorIndex'}
for n, block in enumerate(blocks):
    if not re.match(r'--- !u!1839735485 ', block):
        continue
    match = re.search(r'(?s)(  m_Tiles:\n)(.*?)(  m_AnimatedTiles:)', block)
    if not match: raise SystemExit('Unexpected tilemap format.')
    cells = {}
    for tile in tile_pattern.finditer(match.group(2)):
        x, y = int(tile.group(1)), int(tile.group(2))
        cells[x, y] = tile.group(0)
    if not cells: raise SystemExit('Empty or unrecognized tilemap.')
    is_decor = '&2061807886' in block
    added = []
    result = dict(cells)
    for (x, y), tile in cells.items():
        if x == 19:
            del result[x, y]
            nx = 38
        elif 0 <= x <= 18:
            nx = 37 - x if is_decor and y <= 0 else x + 19
            added.append(tile)
        else:
            continue
        result[nx, y] = re.sub(r'(?m)^(  - first: \{x: )-?\d+', lambda m: m.group(1) + str(nx), tile, count=1)
    text = ''.join(result[p] for p in sorted(result, key=lambda p: (p[1], p[0])))
    block = block[:match.start(2)] + text + block[match.end(2):]
    for array, field in indices.items():
        counts = Counter(int(re.search(r'\b' + field + r': (\d+)', t).group(1)) for t in added)
        array_match = re.search(r'(?ms)(  ' + array + r':\n)(.*?)(?=  m_\w+Array:)', block)
        if not array_match: raise SystemExit('Unexpected tile array format.')
        index = [0]
        def bump(m):
            i = index[0]; index[0] += 1
            return '  - m_RefCount: ' + str(int(m.group(1)) + counts[i])
        array_text = re.sub(r'  - m_RefCount: (\d+)', bump, array_match.group(2))
        block = block[:array_match.start(2)] + array_text + block[array_match.end(2):]
    xs, ys = zip(*result.keys())
    block = re.sub(r'  m_Origin: \{x: -?\d+, y: -?\d+, z: 0\}',
                   f'  m_Origin: {{x: {min(xs)}, y: {min(ys)}, z: 0}}', block)
    block = re.sub(r'  m_Size: \{x: \d+, y: \d+, z: 1\}',
                   f'  m_Size: {{x: {max(xs)-min(xs)+1}, y: {max(ys)-min(ys)+1}, z: 1}}', block)
    blocks[n] = block

def replace_block(number, old, new):
    i = next(i for i,b in enumerate(blocks) if block_id(b) == number)
    if old not in blocks[i]: raise SystemExit('Expected scene property missing.')
    blocks[i] = blocks[i].replace(old, new, 1)

replace_block(1121143253, 'm_Size: {x: 38, y: 12}', 'm_Size: {x: 57, y: 12}')
replace_block(1121143254, 'x: 1.07,', 'x: 10.57,')
exit_block = next(b for b in blocks if 'm_SourcePrefab: {fileID: 100100000, guid: 8d017fe13f1e24a25a59513344d3b9fd' in b)
if 'value: 18.06' not in exit_block: raise SystemExit('Exit moved. No scene changes made.')
blocks[blocks.index(exit_block)] = exit_block.replace('value: 18.06', 'value: 37.06', 1)

trigger_ids = [1394983639, 1394983640, 1394983641, 1394983642]
new_ids = [8100000001, 8100000002, 8100000003, 8100000004]
mapping = dict(zip(trigger_ids, new_ids))
mapping.update({391875856: 8100000011, 1417682798: 8100000021, 1867224088: 8100000031})
def remap(b):
    return re.sub(r'\b\d+\b', lambda m: str(mapping.get(int(m.group()), m.group())), b)
extra = [remap(get(i)) for i in trigger_ids]
extra = [b.replace('m_Name: AmbushTrigger', 'm_Name: AmbushTrigger East')
          .replace('x: 2.83, y: -3.47, z: 0.006579914', 'x: 27, y: -3.5, z: 0') for b in extra]

fast = next(b for b in blocks if 'm_SourcePrefab: {fileID: 100100000, guid: 19f80555bb94f8d4fb119dc9b501bfb5' in b)
for index, (x,y) in enumerate([(24.5,-1.2), (29.5,-1.2), (31,-4.2)]):
    instance = 8100000010 + index * 10
    b = re.sub(r'^--- !u!1001 &\d+', f'--- !u!1001 &{instance}', fast, count=1)
    for axis, value in [('x',x),('y',y),('z',0)]:
        b = re.sub(r'(propertyPath: m_LocalPosition\.' + axis + r'\n      value: )[^\n]+',
                   lambda m: m.group(1) + str(value), b, count=1)
    b = re.sub(r'(propertyPath: m_Name\n      value: )[^\n]+',
               lambda m: m.group(1) + f'Enemy_Fast_East_{index+1}', b, count=1)
    extra.append(b)
    extra.append(f'''--- !u!1 &{instance+1} stripped\nGameObject:\n  m_CorrespondingSourceObject: {{fileID: 7473825973081561027, guid: 19f80555bb94f8d4fb119dc9b501bfb5, type: 3}}\n  m_PrefabInstance: {{fileID: {instance}}}\n  m_PrefabAsset: {{fileID: 0}}\n''')

root_index = next(i for i,b in enumerate(blocks) if block_id(b) == 9223372036854775807)
roots = ''.join(f'  - {{fileID: {i}}}\n' for i in [8100000004,8100000010,8100000020,8100000030])
blocks[root_index] = blocks[root_index].replace('  m_Roots:\n', '  m_Roots:\n' + roots, 1)
blocks[root_index:root_index] = extra
path.write_text(''.join(blocks), encoding='utf-8', newline='\n')

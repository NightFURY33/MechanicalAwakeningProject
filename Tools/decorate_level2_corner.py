"""Place a small street service corner using sprites already in the project."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
scene = root / 'Assets/Scenes/Level2.unity'
source = scene.read_text(encoding='utf-8-sig')
if 'm_Name: SoutheastStreetDecor' in source:
    raise SystemExit('Corner decoration already exists.')
marker = '--- !u!1660057539 &9223372036854775807'
if marker not in source:
    raise SystemExit('Scene roots not found.')

kenney = 'Assets/Art/Level4/Kenney/'
city = 'Assets/Art/Level2/'
# The walking route to the exit remains clear above the service corner.
items = [
    ('Oil stain', kenney+'oilSpill_small.png', 34.2, -3.8, 0.85, -2),
    ('Metal crate A', kenney+'crateMetal.png', 33.6, -4.65, 0.78, 8),
    ('Metal crate B', kenney+'crateMetal.png', 34.45, -4.65, 0.78, 8),
    ('Rust barrel', kenney+'barrelRust_top.png', 35.3, -4.7, 0.75, 8),
    ('Dark barrel', kenney+'barrelBlack_top.png', 36.1, -4.7, 0.75, 8),
    ('Street tree', city+'tree_round.png', 37.15, -4.65, 0.9, 9),
    ('Bench', city+'bench.png', 35.5, -3.55, 1.05, 8),
    ('Cone west', kenney+'cone_straight.png', 32.9, -3.9, 0.45, 9),
    ('Cone east', kenney+'cone_straight.png', 36.8, -3.45, 0.45, 9),
]

def sprite_guid(path):
    return re.search(r'(?m)^guid: ([0-9a-f]+)', (root / (path+'.meta')).read_text(encoding='utf-8-sig')).group(1)

def go(g, tr, sr, name):
    components=f'  - component: {{fileID: {tr}}}\n'
    if sr: components+=f'  - component: {{fileID: {sr}}}\n'
    return f'''--- !u!1 &{g}\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  serializedVersion: 6\n  m_Component:\n{components}  m_Layer: 0\n  m_Name: {name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'''

def transform(tr, g, parent, x, y, scale, children):
    child = '  m_Children: []\n' if not children else '  m_Children:\n'+''.join(f'  - {{fileID: {c}}}\n' for c in children)
    return f'''--- !u!4 &{tr}\nTransform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {g}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: {x}, y: {y}, z: 0}}\n  m_LocalScale: {{x: {scale}, y: {scale}, z: 1}}\n  m_ConstrainProportionsScale: 0\n{child}  m_Father: {{fileID: {parent}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'''

base=9300000000
ids=[(base+10+i*3,base+11+i*3,base+12+i*3) for i in range(len(items))]
parts=[go(base,base+1,0,'SoutheastStreetDecor'),transform(base+1,base,0,0,0,1,[i[1] for i in ids])]
for (name,path,x,y,scale,order),(g,tr,sr) in zip(items,ids):
    parts.extend([go(g,tr,sr,name),transform(tr,g,base+1,x,y,scale,[])])
    parts.append(f'''--- !u!212 &{sr}\nSpriteRenderer:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {g}}}\n  m_Enabled: 1\n  m_CastShadows: 0\n  m_ReceiveShadows: 0\n  m_DynamicOccludee: 1\n  m_MotionVectors: 1\n  m_LightProbeUsage: 0\n  m_ReflectionProbeUsage: 0\n  m_RenderingLayerMask: 1\n  m_RendererPriority: 0\n  m_Materials:\n  - {{fileID: 10754, guid: 0000000000000000f000000000000000, type: 0}}\n  m_SortingLayerID: 310575\n  m_SortingLayer: 3\n  m_SortingOrder: {order}\n  m_Sprite: {{fileID: 21300000, guid: {sprite_guid(path)}, type: 3}}\n  m_Color: {{r: 1, g: 1, b: 1, a: 1}}\n  m_FlipX: 0\n  m_FlipY: 0\n  m_DrawMode: 0\n  m_Size: {{x: 1, y: 1}}\n  m_WasSpriteAssigned: 1\n  m_MaskInteraction: 0\n  m_SpriteSortPoint: 0\n''')
source=source.replace(marker,''.join(parts)+marker,1)
source=source.replace('  m_Roots:\n',f'  m_Roots:\n  - {{fileID: {base+1}}}\n',1)
scene.write_text(source,encoding='utf-8',newline='\n')

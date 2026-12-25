"""Create original pixel neon decorations and place them in Level2 once."""
from pathlib import Path
import re, struct, uuid, zlib

root = Path(__file__).resolve().parents[1]
scene = root / 'Assets/Scenes/Level2.unity'
source = scene.read_text(encoding='utf-8-sig')
if 'm_Name: NeonStreetDecor' in source:
    raise SystemExit('NeonStreetDecor already exists. Scene unchanged.')
folder = root / 'Assets/Art/Level2/Neon'
folder.mkdir(parents=True, exist_ok=True)
def guid(name): return uuid.uuid5(uuid.NAMESPACE_URL, 'mechanical-awakening/neon/' + name).hex
template = (root / 'Assets/Art/Level2/Generated/FastRunner.png.meta').read_text(encoding='utf-8-sig')
font = {
 'S':['11111','10000','10000','11111','00001','00001','11111'],
 'H':['10001','10001','10001','11111','10001','10001','10001'],
 'O':['01110','10001','10001','10001','10001','10001','01110'],
 'P':['11110','10001','10001','11110','10000','10000','10000'],
 'M':['10001','11011','10101','10101','10001','10001','10001'],
 'A':['01110','10001','10001','11111','10001','10001','10001'],
 'R':['11110','10001','10001','11110','10100','10010','10001'],
 'T':['11111','00100','00100','00100','00100','00100','00100'],
 'F':['11111','10000','10000','11110','10000','10000','10000'],
 'I':['11111','00100','00100','00100','00100','00100','11111'],
 'X':['10001','10001','01010','00100','01010','10001','10001'],
 '2':['11110','00001','00001','01110','10000','10000','11111'],
 '4':['10010','10010','10010','11111','00010','00010','00010'],
 '8':['01110','10001','10001','01110','10001','10001','01110'],
}
class Art:
    def __init__(self,w,h): self.w,self.h=w,h; self.p=[[(0,0,0,0)]*w for _ in range(h)]
    def pixel(self,x,y,c):
        if 0<=x<self.w and 0<=y<self.h: self.p[y][x]=c
    def rect(self,x1,y1,x2,y2,c):
        for y in range(y1,y2+1):
            for x in range(x1,x2+1): self.pixel(x,y,c)
    def glow(self,points,color):
        for x,y in points:
            for dy in range(-3,4):
                for dx in range(-3,4):
                    d=(dx*dx+dy*dy)**.5
                    if d>3 or not(0<=x+dx<self.w and 0<=y+dy<self.h): continue
                    alpha=int(90*(1-d/3))
                    old=self.p[y+dy][x+dx]
                    if alpha>old[3]: self.pixel(x+dx,y+dy,(*color,alpha))
        for x,y in points: self.pixel(x,y,(*color,255))
    def save(self,name):
        def chunk(k,d): return struct.pack('!I',len(d))+k+d+struct.pack('!I',zlib.crc32(k+d)&0xffffffff)
        raw=b''.join(b'\0'+bytes(v for p in row for v in p) for row in self.p)
        png=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',self.w,self.h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b'')
        (folder/(name+'.png')).write_bytes(png)
        meta=re.sub(r'(?m)^guid: [0-9a-f]+','guid: '+guid(name),template,count=1)
        meta=re.sub(r'(?m)^(\s*spriteID:) [0-9a-f]+',r'\g<1> '+guid(name+'/sprite'),meta)
        (folder/(name+'.png.meta')).write_text(meta,encoding='utf-8')

for name,label,color in [('NeonShop','SHOP',(255,75,153)),('NeonMart','MART',(55,226,255)),
                         ('NeonFix','FIX',(255,180,53)),('Neon24','24H',(140,106,255))]:
    a=Art(96,28)
    a.rect(4,4,91,23,(23,28,42,255)); a.rect(6,5,89,6,(55,65,80,255))
    a.rect(6,21,89,22,(13,19,30,255))
    points=[(x,8) for x in range(8,88)]+[(x,19) for x in range(8,88)]
    a.glow(points,color)
    scale=2; width=(len(label)*6-1)*scale; start=(96-width)//2
    pts=[]
    for i,ch in enumerate(label):
        for y,row in enumerate(font[ch]):
            for x,bit in enumerate(row):
                if bit=='1':
                    for yy in range(scale):
                        for xx in range(scale): pts.append((start+i*12+x*2+xx,7+y*2+yy))
    a.glow(pts,color); a.save(name)

a=Art(18,32)
a.rect(5,9,12,27,(32,39,52,255)); a.rect(6,10,10,25,(65,79,91,255))
a.rect(3,27,14,29,(24,31,44,255)); a.rect(4,5,13,10,(28,35,48,255))
a.glow([(x,y) for x in range(5,13) for y in (6,7,8)],(65,227,255)); a.save('NeonBollard')
a=Art(64,8)
a.rect(2,3,61,5,(28,36,48,255)); a.glow([(x,4) for x in range(4,60) if x%16<12],(255,77,154)); a.save('NeonStrip')

folder_meta=Path(str(folder)+'.meta')
if not folder_meta.exists():
    fm=(root/'Assets/Art/Level2/Generated.meta').read_text(encoding='utf-8-sig')
    folder_meta.write_text(re.sub(r'(?m)^guid: [0-9a-f]+','guid: '+guid('folder'),fm,count=1),encoding='utf-8')

placements=[]
for x,name in [(-14,'NeonShop'),(-7,'NeonFix'),(3,'NeonMart'),(12,'Neon24'),(23,'NeonShop'),(32,'NeonMart')]:
    placements.append((name,x,4.75,'Objects',8))
for x in [-16,-11,-5,1,7,13,19,25,31,36]:
    placements.append(('NeonBollard',x,-5.3,'Objects',6))
for x in [-13,-5,3,11,19,27,35]:
    placements.append(('NeonStrip',x,0.65,'Objects',4))

layers={'Objects':(310575,3)}
base=9200000000
root_go,root_tr=base,base+1
ids=[(base+10+i*3,base+11+i*3,base+12+i*3) for i in range(len(placements))]
parts=[]
def gameobject(go,tr,renderer,name):
    comps=f'  - component: {{fileID: {tr}}}\n' + (f'  - component: {{fileID: {renderer}}}\n' if renderer else '')
    return f'''--- !u!1 &{go}\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  serializedVersion: 6\n  m_Component:\n{comps}  m_Layer: 0\n  m_Name: {name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'''
def transform(tr,go,parent,x,y,children):
    ch='  m_Children: []\n' if not children else '  m_Children:\n'+''.join(f'  - {{fileID: {i}}}\n' for i in children)
    return f'''--- !u!4 &{tr}\nTransform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {go}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: {x}, y: {y}, z: 0}}\n  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n{ch}  m_Father: {{fileID: {parent}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'''
parts += [gameobject(root_go,root_tr,0,'NeonStreetDecor'),transform(root_tr,root_go,0,0,0,[i[1] for i in ids])]
for (name,x,y,layer,order),(go,tr,sr) in zip(placements,ids):
    lid,lidx=layers[layer]
    parts += [gameobject(go,tr,sr,name),transform(tr,go,root_tr,x,y,[])]
    parts.append(f'''--- !u!212 &{sr}\nSpriteRenderer:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {go}}}\n  m_Enabled: 1\n  m_CastShadows: 0\n  m_ReceiveShadows: 0\n  m_DynamicOccludee: 1\n  m_MotionVectors: 1\n  m_LightProbeUsage: 0\n  m_ReflectionProbeUsage: 0\n  m_RenderingLayerMask: 1\n  m_RendererPriority: 0\n  m_Materials:\n  - {{fileID: 10754, guid: 0000000000000000f000000000000000, type: 0}}\n  m_SortingLayerID: {lid}\n  m_SortingLayer: {lidx}\n  m_SortingOrder: {order}\n  m_Sprite: {{fileID: 21300000, guid: {guid(name)}, type: 3}}\n  m_Color: {{r: 1, g: 1, b: 1, a: 1}}\n  m_FlipX: 0\n  m_FlipY: 0\n  m_DrawMode: 0\n  m_Size: {{x: 1, y: 1}}\n  m_AdaptiveModeThreshold: 0.5\n  m_SpriteTileMode: 0\n  m_WasSpriteAssigned: 1\n  m_MaskInteraction: 0\n  m_SpriteSortPoint: 0\n''')
marker='--- !u!1660057539 &9223372036854775807'
if marker not in source: raise SystemExit('Scene roots not found; scene unchanged.')
source=source.replace(marker,''.join(parts)+marker,1)
source=source.replace('  m_Roots:\n',f'  m_Roots:\n  - {{fileID: {root_tr}}}\n',1)
scene.write_text(source,encoding='utf-8',newline='\n')

"""Deterministic independent PSD/PSB writer for the engine tests only."""
import sys,struct
from pathlib import Path
root=Path(sys.argv[1])
root.mkdir()
(root/'test-only.flag').touch()
def number(n,w=4):
    return n.to_bytes(w,'big')
def sized(b,w=4,p=1):
    return number(len(b),w)+b+b'\0'*(-len(b)%p)
def resource(k,b):
    return b'8BIM'+number(k,2)+b'\0\0'+sized(b,4,2)
def xml(mode,huge=False):
    a='<ps:DocumentAncestors><r:Bag>'+('<r:li>adobe:docid:photoshop:0123456789abcdef</r:li>'*(1550000 if huge else 2))+'</r:Bag></ps:DocumentAncestors>' if mode==0 else ''
    hist='<mm:History><r:Seq><r:li>saved</r:li></r:Seq></mm:History>' if mode<2 else ''
    return ('\ufeff<x:xmpmeta xmlns:x="adobe:ns:meta/"><r:RDF xmlns:r="http://www.w3.org/1999/02/22-rdf-syntax-ns#"><r:Description xmlns:ps="http://ns.adobe.com/photoshop/1.0/" xmlns:mm="http://ns.adobe.com/xap/1.0/mm/" xmlns:t="urn:test"><t:Name>包装📐 &amp; 作品</t:Name>'+a+'<t:History>keep</t:History>\r\n<!-- 保留 -->'+hist+'<t:Text><![CDATA[<ps:DocumentAncestors>]]></t:Text></r:Description></r:RDF></x:xmpmeta>').encode()
def linked(b,kind=b'liFD',fmt=b'8BPS'):
    descriptor=number(16)+number(0)+number(0)+b'null'+number(1)+number(0)+b'UnitUnFl#Pxl'+number(2)+struct.pack('>dd',1,2)
    options=b'\1'+descriptor if kind==b'liFD' and fmt==b'8BPS' else b'\0'
    return sized(kind+number(3)+b'\x02id'+number(2)+b'\0x\0\0'+fmt+b'8BIM'+number(len(b),8)+options+b,8,4)
def doc(v,depth,mode,huge=False):
    w=4*v
    header=b'8BPS'+number(v,2)+bytes(6)+number(3,2)+number(1)*2+number(8,2)+number(3,2)
    xmp=xml(mode,huge)
    ir=resource(1060,xmp)+resource(1034,b'\1')
    layers=b''
    if depth:
        data=linked(doc(3-v,depth-1,mode))+linked(b'not-an-image',fmt=b'JPEG')+linked(b'opaque',kind=b'liFE')
        layers=number(0,w)+number(0)+b'8BIMlnk2'+sized(data,w,4)
    return header+number(0)+sized(ir)+sized(layers,w)+b'\0\0\x22\x44\x88'
for v,name in [(1,'fixture.psd'),(2,'fixture.psb')]:
    for mode,prefix in enumerate(['','gold-base-','gold-all-']):
        (root/(prefix+name)).write_bytes(doc(v,2,mode))
b=doc(1,1,0)
(root/'bad-truncated.psd').write_bytes(b[:-13])
(root/'bad-xml.psd').write_bytes(b.replace(b'</ps:',b'</XX:',1))
(root/'bad-size.psd').write_bytes(b[:30]+b'\xff'*4+b[34:])
if '--stress' in sys.argv:
    (root/'stress.psb').write_bytes(doc(2,0,0,True))

"""Build white placement silhouettes from the original fusion artwork."""
from PIL import Image, ImageChops, ImageFilter, ImageOps

def line_art(surface):
    # Use actual texture alpha; rendering does not rely on the ANIM multiplier.
    mask=surface.getchannel('A').point(lambda x:255 if x>=100 else 0)
    inner=mask.filter(ImageFilter.MinFilter(15))
    border=ImageChops.subtract(mask,inner)
    light=ImageOps.grayscale(surface).filter(ImageFilter.GaussianBlur(2))
    detail=ImageChops.subtract(light.filter(ImageFilter.MaxFilter(7)),
                               light.filter(ImageFilter.MinFilter(7)))
    detail=detail.point(lambda x: 135 if x>=73 else 47)
    alpha=ImageChops.lighter(border.point(lambda x:round(x*.86)),
                             ImageChops.multiply(mask,detail))
    result=Image.new('RGBA',surface.size,'white')
    result.putalpha(alpha)
    return result

def add_layers(path):
    import json, subprocess, math
    import xml.etree.ElementTree as ET
    from pathlib import Path
    script=Path(__file__).with_name('plant-parts.cjs')
    parts=json.loads(subprocess.check_output(['node',str(script),str(path.parent)]))
    tree=ET.parse(path)
    folder=tree.find('folder')
    for number,part in enumerate(parts,109):
        name=part['name']+'_0'
        ET.SubElement(folder,'file',id=str(number),name=name+'.png',width=str(part['w']*2),height=str(part['h']*2),pivot_x='0.5',pivot_y='0.5')
        for anim in tree.findall('entity/animation'):
            kind=anim.get('name')
            if kind not in ('off','idle','on','working_loop','working_pre','working_pst'):continue
            if part['move'] in ('iris','pulse') and not kind.startswith('working'):continue
            tid=str(len(anim.findall('timeline')))
            tl=ET.SubElement(anim,'timeline',id=tid,name=name)
            keys=anim.findall('mainline/key')
            for i,k in enumerate(keys):
                phase=i/len(keys)
                p=i/max(1,len(keys)-1)
                strength=p if kind=='working_pre' else 1-p if kind=='working_pst' else 1
                angle=0;scale=.5;alpha=1;y=part['y']
                if part['move'] in ('forward','reverse'):
                    angle=(1 if part['move']=='forward' else -1)*phase*180
                elif part['move']=='iris':
                    angle=-120*phase
                    scale*=.85+.15*math.cos(phase*math.tau*2)
                    alpha=strength
                elif part['move']=='pulse':
                    y+=phase*48
                    alpha=strength*math.sin(math.pi*phase)
                key=ET.SubElement(tl,'key',id=str(i),time=k.get('time','0'))
                ET.SubElement(key,'object',folder='0',file=str(number),x=str(part['x']),y=str(round(y,3)),angle=str(angle),a=str(round(alpha,4)),scale_x=str(round(scale,4)),scale_y=str(round(scale,4)))
                ET.SubElement(k,'object_ref',id=tid,timeline=tid,key=str(i),z_index=str(number-100))
    tree.write(path,encoding='utf-8',xml_declaration=True)

def prepare(path):
    add_layers(path)
    import xml.etree.ElementTree as ET
    import runpy
    from pathlib import Path
    helpers=runpy.run_path(str(Path(__file__).with_name('verify-anims.py')))
    folder,files,anims=helpers['load'](path.stem)
    body=files['0']
    scale=float(anims['off'].find('timeline/key/object').get('scale_x'))
    width=round(int(body['width'])*scale)
    height=round(int(body['height'])*scale)
    pivot=float(body['pivot_y'])
    canvas=Image.new('RGBA',(width,height))
    for obj in anims['off'].iter('object'):
        helpers['draw_object'](canvas,folder,files,obj,(width/2,height*(1-pivot)))
    plan=line_art(canvas)
    plan.save(folder/'plan_0.png')
    # Keep all meter indices and the original physical size and pivot.
    tree=ET.parse(path)
    tree.find('folder').insert(108,ET.Element('file',id='108',name='plan_0.png',width=str(width),height=str(height),pivot_x='0.5',pivot_y=body['pivot_y']))
    item=tree.find("entity/animation[@name='place']/timeline/key/object")
    item.set('scale_x',str(int(body['width'])*scale/width))
    item.set('scale_y',str(int(body['height'])*scale/height))
    ET.indent(tree,space='  ')
    tree.write(path,encoding='utf-8',xml_declaration=True)

if __name__=='__main__':
    from pathlib import Path
    import sys
    prepare(Path(sys.argv[1]))

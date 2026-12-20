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

def prepare(path):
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
    tree.find('folder').append(ET.Element('file',id='108',name='plan_0.png',width=str(width),height=str(height),pivot_x='0.5',pivot_y=body['pivot_y']))
    item=tree.find("entity/animation[@name='place']/timeline/key/object")
    item.set('scale_x',str(int(body['width'])*scale/width))
    item.set('scale_y',str(int(body['height'])*scale/height))
    ET.indent(tree,space='  ')
    tree.write(path,encoding='utf-8',xml_declaration=True)

if __name__=='__main__':
    from pathlib import Path
    import sys
    prepare(Path(sys.argv[1]))

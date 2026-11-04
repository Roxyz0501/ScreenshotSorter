"""Original geometric icon; no external artwork or fonts."""
from pathlib import Path
from PIL import Image, ImageDraw

s = 4
im = Image.new('RGB', (512*s, 512*s), '#101c30')
d = ImageDraw.Draw(im)
def rect(box, fill, radius=0):
    d.rounded_rectangle(tuple(int(x*s) for x in box), radius*s, fill=fill)
rect((28, 28, 484, 484), '#172e49', 88)
rect((68, 94, 340, 292), '#c7ebef', 30)
rect((85, 111, 323, 275), '#28677b', 20)
d.ellipse((238*s, 134*s, 281*s, 177*s), fill='#f6cc75')
d.polygon([(95*s, 257*s),(164*s, 177*s),(220*s, 237*s),(256*s, 201*s),(313*s, 257*s)], fill='#96d8cb')
rect((226, 316, 435, 436), '#e4ad4d', 18)
rect((226, 298, 322, 340), '#e4ad4d', 13)
rect((244, 335, 416, 418), '#ffd780', 12)
d.line([(139*s, 321*s),(139*s, 380*s),(195*s, 380*s)], fill='#88e4df', width=16*s, joint='curve')
d.polygon([(184*s, 355*s),(212*s, 380*s),(184*s, 405*s)], fill='#88e4df')
out = Path(__file__).parent/'ScreenshotSorter/images/icon.png'
out.parent.mkdir(parents=True, exist_ok=True)
im.resize((512,512), Image.Resampling.LANCZOS).save(out)

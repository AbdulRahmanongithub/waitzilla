# Draws the head-bobbing cat: 16 frames over two beats, into builtin/cat. Original artwork.
import math, os, sys
from PIL import Image, ImageDraw
S, W, H, N = 3, 480, 500, 16
OUT, FUR, SHADE, PINK, DARK = "#6B6470", "#FFFFFF", "#E9E4EC", "#F7B4C0", "#2B2630"
def px(p): return [tuple(v * S for v in q) for q in p]
def blob(d, x0, y0, x1, y1, fill, line=OUT, w=5): d.ellipse([x0*S, y0*S, x1*S, y1*S], fill=fill, outline=line, width=w*S)
def curve(d, pts, w, c):
    pts = px(pts); d.line(pts, fill=c, width=int(w*S), joint="curve")
    for x, y in (pts[0], pts[-1]): d.ellipse([x-w*S/2, y-w*S/2, x+w*S/2, y+w*S/2], fill=c)
def arc(cx, cy, rx, ry, a, b, n=24): return [(cx+rx*math.cos(math.radians(a+(b-a)*i/n)), cy+ry*math.sin(math.radians(a+(b-a)*i/n))) for i in range(n+1)]
def layer(): im = Image.new("RGBA", (W*S, H*S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)

def body(f):
    im, d = layer(); sway = 8 * math.cos(f)
    tail = [(330 + 95*math.sin(t*1.9) + sway*2*t, 455 - 150*t*t) for t in [i/24 for i in range(25)]]
    curve(d, tail, 40, OUT); curve(d, tail, 30, FUR)
    blob(d, 128, 262, 352, 490, FUR)
    blob(d, 186, 300, 294, 470, SHADE, None, 0)
    blob(d, 112, 412, 196, 492, FUR); blob(d, 284, 412, 368, 492, FUR)          # back feet
    for x in (190, 242): blob(d, x, 440, x+52, 494, FUR); curve(d, [(x+19, 476), (x+19, 488)], 3, OUT); curve(d, [(x+34, 476), (x+34, 488)], 3, OUT)
    return im

def head(blink):
    im, d = layer()
    for m in (1, -1):
        X = lambda x: 240 + m*x
        ear = px([(X(-128), 160), (X(-122), 28), (X(-30), 82)]); d.polygon(ear, fill=FUR); curve(d, [(X(-128), 160), (X(-122), 28), (X(-30), 82)], 5, OUT)
        d.polygon(px([(X(-112), 128), (X(-110), 54), (X(-56), 88)]), fill=PINK)
    blob(d, 98, 66, 382, 300, FUR)
    d.ellipse([125*S, 90*S, 355*S, 180*S], fill=FUR)
    for m in (1, -1):
        X = lambda x: 240 + m*x
        if blink: curve(d, arc(X(-62), 192, 27, 20, 200, 340), 7, DARK)
        else:
            d.ellipse([(X(-62)-29)*S, 154*S, (X(-62)+29)*S, 218*S], fill=DARK)
            d.ellipse([(X(-62)-25)*S, 158*S, (X(-62)+25)*S, 214*S], fill="#7FB7D6"); d.ellipse([(X(-62)-19)*S, 160*S, (X(-62)+19)*S, 211*S], fill=DARK)
            d.ellipse([(X(-62)-14)*S, 166*S, (X(-62)+1)*S, 183*S], fill="white"); d.ellipse([(X(-62)+5)*S, 193*S, (X(-62)+12)*S, 201*S], fill="white")
        d.ellipse([(X(-104)-17)*S, 220*S, (X(-104)+17)*S, 238*S], fill="#FBD3DA")
        for y0, y1 in ((214, 204), (228, 230)): curve(d, [(X(-88), y0+4), (X(-158), y1)], 2.5, OUT)
        curve(d, arc(X(-14), 236, 14, 12, 0, 180), 4.5, DARK)
    d.polygon(px([(228, 218), (252, 218), (240, 232)]), fill=PINK); curve(d, [(228, 218), (252, 218), (240, 232), (228, 218)], 3, OUT)
    return im

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "builtin", "cat"); os.makedirs(out, exist_ok=True)
heads = {b: head(b) for b in (False, True)}; frames = []
for i in range(N):
    f = 2*math.pi*i/N                                  # tilts left on one beat and right on the next, dipping on both
    im = body(f); h = heads[i in (7, 8, 9)].rotate(17*math.cos(f), Image.BICUBIC, center=(240*S, 292*S), translate=(int(-16*math.cos(f)*S), int((8 + 11*math.cos(2*f))*S)))
    im.alpha_composite(h); im = im.resize((W, H), Image.LANCZOS); im.save(os.path.join(out, "bob%02d.png" % i)); frames.append(im)
if len(sys.argv) > 1:                                  # contact sheet for checking
    sheet = Image.new("RGB", (W*4, H*2), "#5b7a99")
    for k, i in enumerate((0, 2, 4, 6, 8, 10, 12, 14)): sheet.paste(frames[i], (k % 4 * W, k // 4 * H), frames[i])
    sheet.resize((W*2, H)).save(sys.argv[1])

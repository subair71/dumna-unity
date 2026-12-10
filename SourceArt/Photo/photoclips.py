"""Turns green-screen animal videos into flipbook atlases for the game.

python SourceArt/Photo/photoclips.py        (from the project root; needs ffmpeg, numpy, opencv-python)

For every clip in clips.json it keys out the green background, crops all frames of the clip to one
shared box, packs them into 2048 px atlas pages and writes Assets/Resources/Photo/<clip><page>.png.
Assets/Resources/Photo/Clips.txt describes each frame for PhotoClip.cs:

    clip <name> <fps> <loop> <frames> <width m> <height m>
    f <page> <u> <v> <u size> <v size> <x offset m> <y offset m>

Offsets place the bottom-left corner of the quad relative to the animal's ground point,
so the paws of a running clip sit on the trail. loop: 0 plays once, 1 repeats, 2 ping-pongs.
"""
import json, os, subprocess, sys
import numpy as np, cv2

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Photo')
PAGE = 2048


def frames(path, first, last):
    """Decodes frames first..last (1-based, 30 fps) only, to keep memory low."""
    probe = subprocess.run(['ffprobe', '-v', 'error', '-select_streams', 'v', '-show_entries', 'stream=width,height',
                            '-of', 'csv=p=0', path], capture_output=True, text=True, check=True).stdout
    w, h = map(int, probe.strip().split(','))
    sel = f"fps=30,select='between(n\\,{first - 1}\\,{last - 1})'"
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-vf', sel, '-vsync', '0', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-'],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, h, w, 3)


def key(bgr):
    """Green dominance key with spill suppression. Ground shadows on the green are removed too."""
    im = bgr.astype(np.int32)
    b, g, r = im[..., 0], im[..., 1], im[..., 2]
    dom = g - np.maximum(r, b)
    a = np.clip(255 - (dom - 25) * 255 // 45, 0, 255).astype(np.uint8)
    a = cv2.GaussianBlur(a, (3, 3), 0)
    g = np.minimum(g, np.maximum(r, b) + 5)
    out = np.dstack([b, g, r, a]).clip(0, 255).astype(np.uint8)
    out[a < 8] = 0
    return out


def box(alpha, threshold=40):
    ys, xs = np.where(alpha > threshold)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def main():
    cfg = json.load(open(os.path.join(HERE, 'clips.json')))
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(OUT):
        if f.endswith('.png') and not f.endswith('.meta'):
            os.remove(os.path.join(OUT, f))
    scale = {}
    lines = []
    for clip in cfg['clips']:
        vid = cfg['videos'][clip['video']]
        path = os.path.join(HERE, vid['file'])
        if clip['video'] not in scale and 'ref' not in vid:
            scale[clip['video']] = None  # set from the clip itself below: Herds.cs rescales by body length
        if clip['video'] not in scale:
            lo, hi = vid['ref']
            ref = np.max([key(f)[..., 3] for f in frames(path, lo, hi)], axis=0)
            x0, y0, x1, y1 = box(ref)
            scale[clip['video']] = (y1 - y0) / vid['ref_height']  # pixels per metre
        ppm = scale[clip['video']]
        src = frames(path, clip['first'], clip['last'])
        keyed = [key(f) for f in src[::clip['step']]]
        union = np.max([k[..., 3] for k in keyed], axis=0)
        x0, y0, x1, y1 = box(union, 20)
        pad = 6
        x0, y0 = max(0, x0 - pad), max(0, y0 - pad)
        x1, y1 = min(src.shape[2], x1 + pad), min(src.shape[1], y1 + pad)
        w, h = x1 - x0, y1 - y0
        if ppm is None:
            ppm = float(w)  # clip width becomes 1 m
        s = clip['cell'] / max(w, h)
        cw, ch = round(w * s), round(h * s)
        cols, rows = PAGE // cw, PAGE // ch
        per = cols * rows
        # Ground line in source pixels and the body's horizontal centre, used to anchor the quad.
        def bottom(k):
            return box(k[..., 3])[3]
        if clip['ground'] == 'union':
            grounds = [y1 - pad] * len(keyed)
        elif clip['ground'] == 'first':
            grounds = [bottom(keyed[0])] * len(keyed)
        else:
            g0, g1 = bottom(keyed[0]), bottom(keyed[-1])
            grounds = [g0 + (g1 - g0) * i / max(1, len(keyed) - 1) for i in range(len(keyed))]
        bx = box(keyed[0][..., 3])
        centre = (bx[0] + bx[2]) / 2
        pages = (len(keyed) + per - 1) // per
        lines.append(f"clip {clip['name']} {clip['fps']} {clip['loop']} {len(keyed)} {w / ppm:.4f} {h / ppm:.4f}")
        for p in range(pages):
            n = min(per, len(keyed) - p * per)
            pc, pr = min(cols, n), (n + cols - 1) // cols
            # Pages are power-of-two friendly squares up to 2048; smaller pages for short clips.
            pw = 1 << int(np.ceil(np.log2(pc * cw)))
            ph = 1 << int(np.ceil(np.log2(pr * ch)))
            sheet = np.zeros((ph, pw, 4), np.uint8)
            for j in range(n):
                i = p * per + j
                cell = cv2.resize(keyed[i][y0:y1, x0:x1], (cw, ch), interpolation=cv2.INTER_AREA)
                cx, cy = (j % cols) * cw, (j // cols) * ch
                sheet[cy:cy + ch, cx:cx + cw] = cell
                # UV origin is bottom-left in Unity.
                u, v = cx / pw, 1 - (cy + ch) / ph
                xoff = (x0 - centre) / ppm
                yoff = (grounds[i] - y1) / ppm
                lines.append(f"f {p} {u:.5f} {v:.5f} {cw / pw:.5f} {ch / ph:.5f} {xoff:.4f} {yoff:.4f}")
            # Bleed colour into transparent texels so bilinear filtering and mipmaps keep clean edges.
            known = (sheet[..., 3] >= 8).astype(np.float32)
            col = sheet[..., :3].astype(np.float32)
            for _ in range(10):
                c = cv2.blur(col * known[..., None], (5, 5))
                k = cv2.blur(known, (5, 5))
                grow = (known == 0) & (k > 0)
                col[grow] = c[grow] / k[grow][:, None]
                known[grow] = 1
            col[known == 0] = col[known == 1].mean(axis=0) if known.any() else 0
            sheet[..., :3] = col.clip(0, 255).astype(np.uint8)
            cv2.imwrite(os.path.join(OUT, f"{clip['name']}{p}.png"), sheet)
        print(f"{clip['name']}: {len(keyed)} frames, {pages} page(s), cell {cw}x{ch}, {w / ppm:.2f} x {h / ppm:.2f} m")
    with open(os.path.join(OUT, 'Clips.txt'), 'w') as f:
        f.write('\n'.join(lines) + '\n')


if __name__ == '__main__':
    sys.exit(main())

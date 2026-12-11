"""Paints the level map backdrops, one per jungle, seen from above like a trail map.

python SourceArt/MapArt/paint_maps.py      (needs numpy, pycairo-compatible cairocffi, Pillow)

Writes Assets/Resources/MapArt/Forest0..3.png at 780 x 1560 (twice the 390-wide canvas). Each one
tiles seamlessly from top to bottom, so MapView can stack it up a whole chapter. Trees and rocks keep
to the edges; the middle stays open ground for the level trail.
"""
import math, os, random
import numpy as np
import cairocffi as cairo
from PIL import Image

W, H = 780, 1560
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'MapArt')


def noise(seed, scale, octaves=4):
    """Value noise that wraps in both directions, 0..1."""
    rng = np.random.default_rng(seed)
    out = np.zeros((H, W))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        cells_x, cells_y = max(2, int(W / scale * 2 ** o)), max(2, int(H / scale * 2 ** o))
        grid = rng.random((cells_y, cells_x))
        ys = np.linspace(0, cells_y, H, endpoint=False)
        xs = np.linspace(0, cells_x, W, endpoint=False)
        y0, x0 = np.floor(ys).astype(int), np.floor(xs).astype(int)
        fy, fx = ys - y0, xs - x0
        fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
        y1, x1 = (y0 + 1) % cells_y, (x0 + 1) % cells_x
        a = grid[np.ix_(y0, x0)]; b = grid[np.ix_(y0, x1)]
        c = grid[np.ix_(y1, x0)]; d = grid[np.ix_(y1, x1)]
        top = a + (b - a) * fx[None, :]
        bot = c + (d - c) * fx[None, :]
        out += amp * (top + (bot - top) * fy[:, None])
        total += amp
        amp *= .5
    return out / total


def ground(seed, dark, light, scale=160):
    n = noise(seed, scale)
    n2 = noise(seed + 1, 40, 2)
    t = np.clip(n * .8 + n2 * .35 - .1, 0, 1)[..., None]
    rgb = np.array(dark)[None, None, :] * (1 - t) + np.array(light)[None, None, :] * t
    return rgb


def to_surface(rgb):
    a = np.clip(rgb * 255, 0, 255).astype(np.uint8)
    argb = np.zeros((H, W, 4), np.uint8)
    argb[..., 0], argb[..., 1], argb[..., 2], argb[..., 3] = a[..., 2], a[..., 1], a[..., 0], 255
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    buf = surf.get_data()
    np.frombuffer(buf, np.uint8)[:] = argb.reshape(-1)
    surf.mark_dirty()
    return surf


def wrap(draw, y, reach):
    """Draws at y, and again a tile above or below when the shape crosses the seam."""
    draw(y)
    if y - reach < 0: draw(y + H)
    if y + reach > H: draw(y - H)


def blob(cx, x, y, r, inner, outer, alpha=1.0):
    g = cairo.RadialGradient(x - r * .35, y - r * .4, r * .1, x, y, r)
    g.add_color_stop_rgba(0, *inner, alpha)
    g.add_color_stop_rgba(1, *outer, alpha)
    cx.set_source(g)
    cx.arc(x, y, r, 0, 2 * math.pi)
    cx.fill()


def tree(cx, rng, x, y, size, light, dark, rim=None):
    """A canopy from above: soft shadow, a cluster of leafy lobes lit from the top left."""
    def draw(yy):
        cx.set_source_rgba(0, 0, 0, .28)
        cx.arc(x + size * .25, yy + size * .3, size * 1.05, 0, 2 * math.pi)
        cx.fill()
        lobes = [(0, 0, 1.0)] + [(math.cos(a) * size * .55, math.sin(a) * size * .55, .55 + .2 * rng.random())
                                 for a in np.linspace(0, 2 * math.pi, 7, endpoint=False) + rng.random()]
        for dx, dy, k in sorted(lobes, key=lambda l: l[1]):
            blob(cx, x + dx, yy + dy, size * k * .62, light, dark)
        for _ in range(9):
            a, d = rng.random() * 6.28, rng.random() * size * .6
            blob(cx, x + math.cos(a) * d - size * .1, yy + math.sin(a) * d - size * .12, size * .13,
                 tuple(min(1, v * 1.25) for v in light), light, .6)
        if rim:
            cx.set_source_rgba(*rim, .35)
            cx.set_line_width(3)
            cx.arc(x, yy, size * .9, math.pi * .9, math.pi * 1.6)
            cx.stroke()
    wrap(draw, y, size * 1.4)


def edge_positions(rng, count, margin=150):
    """Mostly along the left and right edges, a few strays further in."""
    pts = []
    for i in range(count):
        side = i % 2
        inward = rng.random() ** 2.2 * margin
        x = (20 + inward) if side == 0 else (W - 20 - inward)
        pts.append((x + rng.normal(0, 18), rng.random() * H))
    return pts


def shola(path):
    rng = np.random.default_rng(11)
    surf = to_surface(ground(1, (.13, .3, .14), (.3, .5, .2)))
    cx = cairo.Context(surf)
    # A mountain stream down the left side with cascades and boulders.
    def river(dx):
        cx.save(); cx.translate(0, dx)
        pts = [(110 + 55 * math.sin(2 * math.pi * y / H * 2) + 25 * math.sin(2 * math.pi * y / H * 5), y) for y in range(0, H + 1, 10)]
        for width, colour in ((74, (.12, .22, .2, 1)), (60, (.16, .44, .52, 1)), (40, (.24, .6, .66, 1))):
            cx.set_source_rgba(*colour); cx.set_line_width(width)
            cx.move_to(*pts[0])
            for p in pts[1:]: cx.line_to(*p)
            cx.stroke()
        for y in range(40, H, 190):
            x = 110 + 55 * math.sin(2 * math.pi * y / H * 2) + 25 * math.sin(2 * math.pi * y / H * 5)
            for k in range(16):
                cx.set_source_rgba(1, 1, 1, .5 * (1 - k / 16))
                cx.arc(x + rng.normal(0, 14), y + k * 3 + rng.normal(0, 3), 3 + 3 * rng.random(), 0, 6.3); cx.fill()
            for _ in range(3):
                bx = x + rng.choice([-1, 1]) * (28 + 8 * rng.random())
                blob(cx, bx, y + rng.normal(0, 20), 9 + 7 * rng.random(), (.62, .62, .58), (.3, .3, .3))
        cx.restore()
    river(0)
    for _ in range(140):
        x, y = rng.random() * W, rng.random() * H
        def grass(yy, x=x):
            cx.set_source_rgba(.45, .7, .28, .5)
            for k in range(5):
                a = -math.pi / 2 + (k - 2) * .3
                cx.move_to(x, yy); cx.line_to(x + 10 * math.cos(a), yy + 10 * math.sin(a))
            cx.set_line_width(2); cx.stroke()
        wrap(grass, y, 12)
    # Wildflowers and low shrubs scattered over the open ground.
    for _ in range(260):
        x, y = rng.random() * W, rng.random() * H
        c = [(1, 1, .92), (1, .85, .3), (.95, .55, .75)][rng.integers(3)]
        wrap(lambda yy, x=x, c=c: (cx.set_source_rgba(*c, .85), cx.arc(x, yy, 2.2, 0, 6.3), cx.fill()), y, 3)
    for _ in range(26):
        x, y = 200 + rng.random() * (W - 260), rng.random() * H
        tree(cx, rng, x, y, 12 + 9 * rng.random(), (.38, .66, .3), (.1, .3, .12))
    for x, y in sorted(edge_positions(rng, 46), key=lambda p: p[1]):
        if 40 < x < 180 and rng.random() < .55: x = 30  # keep the stream visible
        tree(cx, rng, x, y, 46 + 26 * rng.random(), (.32, .62, .26), (.07, .25, .1))
    surf.write_to_png(path)


def bamboo(path):
    rng = np.random.default_rng(22)
    surf = to_surface(ground(2, (.36, .4, .16), (.62, .62, .3), 120))
    cx = cairo.Context(surf)
    # Fallen leaves.
    for _ in range(420):
        x, y, a = rng.random() * W, rng.random() * H, rng.random() * 6.3
        def leaf(yy, x=x, a=a):
            cx.save(); cx.translate(x, yy); cx.rotate(a); cx.scale(1, .32)
            cx.set_source_rgba(.75, .66, .3, .45); cx.arc(0, 0, 9, 0, 6.3); cx.fill(); cx.restore()
        wrap(leaf, y, 10)
    for x, y in sorted(edge_positions(rng, 40, 170), key=lambda p: p[1]):
        size = 40 + 22 * rng.random()
        def clump(yy, x=x, size=size):
            cx.set_source_rgba(0, 0, 0, .25); cx.arc(x + 10, yy + 14, size, 0, 6.3); cx.fill()
            # Arching leaf sprays radiating from the clump.
            for k in range(22):
                a = rng.random() * 6.3; length = size * (.8 + .6 * rng.random())
                cx.save(); cx.translate(x, yy); cx.rotate(a)
                g = cairo.LinearGradient(0, 0, length, 0)
                g.add_color_stop_rgba(0, .3, .5, .12, .95); g.add_color_stop_rgba(1, .62, .78, .3, .9)
                cx.set_source(g); cx.move_to(0, 0)
                cx.curve_to(length * .4, -9, length * .8, -6, length, 0)
                cx.curve_to(length * .8, 6, length * .4, 9, 0, 0); cx.fill(); cx.restore()
            # Culm tops: rings seen from above.
            for k in range(9):
                a, d = rng.random() * 6.3, rng.random() * size * .35
                px, py = x + math.cos(a) * d, yy + math.sin(a) * d
                blob(cx, px, py, 6.5, (.82, .86, .45), (.42, .52, .16))
                cx.set_source_rgba(.25, .3, .08, .9); cx.set_line_width(1.6); cx.arc(px, py, 6.5, 0, 6.3); cx.stroke()
        wrap(clump, y, size * 1.6)
    # Dappled sunlight.
    for _ in range(60):
        x, y, r = rng.random() * W, rng.random() * H, 20 + 40 * rng.random()
        wrap(lambda yy, x=x, r=r: blob(cx, x, yy, r, (1, .95, .7), (1, .95, .7), .0) or blob(cx, x, yy, r * .7, (1, .96, .7), (1, .9, .6), .12), y, r)
    surf.write_to_png(path)


def caverns(path):
    rng = np.random.default_rng(33)
    surf = to_surface(ground(3, (.07, .11, .11), (.2, .25, .24), 110))
    cx = cairo.Context(surf)
    # Cracks in the stone floor.
    for _ in range(40):
        x, y = rng.random() * W, rng.random() * H
        def crack(yy, x=x):
            cx.set_source_rgba(0, 0, 0, .45); cx.set_line_width(1.5)
            px, py = x, yy; cx.move_to(px, py)
            for k in range(7):
                px += rng.normal(0, 12); py += rng.normal(0, 12); cx.line_to(px, py)
            cx.stroke()
        wrap(crack, y, 90)
    # Moss carpets.
    for _ in range(70):
        x, y, r = rng.random() * W, rng.random() * H, 14 + 34 * rng.random()
        wrap(lambda yy, x=x, r=r: blob(cx, x, yy, r, (.3, .55, .3), (.1, .3, .16), .75), y, r)
    # Cave walls: boulders crowding both edges.
    for x, y in sorted(edge_positions(rng, 70, 90), key=lambda p: p[1]):
        r = 30 + 30 * rng.random()
        wrap(lambda yy, x=x, r=r: (cx.set_source_rgba(0, 0, 0, .4), cx.arc(x + 8, yy + 10, r, 0, 6.3), cx.fill(),
                                  blob(cx, x, yy, r, (.38, .42, .42), (.1, .12, .13))), y, r + 12)
    # Glowing mushrooms and crystals.
    for _ in range(46):
        x = rng.choice([rng.random() * 170 + 20, W - 20 - rng.random() * 170]); y = rng.random() * H
        if rng.random() < .6:
            def shroom(yy, x=x):
                blob(cx, x, yy, 22, (.4, 1, .9), (.2, .8, .9), .0)
                g = cairo.RadialGradient(x, yy, 1, x, yy, 26); g.add_color_stop_rgba(0, .4, 1, .9, .45); g.add_color_stop_rgba(1, .2, .8, .9, 0)
                cx.set_source(g); cx.arc(x, yy, 26, 0, 6.3); cx.fill()
                for k in range(3): blob(cx, x + rng.normal(0, 6), yy + rng.normal(0, 6), 4 + 2 * rng.random(), (.85, 1, .95), (.2, .8, .8))
            wrap(shroom, y, 28)
        else:
            def crystal(yy, x=x):
                g = cairo.RadialGradient(x, yy, 1, x, yy, 30); g.add_color_stop_rgba(0, .75, .5, 1, .4); g.add_color_stop_rgba(1, .5, .3, 1, 0)
                cx.set_source(g); cx.arc(x, yy, 30, 0, 6.3); cx.fill()
                for k in range(4):
                    a = rng.random() * 6.3; l = 12 + 10 * rng.random()
                    cx.set_source_rgba(.8, .65, 1, .9)
                    cx.move_to(x, yy); cx.line_to(x + math.cos(a - .25) * l * .5, yy + math.sin(a - .25) * l * .5)
                    cx.line_to(x + math.cos(a) * l, yy + math.sin(a) * l); cx.line_to(x + math.cos(a + .25) * l * .5, yy + math.sin(a + .25) * l * .5)
                    cx.close_path(); cx.fill()
            wrap(crystal, y, 32)
    surf.write_to_png(path)


def firefly(path):
    rng = np.random.default_rng(44)
    surf = to_surface(ground(4, (.03, .07, .1), (.1, .17, .2), 140))
    cx = cairo.Context(surf)
    # Glowing flowers on the forest floor.
    for _ in range(90):
        x, y = rng.random() * W, rng.random() * H
        c = [(1, .45, .8), (.6, .5, 1), (.4, .9, 1)][rng.integers(3)]
        def flower(yy, x=x, c=c):
            g = cairo.RadialGradient(x, yy, 0, x, yy, 14); g.add_color_stop_rgba(0, *c, .7); g.add_color_stop_rgba(1, *c, 0)
            cx.set_source(g); cx.arc(x, yy, 14, 0, 6.3); cx.fill()
            for k in range(5):
                a = k * 1.256; cx.set_source_rgba(*c, .9); cx.arc(x + 4 * math.cos(a), yy + 4 * math.sin(a), 2.6, 0, 6.3); cx.fill()
        wrap(flower, y, 16)
    for x, y in sorted(edge_positions(rng, 44), key=lambda p: p[1]):
        tree(cx, rng, x, y, 46 + 26 * rng.random(), (.13, .28, .32), (.02, .08, .1), rim=(.7, .55, 1))
    # Fireflies drifting over everything.
    for _ in range(95):
        x, y, r = rng.random() * W, rng.random() * H, 1.4 + 1.8 * rng.random()
        def fly(yy, x=x, r=r):
            g = cairo.RadialGradient(x, yy, 0, x, yy, r * 6); g.add_color_stop_rgba(0, 1, .95, .45, .55); g.add_color_stop_rgba(1, 1, .9, .3, 0)
            cx.set_source(g); cx.arc(x, yy, r * 6, 0, 6.3); cx.fill()
            cx.set_source_rgba(1, 1, .8, 1); cx.arc(x, yy, r * .6, 0, 6.3); cx.fill()
        wrap(fly, y, r * 6)
    surf.write_to_png(path)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for i, paint in enumerate((shola, bamboo, caverns, firefly)):
        p = os.path.join(OUT, f'Forest{i}.png')
        paint(p)
        Image.open(p).convert('RGB').save(p, optimize=False)
        print(p)

"""Flipbook VFX sheet üreteci (numpy + Pillow + scipy).

Her sheet: 1536x1536, 3x3 hücre, 9 kare. RGB hep beyaz, şekil yalnızca alpha'da.
Koordinatlar hücre merkezine (pivot) göre, son piksel cinsinden, y yukarı. +X = efektin yönü.

Kullanım:  python vfx_sheets.py <çıktı klasörü> [Slash Hit ...]
"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

CELL, GRID, SS = 512, 3, 4
N = CELL * SS
HALF = CELL / 2
_ax = (np.arange(N, dtype=np.float32) + 0.5) / SS - HALF
X, Y = np.meshgrid(_ax, -_ax)

IMPACT_FILL = [26, 16, 72, 100, 90, 62, 34, 16, 6]
SLASH_FILL = [7, 56, 100, 93, 70, 45, 24, 11, 4]


# ── temel ────────────────────────────────────────────────────────────────────
def pol(deg, r):
    a = np.radians(deg)
    return np.array([np.cos(a) * r, np.sin(a) * r])


def raster(points):
    img = Image.new("L", (N, N), 0)
    ImageDraw.Draw(img).polygon([((x + HALF) * SS, (HALF - y) * SS) for x, y in points], fill=1)
    return np.asarray(img, dtype=bool)


def area(mask):
    return mask.sum() / SS**2


def bisect(make, target, lo, hi, steps=14):
    """make(p) alanı p ile artar; alanı hedefe en yakın p'yi bulur."""
    for _ in range(steps):
        mid = (lo + hi) / 2
        if area(make(mid)) < target: lo = mid
        else: hi = mid
    return make((lo + hi) / 2)


def bezier(p0, p1, p2, n=26):
    t = np.linspace(0, 1, n)[:, None]
    return (1 - t)**2 * p0 + 2 * t * (1 - t) * p1 + t**2 * p2


# ── siluetler ────────────────────────────────────────────────────────────────
def star(spikes, scale=1.0, squash=1.0, flat=False):
    """spikes: (açı, boy, sonraki vadinin oranı 0-1, vadi yarıçapı, önceki yan kalınlığı, sonraki yan kalınlığı).
    Yan kalınlığı 1'e yaklaştıkça kenar düzleşir, 0'a yaklaştıkça uç iğneleşir. squash < 1 sivrileri kısaltır.
    flat: ilk ve son sivri duvar boyunca (x=0) uzanır, aralarını düz bir kenar kapatır."""
    pts, val, n = [], valleys(spikes), len(spikes)
    for i, (a, L, _, _, w0, w1) in enumerate(spikes):
        near = [val[k][1] for k in ((i - 1) % n, i) if not (flat and k == n - 1)]
        base = sum(near) / len(near)
        tip, d = pol(a, base + (L - base) * squash), pol(a, 1)
        for k, w, first in ((i - 1, w0, True), (i, w1, False)):
            if flat and k % n == n - 1:
                pts.append(tip); continue
            va, vr = val[k]; v = pol(va, vr)
            along = v @ d
            # Kontrol noktası kenarın ortasından eksene doğru çekilir: gövdede kalın, uca doğru içbükey
            c = d * (along + (L * squash - along) * 0.36) + (v - along * d) * 0.64 * w
            pts.extend(bezier(v, c, tip) if first else bezier(tip, c, v)[1:-1])
    return np.array(pts) * scale


def valleys(spikes):
    out = []
    for i, (a, _, f, vr, _, _) in enumerate(spikes):
        b = spikes[(i + 1) % len(spikes)][0] + (360 if i == len(spikes) - 1 else 0)
        out.append((a + (b - a) * f, vr))
    return out


def lens(angle, l0, l1, width, bulge=0.45):
    """İki ucu iğne, düz kenarlı flaş çizgisi."""
    d = pol(angle, 1); nrm = np.array([-d[1], d[0]])
    p = -l0 + (l0 + l1) * bulge
    return np.array([-l0 * d, d * (p - 26) + nrm * width * 0.5, d * (p + 30) + nrm * width * 0.40,
                     l1 * d, d * (p + 20) - nrm * width * 0.5, d * (p - 40) - nrm * width * 0.38])


class Crescent:
    """Hilal: u=0 kuyruk (savurmanın başı), u=1 uç."""
    def __init__(s, a0, a1, r0, r1, width, peak, tail_pow=1.45):
        s.a0, s.a1, s.r0, s.r1, s.w, s.p, s.tp = a0, a1, r0, r1, width, peak, tail_pow

    def at(s, u, depth=0.0):
        """u konumunda, iç kenardan 'depth' kadar içeride (pivota doğru) nokta."""
        return pol(s.angle(u), s.outer(u) - s.thick(u) - depth)

    def angle(s, u): return s.a0 + (s.a1 - s.a0) * u
    def outer(s, u): return s.r0 + (s.r1 - s.r0) * u

    def profile(s, v, p, a=None):
        a = a or s.tp; b = a * (1 - p) / p
        return (v / p)**a * ((1 - v) / (1 - p))**b

    def thick(s, u): return s.w * s.profile(np.asarray(u, float), s.p)

    def points(s, u1=1.0, width=None, peak=None, power=None, n=220):
        u = np.linspace(0, u1, n)
        t = (width or s.w) * s.profile(u / u1, peak or s.p, power)
        a = np.radians(s.angle(u)); ro = s.outer(u); ri = ro - t
        out = np.stack([np.cos(a) * ro, np.sin(a) * ro], 1)
        inn = np.stack([np.cos(a) * ri, np.sin(a) * ri], 1)
        return np.concatenate([out, inn[::-1][1:-1]])


# ── erime alanı ──────────────────────────────────────────────────────────────
class Melt:
    """Her pikselin 'yenme zamanı'. Isırıklar yalnızca büyür, silinen yer geri gelmez."""
    def __init__(s, shape):
        s.shape = shape
        s.ys, s.xs = np.nonzero(shape)
        s.sl = (slice(max(s.ys.min() - 8, 0), s.ys.max() + 9), slice(max(s.xs.min() - 8, 0), s.xs.max() + 9))
        s.x, s.y, s.m = X[s.sl], Y[s.sl], shape[s.sl]
        s.t = np.full(s.m.shape, 1e9, np.float32)

    def bite(s, c, start, speed=1.0, stretch=1.0, rot=0.0, push=None):
        """Merkezi siluetin dışında, 'start' anında kenara değen eliptik ısırık."""
        def inside(q):
            ix, iy = int((q[0] + HALF) * SS), int((HALF - q[1]) * SS)
            return 0 <= ix < N and 0 <= iy < N and s.shape[iy, ix]
        if inside(c):
            if push is None: raise ValueError(f"ısırık merkezi siluetin içinde: {c}")
            k = next((k for k in range(4, 90, 4) if not inside(c + push * k)), None)
            if k is None: return  # komşu sivri çok yakın, yan ısırığa yer yok
            c = c + push * (k + 24)
            if inside(c): return
        a = np.radians(rot); dx, dy = s.x - c[0], s.y - c[1]
        e = np.hypot((dx * np.cos(a) + dy * np.sin(a)) / stretch, -dx * np.sin(a) + dy * np.cos(a))
        s.t = np.minimum(s.t, start + (e - e[s.m].min()) / speed)

    def void(s, corners, start, speed=1.0):
        """Pivotta büyüyen tek köşeli boşluk. corners: (açı, yarıçap); yarıçaplara 'start + 60/speed' anında ulaşır."""
        c = sorted(((a + 180) % 360 - 180, r) for a, r in corners)
        P = [pol(a, r) for a, r in c]
        th = np.degrees(np.arctan2(s.y, s.x)); g = np.full(s.x.shape, 1e9, np.float32)
        for i in range(len(c)):
            a0, a1 = c[i][0], c[(i + 1) % len(c)][0]
            sel = (th >= a0) & (th < a1) if i < len(c) - 1 else (th >= a0) | (th < a1)
            p, q = P[i], P[(i + 1) % len(c)]
            nrm = np.array([q[1] - p[1], p[0] - q[0]])
            g[sel] = (s.x[sel] * nrm[0] + s.y[sel] * nrm[1]) / (p @ nrm)
        s.t = np.minimum(s.t, start + g * 60 / speed)

    def frames(s, targets, peak_area, limits):
        """targets: yüzde. limits: karede kalabilecek en fazla parça. Arama yarı çözünürlükte, sonuç tam."""
        out, prev = [], s.m
        lt, H = s.t[::2, ::2], SS // 2
        for target, limit in zip(targets, limits):
            goal = peak_area * target / 100
            lo, hi, best, lp = 0.0, float(s.t[s.m].max()), None, prev[::2, ::2]
            for _ in range(15):
                mid = (lo + hi) / 2
                err = tidy(lp & (lt > mid), limit, H).sum() / H**2 - goal
                if best is None or abs(err) < abs(best[0]): best = (err, mid)
                if err > 0: lo = mid
                else: hi = mid
            prev = tidy(prev & (s.t > best[1]), limit, SS)
            full = np.zeros((N, N), bool); full[s.sl] = prev
            out.append(full)
        return out


_disk = lambda r: np.hypot(*np.mgrid[-r:r + 1, -r:r + 1]) <= r + 0.3


def tidy(mask, limit, ss, min_area=45, hair=0.6):
    """Kıl gibi bağları ve kırıntıları atar, en büyük 'limit' parçayı bırakır."""
    r = max(1, round(hair * ss))
    core = ndi.binary_erosion(mask, _disk(r))
    mask = mask & ndi.binary_dilation(core, _disk(r + 1), iterations=2)
    lab, n = ndi.label(mask)
    if n == 0: return mask
    size = np.bincount(lab.ravel())[1:] / ss**2
    keep = np.zeros(n + 1, bool)
    keep[[i + 1 for i in np.argsort(-size)[:limit] if size[i] >= min_area]] = True
    return keep[lab]


def whole(mask):
    """İğne ucunda kopan pikselleri atar: siluet tek parça kalır."""
    lab, n = ndi.label(mask)
    return lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1


# ── efektler ─────────────────────────────────────────────────────────────────
def impact(spikes, flash, core_squash, bites, void, limits=(1, 4, 7, 6, 5), flat=False):
    """flash: genişlik -> F1 çizgisinin noktaları."""
    peak = whole(raster(star(spikes, flat=flat))); A = area(peak)
    f1 = bisect(lambda w: raster(flash(w)), A * .26, 2, 160)
    f2 = bisect(lambda k: raster(star(spikes, k, core_squash, flat)), A * .16, .1, 1.2)
    f3 = bisect(lambda k: raster(star(spikes, k, flat=flat)), A * .72, .5, 1)
    m = Melt(peak)
    m.void(**void)
    for b in bites: m.bite(**b)
    return [whole(f1), whole(f2), whole(f3), peak] + m.frames(IMPACT_FILL[4:], A, limits)


def hollow(spikes, rng, along=(.44, .58), waist=(.50, .66), short=None, blunt=None):
    """Boşluğun köşeleri: sivrilerin içine doğru uzar, vadilerde dar kalır. Sivrilerden V biçimli kabuk kalır.
    short: kısa sivriler (< 180) için ayrı oran; derin oyulur ki sonda iri parça kalmasın.
    blunt: kısa sivrilere köşe açma, gövde yarıçapının bu oranında geç (testere dişi bırakmaz)."""
    out, val = [], valleys(spikes)
    for i, (a, L, *_) in enumerate(spikes):
        small, angle = L < 180, a + rng.uniform(-5, 5)
        if small and blunt: r = (val[i - 1][1] + val[i][1]) / 2 * rng.uniform(*blunt)
        else: r = L * rng.uniform(*(short if small and short else along))
        out.append((angle, r))
        out.append((val[i][0] + rng.uniform(-6, 6), val[i][1] * rng.uniform(*waist)))
    return out


def valley_bites(spikes, rng, offset=(40, 74), start=(4, 22), speed=(.55, .8), flank=.55, long=170, flat=False,
                 flank_start=(14, 40), flank_speed=(.4, .6)):
    """Her vadiye bir ısırık; uzun sivrilerin yanına, uca yakın birer tane daha (ucu inceltir, dikenleştirir)."""
    out = []
    for i, (va, vr) in enumerate(valleys(spikes)):
        if flat and i == len(spikes) - 1: continue  # duvar tarafı
        out.append(dict(c=pol(va, vr + rng.uniform(*offset)), start=rng.uniform(*start), speed=rng.uniform(*speed),
                        stretch=rng.uniform(1.0, 1.6), rot=va + rng.uniform(-30, 30)))
        for (a, L, *_), side in ((spikes[i], 1), (spikes[(i + 1) % len(spikes)], -1)):
            if L < long: continue
            q = pol(a, L * (flank + rng.uniform(-.07, .10))) + pol(a + 90 * side, rng.uniform(44, 62))
            out.append(dict(c=q, start=rng.uniform(*flank_start), speed=rng.uniform(*flank_speed),
                            stretch=rng.uniform(1.3, 1.9), rot=a + side * rng.uniform(0, 16), push=pol(a + 90 * side, 1)))
    return out


def make_hit():
    rng = np.random.default_rng(5)
    #          açı   boy  vadi  r   önceki/sonraki yan
    spikes = [(-14, 226, .42, 70, .92, .62),
              (30,   98, .42, 62, .85, .95),
              (71,  134, .30, 47, .62, .95),
              (163, 200, .62, 72, .98, .60),
              (207,  90, .50, 62, .80, .90),
              (262, 106, .50, 50, .80, .85)]
    return impact(spikes, lambda w: lens(-15, 216, 226, w), .50, valley_bites(spikes, rng), dict(corners=hollow(spikes, rng), start=0))


def make_finisher():
    rng = np.random.default_rng(3)
    spikes = [(-17, 240, .40, 104, 1.0, .60),
              (24,  120, .45, 78, .85, .92),
              (63,  178, .30, 66, .62, .95),
              (160, 238, .60, 108, 1.0, .58),
              (208, 110, .48, 76, .82, .92),
              (252, 136, .48, 68, .72, .90),
              (300,  98, .50, 86, .85, .90)]
    # Sol kanat geniş: iki yanından ayrıca ısırılır, ucu gövdeden kopup incelir
    wing = [dict(c=np.array([-96, 134]), start=14, speed=.90, stretch=1.25, rot=-10),
            dict(c=np.array([-158, -34]), start=20, speed=.85, stretch=1.30, rot=-28)]
    return impact(spikes, lambda w: lens(-18, 238, 240, w), .52,
                  valley_bites(spikes, rng, offset=(50, 96), start=(4, 24), flank_start=(34, 52)) + wing,
                  dict(corners=hollow(spikes, rng, (.40, .52), (.56, .72), (.66, .80)), start=0, speed=1.55))


def make_wall():
    """Pivot duvardaki temas noktası, +X duvardan dışarı. Şeklin duvar tarafı x=0'da düz."""
    rng = np.random.default_rng(14)
    spikes = [(-90, 134, .50, 92, 1.0, .80),
              (-49, 238, .56, 92, .96, .60),
              (-10, 124, .42, 96, .84, .92),
              (22,  238, .52, 98, .98, .58),
              (60,  166, .52, 84, .66, .92),
              (90,  206, .50, 70, .62, 1.0)]
    flash = lambda w: np.array([(0, -190), (w * .42, -52), (w * .5, 18), (w * .36, 78), (0, 226)])
    corners = [c for c in hollow(spikes, rng, (.42, .54), (.56, .70), blunt=(.78, .92)) if abs(c[0]) < 82]
    return impact(spikes, flash, .52, valley_bites(spikes, rng, offset=(46, 84), start=(4, 24), long=200, flat=True, flank_start=(30, 50)),
                  dict(corners=corners + [(-91, 66), (91, 58), (180, 50)], start=0, speed=1.35), flat=True)


def make_death():
    """Oyunda rastgele döner: ana eksen köşegende, hücrenin en uzun yerinde."""
    rng = np.random.default_rng(1)
    spikes = [(39,  296, .42, 128, 1.0, .60),
              (64,  168, .46, 116, .85, .92),
              (107, 236, .36, 98, .66, .92),
              (137, 146, .40, 108, .82, .92),
              (216, 284, .58, 134, 1.0, .58),
              (249, 158, .46, 112, .85, .92),
              (294, 222, .40, 94, .68, .94),
              (341, 154, .52, 116, .82, .90)]
    return impact(spikes, lambda w: lens(38, 288, 292, w), .52,
                  valley_bites(spikes, rng, offset=(64, 118), start=(4, 28), speed=(.6, .85), long=210, flank_start=(36, 60)),
                  dict(corners=hollow(spikes, rng, (.42, .54), (.56, .70), (.68, .82)), start=0, speed=1.2), limits=(1, 4, 7, 6, 6))


HUB = (78, 54)
#         konum derinlik öncelik uzama eğim
BITES = ((.14, 52, 10, 1.20, 12),
         (.33, 50, 30, 1.35, 20),
         (.52, 46, 44, 1.40, 22),
         (.70, 50, 42, 1.35, 20),
         (.86, 46, 38, 1.30, 16))


def make_slash():
    c = Crescent(a0=113, a1=-114, r0=205, r1=222, width=90, peak=.60)
    peak = whole(raster(c.points())); A = area(peak)
    f1 = bisect(lambda w: raster(c.points(.42, w, .55, 1.3)), A * .07, 2, 60)
    f2 = bisect(lambda u: raster(c.points(u, 78, .60, 1.4)), A * .56, .3, .95)

    # Ana ısırık: merkezi kuyruğa kaymış büyük daire. Kalan şekil hep iki ucu sivri bir hilaldir, ucu en son ölür.
    m = Melt(peak); hub = pol(HUB[0], HUB[1])
    front = lambda u: float(np.hypot(*(c.at(u) - hub)))
    first = min(front(u) for u in np.linspace(.05, .95, 40))
    m.bite(hub, 0)
    # Önden giden büyük yarıçaplı, sığ ısırıklar: hilali enine kesmez, aralarında iç kenara bakan dikenler bırakır
    for u, depth, lead, stretch, tilt in BITES:
        m.bite(c.at(u, depth), start=max(0, front(u) - first - lead), stretch=stretch, rot=c.angle(u) + 90 + tilt)
    return [whole(f1), whole(f2), peak] + m.frames(SLASH_FILL[3:], A, (1, 2, 3, 4, 5, 4))


EFFECTS = {"Slash": (make_slash, SLASH_FILL), "Hit": (make_hit, IMPACT_FILL), "FinisherHit": (make_finisher, IMPACT_FILL),
           "WallHit": (make_wall, IMPACT_FILL), "Death": (make_death, IMPACT_FILL)}


# ── çıktı + denetim ──────────────────────────────────────────────────────────
def downsample(mask):
    return np.rint(mask.reshape(CELL, SS, CELL, SS).mean((1, 3), dtype=np.float64) * 255).astype(np.uint8)


def build(name, out):
    make, targets = EFFECTS[name]
    masks = make(); cells = [downsample(m) for m in masks]
    sheet = np.full((CELL * GRID, CELL * GRID, 4), 255, np.uint8); sheet[..., 3] = 0
    for i, c in enumerate(cells):
        r, k = divmod(i, GRID); sheet[r * CELL:(r + 1) * CELL, k * CELL:(k + 1) * CELL, 3] = c
    path = os.path.join(out, f"{name}.png"); Image.fromarray(sheet, "RGBA").save(path, optimize=True)

    al = np.asarray(Image.open(path))[..., 3]; ok = True
    P = masks[targets.index(100)]; full = area(P)
    print(f"{name}: tepe alanı {full:.0f} px²")
    for i, m in enumerate(masks):
        r, k = divmod(i, GRID); c = al[r * CELL:(r + 1) * CELL, k * CELL:(k + 1) * CELL]
        ys, xs = np.nonzero(c); margin = min(ys.min(), xs.min(), CELL - 1 - ys.max(), CELL - 1 - xs.max())
        fill = c.sum() / 255 / full * 100
        _, parts = ndi.label(m); bg, _ = ndi.label(~m); small = np.sort(np.bincount(bg.ravel())[1:])[:-1] / SS**2
        holes = int((small >= 6).sum())  # iğne ucunda kapanan birkaç piksel delik sayılmaz
        edge = ndi.binary_dilation(c == 255, iterations=2) | ndi.binary_dilation(c == 0, iterations=1)
        semi = ((c > 0) & (c < 255)).mean() * 100
        after = i > targets.index(100)
        grow = int((m & ~masks[i - 1]).sum()) if after else 0
        bad = []
        if abs(fill - targets[i]) > .6: bad.append("DOLULUK")
        if margin < 24: bad.append("BOŞLUK")
        if grow: bad.append("GERİ GELDİ")
        if not after and parts != 1: bad.append("PARÇALI")
        if holes > (1 if targets is IMPACT_FILL and after else 0): bad.append("DELİK")
        ok &= not bad
        print(f"  F{i+1}: doluluk {fill:5.1f}/{targets[i]:<3} parça {parts} delik {holes} boşluk {margin:3d}px yarı saydam %{semi:.2f} {' '.join(bad)}{'  delik alanları ' + str([int(h) for h in small]) if 'DELİK' in bad else ''}")
    rgb = np.asarray(Image.open(path))[..., :3]
    print("  RGB tamamen beyaz:", bool((rgb == 255).all()), "| boyut", al.shape, "|", "TAMAM" if ok else "SORUN VAR")
    return path


if __name__ == "__main__":
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for n in (sys.argv[2:] or EFFECTS): build(n, out)

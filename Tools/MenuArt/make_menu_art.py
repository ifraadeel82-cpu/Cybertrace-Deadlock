"""
Makes the main-menu pictures and sounds for CYBERTRACE: DEADLOCK (all made for this project, no outside images).

  python Tools/MenuArt/make_menu_art.py

Writes Assets/Art/Menu/*.png and Assets/Audio/Menu/*.wav. Needs Pillow + numpy.
Fonts: Saira (title, SIL Open Font License, Tools/MenuArt/OFL_Saira.txt) and the Rajdhani / Share Tech Mono
fonts in Assets/Resources/Fonts (also SIL OFL).
"""
import math
import os
import random
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "Art", "Menu")
AUDIO = os.path.join(ROOT, "Assets", "Audio", "Menu")
FONTS = os.path.join(ROOT, "Assets", "Resources", "Fonts")
SAIRA = os.path.join(os.path.dirname(__file__), "Saira-Variable.ttf")
RAJ_B = os.path.join(FONTS, "Rajdhani-Bold.ttf")
RAJ_S = os.path.join(FONTS, "Rajdhani-SemiBold.ttf")
MONO = os.path.join(FONTS, "ShareTechMono-Regular.ttf")

CYAN = (39, 200, 232)
RED = (216, 60, 69)
rng = random.Random(7)
nrng = np.random.default_rng(7)


def saira(size, weight=900, width=112):
    f = ImageFont.truetype(SAIRA, size)
    try:
        f.set_variation_by_axes([weight, width])
    except Exception:
        pass
    return f


def shear(img, k):
    """Italic slant (k > 0 leans right)."""
    w, h = img.size
    extra = int(abs(k) * h)
    return img.transform((w + extra, h), Image.AFFINE, (1, k, -extra if k > 0 else 0, 0, 1, 0), Image.BICUBIC)


def text_layer(text, font, size_wh, pos, fill):
    layer = Image.new("RGBA", size_wh, (0, 0, 0, 0))
    ImageDraw.Draw(layer).text(pos, text, font=font, fill=fill)
    return layer


def save(img, name):
    img.save(os.path.join(ART, name))
    print("wrote", name, img.size)


# ---------------------------------------------------------------------------------------------- title

def title():
    W, H = 2048, 780
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    # Line 1: CYBERTRACE:  (cool white with cyan glow)
    f1 = saira(220, 900, 108)
    l1 = text_layer("CYBERTRACE:", f1, (W, 330), (70, -20), (225, 248, 255, 255))
    grad = np.linspace(0, 1, 330)[:, None]
    a = np.array(l1).astype(np.float32)
    a[..., 0] = 170 + 70 * grad.squeeze()[:, None]
    a[..., 1] = 236 + 14 * grad.squeeze()[:, None]
    a[..., 2] = 255
    l1 = Image.fromarray(a.clip(0, 255).astype(np.uint8))
    l1 = shear(l1, 0.2)

    # Line 2: DEADLOCK  (scratched white)
    f2 = saira(300, 900, 110)
    l2 = text_layer("DEADLOCK", f2, (W, 400), (110, -40), (236, 238, 240, 255))
    arr = np.array(l2).astype(np.float32)
    # grunge: horizontal scratches + speckle remove some alpha
    scratch = np.ones(arr.shape[:2], np.float32)
    for _ in range(220):
        y = nrng.integers(0, arr.shape[0]); x = nrng.integers(0, W - 200); ln = nrng.integers(30, 260)
        scratch[y:y + nrng.integers(1, 3), x:x + ln] *= nrng.uniform(0.15, 0.6)
    speck = nrng.random(arr.shape[:2]) < 0.035
    scratch[speck] *= 0.25
    shade = 0.78 + 0.22 * np.linspace(1, 0, arr.shape[0])[:, None]
    arr[..., 3] *= scratch
    arr[..., :3] *= shade[..., None]
    l2 = shear(Image.fromarray(arr.clip(0, 255).astype(np.uint8)), 0.2)

    # Red chromatic copy behind DEADLOCK
    red = Image.new("RGBA", l2.size, RED + (0,))
    red.putalpha(l2.split()[3].point(lambda v: int(v * 0.85)))
    glow_c = Image.new("RGBA", l1.size, CYAN + (0,))
    glow_c.putalpha(l1.split()[3].filter(ImageFilter.GaussianBlur(18)).point(lambda v: int(v * 0.75)))

    out.alpha_composite(glow_c, (0, 20))
    out.alpha_composite(l1, (0, 20))
    out.alpha_composite(red, (-10, 300))
    out.alpha_composite(l2, (0, 306))

    # Crosshair over the end of DEADLOCK
    d = ImageDraw.Draw(out)
    cx, cy, r = 1752, 520, 128
    ring = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring)
    rd.ellipse((cx - r, cy - r, cx + r, cy + r), outline=RED + (235,), width=9)
    rd.ellipse((cx - r * 0.55, cy - r * 0.55, cx + r * 0.55, cy + r * 0.55), outline=RED + (200,), width=4)
    rd.ellipse((cx - 14, cy - 14, cx + 14, cy + 14), fill=RED + (255,))
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        rd.line((cx + dx * r * 0.7, cy + dy * r * 0.7, cx + dx * r * 1.45, cy + dy * r * 1.45), fill=RED + (235,), width=6)
    glow = ring.filter(ImageFilter.GaussianBlur(10))
    out.alpha_composite(glow)
    out.alpha_composite(ring)

    # Glitch streaks
    for _ in range(26):
        y = rng.randint(40, H - 40)
        x0 = rng.randint(0, 600) if rng.random() < 0.6 else rng.randint(1200, 1800)
        ln = rng.randint(80, 520)
        col = RED if rng.random() < 0.55 else CYAN
        d.rectangle((x0, y, x0 + ln, y + rng.choice((1, 2, 3))), fill=col + (rng.randint(90, 200),))
    save(out, "Title.png")


# ---------------------------------------------------------------------------------------------- photos and board

def grainy_photo(w, h, kind, seed):
    r = np.random.default_rng(seed)
    base = Image.new("L", (w, h), 40)
    d = ImageDraw.Draw(base)
    # background gradient
    g = np.tile(np.linspace(30, 95, h)[:, None], (1, w)).astype(np.float32)
    base = Image.fromarray(g.astype(np.uint8))
    d = ImageDraw.Draw(base)
    if kind == "person":   # head-and-shoulders silhouette (no real person)
        cx = w * r.uniform(0.4, 0.6)
        d.ellipse((cx - w * 0.13, h * 0.18, cx + w * 0.13, h * 0.52), fill=18)
        d.rounded_rectangle((cx - w * 0.33, h * 0.5, cx + w * 0.33, h * 1.1), radius=int(w * 0.12), fill=14)
    elif kind == "corridor":
        for i in range(8):
            t = i / 8
            d.rectangle((w * (0.1 + 0.4 * t), h * (0.1 + 0.4 * t), w * (0.9 - 0.4 * t), h * (0.9 - 0.4 * t)), outline=int(120 - 60 * t), width=3)
        d.rectangle((w * 0.47, h * 0.45, w * 0.53, h * 0.62), fill=12)  # far figure
    elif kind == "office":
        for i in range(5):
            x = w * (0.08 + i * 0.19)
            d.rectangle((x, h * 0.55, x + w * 0.15, h * 0.62), fill=110)
            d.rectangle((x + w * 0.04, h * 0.4, x + w * 0.11, h * 0.54), fill=150)
        d.rectangle((0, h * 0.62, w, h), fill=50)
    elif kind == "building":
        for i in range(6):
            x = w * (0.05 + i * 0.16); top = h * r.uniform(0.15, 0.5)
            d.rectangle((x, top, x + w * 0.13, h), fill=int(r.uniform(20, 60)))
            for yy in np.arange(top + 10, h, 18):
                for xx in np.arange(x + 6, x + w * 0.13 - 6, 14):
                    if r.random() < 0.35:
                        d.rectangle((xx, yy, xx + 6, yy + 8), fill=int(r.uniform(150, 230)))
    else:  # document
        base = Image.new("L", (w, h), 210)
        d = ImageDraw.Draw(base)
        for yy in range(int(h * 0.12), int(h * 0.9), 22):
            d.rectangle((w * 0.1, yy, w * r.uniform(0.5, 0.9), yy + 7), fill=90)
        d.rectangle((w * 0.1, h * 0.35, w * 0.7, h * 0.42), fill=10)  # redacted bar
    arr = np.array(base).astype(np.float32)
    arr += r.normal(0, 14, arr.shape)                                # film grain
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.55 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    arr *= vig.clip(0.3, 1)
    img = Image.fromarray(arr.clip(0, 255).astype(np.uint8)).convert("RGB")
    framed = Image.new("RGB", (w + 36, h + 36), (232, 230, 222))      # white photo border
    framed.paste(img, (18, 18))
    return framed


def photos():
    kinds = ["person", "corridor", "office", "building", "document", "person"]
    for i, k in enumerate(kinds):
        save(grainy_photo(640, 440, k, 100 + i), f"Photo_{i + 1}.png")


def corkboard():
    W, H = 2048, 1400
    cork = nrng.normal(0, 1, (H // 4, W // 4))
    cork = np.array(Image.fromarray(((cork - cork.min()) / (np.ptp(cork)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)).astype(np.float32)
    speck = nrng.normal(0, 18, (H, W))
    base = np.stack([120 + cork * 0.25 + speck, 86 + cork * 0.18 + speck * 0.8, 52 + cork * 0.12 + speck * 0.6], -1)
    img = Image.fromarray(base.clip(0, 255).astype(np.uint8)).convert("RGBA")
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, W - 1, H - 1), outline=(40, 28, 18, 255), width=36)    # wooden frame

    kinds = ["person", "corridor", "person", "office", "document", "building", "person", "document"]
    spots = [(170, 140), (720, 120), (1290, 160), (1620, 520), (160, 640), (760, 620), (1240, 820), (420, 1010)]
    pins = []
    for i, ((x, y), k) in enumerate(zip(spots, kinds)):
        ph = grainy_photo(380, 270, k, 300 + i).convert("RGBA")
        ang = rng.uniform(-7, 7)
        ph = ph.rotate(ang, expand=True, resample=Image.BICUBIC)
        shadow = Image.new("RGBA", ph.size, (0, 0, 0, 0))
        shadow.putalpha(ph.split()[3].point(lambda v: int(v * 0.55)))
        img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(8)), (x + 10, y + 12))
        img.alpha_composite(ph, (x, y))
        pins.append((x + ph.size[0] // 2, y + 20))
    # sticky notes with short investigator words (no story facts)
    notes = [("MOTIVE?", (600, 470)), ("ACCESS\nLOGS", (1120, 560)), ("TIMELINE", (1660, 220)), ("WHO\nHAD\nACCESS?", (1000, 1080)), ("?", (1520, 1080))]
    font = ImageFont.truetype(RAJ_B, 54)
    for txt, (x, y) in notes:
        note = Image.new("RGBA", (220, 210), (236, 208, 92, 255))
        nd = ImageDraw.Draw(note)
        nd.multiline_text((22, 24), txt, font=font, fill=(40, 40, 60, 255), spacing=0)
        note = note.rotate(rng.uniform(-8, 8), expand=True, resample=Image.BICUBIC)
        img.alpha_composite(note, (x, y))
        pins.append((x + 100, y + 18))
    # red string between pins
    order = [0, 1, 2, 3, 6, 5, 4, 0]
    for a_, b_ in zip(order, order[1:]):
        d.line((pins[a_], pins[b_]), fill=(190, 20, 30, 255), width=5)
    for extra in ((1, 9), (5, 10), (6, 11), (2, 8)):
        if extra[1] < len(pins):
            d.line((pins[extra[0]], pins[extra[1]]), fill=(190, 20, 30, 255), width=5)
    for p in pins:
        d.ellipse((p[0] - 13, p[1] - 13, p[0] + 13, p[1] + 13), fill=(200, 25, 35, 255))
        d.ellipse((p[0] - 5, p[1] - 8, p[0] + 2, p[1] - 2), fill=(255, 150, 150, 255))
    save(img.convert("RGB"), "Corkboard.png")


def case_file():
    W, H = 1400, 1000
    arr = np.zeros((H, W, 3), np.float32)
    arr[...] = (196, 160, 104)
    arr += nrng.normal(0, 7, (H, W, 1))
    img = Image.fromarray(arr.clip(0, 255).astype(np.uint8)).convert("RGBA")
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, W - 1, H - 1), outline=(150, 118, 72, 255), width=10)
    d.polygon([(0, 0), (420, 0), (470, 60), (0, 60)], fill=(178, 142, 90, 255))     # tab
    f = ImageFont.truetype(MONO, 120)
    d.text((170, 260), "CASE FILE", font=f, fill=(42, 36, 30, 255))
    d.text((330, 400), "#001", font=f, fill=(42, 36, 30, 255))
    stamp = Image.new("RGBA", (620, 170), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stamp)
    sd.rounded_rectangle((6, 6, 614, 164), radius=18, outline=(196, 36, 40, 230), width=10)
    sd.text((48, 22), "TOP SECRET", font=ImageFont.truetype(RAJ_B, 118), fill=(196, 36, 40, 230))
    mask = (nrng.random((170, 620)) > 0.18).astype(np.uint8) * 255                  # worn ink
    sa = np.array(stamp); sa[..., 3] = np.minimum(sa[..., 3], mask); stamp = Image.fromarray(sa)
    img.alpha_composite(stamp.rotate(-14, expand=True, resample=Image.BICUBIC), (600, 560))
    save(img.convert("RGB"), "CaseFile.png")


# ---------------------------------------------------------------------------------------------- city, screens, fx

def skyline():
    W, H = 4096, 1024
    sky = np.zeros((H, W, 3), np.float32)
    t = np.linspace(0, 1, H)[:, None]
    sky[...] = 0
    sky[..., 0] = 6 + 22 * t
    sky[..., 1] = 12 + 40 * t
    sky[..., 2] = 26 + 70 * t
    img = Image.fromarray(sky.clip(0, 255).astype(np.uint8)).convert("RGB")
    d = ImageDraw.Draw(img)
    for layer, (shade, hmin, hmax, win) in enumerate([(22, 250, 520, 0.18), (14, 380, 900, 0.3)]):
        x = -40
        while x < W:
            bw = rng.randint(90, 260)
            top = H - rng.randint(hmin, hmax)
            d.rectangle((x, top, x + bw, H), fill=(shade, shade + 4, shade + 12))
            if rng.random() < 0.25:
                d.rectangle((x + bw // 2 - 3, top - 90, x + bw // 2 + 3, top), fill=(shade, shade + 4, shade + 12))
                d.ellipse((x + bw // 2 - 7, top - 100, x + bw // 2 + 7, top - 86), fill=(255, 60, 60))
            for yy in range(top + 14, H - 10, 22 if layer else 18):
                for xx in range(x + 10, x + bw - 12, 16 if layer else 13):
                    if rng.random() < win:
                        c = rng.choice([(255, 214, 150), (190, 225, 255), (140, 200, 255), (255, 240, 210)])
                        k = rng.uniform(0.45, 1)
                        d.rectangle((xx, yy, xx + 7, yy + 9), fill=tuple(int(v * k) for v in c))
            x += bw + rng.randint(8, 40)
    haze = Image.new("RGB", (W, H), (40, 80, 120))
    mask = Image.fromarray((np.linspace(0, 70, H)[:, None] * np.ones((1, W))).astype(np.uint8))
    img = Image.composite(haze, img, mask)
    save(img, "Skyline.png")


def cctv_overlays():
    labels = ["CAM 01  LOBBY", "CAM 04  CHECKPOINT", "CAM 05  CORRIDOR", "CAM 06  CONFERENCE", "CAM 09  SERVER RACKS", "CAM 12  CEO OFFICE"]
    W, H = 1024, 576
    f = ImageFont.truetype(RAJ_B, 46)
    fm = ImageFont.truetype(MONO, 30)
    for i, lab in enumerate(labels):
        img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        a = np.zeros((H, W, 4), np.uint8)
        a[::4, :, 3] = 38                                 # scanlines
        yy, xx = np.mgrid[0:H, 0:W]
        vig = (((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
        a[..., 3] = np.maximum(a[..., 3], (vig.clip(0, 1.4) * 120).astype(np.uint8))
        img = Image.fromarray(a)
        d = ImageDraw.Draw(img)
        d.rectangle((24, 22, 24 + 20 + d.textlength(lab, font=f), 80), fill=(0, 0, 0, 150))
        d.text((34, 24), lab, font=f, fill=(235, 240, 245, 255))
        d.ellipse((W - 170, 34, W - 148, 56), fill=(230, 40, 40, 255))
        d.text((W - 138, 28), "REC", font=fm, fill=(235, 240, 245, 255))
        for (x, y, sx, sy) in ((18, 18, 1, 1), (W - 18, 18, -1, 1), (18, H - 18, 1, -1), (W - 18, H - 18, -1, -1)):
            d.line((x, y, x + 50 * sx, y), fill=(230, 235, 240, 200), width=3)
            d.line((x, y, x, y + 50 * sy), fill=(230, 235, 240, 200), width=3)
        save(img, f"CctvOverlay_{i + 1}.png")


def noise():
    n = (nrng.random((256, 256)) * 255).astype(np.uint8)
    rows = (nrng.random((256, 1)) * 255).astype(np.uint8)
    n = ((n.astype(np.int32) + np.repeat(rows, 256, 1)) // 2).astype(np.uint8)
    save(Image.fromarray(n).convert("RGB"), "Noise.png")


def dust():
    s = 64
    yy, xx = np.mgrid[0:s, 0:s]
    d = np.sqrt((xx - s / 2 + 0.5) ** 2 + (yy - s / 2 + 0.5) ** 2) / (s / 2)
    a = (np.clip(1 - d, 0, 1) ** 2 * 255).astype(np.uint8)
    img = np.dstack([np.full((s, s), 255, np.uint8)] * 3 + [a])
    save(Image.fromarray(img), "Dust.png")


def laptop_screen():
    W, H = 1280, 800
    a = np.zeros((H, W, 3), np.float32)
    t = np.linspace(0, 1, H)[:, None]
    a[..., 0] = 6 + 6 * t; a[..., 1] = 14 + 14 * t; a[..., 2] = 26 + 22 * t
    img = Image.fromarray(a.astype(np.uint8)).convert("RGBA")
    d = ImageDraw.Draw(img)
    for x in range(0, W, 40):
        d.line((x, 0, x, H), fill=(20, 60, 80, 90))
    for y in range(0, H, 40):
        d.line((0, y, W, y), fill=(20, 60, 80, 90))
    cx, cy = W // 2, H // 2 - 30
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    tri = [(cx, cy - 150), (cx + 170, cy + 140), (cx - 170, cy + 140)]
    gd.polygon(tri, outline=CYAN + (255,), width=18)
    inner = [(cx, cy - 60), (cx + 80, cy + 85), (cx - 80, cy + 85)]
    gd.polygon(inner, outline=CYAN + (255,), width=10)
    gd.ellipse((cx - 16, cy + 20, cx + 16, cy + 52), fill=CYAN + (255,))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(14)))
    img.alpha_composite(glow)
    f = ImageFont.truetype(RAJ_B, 54)
    txt = "CYBERTRACE  //  SECURE TERMINAL"
    d.text(((W - d.textlength(txt, font=f)) / 2, cy + 200), txt, font=f, fill=(170, 230, 245, 255))
    fm = ImageFont.truetype(MONO, 26)
    d.text((40, 30), "SESSION: INVESTIGATOR", font=fm, fill=(110, 170, 190, 255))
    d.text((W - 300, 30), "LINK: ENCRYPTED", font=fm, fill=(110, 170, 190, 255))
    for i in range(14):
        d.rectangle((40 + i * 86, H - 70, 40 + i * 86 + 60, H - 70 + rng.randint(6, 40)), fill=CYAN + (150,))
    save(img.convert("RGB"), "Screen_MenuLaptop.png")


# ---------------------------------------------------------------------------------------------- sounds

SR = 44100


def write_wav(name, samples):
    samples = np.clip(samples, -1, 1)
    data = (samples * 32767).astype(np.int16)
    with wave.open(os.path.join(AUDIO, name), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print("wrote", name, round(len(samples) / SR, 2), "s")


def env(n, attack=0.005, release=0.1):
    t = np.arange(n) / SR
    e = np.minimum(1, t / max(attack, 1e-4)) * np.exp(-t / max(release, 1e-4))
    return e


def sounds():
    t = lambda s: np.arange(int(SR * s)) / SR
    # boot blip: short terminal beep
    b = np.sin(2 * np.pi * 1320 * t(0.07)) * env(int(SR * 0.07), 0.002, 0.03) * 0.35
    write_wav("boot_blip.wav", b)
    # menu move: soft tick
    m = np.sin(2 * np.pi * 2200 * t(0.04)) * env(int(SR * 0.04), 0.001, 0.012) * 0.3
    write_wav("menu_move.wav", m)
    # menu select: two rising tones
    s1 = np.sin(2 * np.pi * 880 * t(0.08)) * env(int(SR * 0.08), 0.002, 0.05)
    s2 = np.sin(2 * np.pi * 1320 * t(0.14)) * env(int(SR * 0.14), 0.002, 0.08)
    write_wav("menu_select.wav", np.concatenate([s1, s2]) * 0.32)
    # glitch: bit-crushed noise bursts
    n = nrng.uniform(-1, 1, int(SR * 0.45))
    gate = np.repeat(nrng.random(45) < 0.6, int(SR * 0.01))[: len(n)]
    crushed = np.round(n * 4) / 4 * gate
    buzz = np.sign(np.sin(2 * np.pi * 110 * t(0.45))) * 0.3 * gate
    write_wav("glitch.wav", (crushed * 0.5 + buzz) * np.linspace(1, 0.3, len(n)) * 0.6)
    # alarm hit: breach alert, two-tone x2
    parts = []
    for f in (980, 740, 980, 740):
        parts.append(np.sign(np.sin(2 * np.pi * f * t(0.18))) * 0.25 * env(int(SR * 0.18), 0.003, 0.5))
    write_wav("breach_alarm.wav", np.concatenate(parts))
    # title hit: low boom + noise riser before it
    rn = int(SR * 1.2)
    riser = nrng.uniform(-1, 1, rn)
    k = np.linspace(0.02, 0.6, rn)
    filt = np.zeros(rn); acc = 0.0
    for i in range(rn):
        acc += k[i] * (riser[i] - acc)
        filt[i] = acc
    riser = filt * np.linspace(0, 0.6, rn) ** 2
    bt = t(2.2)
    boom = np.sin(2 * np.pi * (55 * bt + 20 * (1 - np.exp(-bt * 8)) / 8)) * np.exp(-bt * 1.6) * 0.9
    boom += nrng.uniform(-1, 1, len(bt)) * np.exp(-bt * 18) * 0.25
    write_wav("title_hit.wav", np.concatenate([riser, boom]) * 0.8)


if __name__ == "__main__":
    os.makedirs(ART, exist_ok=True)
    os.makedirs(AUDIO, exist_ok=True)
    title(); photos(); corkboard(); case_file(); skyline(); cctv_overlays(); noise(); dust(); laptop_screen(); sounds()

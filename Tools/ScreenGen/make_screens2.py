"""Step 9 screen images (CYBERTRACE: DEADLOCK): green research terminals, the DEADLOCK Adaptive Defence System wall,
AI-lab screens, and tall seamless log strips that scroll on the server-room monitors (ScreenScroll.cs).
Run: python Tools/ScreenGen/make_screens2.py  -> Assets/Art/Screens/*.png  (needs Pillow). Made for this project."""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
from make_screens import OUT, MONO, SANS, SANSB, font, TEAL, NAVY, PANEL, TEXT, DIM

W, H = 1024, 576
GREEN = (95, 245, 130); GREEN_DIM = (40, 120, 62); GREEN_BG = (6, 20, 10)
JUNK = "!@#$%^&*()_+-=[]{};:'\",.<>/?\\|`~"


def glow(im, radius=2.2, amount=0.55):
    """Soft phosphor glow (blur added on top, done once at full size: images are small)."""
    blur = im.filter(ImageFilter.GaussianBlur(radius))
    return Image.blend(im, Image.eval(Image.blend(im, blur, 0.5), lambda v: min(255, int(v * 1.25))), amount)


def green_terminal(seed=11, title="RESEARCH TERMINAL // DEADLOCK"):
    rnd = random.Random(seed)
    im = Image.new("RGB", (W, H), GREEN_BG); d = ImageDraw.Draw(im)
    fh, f = font(MONO, 16), font(MONO, 15)
    d.rounded_rectangle([10, 8, W - 10, H - 8], 10, outline=GREEN_DIM, width=2)
    for i in range(5): d.rectangle([26 + i * 22, 24, 42 + i * 22, 38], fill=GREEN)
    d.text((148, 22), "(5/5)", font=f, fill=GREEN_DIM)
    for i, label in enumerate(["RESET", "*", "LOG"]):
        x = 210 + i * 78
        d.rounded_rectangle([x, 18, x + 64, 42], 5, outline=GREEN, width=2); d.text((x + 10, 22), label, font=f, fill=GREEN)
    d.text((W - 24 - d.textlength(title, font=fh), 22), title, font=fh, fill=(235, 210, 120))
    d.line([(14, 54), (W - 14, 54)], fill=GREEN_DIM, width=1)
    words = ["SIGNAL", "CIPHER", "VECTOR", "BRIDGE", "KERNEL", "SHADOW", "ORACLE", "BEACON", "MATRIX", "PROXY", "RELAY", "ANCHOR"]
    addr = 0xF000
    for col in range(2):
        for row in range(19):
            y = 66 + row * 26
            x = 28 + col * 380
            d.text((x, y), f"0x{addr:04X}", font=f, fill=GREEN_DIM)
            s = "".join(rnd.choice(JUNK) for _ in range(12))
            if rnd.random() < 0.28:
                w = rnd.choice(words); p = rnd.randrange(0, 12 - len(w) + 1); s = s[:p] + w + s[p + len(w):]
            d.text((x + 82, y), s, font=f, fill=GREEN)
            addr += 0x10
    d.rounded_rectangle([780, 62, W - 24, H - 22], 6, outline=GREEN_DIM, width=1)
    log = ["> SELECT CANDIDATE KEY.", "", "> RELAY", "  Entry denied.", "  Likeness=2", "", "> ANCHOR", "  Entry denied.",
           "  Likeness=4", "", "> SCANNING MEMORY...", "  3 MATCHES", "", "> _"]
    for i, line in enumerate(log): d.text((792, 74 + i * 24), line, font=f, fill=GREEN)
    for y in range(0, H, 3): d.line([(0, y), (W, y)], fill=(0, 0, 0), width=1)  # scanlines
    return glow(im)


def ads_wall():
    """The DEADLOCK Adaptive Defence System: the big status wall in the AI lab (aspect of the 6 x 2.1 m screen)."""
    w, h = 1920, 672
    rnd = random.Random(3)
    im = Image.new("RGB", (w, h), (6, 12, 22)); d = ImageDraw.Draw(im)
    big, mid, sm, mono = font(SANSB, 34), font(SANSB, 20), font(SANS, 16), font(MONO, 15)
    d.rectangle([0, 0, w, 54], fill=(4, 30, 40))
    d.text((24, 10), "DEADLOCK  \u2022  ADAPTIVE DEFENCE SYSTEM", font=big, fill=(0, 225, 220))
    d.text((w - 520, 16), "CORE v4.2   |   NODE: AI-LAB-01   |   OWNER: A. CROSS", font=sm, fill=DIM)
    # Left: protected network map
    d.rounded_rectangle([20, 72, 640, 650], 10, outline=(0, 120, 130), width=2)
    d.text((36, 82), "PROTECTED NETWORK", font=mid, fill=TEXT)
    nodes = [(330, 360)] + [(330 + int(220 * math.cos(a)), 360 + int(200 * math.sin(a))) for a in [i * 2 * math.pi / 9 for i in range(9)]]
    for n in nodes[1:]:
        d.line([nodes[0], n], fill=(0, 140, 150), width=2)
        for k in range(3):
            m = (n[0] + int(70 * math.cos(k * 2.1 + n[1])), n[1] + int(60 * math.sin(k * 2.1 + n[0])))
            d.line([n, m], fill=(20, 80, 95), width=1); d.ellipse([m[0] - 5, m[1] - 5, m[0] + 5, m[1] + 5], fill=(30, 110, 125))
    for i, n in enumerate(nodes):
        r = 26 if i == 0 else 12
        c = (0, 230, 220) if i == 0 else ((235, 80, 90) if i in (4, 7) else (0, 190, 180))
        d.ellipse([n[0] - r, n[1] - r, n[0] + r, n[1] + r], fill=c)
    d.text((282, 398), "CORE", font=mid, fill=(6, 12, 22))
    d.text((36, 616), "\u25cf secure   \u25cf isolated", font=sm, fill=DIM)
    # Middle: threat gauge and module states
    cx, cy = 960, 300
    d.arc([cx - 170, cy - 170, cx + 170, cy + 170], 135, 405, fill=(30, 50, 70), width=26)
    d.arc([cx - 170, cy - 170, cx + 170, cy + 170], 135, 135 + 270 * 0.37, fill=(235, 190, 70), width=26)
    d.text((cx - 70, cy - 40), "37%", font=font(SANSB, 64), fill=TEXT)
    d.text((cx - 74, cy + 40), "THREAT LEVEL", font=mid, fill=DIM)
    modules = [("Anomaly detection", "ACTIVE", (90, 210, 130)), ("Behaviour model", "LEARNING", (0, 210, 210)),
               ("Auto-containment", "ARMED", (235, 190, 70)), ("Integrity monitor", "ACTIVE", (90, 210, 130)),
               ("External data export", "REVIEW", (235, 80, 90))]
    for i, (k, v, c) in enumerate(modules):
        y = 500 + i * 30
        d.text((700, y), k, font=sm, fill=TEXT); d.text((1100, y), v, font=font(SANSB, 16), fill=c)
    # Right: live events + sparklines
    d.rounded_rectangle([1280, 72, w - 20, 650], 10, outline=(0, 120, 130), width=2)
    d.text((1296, 82), "LIVE EVENTS", font=mid, fill=TEXT)
    ev = ["blocked  port-scan  185.22.x.x", "quarantined  host IT-07 (policy)", "model update  epoch 4192",
          "verified  config hash  OK", "alert  unusual login  EXEC-02", "blocked  brute force  VPN-gw",
          "sync  server facility  OK", "learning  baseline traffic", "flagged  outbound transfer", "ok  integrity scan 100%"]
    for i, e in enumerate(ev):
        t = f"22:{14 + i:02}:{rnd.randrange(60):02}"
        col = (235, 80, 90) if ("alert" in e or "flagged" in e) else (150, 170, 195)
        d.text((1296, 122 + i * 30), t, font=mono, fill=DIM); d.text((1400, 122 + i * 30), e, font=mono, fill=col)
    for s in range(2):
        base = 500 + s * 70
        d.text((1296, base - 22), ["CPU load", "Inspected packets / s"][s], font=sm, fill=DIM)
        pts = [(1296 + i * 9, base + 30 - 26 * (0.5 + 0.4 * math.sin(i * 0.31 + s * 2) + 0.15 * rnd.random())) for i in range(64)]
        d.line(pts, fill=TEAL if s == 0 else (120, 160, 255), width=2)
    return glow(im, 2.5, 0.35)


def ai_training():
    rnd = random.Random(21)
    im = Image.new("RGB", (W, H), (10, 14, 24)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 34], fill=(16, 22, 36)); d.text((14, 8), "DEADLOCK  \u2022  model training  \u2022  run 4192", font=font(SANSB, 17), fill=TEXT)
    d.rounded_rectangle([16, 48, 640, 400], 8, fill=PANEL)
    d.text((30, 58), "Loss / accuracy (epochs)", font=font(SANS, 14), fill=DIM)
    loss = [(40 + i * 5.8, 110 + 260 * (1 - math.exp(-i / 22)) * 0 + 360 - 250 * (1 - math.exp(-i / 18)) - 8 * rnd.random()) for i in range(100)]
    acc = [(40 + i * 5.8, 380 - 280 * (1 - math.exp(-i / 25)) + 6 * rnd.random()) for i in range(100)]
    d.line([(x, 470 - (y - 110)) for x, y in loss], fill=(235, 120, 90), width=3)
    d.line(acc, fill=TEAL, width=3)
    stats = [("Epoch", "4192 / 5000"), ("Accuracy", "98.7 %"), ("Val. loss", "0.031"), ("GPU", "4 x 92 %"), ("ETA", "01:12:40")]
    for i, (k, v) in enumerate(stats):
        y = 50 + i * 68
        d.rounded_rectangle([660, y, W - 16, y + 58], 8, fill=PANEL)
        d.text((676, y + 8), k, font=font(SANS, 14), fill=DIM); d.text((676, y + 26), v, font=font(SANSB, 22), fill=TEXT)
    d.rounded_rectangle([16, 414, 640, 560], 8, fill=PANEL)
    for g in range(4):
        y = 430 + g * 32
        d.text((30, y), f"GPU{g}", font=font(MONO, 14), fill=DIM)
        d.rectangle([90, y + 2, 600, y + 18], fill=(30, 40, 60)); d.rectangle([90, y + 2, 90 + int(510 * (0.85 + 0.12 * rnd.random())), y + 18], fill=(0, 170, 170))
    return im


def ai_model():
    rnd = random.Random(5)
    im = Image.new("RGB", (W, H), (8, 12, 22)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 34], fill=(16, 22, 36)); d.text((14, 8), "DEADLOCK  \u2022  threat model  \u2022  live inference", font=font(SANSB, 17), fill=TEXT)
    layers = [6, 9, 9, 7, 3]
    pos = [[(80 + li * 150, 70 + (440 / (n + 1)) * (k + 1)) for k in range(n)] for li, n in enumerate(layers)]
    for a, b in zip(pos, pos[1:]):
        for p in a:
            for q in b:
                if rnd.random() < 0.55: d.line([p, q], fill=(25, 70 + rnd.randrange(60), 90), width=1)
    for li, layer in enumerate(pos):
        for p in layer:
            c = (0, 210, 200) if li < 4 else [(90, 210, 130), (235, 190, 70), (235, 80, 90)][layer.index(p)]
            d.ellipse([p[0] - 10, p[1] - 10, p[0] + 10, p[1] + 10], fill=c)
    for i, lab in enumerate(["benign  0.91", "suspicious  0.07", "malicious  0.02"]):
        d.text((700, pos[-1][i][1] - 9), lab, font=font(MONO, 15), fill=TEXT)
    d.rounded_rectangle([700, 380, W - 16, 560], 8, fill=PANEL)
    for i in range(6):
        d.text((714, 392 + i * 26), f"req {48120 + i}  {rnd.choice(['benign', 'benign', 'suspicious'])}  {rnd.randrange(3, 19)} ms",
               font=font(MONO, 14), fill=DIM if i % 2 else TEXT)
    return im


def log_strip(kind, seed):
    """Tall seamless log (64 lines of 32 px): scrolls forever on a monitor without a visible jump."""
    rnd = random.Random(seed)
    w, lh, n = 1024, 32, 64
    im = Image.new("RGB", (w, lh * n), (6, 10, 16)); d = ImageDraw.Draw(im)
    f = font(MONO, 17)
    msgs = {
        "server": [("INFO", "replication shard-%02d synced  (%d ms)"), ("INFO", "backup job %04d chunk ok"), ("WARN", "disk latency node-%02d %d ms"),
                   ("INFO", "health check rack-%02d  OK  (%d ms)"), ("INFO", "auth service: token refreshed  (%d)"), ("ERR ", "retry write volume-%02d (%d)")],
        "system": [("INFO", "kernel: eth%d link up 10Gb/s  (%d)"), ("INFO", "cron[%d]: rotate logs  %d files"), ("WARN", "fw: dropped inbound port %d  (%d)"),
                   ("INFO", "sshd[%d]: session closed  user svc%02d"), ("INFO", "ids: signature db v%d  loaded %d rules"), ("ERR ", "ids: blocked %d.%d.x.x  brute force")],
        "ai": [("INFO", "deadlock.core: epoch %d  loss 0.0%02d"), ("INFO", "inference batch %d  %d ms"), ("WARN", "anomaly score %d.%02d above baseline"),
               ("INFO", "policy update %d  applied to %d nodes"), ("INFO", "feature store sync  %d / %d"), ("ERR ", "containment: host %d isolated  (%d)")],
    }[kind]
    colours = {"INFO": (120, 200, 150), "WARN": (235, 190, 80), "ERR ": (235, 90, 90)}
    for i in range(n):
        lvl, msg = rnd.choice(msgs)
        t = f"{(i * 7) // 60 % 24:02}:{(i * 7) % 60:02}:{rnd.randrange(60):02}.{rnd.randrange(1000):03}"
        y = i * lh + 6
        d.text((16, y), t, font=f, fill=(90, 110, 130))
        d.text((190, y), lvl, font=f, fill=colours[lvl])
        args = (rnd.randrange(1, 99), rnd.randrange(2, 400))[:msg.count("%")]
        d.text((250, y), msg % args, font=f, fill=(185, 200, 215))
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    jobs = [("Screen_Terminal", lambda: green_terminal(11)), ("Screen_Terminal2", lambda: green_terminal(29, "RESEARCH TERMINAL // CONFIG VAULT")),
            ("Screen_ADS", ads_wall), ("Screen_AITraining", ai_training), ("Screen_AIModel", ai_model),
            ("Log_Server", lambda: log_strip("server", 1)), ("Log_System", lambda: log_strip("system", 2)), ("Log_AI", lambda: log_strip("ai", 3))]
    for name, fn in jobs:
        fn().save(os.path.join(OUT, name + ".png"))
        print("wrote", name)

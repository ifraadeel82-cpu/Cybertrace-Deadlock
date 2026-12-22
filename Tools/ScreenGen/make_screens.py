"""Generates the computer-screen images used on the office monitors (CYBERTRACE: DEADLOCK).
Run: python Tools/ScreenGen/make_screens.py  -> Assets/Art/Screens/*.png  (needs Pillow). Made for this project."""
import math, os, random
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Screens")
W, H = 1024, 576
MONO = "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf"
SANS = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
SANSB = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
def font(path, size):
    try: return ImageFont.truetype(path, size)
    except OSError: return ImageFont.load_default()
TEAL = (0, 200, 200); NAVY = (14, 22, 38); PANEL = (24, 34, 54); TEXT = (205, 215, 230); DIM = (120, 135, 160)
rnd = random.Random(7)

def titlebar(d, title):
    d.rectangle([0, 0, W, 34], fill=(10, 16, 28))
    d.text((14, 8), title, font=font(SANSB, 17), fill=TEXT)
    for i, c in enumerate([(230, 90, 90), (230, 190, 80), (90, 200, 120)]):
        d.ellipse([W - 80 + i * 22, 11, W - 68 + i * 22, 23], fill=c)

def code_editor():
    im = Image.new("RGB", (W, H), (22, 26, 34)); d = ImageDraw.Draw(im)
    titlebar(d, "netmon_agent.py  -  NEXUS DevStudio")
    d.rectangle([0, 34, 190, H], fill=(28, 33, 44))
    f = font(MONO, 14)
    for i, n in enumerate(["src", "  netmon_agent.py", "  packet_rules.py", "  alerts.py", "tests", "  test_rules.py", "README.md"]):
        d.text((12, 48 + i * 22), n, font=f, fill=TEXT if i == 1 else DIM)
    cols = [(198, 120, 221), (97, 175, 239), (152, 195, 121), (229, 192, 123), (171, 178, 191), (224, 108, 117)]
    lines = ["import socket, time", "from alerts import notify", "", "class TrafficMonitor:",
             "    def __init__(self, threshold=0.82):", "        self.threshold = threshold", "        self.window = []", "",
             "    def inspect(self, packet):", "        score = self.rules.match(packet)", "        if score > self.threshold:",
             "            notify('SOC', packet.src, score)", "        self.window.append(score)", "",
             "    def report(self):", "        avg = sum(self.window) / len(self.window)", "        return f'avg risk {avg:.2f}'"]
    for i, line in enumerate(lines):
        y = 46 + i * 24
        d.text((200, y), f"{i + 1:>3}", font=f, fill=(80, 90, 110))
        x = 246
        for word in line.split(" "):
            c = cols[0] if word in ("import", "from", "class", "def", "return", "if") else cols[rnd.randrange(1, len(cols))] if word else TEXT
            d.text((x, y), word + " ", font=f, fill=c); x += d.textlength(word + " ", font=f)
    d.rectangle([246, 46 + 10 * 24, 250, 46 + 10 * 24 + 18], fill=(230, 230, 230))  # caret
    return im

def dashboard(title="NEXUS NETWORK OPERATIONS"):
    im = Image.new("RGB", (W, H), NAVY); d = ImageDraw.Draw(im)
    titlebar(d, title)
    fb, fs = font(SANSB, 30), font(SANS, 14)
    for i, (k, v, c) in enumerate([("Active nodes", "1,284", TEAL), ("Threats blocked", "312", (90, 200, 120)),
                                   ("Open alerts", "7", (230, 90, 90)), ("Uptime", "99.98%", TEXT)]):
        x = 16 + i * 252
        d.rounded_rectangle([x, 48, x + 238, 128], 8, fill=PANEL)
        d.text((x + 14, 58), k, font=fs, fill=DIM); d.text((x + 14, 80), v, font=fb, fill=c)
    d.rounded_rectangle([16, 142, 620, 560], 8, fill=PANEL)
    d.text((30, 152), "Traffic (Gbit/s), last 60 min", font=fs, fill=DIM)
    for s, c in ((0, TEAL), (1.7, (230, 120, 90))):
        pts = [(34 + i * 9.6, 470 - 120 * (0.5 + 0.35 * math.sin(i * 0.22 + s) + 0.12 * rnd.random()) - s * 40) for i in range(61)]
        d.line(pts, fill=c, width=3)
    for gx in range(34, 620, 96): d.line([(gx, 180), (gx, 540)], fill=(40, 52, 76))
    d.rounded_rectangle([636, 142, 1008, 560], 8, fill=PANEL)
    d.text((650, 152), "Network map", font=fs, fill=DIM)
    nodes = [(820, 350)] + [(820 + 130 * math.cos(a), 350 + 130 * math.sin(a)) for a in [i * math.pi / 4 for i in range(8)]]
    for n in nodes[1:]: d.line([nodes[0], n], fill=(50, 90, 110), width=2)
    for i, (x, y) in enumerate(nodes):
        c = (230, 90, 90) if i == 5 else TEAL
        d.ellipse([x - 12, y - 12, x + 12, y + 12], fill=c)
    return im

def security_log():
    im = Image.new("RGB", (W, H), (6, 10, 8)); d = ImageDraw.Draw(im)
    titlebar(d, "soc-terminal  -  intrusion detection log")
    f = font(MONO, 15)
    for i in range(21):
        h, m, s = 9 + i // 9, (i * 7) % 60, (i * 13) % 60
        ip = f"10.4.{rnd.randrange(1, 254)}.{rnd.randrange(1, 254)}"
        kind = rnd.choice(["ALLOW tcp/443", "ALLOW tcp/22 ", "DENY  udp/53 ", "ALLOW tcp/443", "WARN  tcp/8443"])
        c = (230, 90, 90) if "DENY" in kind else (230, 190, 80) if "WARN" in kind else (90, 220, 120)
        d.text((14, 44 + i * 24), f"[{h:02}:{m:02}:{s:02}] {kind}  {ip:<16} -> core-fw-0{rnd.randrange(1, 4)}  ok", font=f, fill=c)
    d.text((14, 44 + 21 * 24), "soc@nexus:~$ _", font=f, fill=(90, 220, 120))
    return im

def spreadsheet():
    im = Image.new("RGB", (W, H), (245, 246, 248)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 34], fill=(32, 110, 70)); d.text((14, 8), "Q3_Budget_Review.xlsx", font=font(SANSB, 17), fill=(255, 255, 255))
    f = font(SANS, 14)
    heads = ["Department", "Budget", "Spent", "Remaining", "Status"]
    for c, h in enumerate(heads): d.text((20 + c * 196, 46), h, font=font(SANSB, 14), fill=(40, 40, 40))
    for r in range(18):
        y = 74 + r * 27
        d.line([(10, y - 4), (W - 10, y - 4)], fill=(215, 218, 222))
        budget = rnd.randrange(40, 400) * 1000; spent = int(budget * rnd.uniform(0.3, 1.05))
        row = [rnd.choice(["IT Security", "Research", "Operations", "Facilities", "Legal", "HR"]), f"${budget:,}", f"${spent:,}",
               f"${budget - spent:,}", "Over" if spent > budget else "OK"]
        for c, v in enumerate(row):
            d.text((20 + c * 196, y), v, font=f, fill=(200, 50, 50) if v == "Over" else (50, 50, 50))
    return im

def inbox():
    im = Image.new("RGB", (W, H), (250, 250, 252)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 34], fill=(20, 60, 110)); d.text((14, 8), "NEXUS Mail", font=font(SANSB, 17), fill=(255, 255, 255))
    d.rectangle([0, 34, 200, H], fill=(236, 239, 244))
    for i, n in enumerate(["Inbox (12)", "Sent", "Drafts", "Archive"]): d.text((16, 50 + i * 28), n, font=font(SANS, 15), fill=(40, 40, 60))
    subj = ["Weekly patch schedule", "Re: firewall change request", "Team lunch on Friday", "Access review reminder",
            "Server room maintenance window", "Re: quarterly report draft", "New laptop delivery", "Training: phishing awareness",
            "Re: VPN certificates", "Meeting notes", "Badge reader offline (Floor 2)", "Re: budget approval"]
    for i, s in enumerate(subj):
        y = 46 + i * 43
        d.rectangle([210, y, W - 10, y + 38], fill=(255, 255, 255) if i % 2 else (243, 246, 251))
        d.text((222, y + 4), rnd.choice(["IT Helpdesk", "Facilities", "Security Ops", "Finance", "HR"]), font=font(SANSB, 13), fill=(30, 30, 50))
        d.text((222, y + 20), s, font=font(SANS, 13), fill=(80, 80, 100))
        d.text((W - 90, y + 4), f"{8 + i // 3}:{(i * 11) % 60:02} AM", font=font(SANS, 12), fill=(120, 120, 140))
    return im

def cctv():
    im = Image.new("RGB", (W, H), (0, 0, 0)); d = ImageDraw.Draw(im)
    names = ["CAM 01 LOBBY", "CAM 02 ENTRANCE", "CAM 03 CORRIDOR", "CAM 04 SERVER ROOM"]
    for i in range(4):
        x, y = (i % 2) * 512, (i // 2) * 288
        for k in range(288):
            g = int(30 + 40 * (k / 288) + rnd.randrange(0, 8))
            d.line([(x, y + k), (x + 511, y + k)], fill=(g, g + 4, g))
        d.rectangle([x + 60, y + 120, x + 450, y + 280], outline=(90, 95, 90), width=3)
        d.text((x + 10, y + 8), names[i], font=font(MONO, 16), fill=(230, 230, 230))
        d.text((x + 360, y + 8), "REC", font=font(MONO, 16), fill=(230, 60, 60))
        d.rectangle([x, y, x + 511, y + 287], outline=(20, 20, 20), width=4)
    return im

def lock_screen():
    im = Image.new("RGB", (W, H), (8, 14, 26)); d = ImageDraw.Draw(im)
    for k in range(H): d.line([(0, k), (W, k)], fill=(8, 14 + k // 40, 26 + k // 20))
    d.text((W // 2, 200), "NEXUS CYBERDEFENSE", font=font(SANSB, 40), fill=TEAL, anchor="mm")
    d.text((W // 2, 250), "This workstation is locked.", font=font(SANS, 20), fill=TEXT, anchor="mm")
    d.rounded_rectangle([W // 2 - 160, 300, W // 2 + 160, 340], 6, fill=(30, 42, 64))
    d.text((W // 2 - 145, 310), "Password", font=font(SANS, 16), fill=DIM)
    return im

def visitor_log():
    im = Image.new("RGB", (W, H), (248, 249, 251)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 34], fill=(0, 120, 125)); d.text((14, 8), "Front Desk  -  Visitor Log", font=font(SANSB, 17), fill=(255, 255, 255))
    heads = ["Time in", "Visitor", "Company", "Host", "Badge"]
    for c, h in enumerate(heads): d.text((20 + c * 196, 46), h, font=font(SANSB, 14), fill=(40, 40, 40))
    for r in range(15):
        y = 76 + r * 31
        d.line([(10, y - 5), (W - 10, y - 5)], fill=(220, 222, 226))
        row = [f"{8 + r // 3}:{(r * 17) % 60:02}", rnd.choice(["J. Moreno", "A. Patel", "K. Osei", "L. Novak", "S. Kim"]),
               rnd.choice(["Courier", "Auditor", "Contractor", "Vendor", "Interview"]), rnd.choice(["Facilities", "IT", "HR", "Finance"]),
               f"V-{100 + r}"]
        for c, v in enumerate(row): d.text((20 + c * 196, y), v, font=font(SANS, 14), fill=(50, 50, 50))
    return im

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, fn in [("Screen_Code", code_editor), ("Screen_Dashboard", dashboard), ("Screen_SecurityLog", security_log),
                     ("Screen_Spreadsheet", spreadsheet), ("Screen_Inbox", inbox), ("Screen_CCTV", cctv),
                     ("Screen_Locked", lock_screen), ("Screen_VisitorLog", visitor_log)]:
        fn().save(os.path.join(OUT, name + ".png"))
        print("wrote", name)

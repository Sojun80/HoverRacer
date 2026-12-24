#!/usr/bin/env python3
"""Read a mark (the zip the game saves on F9 / right stick) and show where it is.

    python3 tools/marks/show_mark.py mark-....zip [more.zip ...]

Prints the mark's line, the last two seconds of driving (speed, inputs, pads, contacts),
and any sudden speed loss in the last 8 seconds. Writes <mark>-map.png beside the zip: the
track from above, the last 8 seconds coloured by speed, and the spot marked in red.
Needs Python 3 and Pillow.
"""
import json, sys, zipfile, os
from PIL import Image, ImageDraw

def colour(kmh):
    t = max(0.0, min(1.0, kmh / 320.0))
    return (int(40 + 215 * t), int(200 - 120 * t), int(255 - 200 * t))

def show(path):
    with zipfile.ZipFile(path) as z:
        data = json.loads(z.read("mark.json"))
    m, trail, lines = data["mark"], data["last_8_seconds"], data.get("track_line", {})
    print(f"== {os.path.basename(path)}")
    print(f"build {m['build']}  {m['track']} {m['route']}  lap {m['lap']} at {m['lap_time']} s")
    print(f"sample m{m['sample']} ({m['distance_m']} m along)  position {m['position']}")
    print(f"{m['speed_kmh']} km/h  heading {m['heading_deg']}  climb {m['climb_ms']} m/s  slide {m['slide_deg']}  drifting {m['drifting']}  in air {m['in_air']} ({m['pads_down']} pads down)")
    print(f"detail {m['detail']}  {m['fps']} fps  GPU {m['gpu_ms']} ms  {m['graphics_card']}  controller {m['controller']} {m['controller_name']}  engine {m['engine']}")
    if m.get("contacts"):
        print(f"touching now: {m['contacts']}")

    # Sudden speed losses: more than 40 km/h gone within a tenth of a second.
    for a, b in zip(trail, trail[6:]):
        if a["kmh"] - b["kmh"] > 40:
            print(f"  speed loss {a['kmh']:.0f} -> {b['kmh']:.0f} km/h at {b['t']:+.2f} s, pads {b['pads']}, contacts: {b['contacts'] or 'none'}")
            break
    print("  last 2 s:   t      km/h  thr brk  steer drift slide pads contacts")
    for s in trail[-120::10]:
        print(f"           {s['t']:+.2f} {s['kmh']:7.1f}  {s['throttle']:.1f} {s['brake']:.1f} {s['steer']:+.2f} {str(s['drift'])[0]}  {s['slide']:+6.1f}   {s['pads']}   {s['contacts']}")

    # Map from above.
    pts = [p for line in lines.values() for p in line] + [[s["p"][0], s["p"][2]] for s in trail]
    if not pts:
        return
    xs, zs = [p[0] for p in pts], [p[1] for p in pts]
    pad, size = 40, 900
    span = max(max(xs) - min(xs), max(zs) - min(zs)) or 1.0
    scale = (size - 2 * pad) / span
    def at(x, z):
        return (pad + (x - min(xs)) * scale, pad + (z - min(zs)) * scale)
    img = Image.new("RGB", (size, size), (18, 20, 28))
    d = ImageDraw.Draw(img)
    for name, line in lines.items():
        d.line([at(*p) for p in line] + [at(*line[0])], fill=(90, 90, 110) if name == "main" else (60, 60, 80), width=5)
    for a, b in zip(trail, trail[1:]):
        d.line([at(a["p"][0], a["p"][2]), at(b["p"][0], b["p"][2])], fill=colour(b["kmh"]), width=4)
    x, y = at(m["position"][0], m["position"][2])
    d.ellipse((x - 9, y - 9, x + 9, y + 9), outline=(255, 60, 60), width=4)
    d.text((10, 10), f"build {m['build']}  {m['track']}  m{m['sample']}  {m['speed_kmh']} km/h", fill=(230, 230, 230))
    out = os.path.splitext(path)[0] + "-map.png"
    img.save(out)
    print(f"  map: {out}")

for p in sys.argv[1:]:
    show(p)

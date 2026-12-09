"""Draws docs/images/hero-en.png and hero-zh.png, the pictures at the top of the READMEs,
and social-preview.png (1280 x 640), the repository's GitHub social preview.

A display in the middle of a capture: the selected area with its annotations, the
size label and the real annotation toolbar, over a dimmed desktop. Beside it, the
"Copied · 86.4 KB" notice LiteCap shows after a capture, and on the left the name,
one line and the size meter. Same layout and type as the Blinds README hero.

    python3 branding/readme_hero.py

The editor parts are cut from docs/images/editor-en.png and editor-zh.png (the
app's own editor); the wallpaper is drawn here. Needs Pillow, NumPy, the Inter font
and Noto Sans CJK (fonts-noto-cjk).
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMAGES = os.path.join(ROOT, "docs", "images")
LOGO = os.path.join(ROOT, "macos", "Resources", "AppIcon.iconset", "icon_256x256.png")
INTER = "/usr/share/fonts/opentype/inter/"
NOTO = "/usr/share/fonts/opentype/noto/"

W, H = 1600, 800
SCREEN = (840, 525)  # inside the bezel, 16:10

# Where things are in editor-*.png (1000 x 660).
SELECTION = (69, 64, 931, 486)   # the selected area with its blue border
LABEL = (70, 38, 154, 60)        # "860 × 420"

TEXT = {
    "en": {
        "name": "LiteCap", "name2": None,
        "line1": "Screenshots that fit.", "line2": "Always under 100 KB.",
        "sub1": "Annotate, recognize text and translate, all offline.",
        "sub2": "Copied as a file, ready to paste anywhere.",
        "meter_left": "86.4 KB", "meter_right": "limit 100 KB",
        "foot": "Free and open source for Windows and macOS",
        "toast_title": "Copied · 86.4 KB", "toast_info": "860×420  ·  Quality 88",
        "toast_link": "Click to show in folder →",
    },
    "zh": {
        "name": "轻截", "name2": "LiteCap",
        "line1": "截图，刚刚好。", "line2": "永远小于 100 KB。",
        "sub1": "标注、文字识别、离线翻译，一应俱全。",
        "sub2": "以文件形式复制，随处直接粘贴。",
        "meter_left": "86.4 KB", "meter_right": "上限 100 KB",
        "foot": "免费开源，支持 Windows 和 macOS",
        "toast_title": "已复制 · 86.4 KB", "toast_info": "860×420  ·  质量 88",
        "toast_link": "点击在文件夹中显示 →",
    },
}


def font(weight, size, lang="en"):
    if lang == "zh":
        name = "Bold" if weight in ("Bold", "SemiBold") else "Regular"
        return ImageFont.truetype(NOTO + "NotoSansCJK-" + name + ".ttc", size, index=2)  # SC
    return ImageFont.truetype(INTER + "Inter-" + weight + ".otf", size)


def lerp(a, b, t):
    return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


def gradient(size, stops, horizontal=False):
    w, h = size
    img = Image.new("RGBA", size)
    d = ImageDraw.Draw(img)
    n = w if horizontal else h
    for i in range(n):
        t = i / max(1, n - 1)
        for j in range(len(stops) - 1):
            p0, c0 = stops[j]
            p1, c1 = stops[j + 1]
            if p0 <= t <= p1:
                c = lerp(c0, c1, (t - p0) / max(1e-6, p1 - p0))
                break
        if horizontal:
            d.line([(i, 0), (i, h)], fill=c + (255,))
        else:
            d.line([(0, i), (w, i)], fill=c + (255,))
    return img


def rounded_mask(size, radius):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius, fill=255)
    return m


def glow(canvas, box, color, blur):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(layer).ellipse(box, fill=color)
    canvas.alpha_composite(layer.filter(ImageFilter.GaussianBlur(blur)))


def shadow(canvas, box, radius, alpha, blur, dy=0):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    x0, y0, x1, y1 = box
    ImageDraw.Draw(layer).rounded_rectangle((x0, y0 + dy, x1, y1 + dy), radius, fill=(0, 0, 0, alpha))
    canvas.alpha_composite(layer.filter(ImageFilter.GaussianBlur(blur)))


def wallpaper(size):
    """An original abstract wallpaper: soft waves of blue and indigo light."""
    w, h = size
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = x / w, y / h
    img = np.zeros((h, w, 3), np.float32) + np.array([16, 28, 70], np.float32)

    def band(center, width, color, phase, amp):
        c = center + amp * np.sin(u * 3.0 + phase) + 0.04 * np.sin(u * 7.1 + phase * 2)
        return np.exp(-((v - c) / width) ** 2)[..., None] * np.array(color, np.float32)

    img += band(0.30, 0.16, [40, 90, 200], 0.6, 0.10)
    img += band(0.55, 0.12, [70, 80, 210], 2.0, 0.08)
    img += band(0.74, 0.10, [40, 150, 220], 3.2, 0.07)
    img += band(0.90, 0.14, [30, 50, 130], 4.4, 0.06)
    img = np.clip(img, 0, 255).astype(np.uint8)
    return Image.fromarray(img, "RGB").convert("RGBA").filter(ImageFilter.GaussianBlur(2))


def toolbar_parts(editor):
    """The two toolbar strips (tools, then colours and sizes), each with its own mask."""
    a = np.array(editor.convert("RGB")).astype(int)
    dark = a.sum(-1) < 120
    parts = []
    rows = np.where(dark[490:600].any(1))[0] + 490
    # Split the rows into runs: one run per strip.
    runs, start = [], rows[0]
    for r0, r1 in zip(rows, rows[1:]):
        if r1 != r0 + 1:
            runs.append((start, r0))
            start = r1
    runs.append((start, rows[-1]))
    for top, bottom in runs:
        if bottom - top < 20:
            continue
        cols = np.where(dark[top:bottom + 1].any(0))[0]
        box = (int(cols[0]), int(top), int(cols[-1]) + 1, int(bottom) + 1)
        part = editor.crop(box).convert("RGBA")
        part.putalpha(rounded_mask(part.size, 9))
        parts.append((box, part))
    return parts


def screen(lang, t, with_toast):
    """The display: a dimmed desktop with the selection and the editor on top."""
    editor = Image.open(os.path.join(IMAGES, "editor-" + lang + ".png")).convert("RGBA")
    w, h = SCREEN
    out = wallpaper(SCREEN)
    d = ImageDraw.Draw(out)
    # The app being captured: a plain document window, mostly under the selection.
    s = 0.70
    sel = editor.crop(SELECTION)
    sel = sel.resize((int(sel.width * s), int(sel.height * s)), Image.LANCZOS)
    sx, sy = (w - sel.width) // 2 - 84, 74
    win = (sx - 18, sy - 44, sx + sel.width + 18, sy + sel.height + 18)
    d.rounded_rectangle(win, 10, fill=(246, 248, 251, 255))
    d.rounded_rectangle((win[0], win[1], win[2], win[1] + 30), 10, fill=(228, 232, 238, 255))
    for i, c in enumerate([(255, 95, 87), (254, 188, 46), (40, 200, 64)]):
        d.ellipse((win[0] + 14 + i * 20, win[1] + 10, win[0] + 26 + i * 20, win[1] + 22), fill=c)
    # Menu bar.
    d.rectangle((0, 0, w, 22), fill=(20, 26, 40, 200))
    # The capture dims everything; the selection stays bright.
    out.alpha_composite(Image.new("RGBA", SCREEN, (10, 14, 24, 150)))
    out.alpha_composite(sel, (sx, sy))

    label = editor.crop(LABEL)
    label = label.resize((int(label.width * s), int(label.height * s)), Image.LANCZOS)
    lm = rounded_mask(label.size, 5)
    out.paste(label, (sx + 1, sy - label.height - 6), lm)

    y = sy + sel.height + 8
    right = sx + sel.width
    for box, part in toolbar_parts(editor):
        part = part.resize((int(part.width * s), int(part.height * s)), Image.LANCZOS)
        layer = Image.new("RGBA", SCREEN, (0, 0, 0, 0))
        px = right - part.width if box[2] > 900 else right - int((930 - box[0]) * s)
        shadow(layer, (px, y, px + part.width, y + part.height), 9, 120, 8, dy=3)
        out.alpha_composite(layer)
        out.alpha_composite(part, (px, y))
        y += part.height + 6
    if with_toast:
        # Where LiteCap puts it: the bottom-right corner of the screen.
        toast(out, None, None, sel, t, lang, k=0.74, corner=14)
    return out, sel


def display(canvas, screen_img, x, y):
    bezel = 14
    w, h = SCREEN[0] + 2 * bezel, SCREEN[1] + 2 * bezel
    shadow(canvas, (x + 20, y + 30, x + w - 20, y + h + 20), 30, 150, 36)
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((x, y, x + w, y + h), 26, fill=(20, 24, 32, 255), outline=(70, 80, 96, 255), width=2)
    canvas.paste(screen_img, (x + bezel, y + bezel), rounded_mask(SCREEN, 12))
    cx = x + w // 2
    d.polygon([(cx - 70, y + h), (cx + 70, y + h), (cx + 92, y + h + 52), (cx - 92, y + h + 52)], fill=(46, 54, 68, 255))
    d.rounded_rectangle((cx - 150, y + h + 48, cx + 150, y + h + 60), 6, fill=(60, 70, 86, 255))
    return w, h


def toast(canvas, x, y, thumb_src, t, lang, k=1.0, corner=None):
    """LiteCap's notice after a capture (Tray.cs PreviewToast), drawn at k times."""
    pad, bw, bh = int(14 * k), int(116 * k), int(76 * k)
    tw, th = int(372 * k), int(108 * k)
    card = Image.new("RGBA", (tw, th), (255, 255, 255, 255))
    d = ImageDraw.Draw(card)
    d.rounded_rectangle((0, 0, tw - 1, th - 1), 10, outline=(226, 230, 236), width=1)
    box = (pad, (th - bh) // 2, pad + bw, (th - bh) // 2 + bh)
    d.rounded_rectangle(box, 7, fill=(243, 245, 248))
    th_img = thumb_src.copy()
    th_img.thumbnail((bw - int(8 * k), bh - int(8 * k)), Image.LANCZOS)
    ix, iy = box[0] + (bw - th_img.width) // 2, box[1] + (bh - th_img.height) // 2
    card.paste(th_img, (ix, iy), rounded_mask(th_img.size, 4))
    d.rounded_rectangle((ix, iy, ix + th_img.width - 1, iy + th_img.height - 1), 4, outline=(214, 220, 228))

    tx = box[2] + pad
    ty = int(16 * k)
    r = int(9 * k)
    d.ellipse((tx, ty + 2, tx + 2 * r, ty + 2 + 2 * r), fill=(22, 163, 74))
    cx, cy, u = tx + r, ty + 2 + r, r / 9
    d.line([(cx - 4 * u, cy), (cx - 1.3 * u, cy + 3.3 * u), (cx + 4.6 * u, cy - 3.3 * u)], fill=(255, 255, 255),
           width=max(2, int(2 * u)), joint="curve")
    d.text((tx + 2 * r + int(8 * k), ty + 2 + r), t["toast_title"], font=font("SemiBold", int(16 * k), lang),
           fill=(17, 24, 39), anchor="lm")
    d.text((tx, ty + int(32 * k)), t["toast_info"], font=font("Regular", int(12.5 * k), lang), fill=(100, 110, 126))
    d.text((tx, ty + int(56 * k)), t["toast_link"], font=font("Medium", int(12.5 * k), lang), fill=(37, 99, 235))

    if corner is not None:
        x, y = canvas.width - tw - corner, canvas.height - th - corner
    shadow(canvas, (x, y, x + tw, y + th), 10, 130, 10, dy=4)
    canvas.paste(card, (x, y), rounded_mask(card.size, 10))


def meter(canvas, d, x, y, t, lang):
    """The size meter: this capture against the 100 KB limit."""
    w = 420
    f = font("SemiBold", 22, lang)
    # JPG file badge.
    d.rounded_rectangle((x, y, x + 64, y + 40), 9, fill=(37, 99, 235))
    d.text((x + 32, y + 20), "JPG", font=font("Bold", 17), fill=(255, 255, 255), anchor="mm")
    bx = x + 82
    d.text((bx, y + 9), t["meter_left"], font=font("SemiBold", 22), fill=(255, 255, 255), anchor="lm")
    d.text((x + w, y + 9), t["meter_right"], font=font("Medium", 17, lang), fill=(150, 170, 200), anchor="rm")
    by = y + 28
    d.rounded_rectangle((bx, by, x + w, by + 10), 5, fill=(255, 255, 255, 40))
    fill = bx + int((x + w - bx) * 0.864)
    bar = gradient((fill - bx, 10), [(0, (96, 165, 250)), (1, (147, 197, 253))], horizontal=True)
    canvas.paste(bar, (bx, by), rounded_mask(bar.size, 5))
    d = ImageDraw.Draw(canvas)
    # The limit mark.
    d.line([(x + w, by - 4), (x + w, by + 14)], fill=(255, 255, 255, 160), width=2)


def render(lang, with_toast=True, out=None, social=False):
    t = TEXT[lang]
    canvas = gradient((W, H), [(0, (12, 20, 40)), (0.55, (16, 34, 72)), (1, (24, 58, 120))], horizontal=True)
    glow(canvas, (860, 20, 1640, 800), (59, 130, 246, 80), 170)
    glow(canvas, (-200, 500, 500, 1100), (52, 84, 140, 110), 160)

    scr, sel = screen(lang, t, with_toast)
    dx, dy = W - 56 - SCREEN[0] - 28, 70
    dw, dh = display(canvas, scr, dx, dy)

    d = ImageDraw.Draw(canvas)
    x = 84
    if social:
        return social_text(canvas, d, x, t, lang, out)
    logo = Image.open(LOGO).convert("RGBA").resize((88, 88), Image.LANCZOS)
    canvas.alpha_composite(logo, (x, 150))
    if t["name2"]:
        d.text((x + 108, 194), t["name"], font=font("Bold", 66, lang), fill=(255, 255, 255), anchor="lm")
        nx = x + 108 + d.textlength(t["name"], font=font("Bold", 66, lang)) + 18
        d.text((nx, 200), t["name2"], font=font("SemiBold", 40), fill=(150, 175, 210), anchor="lm")
    else:
        d.text((x + 108, 194), t["name"], font=font("Bold", 64), fill=(255, 255, 255), anchor="lm")
    hf = font("SemiBold", 42 if lang == "en" else 44, lang)
    d.text((x, 290), t["line1"], font=hf, fill=(255, 255, 255))
    d.text((x, 344), t["line2"], font=hf, fill=(125, 182, 255))
    sf = font("Medium", 22 if lang == "en" else 23, lang)
    d.text((x, 424), t["sub1"], font=sf, fill=(176, 192, 214))
    d.text((x, 458), t["sub2"], font=sf, fill=(176, 192, 214))

    meter(canvas, d, x, 528, t, lang)
    d = ImageDraw.Draw(canvas)
    d.text((x, 640), t["foot"], font=font("Medium", 18, lang), fill=(120, 142, 172))

    out = out or os.path.join(IMAGES, "hero-" + lang + ".png")
    canvas.convert("RGB").save(out, optimize=True)
    print("Wrote", out)


def social_text(canvas, d, x, t, lang, out):
    """The GitHub social preview: fewer, larger words, so it reads as a small thumbnail."""
    logo = Image.open(LOGO).convert("RGBA").resize((104, 104), Image.LANCZOS)
    canvas.alpha_composite(logo, (x, 150))
    d.text((x + 126, 202), t["name"], font=font("Bold", 84), fill=(255, 255, 255), anchor="lm")
    hf = font("SemiBold", 50, lang)
    d.text((x, 310), t["line1"], font=hf, fill=(255, 255, 255))
    d.text((x, 372), t["line2"], font=hf, fill=(125, 182, 255))
    meter(canvas, d, x, 500, t, lang)
    d = ImageDraw.Draw(canvas)
    d.text((x, 600), "Windows · macOS · Free & open source", font=font("Medium", 26), fill=(150, 170, 200))
    out = out or os.path.join(IMAGES, "social-preview.png")
    canvas.convert("RGB").resize((1280, 640), Image.LANCZOS).save(out, optimize=True)
    print("Wrote", out)


if __name__ == "__main__":
    for lang in ("en", "zh"):
        render(lang)
    render("en", social=True)

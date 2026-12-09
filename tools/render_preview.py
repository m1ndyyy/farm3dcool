# -*- coding: utf-8 -*-
"""Приблизительный рендер pptx в PNG для визуальной проверки вёрстки."""
import os
import io
from PIL import Image, ImageDraw, ImageFont
from pptx import Presentation
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR

ROOT = r"C:\kawwi\farm3dclod"
OUTDIR = os.path.join(ROOT, "_downloads", "preview")
os.makedirs(OUTDIR, exist_ok=True)

FONTS = {
    (False, False): r"C:\Windows\Fonts\calibri.ttf",
    (True, False): r"C:\Windows\Fonts\calibrib.ttf",
    (False, True): r"C:\Windows\Fonts\calibrii.ttf",
    (True, True): r"C:\Windows\Fonts\calibriz.ttf",
}
_cache = {}


def font(size_pt, bold, italic, px_per_inch):
    key = (round(size_pt, 1), bold, italic)
    if key not in _cache:
        path = FONTS[(bold, italic)]
        _cache[key] = ImageFont.truetype(path, max(6, int(round(size_pt * px_per_inch / 72.0))))
    return _cache[key]


def rgb(color):
    try:
        return (color[0], color[1], color[2])
    except Exception:
        return (0, 0, 0)


def wrap_lines(draw, text, fnt, max_w):
    out = []
    for raw in text.replace("\v", "\n").split("\n"):
        if not raw:
            out.append("")
            continue
        words = raw.split(" ")
        cur = ""
        for w in words:
            trial = w if not cur else cur + " " + w
            if draw.textlength(trial, font=fnt) <= max_w or not cur:
                cur = trial
            else:
                out.append(cur)
                cur = w
        out.append(cur)
    return out


def draw_text_frame(draw, sh, px, dpi):
    tf = sh.text_frame
    left = sh.left / 914400.0 * px
    top = sh.top / 914400.0 * px
    width = sh.width / 914400.0 * px
    height = sh.height / 914400.0 * px
    ml = (tf.margin_left or 0) / 914400.0 * px
    mr = (tf.margin_right or 0) / 914400.0 * px
    mt = (tf.margin_top or 0) / 914400.0 * px
    mb = (tf.margin_bottom or 0) / 914400.0 * px
    inner_w = max(10, width - ml - mr)

    # собрать строки
    blocks = []
    total_h = 0.0
    for p in tf.paragraphs:
        runs = [r for r in p.runs]
        if not runs:
            size = 14.0
            blocks.append(([], p, size, 0.0))
            total_h += size * 1.2 * dpi / 72.0
            continue
        r0 = runs[0]
        size = r0.font.size.pt if r0.font.size else 14.0
        bold = bool(r0.font.bold)
        italic = bool(r0.font.italic)
        color = rgb(r0.font.color.rgb) if r0.font.color and r0.font.color.type is not None else (0, 0, 0)
        text = "".join(r.text for r in runs)
        fnt = font(size, bold, italic, dpi)
        marL = 0.0
        pPr = p._p.find(
            "{http://schemas.openxmlformats.org/drawingml/2006/main}pPr")
        if pPr is not None and pPr.get("marL"):
            marL = int(pPr.get("marL")) / 914400.0 * px
        lines = wrap_lines(draw, text, fnt, inner_w - marL)
        lh = size * (p.line_spacing or 1.12) * dpi / 72.0
        sa = (p.space_after.pt if p.space_after else 0) * dpi / 72.0
        blocks.append((lines, p, size, fnt, bold, italic, color, marL, lh, sa))
        total_h += lh * len(lines) + sa

    y = top + mt
    anchor = tf.vertical_anchor
    if anchor == MSO_ANCHOR.MIDDLE:
        y = top + mt + max(0, (height - mt - mb - total_h) / 2)
    for lines, p, size, fnt, bold, italic, color, marL, lh, sa in blocks:
        for ln in lines:
            x = left + ml + marL
            tw = draw.textlength(ln, font=fnt)
            al = p.alignment
            if al == PP_ALIGN.CENTER:
                x = left + ml + marL + max(0, (inner_w - marL - tw) / 2)
            elif al == PP_ALIGN.RIGHT:
                x = left + ml + marL + max(0, (inner_w - marL - tw))
            draw.text((x, y), ln, font=fnt, fill=color)
            y += lh
        y += sa


def draw_table(draw, sh, px, dpi):
    tbl = sh.table
    x0 = sh.left / 914400.0 * px
    y0 = sh.top / 914400.0 * px
    # высоты строк из sh
    col_w = [c.width / 914400.0 * px for c in tbl.columns]
    row_h = [r.height / 914400.0 * px for r in tbl.rows]
    y = y0
    for ri, row in enumerate(tbl.rows):
        x = x0
        for ci, cell in enumerate(row.cells):
            w = col_w[ci]
            h = row_h[ri]
            fill = None
            try:
                if cell.fill.type is not None:
                    fill = rgb(cell.fill.fore_color.rgb)
            except Exception:
                fill = None
            if fill:
                draw.rectangle([x, y, x + w, y + h], fill=fill)
            tf = cell.text_frame
            para = tf.paragraphs[0]
            if para.runs:
                r0 = para.runs[0]
                size = r0.font.size.pt if r0.font.size else 10
                bold = bool(r0.font.bold)
                color = rgb(r0.font.color.rgb)
                txt = "".join(r.text for r in para.runs)
                fnt = font(size, bold, False, dpi)
                tw = draw.textlength(txt, font=fnt)
                ml = cell.margin_left / 914400.0 * px
                al = para.alignment
                tx = x + ml
                if al == PP_ALIGN.CENTER:
                    tx = x + (w - tw) / 2
                elif al == PP_ALIGN.RIGHT:
                    tx = x + w - tw - ml
                th = size * dpi / 72.0
                draw.text((tx, y + (h - th) / 2 - 1), txt, font=fnt, fill=color)
            x += w
        y += row_h[ri]


def shape_geom(sh):
    try:
        prst = sh._element.spPr.prstGeom.get("prst")
    except Exception:
        prst = None
    return prst


def draw_arrow(draw, sh, px, direction):
    x = sh.left / 914400.0 * px
    y = sh.top / 914400.0 * px
    w = sh.width / 914400.0 * px
    h = sh.height / 914400.0 * px
    fill = (0x94, 0x00, 0xD4)
    try:
        fill = rgb(sh.fill.fore_color.rgb)
    except Exception:
        pass
    if direction == "right":
        hh = h * 0.5
        draw.polygon([(x, y + h * 0.25), (x + w - hh, y + h * 0.25), (x + w - hh, y),
                      (x + w, y + h / 2), (x + w - hh, y + h), (x + w - hh, y + h * 0.75),
                      (x, y + h * 0.75)], fill=fill)
    else:
        hh = h * 0.5
        draw.polygon([(x + hh, y + h * 0.25), (x + w, y + h * 0.25), (x + w, y + h * 0.75),
                      (x + hh, y + h * 0.75), (x + hh, y + h), (x, y + h / 2),
                      (x + hh, y)], fill=fill)


def render(path):
    prs = Presentation(path)
    dpi = 160
    W = int(prs.slide_width / 914400.0 * dpi)
    H = int(prs.slide_height / 914400.0 * dpi)
    files = []
    for idx, slide in enumerate(prs.slides, 1):
        img = Image.new("RGB", (W, H), (255, 255, 255))
        draw = ImageDraw.Draw(img)
        for sh in slide.shapes:
            st = str(sh.shape_type)
            if sh.has_table:
                draw_table(draw, sh, dpi, dpi)
                continue
            if st.startswith("PICTURE") or sh.shape_type == 13:
                try:
                    data = sh.image.blob
                    pic = Image.open(io.BytesIO(data)).convert("RGBA")
                    w = int(sh.width / 914400.0 * dpi)
                    h = int(sh.height / 914400.0 * dpi)
                    pic = pic.resize((max(1, w), max(1, h)), Image.LANCZOS)
                    img.paste(pic, (int(sh.left / 914400.0 * dpi),
                                    int(sh.top / 914400.0 * dpi)), pic)
                except Exception as e:
                    print("pic err", e)
                continue
            prst = shape_geom(sh)
            x = sh.left / 914400.0 * dpi
            y = sh.top / 914400.0 * dpi
            w = sh.width / 914400.0 * dpi
            h = sh.height / 914400.0 * dpi
            fill = None
            try:
                if sh.fill.type is not None and str(sh.fill.type) != "BACKGROUND (5)":
                    fill = rgb(sh.fill.fore_color.rgb)
            except Exception:
                fill = None
            line = None
            try:
                if sh.line.color and sh.line.color.type is not None:
                    line = rgb(sh.line.color.rgb)
            except Exception:
                line = None
            if prst == "roundRect":
                r = 0.10 * min(w, h)
                try:
                    r = sh.adjustments[0] * min(w, h)
                except Exception:
                    pass
                draw.rounded_rectangle([x, y, x + w, y + h], radius=max(2, r),
                                       fill=fill, outline=line)
            elif prst == "rightArrow":
                draw_arrow(draw, sh, dpi, "right")
            elif prst == "leftArrow":
                draw_arrow(draw, sh, dpi, "left")
            else:
                if fill or line:
                    draw.rectangle([x, y, x + w, y + h], fill=fill, outline=line)
            if sh.has_text_frame and sh.text_frame.text.strip():
                draw_text_frame(draw, sh, dpi, dpi)
        out = os.path.join(OUTDIR, f"slide{idx:02d}.png")
        img.save(out)
        files.append(out)
    return files


if __name__ == "__main__":
    p = os.path.join(ROOT, "Farm3D_презентация.pptx")
    for f in render(p):
        print(f)

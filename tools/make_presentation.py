# -*- coding: utf-8 -*-
"""Сборка презентации Farm3D Low-Poly в стиле шаблона IT Top College."""
import os
import math
from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt, Emu
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

ROOT = r"C:\kawwi\farm3dclod"
SHOTS = os.path.join(ROOT, "Screenshots")
TMP = os.path.join(ROOT, "_downloads")
TEMPLATE = r"C:\Users\mary\Downloads\проект шаблон.pptx"
LOGO = os.path.join(TMP, "tpl_logo.png")
OUT = os.path.join(ROOT, "Farm3D_презентация.pptx")

PURPLE = RGBColor(0x94, 0x00, 0xD4)
PURPLE_DARK = RGBColor(0x6A, 0x00, 0x99)
PURPLE_LIGHT = RGBColor(0xF3, 0xE8, 0xFA)
DARK = RGBColor(0x1A, 0x1A, 0x1A)
GRAY = RGBColor(0x5C, 0x5C, 0x5C)
MID = RGBColor(0x8A, 0x8A, 0x8A)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
GREEN = RGBColor(0x2E, 0x7D, 0x32)
CARD = RGBColor(0xF7, 0xF4, 0xFB)

FONT = "Calibri"
SW, SH = 10.0, 7.5


# ---------------------------------------------------------------- утилиты
def crop_panel(src, dst, pad=8, tol=10):
    """Обрезать тёмные поля вокруг интерфейсной панели."""
    if os.path.exists(dst):
        return dst
    im = Image.open(src).convert("RGB")
    w, h = im.size
    bg = im.getpixel((2, 2))
    px = im.load()
    left, top, right, bottom = w, h, 0, 0
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            p = px[x, y]
            if abs(p[0] - bg[0]) + abs(p[1] - bg[1]) + abs(p[2] - bg[2]) > tol:
                if x < left:
                    left = x
                if x > right:
                    right = x
                if y < top:
                    top = y
                if y > bottom:
                    bottom = y
    if right <= left or bottom <= top:
        im.save(dst)
        return dst
    left = max(0, left - pad)
    top = max(0, top - pad)
    right = min(w, right + pad)
    bottom = min(h, bottom + pad)
    im.crop((left, top, right, bottom)).save(dst)
    return dst


def prep_images():
    os.makedirs(TMP, exist_ok=True)
    out = {}
    for key, name in [
        ("shop", "stage5.png"),
        ("market", "stage5_market.png"),
        ("time", "stage5_time.png"),
        ("saves", "stage5_saves.png"),
        ("map", "stage5_map.png"),
    ]:
        dst = os.path.join(TMP, "crop_" + name)
        out[key] = crop_panel(os.path.join(SHOTS, name), dst)
    for key, name in [
        ("yard", "stage4_yard.png"),
        ("plow", "stage4.png"),
        ("grain", "stage5_grain.png"),
        ("sale", "stage5_sale.png"),
    ]:
        out[key] = os.path.join(SHOTS, name)
    return out


IMG = {}


def add_pic(slide, key, x, y, w=None, h=None):
    path = IMG[key]
    iw, ih = Image.open(path).size
    if w and not h:
        h = w * ih / iw
    elif h and not w:
        w = h * iw / ih
    return slide.shapes.add_picture(path, Inches(x), Inches(y), Inches(w), Inches(h))


def text(slide, x, y, w, h, s, size=14, bold=False, color=DARK,
         align=PP_ALIGN.LEFT, line=1.12, space_after=0, italic=False):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    tf.vertical_anchor = MSO_ANCHOR.TOP
    for i, ln in enumerate(s.split("\n")):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        p.line_spacing = line
        p.space_after = Pt(space_after)
        r = p.add_run()
        r.text = ln
        r.font.size = Pt(size)
        r.font.bold = bold
        r.font.italic = italic
        r.font.name = FONT
        r.font.color.rgb = color
    return tb


def bullets(slide, x, y, w, h, items, size=13, gap=7, color=DARK, marker="•",
            line=1.1):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    for i, item in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.line_spacing = line
        p.space_after = Pt(gap)
        pPr = p._p.get_or_add_pPr()
        pPr.set("marL", str(int(Inches(0.22))))
        pPr.set("indent", str(-int(Inches(0.22))))
        r = p.add_run()
        r.text = marker + "  " + item
        r.font.size = Pt(size)
        r.font.name = FONT
        r.font.color.rgb = color
    return tb


def rect(slide, x, y, w, h, fill=None, line=None, radius=None, shadow=False):
    shape_type = MSO_SHAPE.ROUNDED_RECTANGLE if radius else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(shape_type, Inches(x), Inches(y), Inches(w), Inches(h))
    if radius:
        sh.adjustments[0] = radius
    if fill is None:
        sh.fill.background()
    else:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill
    if line is None:
        sh.line.fill.background()
    else:
        sh.line.color.rgb = line
        sh.line.width = Pt(1)
    sh.shadow.inherit = False
    sh.text_frame.word_wrap = True
    sh.text_frame.margin_left = Inches(0.12)
    sh.text_frame.margin_right = Inches(0.12)
    sh.text_frame.margin_top = Inches(0.06)
    sh.text_frame.margin_bottom = Inches(0.06)
    return sh


def shape_text(sh, s, size=12, bold=False, color=DARK, align=PP_ALIGN.CENTER,
               anchor=MSO_ANCHOR.MIDDLE, line=1.05):
    tf = sh.text_frame
    tf.vertical_anchor = anchor
    for i, ln in enumerate(s.split("\n")):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        p.line_spacing = line
        r = p.add_run()
        r.text = ln
        r.font.size = Pt(size)
        r.font.bold = bold
        r.font.name = FONT
        r.font.color.rgb = color


# ------------------------------------------------------------ оформление
def new_slide(prs, title=None, notes="", kicker=None):
    slide = prs.slides.add_slide(prs.slide_layouts[6])
    # левая акцентная полоса
    bar = rect(slide, 0, 0, 0.16, SH, fill=PURPLE)
    bar.line.fill.background()
    # логотип
    slide.shapes.add_picture(LOGO, Inches(8.28), Inches(0.26), Inches(1.45), Inches(0.73))
    # нижняя линия
    ln = rect(slide, 0.62, 6.93, 8.78, 0.012, fill=RGBColor(0xE0, 0xDC, 0xE6))
    ln.line.fill.background()
    if title:
        text(slide, 0.62, 0.40, 7.4, 0.62, title, size=25, bold=True, color=DARK)
        acc = rect(slide, 0.62, 1.06, 1.30, 0.05, fill=PURPLE)
        acc.line.fill.background()
    if kicker:
        text(slide, 0.62, 1.16, 8.0, 0.3, kicker, size=11.5, color=GRAY, italic=True)
    if notes:
        slide.notes_slide.notes_text_frame.text = notes
    return slide


def page_no(slide, n):
    text(slide, 8.75, 7.02, 0.65, 0.28, str(n), size=10, color=MID,
         align=PP_ALIGN.RIGHT)


def table(slide, x, y, w, rows, col_w, header_size=11, body_size=10.5,
          row_h=0.34, head_h=0.36):
    n_rows = len(rows)
    n_cols = len(rows[0])
    shape = slide.shapes.add_table(n_rows, n_cols, Inches(x), Inches(y),
                                   Inches(w), Inches(head_h + row_h * (n_rows - 1)))
    tbl = shape.table
    tbl.first_row = False
    tbl.horz_banding = False
    total = sum(col_w)
    for i, cw in enumerate(col_w):
        tbl.columns[i].width = Emu(int(Inches(w) * cw / total))
    tbl.rows[0].height = Inches(head_h)
    for r in range(1, n_rows):
        tbl.rows[r].height = Inches(row_h)
    for r, row in enumerate(rows):
        for c, val in enumerate(row):
            cell = tbl.cell(r, c)
            cell.margin_left = Inches(0.09)
            cell.margin_right = Inches(0.06)
            cell.margin_top = Inches(0.03)
            cell.margin_bottom = Inches(0.03)
            cell.vertical_anchor = MSO_ANCHOR.MIDDLE
            cell.fill.solid()
            if r == 0:
                cell.fill.fore_color.rgb = PURPLE
            elif r % 2 == 1:
                cell.fill.fore_color.rgb = CARD
            else:
                cell.fill.fore_color.rgb = WHITE
            tf = cell.text_frame
            tf.word_wrap = True
            p = tf.paragraphs[0]
            p.alignment = PP_ALIGN.LEFT if c == 0 else PP_ALIGN.CENTER
            run = p.add_run()
            run.text = val
            run.font.size = Pt(header_size if r == 0 else body_size)
            run.font.bold = (r == 0) or (c == 0)
            run.font.name = FONT
            run.font.color.rgb = WHITE if r == 0 else DARK
    return tbl


def notes_only(prs, s):
    return s


# ---------------------------------------------------------------- данные
def build():
    global IMG
    IMG = prep_images()

    prs = Presentation(TEMPLATE)
    # удаляем демонстрационный слайд шаблона, оставляя мастер и тему
    xml_slides = prs.slides._sldIdLst
    for sld in list(xml_slides):
        rId = sld.rId
        prs.part.drop_rel(rId)
        xml_slides.remove(sld)

    # =========================================================== 1. Титул
    s = prs.slides.add_slide(prs.slide_layouts[6])
    bg = rect(s, 0, 0, SW, SH, fill=WHITE)
    bg.line.fill.background()
    bar = rect(s, 0, 0, 0.26, SH, fill=PURPLE)
    bar.line.fill.background()
    top = rect(s, 0, 0, SW, 0.10, fill=PURPLE)
    top.line.fill.background()
    s.shapes.add_picture(LOGO, Inches(7.55), Inches(0.42), Inches(1.85), Inches(0.93))

    text(s, 0.95, 1.55, 8.2, 0.4, "КУРСОВОЙ ПРОЕКТ · IT TOP COLLEGE", size=11.5,
         bold=True, color=PURPLE)
    text(s, 0.95, 2.02, 8.4, 1.0, "Farm3D Low-Poly", size=44, bold=True, color=DARK)
    text(s, 0.95, 2.95, 7.9, 0.9,
         "3D-симулятор фермы с полным циклом\n«поле → урожай → деньги»", size=19,
         color=GRAY, line=1.15)
    acc = rect(s, 0.95, 3.95, 2.2, 0.06, fill=PURPLE)
    acc.line.fill.background()

    text(s, 0.95, 4.30, 4.6, 0.28, "АВТОР", size=9.5, bold=True, color=PURPLE)
    text(s, 0.95, 4.58, 4.6, 0.34, "[Фамилия Имя Отчество]", size=14, bold=True, color=DARK)
    text(s, 0.95, 4.98, 4.6, 0.28, "ГРУППА", size=9.5, bold=True, color=PURPLE)
    text(s, 0.95, 5.26, 4.6, 0.34, "[номер группы]", size=14, color=DARK)

    text(s, 5.55, 4.30, 3.9, 0.28, "РУКОВОДИТЕЛЬ", size=9.5, bold=True, color=PURPLE)
    text(s, 5.55, 4.58, 3.9, 0.34, "Фомин Алексей Иванович", size=14, bold=True, color=DARK)
    text(s, 5.55, 4.98, 3.9, 0.28, "УЧЕБНОЕ ЗАВЕДЕНИЕ", size=9.5, bold=True, color=PURPLE)
    text(s, 5.55, 5.26, 3.9, 0.34, "IT Top College", size=14, color=DARK)

    ln = rect(s, 0.95, 6.05, 8.2, 0.012, fill=RGBColor(0xE0, 0xDC, 0xE6))
    ln.line.fill.background()
    text(s, 0.95, 6.18, 5.0, 0.3, "2026 г.", size=12, color=GRAY)
    text(s, 5.55, 6.18, 3.6, 0.3, "Unity 6000.6.10f1 · C#", size=12, color=GRAY,
         align=PP_ALIGN.RIGHT)
    s.notes_slide.notes_text_frame.text = (
        "Добрый день. Меня зовут [ФИО], я представляю проект Farm3D Low-Poly — "
        "3D-симулятор фермы на Unity. Работа выполнена под руководством Фомина Алексея Ивановича. "
        "За 10 минут покажу проблему, цель, что уже работает в прототипе, стек и планы."
    )
    page_no(s, 1)

    # ====================================================== 2. Актуальность
    s = new_slide(prs, "Актуальность темы",
                  "Фермерские симуляторы — это два полюса. AAA-проекты вроде Farming Simulator 25 "
                  "дают реализм, но требуют десятков гигабайт, мощного ПК и часов на освоение. "
                  "На другом полюсе — 2D-игры вроде Stardew Valley: они лёгкие, но в них нет техники, "
                  "масштаба полей и ощущения работы. Между ними пустая ниша: короткая 3D-сессия на 15–30 минут, "
                  "которая запускается на слабом ноутбуке и полностью говорит по-русски. "
                  "Наш прототип закрывает именно её. Сравнение по критериям — в таблице.")
    text(s, 0.62, 1.48, 4.3, 0.3, "Проблема", size=13, bold=True, color=PURPLE)
    text(s, 0.62, 1.80, 8.76, 1.05,
         "Фермерские симуляторы делятся на два полюса: тяжёлые AAA-проекты с порогом входа в десятки часов "
         "и плоские 2D-игры без техники и масштаба полей. Между ними нет короткой 3D-сессии «на 20 минут», "
         "которая идёт на слабом ноутбуке и говорит по-русски.", size=12.5, color=DARK, line=1.2)

    table(s, 0.62, 3.00, 8.76,
          [["Критерий", "Farming Simulator 25", "Stardew Valley", "Farm3D Low-Poly"],
           ["Порог входа", "высокий: обучение часами", "низкий", "низкий: цикл за 20 мин"],
           ["Техника и 3D", "да, фотореализм", "нет, 2D-пиксели", "да, low-poly 3D"],
           ["Требования к ПК", "высокие, десятки ГБ", "минимальные", "слабый ноутбук"],
           ["Русский интерфейс", "есть", "есть", "полностью"]],
          [1.85, 2.55, 2.0, 2.36], header_size=10.5, body_size=10, row_h=0.33)

    box = rect(s, 0.62, 5.02, 8.76, 0.62, fill=PURPLE_LIGHT, radius=0.12)
    shape_text(box, "Ниша проекта: короткая 3D-сессия с понятным циклом, низкими требованиями "
                    "и живой экономикой — без многочасового обучения.",
               size=11.5, bold=True, color=PURPLE_DARK, align=PP_ALIGN.LEFT)
    page_no(s, 2)

    # ==================================================== 3. Цель и задачи
    s = new_slide(prs, "Цель и задачи",
                  "Цель — не «сделать игру вообще», а довести один полный цикл до играбельного состояния. "
                  "Шесть задач: исследование, архитектура, поле, техника, экономика с интерфейсом и проверка. "
                  "Каждая задача закрыта артефактом: документом, кодом или автотестом.")
    box = rect(s, 0.62, 1.42, 8.76, 1.06, fill=PURPLE, radius=0.10)
    shape_text(box, "Цель: разработать играбельный 3D-прототип фермерского симулятора с полным циклом "
                    "«поле → урожай → деньги», low-poly графикой и работой на слабом ПК.",
               size=13.5, bold=True, color=WHITE, align=PP_ALIGN.LEFT, line=1.15)

    tasks = [
        ("1", "Изучить механики FS25 и ЦА", "29 источников, числа сведены в MECHANICS.md"),
        ("2", "Спроектировать архитектуру", "data-driven JSON, мир собирается кодом"),
        ("3", "Реализовать полевой цикл", "вспашка → сев → удобрение → уборка → продажа"),
        ("4", "Реализовать технику", "трактор, комбайн, прицеп, 3 орудия, сцепка"),
        ("5", "Собрать экономику и интерфейс", "магазин, рынок, время, погода, сохранения"),
        ("6", "Проверить и задокументировать", "автотесты, README, 6 технических документов"),
    ]
    y = 2.72
    for num, head, sub in tasks:
        circ = rect(s, 0.62, y, 0.40, 0.40, fill=PURPLE_LIGHT, radius=0.5)
        shape_text(circ, num, size=12, bold=True, color=PURPLE)
        text(s, 1.14, y - 0.01, 3.5, 0.26, head, size=12, bold=True, color=DARK)
        text(s, 1.14, y + 0.22, 3.5, 0.24, sub, size=9.5, color=GRAY)
        y += 0.66
    page_no(s, 3)

    # ============================================ 4. Мир и полевой цикл
    s = new_slide(prs, "Функционал: мир и полевой цикл",
                  "Первый экран — фермерский двор: дом, амбар, два силоса, забор с воротами, стога, "
                  "точка продажи. Четыре поля общей площадью 2,4 гектара, сетка 4 на 4 метра, 1500 клеток. "
                  "Пять культур, у каждой пять стадий роста. Игрок работает инструментом или техникой: "
                  "вспашка, сев, два прохода удобрения по плюс 22,5 процента, уборка. "
                  "Урожай уходит в груз, груз продаётся на точке — деньги сразу в кошельке.")
    add_pic(s, "yard", 0.62, 1.45, w=4.30)
    add_pic(s, "plow", 4.68, 1.45, w=4.30)
    text(s, 0.62, 4.00, 4.30, 0.24, "Фермерский двор: дом, амбар, силосы, магазин, точка продажи",
         size=9.5, color=GRAY)
    text(s, 4.68, 4.00, 4.30, 0.24, "Трактор с плугом 3 м: полоса вспашки по клеткам поля",
         size=9.5, color=GRAY)
    bullets(s, 0.62, 4.42, 8.76, 1.5, [
        "4 поля (A–D) общей площадью 2,40 га: 1 500 клеток по 4×4 м, почва меняет цвет по состоянию",
        "5 культур — пшеница, ячмень, рапс, кукуруза, трава; 5 стадий роста, урожайность из данных FS25",
        "Рост зависит от сезона (×1,4 летом, ×0,7 осенью, зимой 0) и погоды; удобрение даёт +45 % к урожаю",
    ], size=11.5, gap=6)
    page_no(s, 4)

    # ============================================ 5. Техника и урожай
    s = new_slide(prs, "Функционал: техника и уборка урожая",
                  "Техника — сердце проекта. Трактор тянет плуг, сеялку или разбрасыватель, "
                  "комбайн с жаткой 6 метров убирает и складывает зерно в бункер на 5 тысяч литров, "
                  "прицеп на 12 тысяч литров принимает выгрузку по клавише U и везёт урожай на продажу. "
                  "Сцепка одна, задняя: клавиша G цепляет ближайшее орудие или прицеп, на поворотах "
                  "прицеп складывается пружиной, а не жёстко. Топливо и износ реально ограничивают работу: "
                  "при износе мощность падает до минус 45 процентов, заправка и ремонт — клавиша X.")
    add_pic(s, "grain", 0.62, 1.48, w=5.05)
    text(s, 0.62, 4.36, 5.05, 0.24, "Прицеп 12 000 л с зерном, фермер и трактор во дворе",
         size=9.5, color=GRAY)
    bullets(s, 5.90, 1.48, 3.48, 3.6, [
        "7 единиц техники: трактор, комбайн, жатка 6 м, прицеп, плуг 3 м, сеялка 4 м, разбрасыватель 12 м",
        "Бункер комбайна 5 000 л → выгрузка в прицеп (U) → продажа на точке (P)",
        "Аркадная кинематическая физика вместо WheelCollider: стабильно и предсказуемо",
        "Колёса крутятся и рулят, прицеп и орудия сталкиваются с препятствиями",
        "Топливо, износ, сервис: 35 руб./л дизеля + 20 руб./% износа",
    ], size=10.5, gap=8)
    page_no(s, 5)

    # ========================================== 6. Экономика и интерфейс
    s = new_slide(prs, "Функционал: экономика и интерфейс",
                  "Экономика замкнута на интерфейс. Магазин открывается по B: шесть позиций, цена, "
                  "количество в хозяйстве, кнопка «Купить» гаснет, если денег не хватает. "
                  "Рынок по J показывает базовую цену, текущую, тренд, историю из восьми значений и прогноз: "
                  "раз в игровой день цена дрейфует на плюс-минус 3 процента. "
                  "Стартовый набор уже выдан, поэтому первые деньги игрок получает с поля, а не с магазина.")
    add_pic(s, "shop", 0.62, 1.45, w=4.30)
    add_pic(s, "market", 4.68, 1.45, w=4.30)
    text(s, 0.62, 3.98, 4.30, 0.24, "Магазин техники: 6 позиций, цена, наличие, покупка в один клик",
         size=9.5, color=GRAY)
    text(s, 4.68, 3.98, 4.30, 0.24, "Рынок зерна: база, текущая цена, тренд, история и прогноз",
         size=9.5, color=GRAY)
    bullets(s, 0.62, 4.40, 8.76, 1.5, [
        "Экономика: старт 25 000 руб., продажа по ×0,9 от цены, суточный дрейф цен ±3 %, границы 0,80–1,25",
        "Покупка добавляет вторую единицу техники и сразу пишет автосейв — прогресс не теряется",
        "Рейтинг ферм (L): пять ботов со средним балансом 40 000 руб., цель — выйти на первое место",
    ], size=11.5, gap=6)
    page_no(s, 6)

    # ================================= 7. Время, карта, сохранения
    s = new_slide(prs, "Функционал: время, карта, сохранения",
                  "Три системных экрана. Календарь по K: 12 месяцев, четыре сезона, окна сева и уборки, "
                  "ручная погода и кнопки прокрутки времени. Карта по M: схема полей, двор, магазин, "
                  "точка продажи, игрок и вся техника. Сохранения по F3: автосейв плюс три ручных слота, "
                  "быстрые F5 и F9. Запись атомарная, предыдущая версия остаётся резервной копией.")
    add_pic(s, "time", 0.62, 1.45, w=2.85)
    add_pic(s, "map", 3.58, 1.45, w=2.85)
    add_pic(s, "saves", 6.54, 1.45, w=2.85)
    text(s, 0.62, 3.19, 2.85, 0.24, "Время, погода и сезон", size=9.5, color=GRAY)
    text(s, 3.58, 3.19, 2.85, 0.24, "Карта фермы", size=9.5, color=GRAY)
    text(s, 6.54, 3.19, 2.85, 0.24, "Сохранения: авто + 3 слота", size=9.5, color=GRAY)
    bullets(s, 0.62, 3.62, 8.76, 2.4, [
        "Время идёт плавно: 1 игровой час = 2 реальные минуты, дробные часы, плавная смена света",
        "День и ночь, 5 типов погоды, 4 сезона: цвет земли и листвы, дождь, снег, температура",
        "Сохранение — JSON с версией: атомарная запись .tmp → замена, резервная копия .bak",
        "Сохраняются поля, деньги, время, рынок, груз, парк техники, игрок и камера",
        "Открытая панель ставит игру на паузу и блокирует управление — Esc закрывает",
    ], size=11.5, gap=7)
    page_no(s, 7)

    # ================================================ 8. Онлайн-контур
    s = new_slide(prs, "Онлайн-контур: игра + сервис + аналитик",
                  "Отдельная фишка проекта — сквозной онлайн-механизм из трёх частей. "
                  "Игра отправляет каждую продажу в сервис на FastAPI, тот складывает её в SQLite. "
                  "Десктопный аналитик на Tkinter показывает сводку, парсит HTML-таблицу котировок "
                  "через BeautifulSoup и отправляет их обратно. Игра принимает котировки как множитель "
                  "в диапазоне 0,80–1,25. Если сервер выключен, игра работает по локальной модели, "
                  "а очередь продаж сохраняется на диск.")
    blocks = [
        ("Unity", "продажа урожая\nочередь на диске", 0.62),
        ("FastAPI + SQLite", "POST /api/sales\nистория и сводка", 2.85),
        ("Tkinter-аналитик", "графики, сводка\nпарсер котировок", 5.08),
        ("MarketSystem", "множитель 0,80–1,25\nцена в игре", 7.31),
    ]
    for title_, sub, x in blocks:
        card = rect(s, x, 1.55, 2.02, 1.22, fill=CARD, radius=0.10,
                    line=RGBColor(0xDD, 0xD3, 0xEA))
        shape_text(card, title_ + "\n" + sub, size=10.5, bold=False, color=DARK)
        card.text_frame.paragraphs[0].runs[0].font.size = Pt(11.5)
        card.text_frame.paragraphs[0].runs[0].font.bold = True
        card.text_frame.paragraphs[0].runs[0].font.color.rgb = PURPLE_DARK
    for x in (2.66, 4.89, 7.12):
        ar = s.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(x), Inches(2.02),
                                Inches(0.17), Inches(0.26))
        ar.fill.solid()
        ar.fill.fore_color.rgb = PURPLE
        ar.line.fill.background()
        ar.shadow.inherit = False
    back = s.shapes.add_shape(MSO_SHAPE.LEFT_ARROW, Inches(3.10), Inches(3.05),
                              Inches(5.20), Inches(0.20))
    back.fill.solid()
    back.fill.fore_color.rgb = RGBColor(0xC9, 0xB4, 0xDD)
    back.line.fill.background()
    back.shadow.inherit = False
    text(s, 3.10, 3.28, 5.2, 0.24, "GET /api/market/adjustments — котировки возвращаются в игру",
         size=9, color=GRAY, align=PP_ALIGN.CENTER)

    bullets(s, 0.62, 3.72, 8.76, 2.5, [
        "Стек сервиса: Python, FastAPI, Pydantic-валидация, SQLite (таблицы sales и market_quotes), /docs",
        "Аналитик: Tkinter, matplotlib, BeautifulSoup; ошибки сети и HTML показываются, окно не падает",
        "Проверки: 18 pytest-тестов, HTTP-смоук, self-test аналитика без окна",
        "Офлайн-режим: нет сервера — множители 1,0, игра идёт по локальной модели, продажи ждут в очереди",
        "Продажи не двигают цену автоматически: аналитик видит сводку и сам отправляет котировки",
    ], size=11.5, gap=7)
    page_no(s, 8)

    # ================================================ 9. Технологии
    s = new_slide(prs, "Технологии и инструменты",
                  "Стек выбран по принципу минимума зависимостей. Unity 6000 и C# — сцена и вся логика. "
                  "Built-in Render Pipeline, а не URP: flat-shaded low-poly не требует тяжёлого пайплайна, "
                  "а сборка остаётся лёгкой. uGUI и TextMeshPro дают русский текст с кириллицей. "
                  "Blender — семь моделей техники и орудий. Все балансные числа — в JSON, поэтому "
                  "правка экономики не требует пересборки. Серверный контур — Python.")
    cards = [
        ("U", "Unity 6000.6.10f1", "движок, Built-in RP, Linear"),
        ("C#", "C# · .NET Standard 2.1", "69 файлов, ~19 000 строк"),
        ("T", "uGUI + TextMeshPro", "интерфейс строится кодом"),
        ("B", "Blender 5.3", "7 моделей техники и орудий"),
        ("{}", "JSON data-driven", "культуры, машины, экономика"),
        ("Py", "Python + FastAPI", "сервис продаж и котировок"),
        ("DB", "SQLite", "история продаж и цен"),
        ("Tk", "Tkinter + matplotlib", "десктоп-аналитик"),
        ("CC0", "Quaternius · Innerscene", "лицензионно чистые ассеты"),
    ]
    x0, y0, cw, ch, gx, gy = 0.62, 1.45, 2.82, 1.28, 0.15, 0.14
    for i, (badge, name, sub) in enumerate(cards):
        col, row = i % 3, i // 3
        x = x0 + col * (cw + gx)
        y = y0 + row * (ch + gy)
        card = rect(s, x, y, cw, ch, fill=CARD, radius=0.09, line=RGBColor(0xE4, 0xDC, 0xEE))
        circle = rect(s, x + 0.14, y + 0.16, 0.52, 0.52, fill=PURPLE, radius=0.5)
        shape_text(circle, badge, size=10 if len(badge) > 1 else 13, bold=True, color=WHITE)
        text(s, x + 0.76, y + 0.18, cw - 0.9, 0.28, name, size=11, bold=True, color=DARK)
        text(s, x + 0.76, y + 0.50, cw - 0.9, 0.62, sub, size=9, color=GRAY, line=1.1)
    box = rect(s, 0.62, 5.78, 8.76, 0.72, fill=PURPLE_LIGHT, radius=0.10)
    shape_text(box, "Почему так: минимум зависимостей и кинематическая физика дают стабильный FPS "
                    "на слабом железе; JSON позволяет править баланс без пересборки; "
                    "Python — самый быстрый способ поднять серверный контур и аналитику.",
               size=10.5, bold=False, color=PURPLE_DARK, align=PP_ALIGN.LEFT, line=1.1)
    page_no(s, 9)

    # ================================================ 10. Демонстрация
    s = new_slide(prs, "Демонстрация работы",
                  "Видео на полторы минуты, записано без монтажа, одним прогоном. "
                  "Пять шагов: новая игра, сцепка плуга и вспашка, сев с удобрением и пропуск времени, "
                  "уборка комбайном с выгрузкой в прицеп, продажа и сохранение. "
                  "Если видео не откроется, те же шаги показываются на скриншотах в приложении.")
    text(s, 0.62, 1.45, 4.9, 0.28, "СЦЕНАРИЙ ВИДЕО · 90 СЕКУНД", size=10, bold=True, color=PURPLE)
    steps = [
        ("0:00", "Новая игра, двор фермы, осмотр камерой"),
        ("0:15", "Сцепка плуга (G), вспашка поля D"),
        ("0:35", "Сев (V — культура), два прохода удобрения"),
        ("0:55", "Пропуск времени (N), уборка комбайном"),
        ("1:10", "Выгрузка в прицеп (U), продажа (P)"),
        ("1:25", "Магазин, рынок, сохранение (F5)"),
    ]
    y = 1.82
    for t, d in steps:
        text(s, 0.62, y, 0.52, 0.26, t, size=10, bold=True, color=PURPLE)
        text(s, 1.18, y, 4.3, 0.42, d, size=10.5, color=DARK, line=1.1)
        y += 0.55
    add_pic(s, "sale", 0.62, 5.28, w=4.9)
    text(s, 0.62, 6.62, 4.9, 0.24, "HUD: продажа 6 000 л пшеницы, +12 400 руб. в кошелёк",
         size=9, color=GRAY)

    add_pic(s, "yard", 5.78, 1.45, w=3.60)
    text(s, 5.78, 3.48, 3.6, 0.24, "Полный мир собирается кодом из одной сцены", size=9, color=GRAY)
    bullets(s, 5.78, 3.86, 3.60, 2.6, [
        "Сборка Windows x64, запуск одним Play в Unity",
        "Ни одного стороннего плагина",
        "Видео и сборка — на флешке и в облаке",
    ], size=10.5, gap=8)
    page_no(s, 10)

    # ==================================================== 11. Выводы
    s = new_slide(prs, "Выводы",
                  "Все шесть задач закрыты. Механики изучены и подтверждены источниками. "
                  "Цикл работает и проверяется автоматически. Техника и экономика связаны в одну систему. "
                  "Данные вынесены в JSON, поэтому баланс правится без пересборки. "
                  "Прототип стабилен: ноль ошибок компиляции, смоук-тест и 18 тестов сервиса проходят. "
                  "Документация позволяет продолжить работу другому разработчику.")
    marks = [
        "Изучены механики FS25: 29 источников, спорные числа помечены как оценки",
        "Реализован полный цикл «поле → урожай → деньги» — проверяется автотестом",
        "Техника, сцепка, топливо и износ работают; магазин и рынок замкнуты на экономику",
        "Данные вынесены в JSON: культуры, техника и цены правятся без пересборки",
        "Прототип стабилен: 0 ошибок компиляции, смоук-тест и 18 тестов сервиса",
        "Подготовлена документация: README, архитектура, механики, реестр ассетов",
    ]
    y = 1.50
    for m in marks:
        ok = rect(s, 0.62, y + 0.02, 0.30, 0.30, fill=GREEN, radius=0.5)
        shape_text(ok, "✓", size=11, bold=True, color=WHITE)
        text(s, 1.04, y, 8.3, 0.30, m, size=11.5, color=DARK)
        y += 0.46

    text(s, 0.62, 4.42, 8.76, 0.26, "ПРОТОТИП В ЦИФРАХ", size=9.5, bold=True, color=PURPLE)
    stats = [("4", "поля, 2,40 га"), ("5", "культур"), ("7", "машин и орудий"),
             ("1 500", "клеток поля"), ("19 044", "строки C#"), ("0", "ошибок сборки")]
    x = 0.62
    for val, label in stats:
        card = rect(s, x, 4.78, 1.36, 0.92, fill=CARD, radius=0.10, line=RGBColor(0xE4, 0xDC, 0xEE))
        text(s, x + 0.06, 4.86, 1.24, 0.36, val, size=17, bold=True, color=PURPLE, align=PP_ALIGN.CENTER)
        text(s, x + 0.04, 5.28, 1.28, 0.32, label, size=8.5, color=GRAY, align=PP_ALIGN.CENTER, line=1.0)
        x += 1.48
    page_no(s, 11)

    # ============================================== 12. Перспективы
    s = new_slide(prs, "Перспективы развития",
                  "Дорожная карта уже разбита на этапы, каждый опирается на готовый фундамент. "
                  "Ближайший — земля, кредиты и банк. Дальше силосы и логистика, полировка графики и звука. "
                  "После этого животные, производственные цепочки и контракты. "
                  "Отдельная ветка — мобильный порт и полноценный сетевой режим.")
    items = [
        ("Этап 6", "Земля, кредиты, банк", "покупка полей, займы, ежедневные платежи"),
        ("Этап 7", "Силосы и логистика", "хранение, динамические цены, точки сбыта"),
        ("Этап 9", "Графика и звук", "замена примитивов, CC0-звуки, полировка"),
        ("Этап 10+", "Животные и контракты", "коровы и куры, производство, наёмный работник"),
        ("Развитие", "Мобильный порт и сеть", "WebGL/Android, серверный рынок на несколько игроков"),
    ]
    y = 1.50
    for i, (tag, head, sub) in enumerate(items):
        line = rect(s, 1.05, y + 0.30, 0.03, 0.62, fill=RGBColor(0xE0, 0xD6, 0xEC))
        line.line.fill.background()
        dot = rect(s, 0.90, y + 0.16, 0.30, 0.30, fill=PURPLE if i == 0 else WHITE,
                   radius=0.5, line=PURPLE)
        text(s, 1.42, y + 0.05, 1.05, 0.26, tag, size=9.5, bold=True, color=PURPLE)
        text(s, 2.45, y + 0.02, 3.1, 0.28, head, size=12.5, bold=True, color=DARK)
        text(s, 5.62, y + 0.06, 3.76, 0.28, sub, size=10, color=GRAY)
        y += 0.98
    box = rect(s, 0.62, 6.05, 8.76, 0.60, fill=PURPLE_LIGHT, radius=0.10)
    shape_text(box, "Каждый этап добавляет подсистему, не ломая цикл: формат сохранений версионируется, "
                    "а смоук-тест проверяет старые сценарии после каждой итерации.",
               size=10.5, color=PURPLE_DARK, align=PP_ALIGN.LEFT)
    page_no(s, 12)

    # ========================================== 13. Трудности и решения
    s = new_slide(prs, "Трудности и решения",
                  "Три главные сложности. Первая — кириллица: стандартный шрифт TextMeshPro её не содержит, "
                  "а компилятор читал файлы в системной кодировке. Решили динамическим шрифтом "
                  "и сохранением файлов в UTF-8 с BOM. Вторая — физика сцепки: WheelCollider вёл себя "
                  "нестабильно на low-poly колёсах, а жёсткое крепление ломало повороты. Сделали "
                  "кинематическую модель и пружинное рыскание плюс проверку корпусов. Третья — сохранения: "
                  "запись могла оборваться. Сделали атомарную запись с резервной копией.")
    probs = [
        ("Кириллица в интерфейсе",
         "Шрифт TMP без кириллицы, компилятор ломал русский текст в .cs",
         "Динамический TMP-шрифт из LiberationSans (SIL OFL) и UTF-8 с BOM для всех скриптов"),
        ("Сцепка и коллизии",
         "WheelCollider нестабилен, жёсткое крепление ломало поворот, прицеп проходил сквозь забор",
         "Кинематическая физика, пружинное рыскание, реальные корпуса-коллайдеры у прицепа и орудий"),
        ("Надёжность сохранений",
         "Обрыв записи мог испортить файл и обнулить прогресс",
         "Атомарная запись .tmp → замена, резервная копия .bak, версия формата и восстановление"),
    ]
    y = 1.48
    for head, prob, sol in probs:
        card = rect(s, 0.62, y, 8.76, 1.42, fill=CARD, radius=0.08,
                    line=RGBColor(0xE4, 0xDC, 0xEE))
        text(s, 0.80, y + 0.12, 3.2, 0.26, head, size=12, bold=True, color=DARK)
        text(s, 0.80, y + 0.42, 3.9, 0.86, prob, size=9.5, color=GRAY, line=1.12)
        ar = s.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(4.86), Inches(y + 0.62),
                                Inches(0.26), Inches(0.20))
        ar.fill.solid()
        ar.fill.fore_color.rgb = PURPLE
        ar.line.fill.background()
        ar.shadow.inherit = False
        text(s, 5.24, y + 0.34, 3.96, 0.92, sol, size=9.5, color=DARK, line=1.12)
        y += 1.56
    page_no(s, 13)

    # =============================================== 14. Благодарности
    s = prs.slides.add_slide(prs.slide_layouts[6])
    bar = rect(s, 0, 0, 0.26, SH, fill=PURPLE)
    bar.line.fill.background()
    top = rect(s, 0, 0, SW, 0.10, fill=PURPLE)
    top.line.fill.background()
    s.shapes.add_picture(LOGO, Inches(7.55), Inches(0.42), Inches(1.85), Inches(0.93))
    text(s, 0.95, 2.05, 8.0, 0.9, "Спасибо за внимание", size=38, bold=True, color=DARK)
    acc = rect(s, 0.95, 3.02, 2.2, 0.06, fill=PURPLE)
    acc.line.fill.background()
    text(s, 0.95, 3.30, 7.6, 0.32, "Благодарности", size=12, bold=True, color=PURPLE)
    text(s, 0.95, 3.66, 7.9, 1.25,
         "Фомину Алексею Ивановичу — за руководство и разбор каждой итерации.\n"
         "Тестировщикам — за подробные отзывы: по ним исправлено 18 пунктов управления, "
         "физики и интерфейса.\n"
         "Авторам CC0-ассетов Quaternius и Innerscene — за модели, на которых собран мир.",
         size=12, color=GRAY, line=1.25)
    box = rect(s, 0.95, 5.15, 8.2, 0.86, fill=PURPLE_LIGHT, radius=0.10)
    shape_text(box, "Проект: Farm3D Low-Poly  ·  Unity 6000.6.10f1  ·  C#  ·  Python\n"
                    "Сборка, видео и исходный код — на флешке и по ссылке на репозиторий",
               size=11, color=PURPLE_DARK, align=PP_ALIGN.LEFT, line=1.2)
    text(s, 0.95, 6.25, 5.0, 0.3, "[Фамилия Имя Отчество] · [группа] · 2026", size=11, color=GRAY)
    s.notes_slide.notes_text_frame.text = (
        "Спасибо за внимание. Готов ответить на вопросы по механике, архитектуре и планам развития. "
        "Отдельно могу показать сервис и аналитик вживую."
    )
    page_no(s, 14)

    prs.save(OUT)
    print("SAVED:", OUT, os.path.getsize(OUT), "bytes")
    return prs


def check_overflow(prs):
    """Грубая проверка: не вылезает ли текст за пределы своих блоков."""
    warn = 0
    for idx, slide in enumerate(prs.slides, 1):
        for sh in slide.shapes:
            if not sh.has_text_frame:
                continue
            tf = sh.text_frame
            txt = tf.text.strip()
            if not txt:
                continue
            w_in = sh.width / 914400.0
            h_in = sh.height / 914400.0
            if w_in <= 0.2:
                continue
            need = 0.0
            for p in tf.paragraphs:
                size = None
                for r in p.runs:
                    if r.font.size:
                        size = r.font.size.pt
                        break
                size = size or 14
                cpl = max(8, int(w_in * 72 / (size * 0.52)))
                chars = len("".join(r.text for r in p.runs))
                lines = max(1, math.ceil(chars / cpl))
                need += lines * size * 1.18 / 72
                need += (p.space_after.pt / 72) if p.space_after else 0
            if need > h_in + 0.14:
                warn += 1
                print(f"  ! слайд {idx}: {txt[:52]!r} нужно ~{need:.2f}\" при {h_in:.2f}\"")
    print("ПРЕДУПРЕЖДЕНИЙ:", warn)


if __name__ == "__main__":
    p = build()
    print("--- проверка переполнения ---")
    check_overflow(p)
    print("слайдов:", len(p.slides))

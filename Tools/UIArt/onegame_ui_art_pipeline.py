#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
OneGame UI 图像生成管线。

默认会生成一套可直接放进 Unity 的程序化 PNG 占位 UI 图。
如果本机配置了 OPENAI_API_KEY，也可以使用 gpt-image-2 生成整张源图，再按固定网格切图。
"""

from __future__ import annotations

import argparse
import base64
import json
import os
import time
import urllib.error
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from typing import Callable, Iterable

from PIL import Image, ImageDraw, ImageFilter, ImageFont


ROOT_RELATIVE_OUTPUT = Path("xr_application_template/Assets/Gameplay/OneGamePrototype/UIArt")
DEFAULT_MODEL = "gpt-image-2"
OPENAI_IMAGE_URL = "https://api.openai.com/v1/images/generations"

GOLD = (235, 218, 152, 255)
GOLD_DARK = (156, 124, 55, 255)
INK = (23, 26, 29, 255)
PARCHMENT = (216, 204, 170, 255)
PARCHMENT_DARK = (111, 93, 62, 255)
BLUE = (83, 174, 221, 255)
BLUE_DARK = (29, 76, 96, 255)
TEAL = (77, 205, 178, 255)
GREEN = (93, 183, 97, 255)
RED = (208, 68, 68, 255)
PURPLE = (151, 100, 221, 255)
ORANGE = (220, 139, 54, 255)
WHITE = (244, 241, 225, 255)
MUTED = (125, 129, 120, 255)
TRANSPARENT = (0, 0, 0, 0)


@dataclass(frozen=True)
class UIAsset:
    name: str
    category: str
    size: tuple[int, int]
    draw: Callable[[Image.Image, ImageDraw.ImageDraw], None]


@dataclass(frozen=True)
class SheetSpec:
    name: str
    prompt: str
    assets: tuple[str, ...]
    grid: tuple[int, int]
    size: tuple[int, int]


def ensure_dirs(output: Path) -> dict[str, Path]:
    dirs = {
        "root": output,
        "core": output / "Generated" / "Core",
        "icons": output / "Generated" / "Icons",
        "p0": output / "Generated" / "P0",
        "p0_icons": output / "Generated" / "P0Icons",
        "mockups": output / "Generated" / "Mockups",
        "p0_mockups": output / "Generated" / "P0Mockups",
        "source": output / "SourceSheets",
        "p0_source": output / "SourceSheets" / "P0",
        "openai_source": output / "SourceSheets" / "OpenAI",
        "openai_sliced": output / "Sliced" / "OpenAI",
        "data": output / "Data",
    }
    for path in dirs.values():
        path.mkdir(parents=True, exist_ok=True)
    return dirs


def rgba(hex_color: str, alpha: int = 255) -> tuple[int, int, int, int]:
    hex_color = hex_color.lstrip("#")
    return tuple(int(hex_color[i : i + 2], 16) for i in (0, 2, 4)) + (alpha,)


def add_shadow(base: Image.Image, mask: Image.Image, offset=(0, 6), blur=12, color=(0, 0, 0, 110)) -> None:
    shadow = Image.new("RGBA", base.size, TRANSPARENT)
    shadow.paste(color, offset, mask)
    shadow = shadow.filter(ImageFilter.GaussianBlur(blur))
    base.alpha_composite(shadow)


def rounded_panel(img: Image.Image, box, radius: int, fill, outline=GOLD, width: int = 3) -> None:
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle(box, radius=radius, fill=255)
    add_shadow(img, mask, blur=14)
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def glow_circle(img: Image.Image, center, radius: int, color, blur: int = 16) -> None:
    layer = Image.new("RGBA", img.size, TRANSPARENT)
    ld = ImageDraw.Draw(layer)
    x, y = center
    ld.ellipse((x - radius, y - radius, x + radius, y + radius), fill=color)
    layer = layer.filter(ImageFilter.GaussianBlur(blur))
    img.alpha_composite(layer)


def font(size: int) -> ImageFont.ImageFont:
    candidates = [
        "/System/Library/Fonts/PingFang.ttc",
        "/System/Library/Fonts/Supplemental/Arial Unicode.ttf",
        "/System/Library/Fonts/Helvetica.ttc",
    ]
    for candidate in candidates:
        if Path(candidate).exists():
            try:
                return ImageFont.truetype(candidate, size)
            except Exception:
                pass
    return ImageFont.load_default()


def center_text(draw: ImageDraw.ImageDraw, box, text: str, fill=WHITE, size=28) -> None:
    f = font(size)
    bbox = draw.textbbox((0, 0), text, font=f)
    w = bbox[2] - bbox[0]
    h = bbox[3] - bbox[1]
    x = box[0] + ((box[2] - box[0]) - w) / 2
    y = box[1] + ((box[3] - box[1]) - h) / 2
    draw.text((x, y), text, fill=fill, font=f)


def draw_book_page(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
    rounded_panel(img, (24, 20, img.width - 24, img.height - 20), 28, rgba("2e2b24", 245), GOLD, 5)
    draw.rounded_rectangle((54, 50, img.width - 54, img.height - 50), radius=20, fill=rgba("ddd1aa", 238), outline=GOLD_DARK, width=3)
    for i in range(6):
        y = 120 + i * 64
        draw.line((100, y, img.width - 100, y), fill=rgba("8e7547", 125), width=3)
    glow_circle(img, (img.width // 2, 72), 26, rgba("fff2a8", 100))


def draw_panel_dark(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
    rounded_panel(img, (10, 10, img.width - 10, img.height - 10), 24, rgba("171b1e", 235), rgba("667173", 255), 3)
    draw.rounded_rectangle((26, 26, img.width - 26, img.height - 26), radius=18, outline=rgba("e8d798", 120), width=2)


def draw_button_factory(fill, outline=GOLD, label="") -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def draw_button(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        rounded_panel(img, (8, 8, img.width - 8, img.height - 8), 18, fill, outline, 3)
        draw.line((26, 20, img.width - 26, 20), fill=rgba("ffffff", 60), width=2)
        if label:
            center_text(draw, (8, 8, img.width - 8, img.height - 8), label, WHITE, 26)

    return draw_button


def draw_slot_factory(outline, fill=rgba("273138", 190), inner=None) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def draw_slot(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        rounded_panel(img, (8, 8, img.width - 8, img.height - 8), 14, fill, outline, 4)
        if inner:
            draw.rounded_rectangle((24, 24, img.width - 24, img.height - 24), radius=10, outline=inner, width=3)

    return draw_slot


def draw_bar_factory(color) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def draw_bar(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        rounded_panel(img, (8, 20, img.width - 8, img.height - 20), 22, rgba("151819", 230), rgba("4a5152", 255), 3)
        draw.rounded_rectangle((20, 32, img.width - 20, img.height - 32), radius=14, fill=color)
        draw.line((30, 38, img.width - 30, 38), fill=rgba("ffffff", 65), width=3)

    return draw_bar


def draw_tab_factory(active: bool) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def draw_tab(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        fill = rgba("e0d1a1", 240) if active else rgba("2c3030", 230)
        outline = GOLD if active else rgba("7e816f", 255)
        rounded_panel(img, (6, 6, img.width - 6, img.height - 6), 16, fill, outline, 3)
        draw.rectangle((img.width - 18, 28, img.width - 8, img.height - 28), fill=outline)

    return draw_tab


def draw_icon_base(img: Image.Image, color=GOLD, ring=True) -> ImageDraw.ImageDraw:
    glow_circle(img, (img.width // 2, img.height // 2), 40, (*color[:3], 65))
    draw = ImageDraw.Draw(img)
    if ring:
        draw.ellipse((12, 12, img.width - 12, img.height - 12), outline=rgba("f0df9a", 210), width=5)
        draw.ellipse((24, 24, img.width - 24, img.height - 24), outline=rgba("ffffff", 55), width=2)
    return draw


def line_icon(points: Iterable[tuple[int, int]], color=WHITE, width=8) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, _unused: ImageDraw.ImageDraw) -> None:
        draw = draw_icon_base(img)
        draw.line(list(points), fill=color, width=width, joint="curve")

    return _draw


def draw_simple_icon(kind: str) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, _unused: ImageDraw.ImageDraw) -> None:
        d = draw_icon_base(img)
        cx, cy = img.width // 2, img.height // 2
        if kind == "health":
            d.polygon([(cx, 86), (42, 48), (30, 72), (cx, 102), (98, 72), (86, 48)], fill=RED)
        elif kind == "stamina":
            d.polygon([(52, 20), (88, 20), (72, 56), (94, 56), (44, 108), (60, 68), (40, 68)], fill=GREEN)
        elif kind == "hunger":
            d.ellipse((34, 44, 76, 92), fill=ORANGE)
            d.rectangle((72, 34, 82, 100), fill=WHITE)
            d.rectangle((88, 34, 94, 100), fill=WHITE)
        elif kind == "thirst":
            d.polygon([(cx, 24), (78, 72), (cx, 108), (50, 72)], fill=BLUE)
        elif kind == "mind":
            d.ellipse((34, 36, 94, 88), outline=PURPLE, width=9)
            d.line((40, 64, 88, 64), fill=PURPLE, width=6)
        elif kind == "coin":
            d.ellipse((34, 28, 94, 100), fill=GOLD, outline=GOLD_DARK, width=5)
            center_text(d, (34, 28, 94, 100), "G", INK, 38)
        elif kind == "wood":
            d.rectangle((34, 42, 94, 76), fill=rgba("8b5b2b", 255))
            d.line((40, 50, 88, 68), fill=rgba("d1a066", 255), width=4)
        elif kind == "stone":
            d.polygon([(32, 78), (48, 42), (84, 32), (102, 72), (78, 102), (42, 98)], fill=rgba("9ca0a0", 255))
        elif kind == "ore":
            d.polygon([(28, 82), (46, 36), (84, 30), (104, 76), (76, 104), (44, 98)], fill=rgba("39454d", 255))
            d.polygon([(54, 44), (72, 38), (84, 66), (62, 74)], fill=BLUE)
        elif kind == "herb":
            d.line((64, 100, 64, 42), fill=GREEN, width=8)
            d.ellipse((34, 44, 66, 74), fill=GREEN)
            d.ellipse((64, 36, 98, 70), fill=rgba("78d07a", 255))
        elif kind == "sword":
            d.line((36, 96, 88, 32), fill=WHITE, width=10)
            d.line((32, 72, 58, 98), fill=GOLD, width=8)
        elif kind == "shield":
            d.polygon([(64, 22), (100, 38), (94, 82), (64, 108), (34, 82), (28, 38)], fill=rgba("5e7f91", 255), outline=WHITE)
        elif kind == "staff":
            d.line((44, 102, 84, 26), fill=rgba("8a642c", 255), width=8)
            d.ellipse((70, 16, 102, 48), fill=PURPLE, outline=GOLD, width=3)
        elif kind == "bow":
            d.arc((34, 20, 94, 108), start=88, end=272, fill=rgba("a16d34", 255), width=8)
            d.line((64, 24, 64, 104), fill=WHITE, width=3)
        elif kind == "gun":
            d.rectangle((28, 52, 86, 70), fill=rgba("40464a", 255))
            d.rectangle((70, 68, 88, 94), fill=rgba("303336", 255))
            d.rectangle((86, 56, 108, 64), fill=rgba("2b2e30", 255))
        elif kind == "hammer":
            d.rectangle((34, 34, 92, 54), fill=rgba("596064", 255))
            d.line((72, 52, 42, 104), fill=rgba("8b5b2b", 255), width=10)
        elif kind == "pickaxe":
            d.arc((24, 24, 104, 86), start=200, end=340, fill=rgba("c0c4c4", 255), width=9)
            d.line((68, 58, 44, 106), fill=rgba("8b5b2b", 255), width=9)
        elif kind == "book":
            d.rounded_rectangle((30, 30, 94, 100), radius=8, fill=PARCHMENT, outline=GOLD_DARK, width=4)
            d.line((64, 32, 64, 98), fill=GOLD_DARK, width=3)
        elif kind == "quest":
            center_text(d, (20, 18, 108, 108), "?", GOLD, 72)
        elif kind == "trade":
            d.line((34, 50, 92, 50), fill=TEAL, width=7)
            d.polygon([(92, 50), (76, 38), (76, 62)], fill=TEAL)
            d.line((94, 82, 36, 82), fill=GOLD, width=7)
            d.polygon([(36, 82), (52, 70), (52, 94)], fill=GOLD)
        elif kind == "home":
            d.polygon([(30, 62), (64, 30), (98, 62)], fill=GOLD)
            d.rectangle((40, 62, 88, 100), fill=rgba("8b5b2b", 255))
        elif kind == "portal":
            d.ellipse((30, 22, 98, 106), outline=BLUE, width=10)
            d.ellipse((46, 38, 82, 90), fill=rgba("75a7ff", 170))
        elif kind == "settings":
            d.ellipse((44, 44, 84, 84), outline=WHITE, width=10)
            for x, y in [(64, 24), (64, 104), (24, 64), (104, 64)]:
                d.line((64, 64, x, y), fill=WHITE, width=7)
        elif kind == "warning":
            d.polygon([(64, 20), (108, 104), (20, 104)], fill=ORANGE, outline=WHITE)
            center_text(d, (20, 34, 108, 106), "!", INK, 58)
        elif kind == "lock":
            d.rounded_rectangle((36, 58, 92, 102), radius=8, fill=rgba("5b6266", 255))
            d.arc((44, 24, 84, 72), 180, 360, fill=WHITE, width=8)
        elif kind == "check":
            d.line((34, 68, 56, 92, 96, 38), fill=GREEN, width=11)
        elif kind == "close":
            d.line((38, 38, 90, 90), fill=RED, width=10)
            d.line((90, 38, 38, 90), fill=RED, width=10)
        else:
            center_text(d, (18, 18, 110, 110), kind[:2].upper(), GOLD, 38)

    return _draw


def draw_notice_factory(accent, danger=False) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        fill = rgba("2a2f30", 238)
        outline = RED if danger else accent
        rounded_panel(img, (8, 8, img.width - 8, img.height - 8), 20, fill, outline, 4)
        draw.rounded_rectangle((26, 22, 104, img.height - 22), radius=16, fill=rgba("151819", 230), outline=outline, width=3)
        draw.ellipse((44, 40, 86, 82), fill=outline)
        draw.rectangle((128, 30, img.width - 38, 44), fill=rgba("f4f1e1", 180))
        draw.rectangle((128, 62, img.width - 82, 76), fill=rgba("f4f1e1", 95))
        draw.rectangle((128, 92, img.width - 150, 106), fill=rgba("f4f1e1", 70))

    return _draw


def draw_card_factory(accent, state="normal", rows=3) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        fill = rgba("202526", 238)
        outline = accent
        if state == "locked":
            fill = rgba("161819", 220)
            outline = rgba("666b6c", 255)
        elif state == "danger":
            outline = RED
        elif state == "complete":
            outline = GREEN
        elif state == "active":
            outline = BLUE
        rounded_panel(img, (8, 8, img.width - 8, img.height - 8), 22, fill, outline, 4)
        draw.rectangle((28, 26, 40, img.height - 26), fill=outline)
        draw.rounded_rectangle((58, 26, 128, 96), radius=14, fill=rgba("121416", 220), outline=rgba("f4f1e1", 80), width=2)
        draw.ellipse((78, 44, 108, 74), fill=outline)
        for i in range(rows):
            y = 34 + i * 30
            width = img.width - 174 - i * 38
            draw.rounded_rectangle((148, y, 148 + width, y + 14), radius=7, fill=rgba("f4f1e1", 150 - i * 25))
        if state == "locked":
            draw.arc((img.width - 82, img.height - 86, img.width - 36, img.height - 34), 180, 360, fill=WHITE, width=6)
            draw.rounded_rectangle((img.width - 88, img.height - 58, img.width - 30, img.height - 20), radius=7, fill=rgba("5b6266", 255))
        elif state == "complete":
            draw.line((img.width - 92, img.height - 44, img.width - 70, img.height - 22, img.width - 34, img.height - 70), fill=GREEN, width=8)

    return _draw


def draw_small_badge_factory(color, mark="circle") -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        glow_circle(img, (img.width // 2, img.height // 2), 44, (*color[:3], 80), blur=18)
        draw.ellipse((12, 12, img.width - 12, img.height - 12), fill=rgba("151819", 235), outline=color, width=5)
        if mark == "warning":
            draw.polygon([(64, 28), (100, 96), (28, 96)], fill=color)
            center_text(draw, (28, 36, 100, 98), "!", INK, 48)
        elif mark == "lock":
            draw.arc((42, 30, 86, 78), 180, 360, fill=WHITE, width=7)
            draw.rounded_rectangle((36, 58, 92, 100), radius=8, fill=color)
        elif mark == "plus":
            draw.line((64, 34, 64, 94), fill=color, width=10)
            draw.line((34, 64, 94, 64), fill=color, width=10)
        elif mark == "minus":
            draw.line((34, 64, 94, 64), fill=color, width=10)
        elif mark == "star":
            draw.polygon([(64, 28), (74, 54), (102, 54), (80, 70), (90, 100), (64, 82), (38, 100), (48, 70), (26, 54), (54, 54)], fill=color)
        else:
            draw.ellipse((38, 38, 90, 90), fill=color)

    return _draw


def draw_item_slot_state_factory(accent, fill=rgba("273138", 210), mark="none") -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        rounded_panel(img, (8, 8, img.width - 8, img.height - 8), 14, fill, accent, 4)
        draw.rounded_rectangle((26, 26, img.width - 26, img.height - 26), radius=10, fill=rgba("121416", 95), outline=rgba("f4f1e1", 45), width=2)
        if mark == "plus":
            draw.line((64, 42, 64, 86), fill=accent, width=8)
            draw.line((42, 64, 86, 64), fill=accent, width=8)
        elif mark == "x":
            draw.line((42, 42, 86, 86), fill=RED, width=8)
            draw.line((86, 42, 42, 86), fill=RED, width=8)
        elif mark == "lock":
            draw.arc((46, 38, 82, 74), 180, 360, fill=WHITE, width=6)
            draw.rounded_rectangle((40, 60, 88, 94), radius=7, fill=accent)
        elif mark == "changed":
            draw.line((38, 52, 88, 52), fill=TEAL, width=6)
            draw.polygon([(88, 52), (74, 42), (74, 62)], fill=TEAL)
            draw.line((90, 78, 40, 78), fill=GOLD, width=6)
            draw.polygon([(40, 78), (54, 68), (54, 88)], fill=GOLD)

    return _draw


def draw_progress_asset_factory(accent, danger=False) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        outline = RED if danger else accent
        rounded_panel(img, (8, 16, img.width - 8, img.height - 16), 22, rgba("151819", 235), outline, 3)
        draw.rounded_rectangle((26, 34, img.width - 26, img.height - 34), radius=13, fill=rgba("303436", 255))
        draw.rounded_rectangle((30, 38, int(img.width * 0.68), img.height - 38), radius=10, fill=outline)
        for x in range(46, int(img.width * 0.68), 42):
            draw.line((x, 40, x - 16, img.height - 40), fill=rgba("ffffff", 55), width=3)

    return _draw


def draw_quality_result_factory(accent, stars=3) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        rounded_panel(img, (8, 8, img.width - 8, img.height - 8), 22, rgba("202526", 238), accent, 4)
        draw.rounded_rectangle((32, 34, 136, 138), radius=18, fill=rgba("121416", 230), outline=accent, width=3)
        for i in range(stars):
            x = 182 + i * 58
            draw.polygon([(x, 50), (x + 12, 78), (x + 42, 78), (x + 18, 96), (x + 28, 128), (x, 108), (x - 28, 128), (x - 18, 96), (x - 42, 78), (x - 12, 78)], fill=accent)
        draw.rectangle((180, 154, img.width - 46, 168), fill=rgba("f4f1e1", 110))

    return _draw


def draw_healthbar_factory(accent, boss=False) -> Callable[[Image.Image, ImageDraw.ImageDraw], None]:
    def _draw(img: Image.Image, draw: ImageDraw.ImageDraw) -> None:
        radius = 18 if boss else 14
        outline = accent
        rounded_panel(img, (8, 14, img.width - 8, img.height - 14), radius, rgba("151819", 235), outline, 3)
        draw.rounded_rectangle((28, 34, img.width - 28, img.height - 34), radius=10, fill=rgba("303436", 255))
        draw.rounded_rectangle((32, 38, int(img.width * (0.82 if boss else 0.64)), img.height - 38), radius=8, fill=accent)
        if boss:
            draw.line((40, 24, img.width - 40, 24), fill=GOLD, width=3)
            draw.line((40, img.height - 24, img.width - 40, img.height - 24), fill=GOLD, width=3)

    return _draw


def build_assets() -> list[UIAsset]:
    assets: list[UIAsset] = [
        UIAsset("ui_panel_book_page", "core", (768, 1024), draw_book_page),
        UIAsset("ui_panel_dark_large", "core", (768, 512), draw_panel_dark),
        UIAsset("ui_panel_modal", "core", (640, 420), draw_panel_dark),
        UIAsset("ui_tooltip_panel", "core", (420, 180), draw_panel_dark),
        UIAsset("ui_button_primary", "core", (320, 96), draw_button_factory(rgba("566e57", 245), GOLD, "")),
        UIAsset("ui_button_secondary", "core", (320, 96), draw_button_factory(rgba("34444a", 245), rgba("b8c1bd", 255), "")),
        UIAsset("ui_button_danger", "core", (320, 96), draw_button_factory(rgba("7a3434", 245), rgba("ffb2a6", 255), "")),
        UIAsset("ui_button_disabled", "core", (320, 96), draw_button_factory(rgba("343638", 180), rgba("6d7070", 220), "")),
        UIAsset("ui_tab_active", "core", (220, 96), draw_tab_factory(True)),
        UIAsset("ui_tab_inactive", "core", (220, 96), draw_tab_factory(False)),
        UIAsset("ui_inventory_slot_empty", "core", (128, 128), draw_slot_factory(rgba("9fbfd0", 190))),
        UIAsset("ui_inventory_slot_hover", "core", (128, 128), draw_slot_factory(rgba("fff0a4", 255), inner=rgba("fff0a4", 190))),
        UIAsset("ui_inventory_slot_locked", "core", (128, 128), draw_slot_factory(rgba("5c6268", 200), fill=rgba("161819", 210), inner=rgba("30353a", 200))),
        UIAsset("ui_inventory_slot_quest", "core", (128, 128), draw_slot_factory(GOLD, inner=rgba("fff0a4", 210))),
        UIAsset("ui_rarity_common", "core", (128, 128), draw_slot_factory(rgba("d6d6d6", 255))),
        UIAsset("ui_rarity_uncommon", "core", (128, 128), draw_slot_factory(GREEN)),
        UIAsset("ui_rarity_rare", "core", (128, 128), draw_slot_factory(BLUE)),
        UIAsset("ui_rarity_epic", "core", (128, 128), draw_slot_factory(PURPLE)),
        UIAsset("ui_bar_health", "core", (512, 72), draw_bar_factory(RED)),
        UIAsset("ui_bar_stamina", "core", (512, 72), draw_bar_factory(GREEN)),
        UIAsset("ui_bar_hunger", "core", (512, 72), draw_bar_factory(ORANGE)),
        UIAsset("ui_bar_thirst", "core", (512, 72), draw_bar_factory(BLUE)),
        UIAsset("ui_bar_mind", "core", (512, 72), draw_bar_factory(PURPLE)),
    ]

    icon_names = [
        "health", "stamina", "hunger", "thirst", "mind", "coin", "wood", "stone", "ore", "herb",
        "food", "potion", "sword", "shield", "staff", "bow", "gun", "hammer", "pickaxe", "book",
        "quest", "commission", "trade", "guild", "home", "portal", "dungeon", "settings", "voice", "warning",
        "lock", "check", "close", "pet", "farm", "fish", "map", "clue", "event", "storage",
    ]
    for name in icon_names:
        assets.append(UIAsset("ui_icon_" + name, "icons", (128, 128), draw_simple_icon(name)))

    return assets


def build_p0_assets() -> list[UIAsset]:
    assets: list[UIAsset] = []

    status_specs = [
        ("ui_p0_notice_pickup", BLUE, False),
        ("ui_p0_notice_gold_delta", GOLD, False),
        ("ui_p0_notice_bag_full", ORANGE, True),
        ("ui_p0_notice_low_health", RED, True),
        ("ui_p0_notice_low_stamina", GREEN, True),
        ("ui_p0_notice_hunger_danger", ORANGE, True),
        ("ui_p0_notice_thirst_danger", BLUE, True),
        ("ui_p0_notice_material_missing", RED, True),
        ("ui_p0_notice_level_locked", MUTED, True),
        ("ui_p0_notice_interaction_prompt", TEAL, False),
        ("ui_p0_notice_interaction_unavailable", MUTED, True),
        ("ui_p0_notice_protected_area", GREEN, False),
        ("ui_p0_notice_night_danger", PURPLE, True),
        ("ui_p0_notice_durability_broken", RED, True),
        ("ui_p0_notice_ammo_missing", ORANGE, True),
        ("ui_p0_notice_risky_confirm", RED, True),
    ]
    for name, color, danger in status_specs:
        assets.append(UIAsset(name, "p0", (512, 160), draw_notice_factory(color, danger)))

    task_specs = [
        ("ui_p0_task_card_available", GOLD, "normal"),
        ("ui_p0_task_card_active", BLUE, "active"),
        ("ui_p0_task_card_complete", GREEN, "complete"),
        ("ui_p0_task_card_failed", RED, "danger"),
        ("ui_p0_task_card_locked", MUTED, "locked"),
        ("ui_p0_task_card_tracked", TEAL, "active"),
        ("ui_p0_task_reward_strip", GOLD, "normal"),
        ("ui_p0_task_objective_row", BLUE, "normal"),
        ("ui_p0_task_progress_row", TEAL, "active"),
        ("ui_p0_task_rank_f", MUTED, "normal"),
        ("ui_p0_task_rank_e", GREEN, "normal"),
        ("ui_p0_task_rank_d", BLUE, "normal"),
        ("ui_p0_task_rank_c", PURPLE, "normal"),
        ("ui_p0_task_mainline", GOLD, "active"),
        ("ui_p0_task_daily", ORANGE, "normal"),
        ("ui_p0_task_guild", TEAL, "normal"),
    ]
    for name, color, state in task_specs:
        assets.append(UIAsset(name, "p0", (640, 180), draw_card_factory(color, state, 3)))

    trade_specs = [
        ("ui_p0_shop_slot_buyable", GREEN, "none"),
        ("ui_p0_shop_slot_insufficient_gold", RED, "x"),
        ("ui_p0_shop_slot_sold_out", MUTED, "lock"),
        ("ui_p0_shop_slot_level_locked", PURPLE, "lock"),
        ("ui_p0_shop_price_tag", GOLD, "none"),
        ("ui_p0_shop_stock_tag", BLUE, "none"),
        ("ui_p0_trade_slot_local", TEAL, "plus"),
        ("ui_p0_trade_slot_remote", BLUE, "plus"),
        ("ui_p0_trade_slot_local_locked", GREEN, "lock"),
        ("ui_p0_trade_slot_remote_locked", GOLD, "lock"),
        ("ui_p0_trade_slot_changed", ORANGE, "changed"),
        ("ui_p0_trade_confirm_bar", GREEN, "none"),
        ("ui_p0_trade_cancel_bar", RED, "x"),
        ("ui_p0_trade_warning_changed", ORANGE, "changed"),
        ("ui_p0_trade_gold_input", GOLD, "none"),
        ("ui_p0_trade_empty_side", MUTED, "none"),
    ]
    for name, color, mark in trade_specs:
        size = (128, 128) if "slot" in name else (420, 96)
        assets.append(UIAsset(name, "p0", size, draw_item_slot_state_factory(color, mark=mark)))

    crafting_specs = [
        ("ui_p0_craft_recipe_ready", GREEN, "active"),
        ("ui_p0_craft_recipe_missing_material", RED, "danger"),
        ("ui_p0_craft_recipe_missing_tool", ORANGE, "danger"),
        ("ui_p0_craft_recipe_level_locked", MUTED, "locked"),
        ("ui_p0_craft_material_slot_ready", GREEN, "plus"),
        ("ui_p0_craft_material_slot_missing", RED, "x"),
        ("ui_p0_craft_tool_slot_ready", BLUE, "plus"),
        ("ui_p0_craft_tool_slot_missing", ORANGE, "x"),
        ("ui_p0_craft_progress", TEAL, "progress"),
        ("ui_p0_craft_quality_common", rgba("d6d6d6", 255), "quality1"),
        ("ui_p0_craft_quality_good", GREEN, "quality2"),
        ("ui_p0_craft_quality_rare", BLUE, "quality3"),
        ("ui_p0_craft_quality_epic", PURPLE, "quality4"),
        ("ui_p0_craft_success_rate", GOLD, "progress"),
        ("ui_p0_craft_repair_cost", ORANGE, "normal"),
        ("ui_p0_craft_result_panel", GOLD, "quality3"),
    ]
    for name, color, kind in crafting_specs:
        if kind == "progress":
            assets.append(UIAsset(name, "p0", (512, 84), draw_progress_asset_factory(color)))
        elif kind.startswith("quality"):
            stars = int(kind[-1])
            assets.append(UIAsset(name, "p0", (420, 190), draw_quality_result_factory(color, stars)))
        elif "slot" in name:
            mark = "plus" if "ready" in name else "x"
            assets.append(UIAsset(name, "p0", (128, 128), draw_item_slot_state_factory(color, mark=mark)))
        else:
            assets.append(UIAsset(name, "p0", (640, 180), draw_card_factory(color, kind, 3)))

    dungeon_specs = [
        ("ui_p0_healthbar_enemy_normal", RED, False),
        ("ui_p0_healthbar_enemy_elite", PURPLE, False),
        ("ui_p0_healthbar_boss", RED, True),
        ("ui_p0_dungeon_entry_card", PURPLE, "active"),
        ("ui_p0_dungeon_room_progress", BLUE, "progress"),
        ("ui_p0_dungeon_remaining_enemy", RED, "normal"),
        ("ui_p0_dungeon_reward_slot", GOLD, "plus"),
        ("ui_p0_dungeon_reward_rare_slot", PURPLE, "plus"),
        ("ui_p0_dungeon_failure_panel", RED, "danger"),
        ("ui_p0_dungeon_death_no_bag_drop", GREEN, "normal"),
        ("ui_p0_dungeon_revive_button", BLUE, "normal"),
        ("ui_p0_dungeon_exit_button", GOLD, "normal"),
        ("ui_p0_dungeon_key_clue", PURPLE, "normal"),
        ("ui_p0_dungeon_first_clear_badge", GOLD, "star"),
        ("ui_p0_dungeon_repeat_reward_badge", BLUE, "circle"),
        ("ui_p0_dungeon_durability_loss", ORANGE, "warning"),
    ]
    for name, color, kind in dungeon_specs:
        if "healthbar" in name:
            assets.append(UIAsset(name, "p0", (640 if kind else 420, 80), draw_healthbar_factory(color, bool(kind))))
        elif kind == "progress":
            assets.append(UIAsset(name, "p0", (512, 84), draw_progress_asset_factory(color)))
        elif "slot" in name:
            assets.append(UIAsset(name, "p0", (128, 128), draw_item_slot_state_factory(color, mark="plus")))
        elif "badge" in name or "loss" in name:
            mark = "star" if kind == "star" else ("warning" if kind == "warning" else "circle")
            assets.append(UIAsset(name, "p0_icons", (128, 128), draw_small_badge_factory(color, mark)))
        else:
            assets.append(UIAsset(name, "p0", (640, 180), draw_card_factory(color, kind, 3)))

    pet_home_specs = [
        ("ui_p0_pet_tame_card", TEAL, "active"),
        ("ui_p0_pet_loyalty_bar", GREEN, "progress"),
        ("ui_p0_pet_injured_badge", RED, "warning"),
        ("ui_p0_pet_low_loyalty_badge", ORANGE, "warning"),
        ("ui_p0_pet_contract_stone_slot", PURPLE, "plus"),
        ("ui_p0_pet_food_slot", GREEN, "plus"),
        ("ui_p0_home_build_card", GOLD, "normal"),
        ("ui_p0_home_material_slot", ORANGE, "plus"),
        ("ui_p0_home_build_timer", BLUE, "progress"),
        ("ui_p0_home_worker_hire_card", TEAL, "normal"),
        ("ui_p0_farm_growth_bar", GREEN, "progress"),
        ("ui_p0_farm_ready_badge", GREEN, "star"),
        ("ui_p0_livestock_feed_badge", ORANGE, "circle"),
        ("ui_p0_storage_upgrade_card", GOLD, "normal"),
        ("ui_p0_blueprint_slot", BLUE, "plus"),
        ("ui_p0_build_locked_warning", MUTED, "lock"),
    ]
    for name, color, kind in pet_home_specs:
        if kind == "progress":
            assets.append(UIAsset(name, "p0", (512, 84), draw_progress_asset_factory(color)))
        elif kind in ("warning", "star", "circle", "lock"):
            assets.append(UIAsset(name, "p0_icons", (128, 128), draw_small_badge_factory(color, kind)))
        elif "slot" in name:
            assets.append(UIAsset(name, "p0", (128, 128), draw_item_slot_state_factory(color, mark="plus")))
        else:
            assets.append(UIAsset(name, "p0", (640, 180), draw_card_factory(color, kind, 3)))

    icon_names = [
        "water", "berry", "meat", "bread", "plank", "leather", "cloth", "ingot", "gunpowder", "arrow",
        "bullet", "axe", "fishing_rod", "hoe", "sickle", "alchemy_pot", "forge", "repair_hammer", "contract_stone", "cage",
        "fireball", "heal_spell", "barrier_spell", "light_spell", "trap", "throwable", "poison", "bleed", "safe_zone", "night",
        "main_quest", "side_quest", "daily_commission", "guild_commission", "recipe", "quality", "success_rate", "enchant", "identify", "team",
        "friend", "permission", "log", "sort", "filter", "search", "comfort", "save", "back", "page",
    ]
    for name in icon_names:
        assets.append(UIAsset("ui_p0_icon_" + name, "p0_icons", (128, 128), draw_simple_icon(name)))

    return assets


def save_png(img: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path, "PNG")


def generate_asset(asset: UIAsset, dirs: dict[str, Path]) -> dict:
    img = Image.new("RGBA", asset.size, TRANSPARENT)
    draw = ImageDraw.Draw(img)
    asset.draw(img, draw)
    if asset.category == "icons":
        target_dir = dirs["icons"]
    elif asset.category == "p0_icons":
        target_dir = dirs["p0_icons"]
    elif asset.category == "p0":
        target_dir = dirs["p0"]
    else:
        target_dir = dirs["core"]
    path = target_dir / f"{asset.name}.png"
    save_png(img, path)
    return {
        "name": asset.name,
        "category": asset.category,
        "size": list(asset.size),
        "path": str(path),
        "unityPath": "Assets/" + str(path).split("/Assets/", 1)[1] if "/Assets/" in str(path) else str(path),
    }


def draw_mockup_background(size=(1536, 1024)) -> Image.Image:
    img = Image.new("RGBA", size, rgba("111315", 255))
    d = ImageDraw.Draw(img)
    for y in range(0, size[1], 32):
        shade = 18 + int(y / size[1] * 18)
        d.rectangle((0, y, size[0], y + 32), fill=(shade, shade + 3, shade + 4, 255))
    glow_circle(img, (size[0] // 2, 140), 180, rgba("e8d798", 45), blur=60)
    return img


def generate_mockups(dirs: dict[str, Path]) -> list[dict]:
    mockups: list[dict] = []
    specs = [
        ("ui_mockup_mystic_book_home", "神秘书本 / 首页"),
        ("ui_mockup_inventory", "神秘书本 / 背包"),
        ("ui_mockup_commission_board", "委托板"),
        ("ui_mockup_trade", "面对面交易"),
        ("ui_mockup_vendor", "商店"),
        ("ui_mockup_adventure_group", "冒险团"),
        ("ui_mockup_audio_settings", "语音设置"),
        ("ui_mockup_dungeon_reward", "副本结算"),
    ]
    f_title = font(48)
    f_body = font(28)
    for index, (name, title) in enumerate(specs):
        img = draw_mockup_background()
        d = ImageDraw.Draw(img)
        rounded_panel(img, (70, 70, 1466, 954), 34, rgba("222721", 235), GOLD, 5)
        d.text((110, 105), title, fill=GOLD, font=f_title)
        d.line((110, 180, 1420, 180), fill=rgba("e8d798", 150), width=4)
        if "背包" in title or "交易" in title:
            for r in range(4):
                for c in range(6):
                    x = 120 + c * 116
                    y = 230 + r * 116
                    d.rounded_rectangle((x, y, x + 92, y + 92), radius=14, fill=rgba("293136", 220), outline=rgba("9fbfd0", 190), width=3)
            rounded_panel(img, (900, 240, 1360, 800), 24, rgba("171b1e", 220), rgba("8fa3a7", 255), 3)
        elif "委托" in title or "冒险团" in title:
            for i in range(5):
                y = 230 + i * 120
                rounded_panel(img, (120, y, 930, y + 88), 18, rgba("303833", 235), rgba("c9b56e", 255), 3)
                d.text((150, y + 24), f"任务卡 {i + 1}", fill=WHITE, font=f_body)
            rounded_panel(img, (1010, 230, 1380, 830), 24, rgba("171b1e", 220), BLUE, 3)
        elif "设置" in title:
            for i in range(7):
                y = 230 + i * 82
                d.text((140, y), f"音量项 {i + 1}", fill=WHITE, font=f_body)
                d.rounded_rectangle((420, y + 10, 1050, y + 38), radius=14, fill=rgba("151819", 230), outline=rgba("657070", 255), width=3)
                d.rounded_rectangle((430, y + 18, 430 + 440 - i * 34, y + 30), radius=6, fill=BLUE)
        else:
            for i in range(3):
                rounded_panel(img, (120 + i * 440, 260, 480 + i * 440, 760), 24, rgba("303833", 235), [GOLD, BLUE, PURPLE][i], 4)
                d.text((160 + i * 440, 320), f"模块 {i + 1}", fill=WHITE, font=f_body)
        d.text((1120, 890), f"OneGame UI V0.1 / {index + 1:02d}", fill=rgba("e8d798", 170), font=f_body)
        path = dirs["mockups"] / f"{name}.png"
        save_png(img, path)
        mockups.append({"name": name, "category": "mockups", "size": [img.width, img.height], "path": str(path)})
    return mockups


def generate_p0_mockups(dirs: dict[str, Path]) -> list[dict]:
    mockups: list[dict] = []
    specs = [
        ("ui_p0_mockup_status_warnings", "P0 / 状态与警告"),
        ("ui_p0_mockup_npc_dialogue", "P0 / NPC 对话"),
        ("ui_p0_mockup_item_detail", "P0 / 物品详情"),
        ("ui_p0_mockup_task_commission", "P0 / 任务委托"),
        ("ui_p0_mockup_trade_shop", "P0 / 交易商店"),
        ("ui_p0_mockup_crafting_forge", "P0 / 锻造制作"),
        ("ui_p0_mockup_pet_taming", "P0 / 宠物驯服"),
        ("ui_p0_mockup_dungeon_entry", "P0 / 副本入场"),
        ("ui_p0_mockup_death_fail", "P0 / 死亡失败"),
        ("ui_p0_mockup_home_building", "P0 / 家园升级"),
    ]
    f_title = font(48)
    f_body = font(26)
    for index, (name, title) in enumerate(specs):
        img = draw_mockup_background()
        d = ImageDraw.Draw(img)
        rounded_panel(img, (70, 70, 1466, 954), 34, rgba("222721", 235), GOLD, 5)
        d.text((110, 105), title, fill=GOLD, font=f_title)
        d.line((110, 180, 1420, 180), fill=rgba("e8d798", 150), width=4)

        if "状态" in title:
            for i, color in enumerate([RED, GREEN, ORANGE, BLUE, PURPLE]):
                y = 240 + i * 110
                d.rounded_rectangle((150, y, 960, y + 64), radius=22, fill=rgba("151819", 235), outline=color, width=3)
                d.rounded_rectangle((170, y + 18, 720 - i * 56, y + 46), radius=12, fill=color)
                d.rounded_rectangle((1010, y - 12, 1320, y + 86), radius=18, fill=rgba("303833", 235), outline=color, width=3)
        elif "对话" in title:
            rounded_panel(img, (130, 245, 430, 720), 26, rgba("303833", 235), BLUE, 4)
            d.ellipse((210, 330, 350, 470), fill=rgba("5c6568", 255))
            rounded_panel(img, (480, 245, 1380, 720), 26, rgba("171b1e", 235), GOLD, 4)
            for i in range(5):
                d.rectangle((540, 320 + i * 54, 1260 - i * 55, 338 + i * 54), fill=rgba("f4f1e1", 145))
            for i in range(3):
                rounded_panel(img, (540, 750 + i * 62, 1180, 800 + i * 62), 14, rgba("303833", 235), [GOLD, BLUE, GREEN][i], 3)
        elif "物品" in title or "交易" in title:
            for r in range(4):
                for c in range(5):
                    x = 130 + c * 112
                    y = 240 + r * 112
                    d.rounded_rectangle((x, y, x + 88, y + 88), radius=14, fill=rgba("293136", 220), outline=rgba("9fbfd0", 190), width=3)
            rounded_panel(img, (800, 240, 1380, 820), 24, rgba("171b1e", 220), GOLD, 3)
            for i in range(7):
                d.rectangle((860, 300 + i * 56, 1300 - i * 24, 318 + i * 56), fill=rgba("f4f1e1", 130))
        elif "任务" in title:
            for i, color in enumerate([GOLD, BLUE, GREEN, RED, MUTED]):
                y = 240 + i * 120
                rounded_panel(img, (130, y, 980, y + 88), 18, rgba("303833", 235), color, 3)
                d.rectangle((180, y + 30, 760, y + 44), fill=rgba("f4f1e1", 120))
            rounded_panel(img, (1040, 240, 1380, 820), 22, rgba("171b1e", 220), BLUE, 3)
        elif "制作" in title:
            rounded_panel(img, (130, 230, 560, 820), 24, rgba("303833", 235), GOLD, 4)
            for i in range(5):
                rounded_panel(img, (170, 280 + i * 96, 520, 350 + i * 96), 16, rgba("202526", 235), [GREEN, RED, BLUE, ORANGE, MUTED][i], 3)
            rounded_panel(img, (650, 230, 1380, 820), 24, rgba("171b1e", 220), TEAL, 3)
            d.rounded_rectangle((720, 680, 1300, 732), radius=20, fill=rgba("303436", 255), outline=TEAL, width=3)
            d.rounded_rectangle((728, 688, 1080, 724), radius=16, fill=TEAL)
        elif "宠物" in title or "家园" in title:
            rounded_panel(img, (130, 230, 760, 820), 24, rgba("303833", 235), TEAL, 4)
            d.ellipse((330, 340, 560, 560), fill=rgba("5c6568", 255), outline=TEAL, width=5)
            for i, color in enumerate([GREEN, ORANGE, BLUE]):
                d.rounded_rectangle((840, 300 + i * 120, 1320, 360 + i * 120), radius=22, fill=rgba("151819", 235), outline=color, width=3)
                d.rounded_rectangle((860, 322 + i * 120, 1130, 340 + i * 120), radius=9, fill=color)
        else:
            rounded_panel(img, (130, 230, 1380, 820), 26, rgba("171b1e", 230), RED if "死亡" in title else PURPLE, 4)
            for i in range(3):
                rounded_panel(img, (190 + i * 380, 320, 500 + i * 380, 660), 20, rgba("303833", 235), [GOLD, BLUE, PURPLE][i], 3)
            rounded_panel(img, (520, 720, 1010, 800), 22, rgba("566e57", 245), GREEN, 3)

        d.text((1120, 890), f"OneGame P0 UI / {index + 1:02d}", fill=rgba("e8d798", 170), font=f_body)
        path = dirs["p0_mockups"] / f"{name}.png"
        save_png(img, path)
        mockups.append({"name": name, "category": "p0_mockups", "size": [img.width, img.height], "path": str(path)})
    return mockups


def make_source_sheet(assets: list[UIAsset], dirs: dict[str, Path], name: str, columns=6, cell=256) -> dict:
    rows = (len(assets) + columns - 1) // columns
    sheet = Image.new("RGBA", (columns * cell, rows * cell), rgba("101316", 255))
    d = ImageDraw.Draw(sheet)
    meta = []
    for i, asset in enumerate(assets):
        col = i % columns
        row = i // columns
        x = col * cell
        y = row * cell
        d.rectangle((x, y, x + cell, y + cell), outline=rgba("526061", 255), width=2)
        img = Image.new("RGBA", asset.size, TRANSPARENT)
        asset.draw(img, ImageDraw.Draw(img))
        img.thumbnail((cell - 56, cell - 70), Image.Resampling.LANCZOS)
        px = x + (cell - img.width) // 2
        py = y + 24
        sheet.alpha_composite(img, (px, py))
        center_text(d, (x + 8, y + cell - 42, x + cell - 8, y + cell - 8), asset.name.replace("ui_", ""), rgba("d8d2ba", 230), 17)
        meta.append({"name": asset.name, "rect": [x, y, cell, cell]})
    path = dirs["source"] / f"{name}.png"
    save_png(sheet, path)
    meta_path = dirs["source"] / f"{name}.json"
    meta_path.write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
    return {"name": name, "path": str(path), "meta": str(meta_path), "count": len(assets)}


def write_manifest(dirs: dict[str, Path], assets: list[dict], mockups: list[dict], sheets: list[dict]) -> None:
    manifest = {
        "version": "0.1",
        "generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"),
        "style": {
            "name": "OneGame warm guardian VR UI placeholder",
            "notes": [
                "淡金、羊皮纸、深石灰、青蓝提示色。",
                "优先用于 VR 世界内面板、神秘书本、背包、委托、交易、商店和设置。",
                "这些 PNG 是可替换占位图，后续可用 gpt-image-2 图集重跑并覆盖。"
            ],
        },
        "assets": assets,
        "mockups": mockups,
        "sourceSheets": sheets,
    }
    (dirs["data"] / "OG_UIArtManifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")


def write_p0_manifest(dirs: dict[str, Path], assets: list[dict], mockups: list[dict], sheets: list[dict]) -> None:
    manifest = {
        "version": "0.2-p0",
        "generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"),
        "style": {
            "name": "OneGame P0 production placeholder UI",
            "notes": [
                "第二批 P0 图像资源，用于后续搭建 UI Prefab。",
                "覆盖状态警告、任务委托、交易商店、制作、副本战斗、宠物和家园基础状态。",
                "仍然是可替换占位图，正式美术可覆盖同名 PNG 或替换 Sprite 引用。"
            ],
        },
        "assets": assets,
        "mockups": mockups,
        "sourceSheets": sheets,
    }
    (dirs["data"] / "OG_UIArtP0Manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")


def build_openai_sheet_specs() -> list[SheetSpec]:
    style = (
        "VR fantasy life simulation game UI, elegant guardian relic style, warm parchment, soft gold, deep charcoal stone, "
        "subtle cyan magical highlights, clean readable silhouettes, no text, no letters, no logos, no watermark, "
        "game-ready asset sheet, each cell isolated with padding, orthographic front view"
    )
    return [
        SheetSpec(
            "OG_AI_SourceSheet_CorePanels",
            style + "; create a 4 by 4 grid of UI panels: book pages, dark panels, modal frames, buttons, tabs, inventory slots, progress bars.",
            tuple(a.name for a in build_assets() if a.category == "core")[:16],
            (4, 4),
            (2048, 2048),
        ),
        SheetSpec(
            "OG_AI_SourceSheet_Icons_A",
            style + "; create a 5 by 5 grid of simple UI icons for health, stamina, hunger, thirst, mind, coin, wood, stone, ore, herb, sword, shield, staff, bow, gun, hammer, pickaxe, book, quest, trade, home, portal, settings, warning, lock.",
            tuple(a.name for a in build_assets() if a.category == "icons")[:25],
            (5, 5),
            (2048, 2048),
        ),
        SheetSpec(
            "OG_AI_SourceSheet_Mockups",
            style + "; create four complete rectangular UI mockups without readable text: mystic book page, backpack grid, commission board, face-to-face trade panel.",
            ("mockup_book", "mockup_inventory", "mockup_commission", "mockup_trade"),
            (2, 2),
            (2048, 2048),
        ),
    ]


def call_openai_image(prompt: str, size: tuple[int, int], model: str) -> bytes:
    api_key = os.environ.get("OPENAI_API_KEY")
    if not api_key:
        raise RuntimeError("OPENAI_API_KEY 未配置，无法调用 OpenAI 图像生成。")

    payload = {
        "model": model,
        "prompt": prompt,
        "size": f"{size[0]}x{size[1]}",
        "n": 1,
    }
    req = urllib.request.Request(
        OPENAI_IMAGE_URL,
        data=json.dumps(payload).encode("utf-8"),
        headers={
            "Authorization": f"Bearer {api_key}",
            "Content-Type": "application/json",
        },
        method="POST",
    )
    try:
        with urllib.request.urlopen(req, timeout=180) as response:
            data = json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as exc:
        detail = exc.read().decode("utf-8", errors="replace")
        raise RuntimeError(f"OpenAI 图像生成失败：HTTP {exc.code} {detail}") from exc

    b64 = data["data"][0]["b64_json"]
    return base64.b64decode(b64)


def generate_openai_source_sheets(dirs: dict[str, Path], model: str) -> list[dict]:
    outputs: list[dict] = []
    for spec in build_openai_sheet_specs():
        png_bytes = call_openai_image(spec.prompt, spec.size, model)
        path = dirs["openai_source"] / f"{spec.name}.png"
        path.write_bytes(png_bytes)
        spec_path = dirs["openai_source"] / f"{spec.name}.json"
        spec_path.write_text(json.dumps(spec.__dict__, ensure_ascii=False, indent=2), encoding="utf-8")
        outputs.append({"name": spec.name, "path": str(path), "spec": str(spec_path)})
    return outputs


def slice_openai_sheets(dirs: dict[str, Path]) -> list[dict]:
    sliced: list[dict] = []
    for spec in build_openai_sheet_specs():
        path = dirs["openai_source"] / f"{spec.name}.png"
        if not path.exists():
            continue
        sheet = Image.open(path).convert("RGBA")
        cols, rows = spec.grid
        cell_w = sheet.width // cols
        cell_h = sheet.height // rows
        for i, asset_name in enumerate(spec.assets):
            col = i % cols
            row = i // cols
            crop = sheet.crop((col * cell_w, row * cell_h, (col + 1) * cell_w, (row + 1) * cell_h))
            out = dirs["openai_sliced"] / f"{asset_name}.png"
            save_png(crop, out)
            sliced.append({"name": asset_name, "source": spec.name, "path": str(out), "rect": [col * cell_w, row * cell_h, cell_w, cell_h]})
    (dirs["data"] / "OG_OpenAISlicedManifest.json").write_text(json.dumps(sliced, ensure_ascii=False, indent=2), encoding="utf-8")
    return sliced


def generate_placeholder(project_root: Path) -> None:
    dirs = ensure_dirs(project_root / ROOT_RELATIVE_OUTPUT)
    assets = build_assets()
    asset_records = [generate_asset(asset, dirs) for asset in assets]
    mockups = generate_mockups(dirs)
    sheets = [
        make_source_sheet([a for a in assets if a.category == "core"], dirs, "OG_UI_SourceSheet_Core"),
        make_source_sheet([a for a in assets if a.category == "icons"], dirs, "OG_UI_SourceSheet_Icons"),
    ]
    write_manifest(dirs, asset_records, mockups, sheets)
    print(f"Generated {len(asset_records)} UI asset PNGs")
    print(f"Generated {len(mockups)} UI mockup PNGs")
    print(f"Output: {dirs['root']}")


def generate_p0(project_root: Path) -> None:
    dirs = ensure_dirs(project_root / ROOT_RELATIVE_OUTPUT)
    assets = build_p0_assets()
    asset_records = [generate_asset(asset, dirs) for asset in assets]
    mockups = generate_p0_mockups(dirs)
    p0_assets = [a for a in assets if a.category == "p0"]
    p0_icons = [a for a in assets if a.category == "p0_icons"]
    sheets = [
        make_source_sheet(p0_assets[:32], dirs, "P0/OG_UI_SourceSheet_StatusTaskTrade_B", columns=4, cell=256),
        make_source_sheet(p0_assets[32:72], dirs, "P0/OG_UI_SourceSheet_CraftingDungeonPetHome_B", columns=4, cell=256),
        make_source_sheet(p0_icons, dirs, "P0/OG_UI_SourceSheet_P0Icons_B", columns=5, cell=256),
    ]
    write_p0_manifest(dirs, asset_records, mockups, sheets)
    print(f"Generated {len(asset_records)} P0 UI asset PNGs")
    print(f"Generated {len(mockups)} P0 UI mockup PNGs")
    print(f"Output: {dirs['root']}")


def generate_openai(project_root: Path, model: str, slice_after: bool) -> None:
    dirs = ensure_dirs(project_root / ROOT_RELATIVE_OUTPUT)
    outputs = generate_openai_source_sheets(dirs, model)
    print(f"Generated {len(outputs)} OpenAI source sheets")
    if slice_after:
        sliced = slice_openai_sheets(dirs)
        print(f"Sliced {len(sliced)} OpenAI UI assets")


def main() -> None:
    parser = argparse.ArgumentParser(description="OneGame UI 图像生成与切图工具")
    parser.add_argument("--project-root", default=".", help="OneGame 项目根目录")
    parser.add_argument("--mode", choices=["placeholder", "p0", "openai-source", "openai-slice", "openai-all"], default="placeholder")
    parser.add_argument("--model", default=DEFAULT_MODEL)
    args = parser.parse_args()

    project_root = Path(args.project_root).resolve()
    dirs = ensure_dirs(project_root / ROOT_RELATIVE_OUTPUT)

    if args.mode == "placeholder":
        generate_placeholder(project_root)
    elif args.mode == "p0":
        generate_p0(project_root)
    elif args.mode == "openai-source":
        generate_openai(project_root, args.model, False)
    elif args.mode == "openai-slice":
        sliced = slice_openai_sheets(dirs)
        print(f"Sliced {len(sliced)} OpenAI UI assets")
    elif args.mode == "openai-all":
        generate_openai(project_root, args.model, True)


if __name__ == "__main__":
    main()

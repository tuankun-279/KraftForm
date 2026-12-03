"""Cut Codex art batch 2 (map, icons, brand, app icon, store) into Unity sprites and store images.

    python ArtRef/tools/cut_batch2.py

Inputs (gitignored raw images made with `codex exec`, prompts in ArtRef/prompts): ArtRef/raw5..raw14_*.png.
Sheets are grids of objects on solid magenta: each grid cell is keyed (same key as batch 1), specks are dropped,
the cell is trimmed to its object and scaled to a size that fits the map scale (about 2.7 px per map unit on a
1080 px wide phone, times 1.5 for sharpness). Icons are turned into white masks (tinted by theme role in the game).
Outputs go straight into the Unity art folders; the store images go to Store/; a contact sheet goes to
ArtRef/tools/out/contact_batch2.png.
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

from cut_batch1 import ART, ROOT, OUT, UI, key_magenta, load

MAP = os.path.join(UI, "Map")
MAPTEX = os.path.join(ROOT, "Assets", "Game", "Art", "Map")
ICONS = os.path.join(UI, "Icons")
BRAND = os.path.join(UI, "Brand")
FX = os.path.join(UI, "Fx")
APPICON = os.path.join(ROOT, "Assets", "Game", "Art", "AppIcon")
STORE = os.path.join(ROOT, "Store")

# name, longest side in px (None = skip the cell)
SMALL = [("tree", 128), ("fruit", 128), ("bush", 96), ("willow", 144), ("pine", 128), ("bamboo", 128),
         ("hay", 96), ("well", 96), ("rock", 80), ("mushroom", 48), ("garden", 144), ("chicken", 48),
         ("egret", 48), ("rabbit", 48), ("duck", 48), ("reeds", 64)]
BIG = [("banyan", 288), ("house", 224), ("house_thatch", 224), ("barn", 240), ("mountain", 384),
       ("mountain_snow", 384), ("boat", 96), ("cloud_puff", 192), ("smoke", 64)]
FARM = [("sheep", 96), ("cow", 96), ("buffalo", 96), ("deer", 96), ("goat", 80), ("paddy_green", 160),
        ("paddy_ripe", 160), ("fence_pen", 256), ("lotus_pond", 256)]
NODES = [("lake", 320), ("node_cream", 112), ("node_red", 112), ("node_locked", 112), ("flag_yellow", 96),
         ("flag_red", 96), ("plank", 64), ("flower", 24), ("ground_patch", 192)]
ICON_NAMES = ["icon_settings", "icon_back", "icon_check", "icon_close", "icon_pause", "icon_hint", "icon_sound_on",
              "icon_sound_off", "icon_vibration", "icon_language", "icon_daily", "icon_streak", "icon_star",
              "icon_replay", "icon_play", "icon_trophy"]
BRAND_NAMES = [("logo_mark", 192), ("tile_red", 128), ("tile_yellow", 128), ("tile_green", 128), ("tile_blue", 128),
               ("tile_orange", 128), ("tile_teal", 128), ("confetti_diamond", 64), ("star", 128)]
# sprites the game tints: white masks that keep their shading in the luminance
WHITE = {"flower", "ground_patch", "confetti_diamond", "node_locked"}


def trim(rgb, a, min_frac=0.02):
    """Drop specks (components under min_frac of the largest), then crop to what is left."""
    lab, n = ndimage.label(a > 0.5)
    if n == 0:
        return None
    areas = ndimage.sum(np.ones_like(a), lab, index=range(1, n + 1))
    keep = np.isin(lab, [i + 1 for i, s in enumerate(areas) if s >= max(40, areas.max() * min_frac)])
    # keep the soft rim next to kept pixels
    near = ndimage.binary_dilation(keep, iterations=3)
    a = np.where(near, a, 0)
    ys, xs = np.where(a > 0.02)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    return rgb[y0:y1, x0:x1], a[y0:y1, x0:x1]


def to_white(rgb, a):
    lum = (rgb * [0.299, 0.587, 0.114]).sum(-1)
    ref = np.percentile(lum[a > 0.5], 80) if (a > 0.5).any() else 1
    lum = np.clip(lum / max(1e-6, ref), 0, 1)
    return np.repeat(lum[..., None], 3, -1)


def save_rgba(rgb, a, path, longest=None, pad=2):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img = Image.fromarray((np.dstack([rgb, a]) * 255).round().astype(np.uint8), "RGBA")
    if longest and max(img.size) > longest:
        f = longest / max(img.size)
        img = img.resize((max(1, round(img.width * f)), max(1, round(img.height * f))), Image.LANCZOS)
    out = Image.new("RGBA", (img.width + 2 * pad, img.height + 2 * pad), (0, 0, 0, 0))
    out.paste(img, (pad, pad))
    out.save(path)
    print("wrote", os.path.relpath(path, ROOT), out.width, "x", out.height)
    return path


def grid(name, cols, rows, entries, folder, prefix="", white=()):
    src = load(name)
    if src is None:
        return []
    h, w = src.shape[:2]
    made = []
    for i, (n, longest) in enumerate(entries):
        if n is None:
            continue
        r, c = divmod(i, cols)
        y0, y1 = round(r * h / rows) + 4, round((r + 1) * h / rows) - 4
        x0, x1 = round(c * w / cols) + 4, round((c + 1) * w / cols) - 4
        rgb, a = key_magenta(src[y0:y1, x0:x1])
        t = trim(rgb, a)
        if t is None:
            print("warning: empty cell", name, i, n)
            continue
        rgb, a = t
        if n.startswith("icon_"):
            rgb = np.ones_like(rgb)   # flat glyphs: alpha only, the theme role gives the colour
        elif n in white or prefix + n in white:
            rgb = to_white(rgb, a)
        made.append(save_rgba(rgb, a, os.path.join(folder, prefix + n + ".png"), longest))
    return made


def strip_texture(rgb, a, x0, x1, path, size=(64, 256)):
    """One vertical strip of the road / water sheet, as a texture that repeats along the ribbon."""
    cols = np.where(a[:, x0:x1].mean(0) > 0.9)[0] + x0
    rows = np.where(a[:, cols[0]:cols[-1]].mean(1) > 0.9)[0]
    crop = rgb[rows[0] + 4:rows[-1] - 4, cols[0] + 1:cols[-1]]
    img = Image.fromarray((crop * 255).round().astype(np.uint8), "RGB").resize(size, Image.LANCZOS)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", os.path.relpath(path, ROOT), size)
    return path


def ground(path, size=512):
    """Green paper ground as a near-white grain (80th percentile = white): the map tints it per region kind."""
    src = load("raw9_ground.png")
    if src is None:
        return None
    src = src[24:-24, 24:-24]
    lum = (src * [0.299, 0.587, 0.114]).sum(-1)
    g = np.clip(lum / np.percentile(lum, 80), 0, 1)
    g = 1 - (1 - g) * 1.6   # a little more grain: the tint is light
    img = Image.fromarray((np.clip(g, 0, 1) * 255).round().astype(np.uint8), "L").resize((size, size), Image.LANCZOS)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.convert("RGB").save(path)
    print("wrote", os.path.relpath(path, ROOT), size)
    return path


def app_icons():
    """Play icon (512, opaque) and the adaptive layers (432: kraft background, crane + L on transparent)."""
    src = load("raw13_app_icon.png")
    if src is None:
        return []
    made = []
    os.makedirs(APPICON, exist_ok=True)
    full = Image.fromarray((src * 255).round().astype(np.uint8), "RGB")
    p = os.path.join(APPICON, "app_icon.png")
    full.resize((1024, 1024), Image.LANCZOS).save(p)
    made.append(p)
    os.makedirs(STORE, exist_ok=True)
    p = os.path.join(STORE, "icon_512.png")
    full.resize((512, 512), Image.LANCZOS).save(p)
    made.append(p)
    # background: the plain kraft of the corners, tiled into a square (no objects)
    corner = src[20:300, 20:300]
    bg = Image.fromarray((corner * 255).round().astype(np.uint8), "RGB").resize((432, 432), Image.LANCZOS)
    p = os.path.join(APPICON, "adaptive_background.png")
    bg.save(p)
    made.append(p)
    # foreground: everything far from the kraft colour, scaled into the 66 % safe zone
    kraft = np.median(corner.reshape(-1, 3), 0)
    d = np.sqrt(((src - kraft) ** 2).sum(-1))
    a = np.clip((d - 0.10) / 0.10, 0, 1)
    a = ndimage.binary_opening(a > 0.5, iterations=2).astype(np.float32) * a
    t = trim(src, a)
    rgb, a = t
    fg = Image.fromarray((np.dstack([rgb, a]) * 255).round().astype(np.uint8), "RGBA")
    safe = int(432 * 0.62)
    f = safe / max(fg.size)
    fg = fg.resize((round(fg.width * f), round(fg.height * f)), Image.LANCZOS)
    out = Image.new("RGBA", (432, 432), (0, 0, 0, 0))
    out.paste(fg, ((432 - fg.width) // 2, (432 - fg.height) // 2), fg)
    p = os.path.join(APPICON, "adaptive_foreground.png")
    out.save(p)
    made.append(p)
    print("wrote app icons")
    return made


def feature():
    src = load("raw14_feature.png")
    if src is None:
        return []
    img = Image.fromarray((src * 255).round().astype(np.uint8), "RGB")
    # 1024 x 500: scale to width, crop the height evenly
    f = 1024 / img.width
    img = img.resize((1024, round(img.height * f)), Image.LANCZOS)
    top = (img.height - 500) // 2
    img = img.crop((0, top, 1024, top + 500))
    os.makedirs(STORE, exist_ok=True)
    p = os.path.join(STORE, "feature_graphic.png")
    img.save(p)
    print("wrote", os.path.relpath(p, ROOT))
    return [p]


def white_on_magenta(name, entries, cols=2, rows=2):
    """White shapes (some with soft edges) on magenta: the green channel is the alpha (white g=1, magenta g=0), so
    soft edges come out as a clean falloff. Saved as white masks the game tints (map dot, soft shadows)."""
    src = load(name)
    if src is None:
        return []
    h, w = src.shape[:2]
    made = []
    for i, (n, longest) in enumerate(entries):
        r, c = divmod(i, cols)
        cell = src[round(r * h / rows) + 6:round((r + 1) * h / rows) - 6, round(c * w / cols) + 6:round((c + 1) * w / cols) - 6]
        a = np.clip((cell[..., 1] - 0.04) / 0.92, 0, 1)
        ys, xs = np.where(a > 0.02)
        if len(ys) == 0:
            continue
        a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]   # no erosion or speck removal: keep the soft falloff
        made.append(save_rgba(np.ones(a.shape + (3,), np.float32), a, os.path.join(MAP, "map_" + n + ".png"), longest, 1))
    return made


KIT = ["paper", "fold", "ring", "tape", "round", "round_line", "bar", "diamond", "circle", "triangle", "corner",
       "soft", "fold_tile", "strip"]
SOFT_KIT = {"soft"}
FOLD_KIT = {"fold", "fold_tile"}


def shape_kit():
    """raw16_shape_kit: the flat paper shapes (plain sheet, folded sheet, ring, tape, rounded squares, bars, glyphs, soft
    glow). Saved twice: as white UI sprites (Art/UI/Common/kit_*.png, tinted by theme role) and as the board's shape
    atlas (Art/Board/shape_kit.png, 4 x 4 cells of 256 px, each object stretched to its cell inside a 16 px margin;
    rgb = shade (folded tiles: 1 on the light half, 0 on the dark half), a = coverage), sampled by the board shader."""
    src = load("raw16_shape_kit.png")
    if src is None:
        return []
    h, w = src.shape[:2]
    made = []
    atlas = np.zeros((1024, 1024, 4), np.float32)
    for i, n in enumerate(KIT):
        r, c = divmod(i, 4)
        cell = src[round(r * h / 4) + 6:round((r + 1) * h / 4) - 6, round(c * w / 4) + 6:round((c + 1) * w / 4) - 6]
        if n in SOFT_KIT:
            a = np.clip((cell[..., 1] - 0.04) / 0.92, 0, 1)
            ys, xs = np.where(a > 0.02)
            a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
            rgb = np.ones(a.shape + (3,), np.float32)
            mid = a[a.shape[0] // 2]
            print("soft fade fraction", round(float(np.argmax(mid > 0.95)) / len(mid), 3))
        else:
            rgb, a = key_magenta(cell)
            rgb, a = trim(rgb, a)
            lum = (rgb * [0.299, 0.587, 0.114]).sum(-1)
            if n in FOLD_KIT:
                hh, ww = lum.shape
                yy, xx = np.mgrid[0:hh, 0:ww]
                light = lum[(xx / ww + yy / hh < 0.8) & (a > 0.5)]
                dark = lum[(xx / ww + yy / hh > 1.2) & (a > 0.5)]
                lo, hi = np.median(dark), np.median(light)
                t = np.clip((lum - lo) / max(1e-3, hi - lo), 0, 1)
                print(n, "light", round(float(hi), 3), "dark", round(float(lo), 3))
                rgb = np.repeat(t[..., None], 3, -1)
            else:
                rgb = to_white(rgb, a)
            if n in ("round", "round_line"):
                row = a[2]
                print(n, "corner fraction", round(float(np.argmax(row > 0.5)) / len(row), 3))
            if n == "ring":
                mid = a[a.shape[0] // 2]
                print("ring width fraction", round(float(np.argmax(mid < 0.5)) / len(mid), 3))
        made.append(save_rgba(rgb, a, os.path.join(UI, "Common", "kit_" + n + ".png"), 256, 2))
        im = Image.fromarray((np.dstack([rgb, a]) * 255).round().astype(np.uint8), "RGBA").resize((224, 224), Image.LANCZOS)
        atlas[r * 256 + 16:r * 256 + 240, c * 256 + 16:c * 256 + 240] = np.asarray(im).astype(np.float32) / 255
    p = os.path.join(ROOT, "Assets", "Game", "Art", "Board", "shape_kit.png")
    Image.fromarray((atlas * 255).round().astype(np.uint8), "RGBA").save(p)
    print("wrote", os.path.relpath(p, ROOT))
    made.append(p)
    # a plain white pixel block for scrims and invisible hit areas (no visible shape is drawn with it)
    p = os.path.join(UI, "Common", "px_white.png")
    Image.new("RGBA", (4, 4), (255, 255, 255, 255)).save(p)
    made.append(p)
    return made


def main():
    os.makedirs(OUT, exist_ok=True)
    made = []
    made += grid("raw5_map_small.png", 4, 4, SMALL, MAP, "map_")
    made += grid("raw6_map_big.png", 3, 3, BIG, MAP, "map_")
    made += grid("raw7_map_farm.png", 3, 3, FARM, MAP, "map_")
    made += grid("raw8_map_nodes.png", 3, 3, NODES, MAP, "map_", white={"map_" + n for n in WHITE})
    made += shape_kit()
    made += white_on_magenta("raw15_fx_dots.png", [("dot", 32), ("shadow", 128), ("shadow_round", 96), ("shadow_wide", 128)])
    made += grid("raw11_icons.png", 4, 4, [(n, 128) for n in ICON_NAMES], ICONS, white=set(ICON_NAMES))
    made += grid("raw12_brand.png", 3, 3, BRAND_NAMES, BRAND, white=WHITE)
    # confetti: the red tile as a white mask (its fold shading kept), tinted by the piece colours
    tile = os.path.join(BRAND, "tile_red.png")
    if os.path.exists(tile):
        im = np.asarray(Image.open(tile)).astype(np.float32) / 255
        made.append(save_rgba(to_white(im[..., :3], im[..., 3]), im[..., 3], os.path.join(FX, "confetti_square.png"), 48, 1))
    dia = os.path.join(BRAND, "confetti_diamond.png")
    if os.path.exists(dia):
        os.replace(dia, os.path.join(FX, "confetti_diamond.png"))
        made[made.index(dia)] = os.path.join(FX, "confetti_diamond.png")
    rw = load("raw10_road_water.png")
    if rw is not None:
        rgb, a = key_magenta(rw)
        w = rw.shape[1]
        made.append(strip_texture(rgb, a, 0, w // 2, os.path.join(MAPTEX, "road.png")))
        made.append(strip_texture(rgb, a, w // 2, w, os.path.join(MAPTEX, "water.png")))
    g = ground(os.path.join(MAPTEX, "ground.png"))
    if g:
        made.append(g)
    made += app_icons()
    made += feature()
    # contact sheet on kraft
    thumbs = [Image.open(p).convert("RGBA") for p in made if p]
    cols, cell = 10, 136
    rows = (len(thumbs) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (200, 166, 123, 255))
    for i, t in enumerate(thumbs):
        t.thumbnail((cell - 12, cell - 12))
        r, c = divmod(i, cols)
        sheet.alpha_composite(t, (c * cell + (cell - t.width) // 2, r * cell + (cell - t.height) // 2))
    p = os.path.join(OUT, "contact_batch2.png")
    sheet.save(p)
    print("contact sheet", p, len(thumbs), "images")


if __name__ == "__main__":
    main()

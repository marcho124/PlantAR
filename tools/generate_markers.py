"""Membuat 10 marker AR prosedural 1024x1024 PNG di Assets/Markers.
Seluruh pola, ikon, dan bingkai dibuat secara prosedural menggunakan PIL & numpy
tanpa aset gambar/clipart eksternal.
"""

import hashlib
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SIZE = 1024

PLANTS = [
    ("bambu", "BAMBU", "SDG 13, 15", (22, 74, 44), (168, 214, 118)),
    ("buah_naga", "BUAH NAGA", "SDG 2", (128, 20, 68), (235, 118, 165)),
    ("durian", "DURIAN", "SDG 15, 2", (86, 72, 18), (218, 198, 92)),
    ("kakao", "KAKAO", "SDG 2, 15", (92, 44, 22), (216, 148, 86)),
    ("kopi", "KOPI", "SDG 2, 15", (66, 36, 24), (196, 144, 102)),
    ("mangga", "MANGGA", "SDG 2", (142, 74, 14), (242, 192, 68)),
    ("pepaya", "PEPAYA", "SDG 2", (134, 58, 18), (244, 164, 72)),
    ("pisang", "PISANG", "SDG 2", (98, 82, 14), (242, 222, 76)),
    ("cabai", "CABAI (RICA)", "SDG 2", (138, 22, 22), (238, 92, 72)),
    ("sawit", "KELAPA SAWIT", "SDG 12, 15", (28, 66, 36), (222, 134, 52)),
]


def load_font(size):
    candidates = [
        r"C:\Windows\Fonts\arialbd.ttf",
        r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\DejaVuSans-Bold.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except OSError:
                pass
    return ImageFont.load_default(size=size)


def draw_procedural_icon(draw, plant_id, cx, cy, r, fg, accent):
    """Menggambar ikon botani sederhana berbasis vektor prosedural di tepi marker."""
    if plant_id == "bambu":
        for dx, h in [(-r * 0.35, r * 1.4), (0, r * 1.6), (r * 0.35, r * 1.25)]:
            x = cx + dx
            for seg in range(3):
                y0 = cy + h * 0.45 - seg * (h * 0.32)
                y1 = y0 - h * 0.26
                draw.rounded_rectangle([x - 6, y1, x + 6, y0], radius=3, fill=fg)
            draw.polygon([(x + 6, cy - h * 0.2), (x + 28, cy - h * 0.42), (x + 10, cy - h * 0.05)], fill=accent)
    elif plant_id == "buah_naga":
        draw.ellipse([cx - r * 0.55, cy - r * 0.65, cx + r * 0.55, cy + r * 0.7], fill=fg)
        for ang in (-50, -15, 25, 60):
            rad = math.radians(ang)
            px = cx + math.sin(rad) * r * 0.68
            py = cy - math.cos(rad) * r * 0.75
            draw.polygon([(cx, cy - r * 0.3), (px - 8, py), (px + 10, py + 12)], fill=accent)
    elif plant_id == "durian":
        pts = []
        spikes = 14
        for i in range(spikes * 2):
            a = i * math.pi / spikes
            rad = r * (0.82 if i % 2 == 0 else 0.56)
            pts.append((cx + math.cos(a) * rad, cy + math.sin(a) * rad))
        draw.polygon(pts, fill=fg, outline=accent)
        draw.ellipse([cx - r * 0.25, cy - r * 0.25, cx + r * 0.25, cy + r * 0.25], fill=accent)
    elif plant_id == "kakao":
        draw.ellipse([cx - r * 0.45, cy - r * 0.75, cx + r * 0.45, cy + r * 0.75], fill=fg)
        for offset in (-r * 0.2, 0, r * 0.2):
            draw.arc([cx - r * 0.35 + offset, cy - r * 0.65, cx + r * 0.35 + offset, cy + r * 0.65], 270, 90, fill=accent, width=4)
    elif plant_id == "kopi":
        draw.ellipse([cx - r * 0.5, cy - r * 0.68, cx + r * 0.5, cy + r * 0.68], fill=fg)
        draw.line([(cx - 4, cy - r * 0.58), (cx + 8, cy), (cx - 4, cy + r * 0.58)], fill=accent, width=6)
    elif plant_id == "mangga":
        draw.polygon(
            [
                (cx - r * 0.1, cy - r * 0.7),
                (cx + r * 0.55, cy - r * 0.35),
                (cx + r * 0.45, cy + r * 0.45),
                (cx - r * 0.15, cy + r * 0.75),
                (cx - r * 0.55, cy + r * 0.15),
            ],
            fill=fg,
        )
        draw.polygon([(cx, cy - r * 0.68), (cx + r * 0.35, cy - r * 0.85), (cx + r * 0.15, cy - r * 0.5)], fill=accent)
    elif plant_id == "pepaya":
        draw.ellipse([cx - r * 0.42, cy - r * 0.75, cx + r * 0.42, cy + r * 0.75], fill=fg)
        draw.ellipse([cx - r * 0.22, cy - r * 0.45, cx + r * 0.22, cy + r * 0.45], fill=accent)
        for sy in (-r * 0.25, 0, r * 0.25):
            draw.ellipse([cx - 5, cy + sy - 5, cx + 5, cy + sy + 5], fill=fg)
    elif plant_id == "pisang":
        for i, off in enumerate((-16, 0, 16)):
            draw.arc(
                [cx - r * 0.65 + off, cy - r * 0.55, cx + r * 0.55 + off, cy + r * 0.75],
                start=290,
                end=75,
                fill=accent if i == 1 else fg,
                width=12,
            )
    elif plant_id == "cabai":
        draw.polygon(
            [
                (cx - r * 0.35, cy - r * 0.55),
                (cx + r * 0.25, cy - r * 0.5),
                (cx + r * 0.45, cy + r * 0.15),
                (cx + r * 0.05, cy + r * 0.78),
                (cx - r * 0.15, cy + r * 0.1),
            ],
            fill=fg,
        )
        draw.rectangle([cx - 10, cy - r * 0.78, cx + 4, cy - r * 0.48], fill=accent)
    elif plant_id == "sawit":
        draw.rectangle([cx - 8, cy - r * 0.1, cx + 8, cy + r * 0.75], fill=fg)
        for ang in (-70, -35, 0, 35, 70):
            rad = math.radians(ang)
            ex = cx + math.sin(rad) * r * 0.85
            ey = cy - math.cos(rad) * r * 0.72
            draw.line([(cx, cy - r * 0.1), (ex, ey)], fill=accent, width=7)


def generate_voronoi_field(rng, width, height, num_sites):
    """Menghasilkan peta sel Voronoi prosedural yang kaya sudut dan non-simetris."""
    sites_x = rng.uniform(0, width, size=num_sites)
    sites_y = rng.uniform(0, height, size=num_sites)

    yy, xx = np.mgrid[0:height, 0:width]
    # Evaluasi jarak kuadrat pada grid kecil lalu skalakan jika perlu (640x640 cepat di numpy)
    best_dist = np.full((height, width), np.inf, dtype=np.float32)
    second_dist = np.full((height, width), np.inf, dtype=np.float32)
    best_idx = np.zeros((height, width), dtype=np.int32)

    for i in range(num_sites):
        d = (xx - sites_x[i]) ** 2 + (yy - sites_y[i]) ** 2
        mask1 = d < best_dist
        second_dist = np.where(mask1, best_dist, np.minimum(second_dist, d))
        best_dist = np.where(mask1, d, best_dist)
        best_idx = np.where(mask1, i, best_idx)

    # Deteksi tepi sel Voronoi untuk garis kontras tajam
    edge_metric = np.sqrt(second_dist) - np.sqrt(best_dist)
    return best_idx, edge_metric


def create_marker(plant_id, display_name, sdg_label, dark_rgb, accent_rgb, out_path):
    seed = int.from_bytes(hashlib.sha256(plant_id.encode("utf-8")).digest()[:4], "little")
    rng = np.random.default_rng(seed)

    # Kanvas dasar krem terang agar kontras tinggi dengan bingkai gelap
    bg_cream = (244, 247, 236)
    ink_black = (16, 28, 20)
    img = Image.new("RGB", (SIZE, SIZE), bg_cream)
    draw = ImageDraw.Draw(img)

    # Bingkai luar kontras tinggi (quiet zone putih/krem di tepi 24px)
    draw.rectangle([24, 24, SIZE - 24, SIZE - 24], outline=ink_black, width=14)
    draw.rectangle([46, 46, SIZE - 46, SIZE - 46], outline=dark_rgb, width=6)

    # Area pola prosedural utama di bagian tengah (680x640) agar kaya fitur lokal untuk ARCore
    pat_x0, pat_y0 = 112, 168
    pat_w, pat_h = 800, 680

    # Grid sel Voronoi 640x544 lalu tempel tajam (NEAREST) atau langsung di resolusi 400x340
    gw, gh = 400, 340
    cell_idx, edge_dist = generate_voronoi_field(rng, gw, gh, num_sites=95)

    # Palet kontras tinggi berbasis luminansi untuk sel Voronoi
    palette = np.array(
        [
            [246, 248, 240],
            list(accent_rgb),
            [26, 40, 30],
            list(dark_rgb),
            [218, 230, 206],
            [18, 24, 20],
        ],
        dtype=np.uint8,
    )
    cell_colors = rng.integers(0, len(palette), size=95)
    rgb_arr = palette[cell_colors[cell_idx]]

    # Garis batas sel hitam tebal + titik pusat putih/hitam kontras tinggi
    border_mask = edge_dist < 2.2
    rgb_arr[border_mask] = ink_black

    pat_img = Image.fromarray(rgb_arr, mode="RGB").resize((pat_w, pat_h), Image.Resampling.NEAREST)
    img.paste(pat_img, (pat_x0, pat_y0))

    # Tambahkan overlay bentuk geometris tajam & matriks bit unik asimetris di atas pola
    draw.rectangle([pat_x0, pat_y0, pat_x0 + pat_w, pat_y0 + pat_h], outline=ink_black, width=8)

    # Matriks bit 6x6 unik berdasarkan hash plant_id di kuadran kiri atas & kanan bawah (asimetris)
    digest = hashlib.sha256(plant_id.encode("utf-8")).digest()
    for gy in range(6):
        for gx in range(6):
            bit = (digest[(gy * 6 + gx) // 8] >> ((gy * 6 + gx) % 8)) & 1
            bx = pat_x0 + 24 + gx * 36
            by = pat_y0 + 24 + gy * 36
            fill_c = ink_black if bit else (248, 250, 244)
            draw.rectangle([bx, by, bx + 30, by + 30], fill=fill_c, outline=dark_rgb, width=2)

    # Elemen poligon & kurva tajam asimetris agar kaya corner features untuk ARCore
    for k in range(28):
        cx = int(rng.integers(pat_x0 + 60, pat_x0 + pat_w - 60))
        cy = int(rng.integers(pat_y0 + 60, pat_y0 + pat_h - 60))
        rad = int(rng.integers(24, 68))
        sides = int(rng.choice([3, 4, 5, 7]))
        rot = float(rng.uniform(0, 2 * math.pi))
        pts = [
            (cx + math.cos(rot + 2 * math.pi * i / sides) * rad, cy + math.sin(rot + 2 * math.pi * i / sides) * rad)
            for i in range(sides)
        ]
        fill_col = ink_black if k % 3 == 0 else ((248, 250, 242) if k % 3 == 1 else accent_rgb)
        draw.polygon(pts, fill=fill_col, outline=ink_black if fill_col != ink_black else (248, 250, 242))

        # Cincin/titik dalam kontras balik
        inner_r = max(6, rad // 3)
        inner_col = (248, 250, 242) if fill_col == ink_black else ink_black
        draw.ellipse([cx - inner_r, cy - inner_r, cx + inner_r, cy + inner_r], fill=inner_col)

    # Fiducial asimetris di sudut (3 sudut L-kotak + 1 sudut lingkaran konsentris) agar orientasi tidak ambigu
    corners = [
        (74, 184, "sq"),
        (SIZE - 102, 184, "sq"),
        (74, 804, "sq"),
        (SIZE - 102, 804, "circle"),
    ]
    for fx, fy, kind in corners:
        if kind == "sq":
            draw.rectangle([fx, fy, fx + 28, fy + 28], fill=ink_black)
            draw.rectangle([fx + 7, fy + 7, fx + 21, fy + 21], fill=(248, 250, 242))
        else:
            draw.ellipse([fx, fy, fx + 28, fy + 28], fill=dark_rgb, outline=ink_black, width=4)
            draw.ellipse([fx + 9, fy + 9, fx + 19, fy + 19], fill=accent_rgb)

    # Header pita atas: Nama Tanaman + Label SDGs
    draw.rectangle([64, 64, SIZE - 64, 148], fill=dark_rgb)
    title_font = load_font(44)
    sub_font = load_font(28)
    draw.text((88, 82), display_name, font=title_font, fill=(248, 250, 242))
    sdg_bbox = draw.textbbox((0, 0), sdg_label, font=sub_font)
    sdg_w = sdg_bbox[2] - sdg_bbox[0]
    draw.rectangle([SIZE - 96 - sdg_w - 28, 78, SIZE - 84, 134], fill=accent_rgb)
    draw.text((SIZE - 96 - sdg_w - 14, 90), sdg_label, font=sub_font, fill=ink_black)

    # Footer bawah: Nama ID marker & ikon botani prosedural di tepi kiri & kanan
    draw.rectangle([64, 868, SIZE - 64, SIZE - 64], fill=(234, 240, 224), outline=dark_rgb, width=4)
    draw_procedural_icon(draw, plant_id, 136, 914, 34, dark_rgb, accent_rgb)
    draw_procedural_icon(draw, plant_id, SIZE - 136, 914, 34, dark_rgb, accent_rgb)

    footer_font = load_font(30)
    small_font = load_font(22)
    label_main = f"PLANT AR SDGs  •  {display_name}"
    mb = draw.textbbox((0, 0), label_main, font=footer_font)
    draw.text(((SIZE - (mb[2] - mb[0])) // 2, 882), label_main, font=footer_font, fill=ink_black)

    id_text = f"ID: {plant_id}"
    ib = draw.textbbox((0, 0), id_text, font=small_font)
    draw.text(((SIZE - (ib[2] - ib[0])) // 2, 924), id_text, font=small_font, fill=dark_rgb)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    img.save(out_path, format="PNG")


def main():
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.dirname(script_dir)
    out_dir = os.path.join(project_root, "Assets", "Markers")

    for plant_id, display_name, sdg_label, dark_rgb, accent_rgb in PLANTS:
        out_path = os.path.join(out_dir, f"{plant_id}.png")
        create_marker(plant_id, display_name, sdg_label, dark_rgb, accent_rgb, out_path)
        print(f"[OK] {out_path}")


if __name__ == "__main__":
    main()

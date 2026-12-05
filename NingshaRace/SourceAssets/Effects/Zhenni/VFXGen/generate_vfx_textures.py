# -*- coding: utf-8 -*-
"""生成震尼系列商业级 VFX 所需的无缝多通道程序化噪声与图案贴图（512x512 线性 RGBA）。"""

import os
import math
import numpy as np
from PIL import Image


SIZE = 512


def tileable_value_noise(size: int, period_x: int, period_y: int, seed: int) -> np.ndarray:
    """生成严格周期无缝的双三次平滑晶格噪声（范围 0..1）。"""
    rng = np.random.default_rng(seed)
    grid = rng.random((period_y, period_x), dtype=np.float32)

    y = np.linspace(0.0, period_y, size, endpoint=False, dtype=np.float32)
    x = np.linspace(0.0, period_x, size, endpoint=False, dtype=np.float32)
    x0 = np.floor(x).astype(np.int32)
    y0 = np.floor(y).astype(np.int32)
    fx = x - x0
    fy = y - y0

    # 五次 Hermite 缓动曲线，消除晶格二阶导数折痕。
    ux = fx * fx * fx * (fx * (fx * 6.0 - 15.0) + 10.0)
    uy = fy * fy * fy * (fy * (fy * 6.0 - 15.0) + 10.0)

    x0m = x0 % period_x
    x1m = (x0 + 1) % period_x
    y0m = y0 % period_y
    y1m = (y0 + 1) % period_y

    v00 = grid[np.ix_(y0m, x0m)]
    v10 = grid[np.ix_(y0m, x1m)]
    v01 = grid[np.ix_(y1m, x0m)]
    v11 = grid[np.ix_(y1m, x1m)]

    nx0 = v00 * (1.0 - ux[None, :]) + v10 * ux[None, :]
    nx1 = v01 * (1.0 - ux[None, :]) + v11 * ux[None, :]
    return nx0 * (1.0 - uy[:, None]) + nx1 * uy[:, None]


def tileable_fbm(
    size: int,
    base_px: int,
    base_py: int,
    octaves: int,
    seed: int,
    gain: float = 0.52,
    ridge: bool = False,
) -> np.ndarray:
    """生成各向异性可无缝平铺的分形噪声（支持普通 FBM 与锐利脊状噪声）。"""
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 1.0
    total = 0.0
    px, py = base_px, base_py
    for i in range(octaves):
        n = tileable_value_noise(size, px, py, seed + i * 193)
        if ridge:
            n = 1.0 - np.abs(n * 2.0 - 1.0)
            n = n * n
        acc += n * amp
        total += amp
        amp *= gain
        px *= 2
        py *= 2
    acc /= max(total, 1e-6)
    return normalize01(acc)


def tileable_voronoi(size: int, cells_x: int, cells_y: int, seed: int, jitter: float = 0.88):
    """生成严格周期无缝的 Voronoi F1 与边缘距离 (F2 - F1)。"""
    rng = np.random.default_rng(seed)
    pts_x = (np.arange(cells_x, dtype=np.float32)[None, :] + 0.5 + (rng.random((cells_y, cells_x)) - 0.5) * jitter).astype(np.float32)
    pts_y = (np.arange(cells_y, dtype=np.float32)[:, None] + 0.5 + (rng.random((cells_y, cells_x)) - 0.5) * jitter).astype(np.float32)

    gx = np.linspace(0.0, cells_x, size, endpoint=False, dtype=np.float32)
    gy = np.linspace(0.0, cells_y, size, endpoint=False, dtype=np.float32)
    xx, yy = np.meshgrid(gx, gy)
    cx = np.floor(xx).astype(np.int32)
    cy = np.floor(yy).astype(np.int32)

    d1 = np.full((size, size), 1e6, dtype=np.float32)
    d2 = np.full((size, size), 1e6, dtype=np.float32)

    for dy in (-1, 0, 1):
        ny = cy + dy
        nym = ny % cells_y
        wrap_y = (ny - nym).astype(np.float32)
        for dx in (-1, 0, 1):
            nx = cx + dx
            nxm = nx % cells_x
            wrap_x = (nx - nxm).astype(np.float32)

            px = pts_x[nym, nxm] + wrap_x
            py = pts_y[nym, nxm] + wrap_y
            dist = np.sqrt((xx - px) ** 2 + (yy - py) ** 2)

            closer = dist < d1
            d2 = np.where(closer, d1, np.minimum(d2, dist))
            d1 = np.where(closer, dist, d1)

    edge = np.clip(d2 - d1, 0.0, 1.0)
    return np.clip(d1, 0.0, 1.0), edge


def sample_periodic_bilinear(img: np.ndarray, ux: np.ndarray, uy: np.ndarray) -> np.ndarray:
    """对二维数组执行周期双线性采样，供域扭曲使用。"""
    h, w = img.shape
    fx = (ux % 1.0) * w
    fy = (uy % 1.0) * h
    x0 = np.floor(fx).astype(np.int32) % w
    y0 = np.floor(fy).astype(np.int32) % h
    x1 = (x0 + 1) % w
    y1 = (y0 + 1) % h
    tx = fx - np.floor(fx)
    ty = fy - np.floor(fy)
    v00 = img[y0, x0]
    v10 = img[y0, x1]
    v01 = img[y1, x0]
    v11 = img[y1, x1]
    return (v00 * (1.0 - tx) + v10 * tx) * (1.0 - ty) + (v01 * (1.0 - tx) + v11 * tx) * ty


def normalize01(arr: np.ndarray, low_pct: float = 0.5, high_pct: float = 99.5) -> np.ndarray:
    """按分位数拉伸对比度到 0..1，确保商业级锐利动态范围。"""
    lo = float(np.percentile(arr, low_pct))
    hi = float(np.percentile(arr, high_pct))
    if hi - lo < 1e-6:
        return np.zeros_like(arr, dtype=np.float32)
    return np.clip((arr - lo) / (hi - lo), 0.0, 1.0).astype(np.float32)


def smoothstep(edge0: float, edge1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - edge0) / max(edge1 - edge0, 1e-6), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def save_rgba(path: str, r: np.ndarray, g: np.ndarray, b: np.ndarray, a: np.ndarray) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    rgba = np.stack(
        [
            np.clip(r * 255.0 + 0.5, 0, 255).astype(np.uint8),
            np.clip(g * 255.0 + 0.5, 0, 255).astype(np.uint8),
            np.clip(b * 255.0 + 0.5, 0, 255).astype(np.uint8),
            np.clip(a * 255.0 + 0.5, 0, 255).astype(np.uint8),
        ],
        axis=-1,
    )
    Image.fromarray(rgba, mode="RGBA").save(path, format="PNG")
    print(f"已生成贴图：{path} ({SIZE}x{SIZE})")


def build_noise_atlas() -> tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    """
    ZhenniNoiseAtlas (512x512 周期无缝线性 RGBA):
      R - 各向异性拉丝幽焰 FBM（域扭曲后带锐利流动焰舌，适合刀光与箭尾）
      G - Voronoi 细胞裂纹等离子脉络（锐利高亮细脉，驱动紫焰电弧与破碎边缘）
      B - 旋卷墨紫幽烟 FBM（两级域扭曲流体烟雾，制造暗墨外框对比度）
      A - 高频火星剥离 Voronoi F1（驱动边缘侵蚀与离散余烬）
    """
    u = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)
    v = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)
    uu, vv = np.meshgrid(u, v)

    # R：沿 V 方向拉长的幽焰流动条纹 + 轻微横向漩涡扭曲。
    warp_x = tileable_fbm(SIZE, 4, 4, 4, seed=101, gain=0.5) - 0.5
    warp_y = tileable_fbm(SIZE, 4, 6, 4, seed=202, gain=0.5) - 0.5
    base_streak = tileable_fbm(SIZE, 10, 3, 5, seed=303, gain=0.54, ridge=False)
    ridge_streak = tileable_fbm(SIZE, 14, 4, 4, seed=404, gain=0.52, ridge=True)
    warped_streak = sample_periodic_bilinear(base_streak, uu + warp_x * 0.085, vv + warp_y * 0.12)
    warped_ridge = sample_periodic_bilinear(ridge_streak, uu - warp_x * 0.06, vv + warp_y * 0.14)
    ch_r = normalize01(warped_streak * 0.62 + warped_ridge * 0.38)

    # G：双尺度 Voronoi 边缘反色形成的锐利电浆/裂纹网络。
    _, edge_coarse = tileable_voronoi(SIZE, 7, 7, seed=505)
    _, edge_fine = tileable_voronoi(SIZE, 15, 15, seed=606)
    vein_warp_x = tileable_fbm(SIZE, 6, 6, 3, seed=707, gain=0.5) - 0.5
    vein_warp_y = tileable_fbm(SIZE, 6, 6, 3, seed=808, gain=0.5) - 0.5
    ec_w = sample_periodic_bilinear(edge_coarse, uu + vein_warp_x * 0.055, vv + vein_warp_y * 0.055)
    ef_w = sample_periodic_bilinear(edge_fine, uu - vein_warp_x * 0.035, vv + vein_warp_y * 0.035)
    cracks_coarse = np.exp(-ec_w * 11.0)
    cracks_fine = np.exp(-ef_w * 14.0)
    ch_g = normalize01(np.maximum(cracks_coarse, cracks_fine * 0.72) + cracks_coarse * cracks_fine * 0.45)

    # B：两级卷曲域扭曲流体烟雾（像水墨幽烟翻滚）。
    curl_a = tileable_fbm(SIZE, 4, 4, 4, seed=909, gain=0.5) - 0.5
    curl_b = tileable_fbm(SIZE, 4, 4, 4, seed=1010, gain=0.5) - 0.5
    smoke_base = tileable_fbm(SIZE, 5, 5, 5, seed=1111, gain=0.55)
    smoke_1 = sample_periodic_bilinear(smoke_base, uu + curl_a * 0.16, vv + curl_b * 0.16)
    smoke_2 = sample_periodic_bilinear(smoke_base, uu + (smoke_1 - 0.5) * 0.14 - curl_b * 0.08, vv + (smoke_1 - 0.5) * 0.14 + curl_a * 0.08)
    ch_b = normalize01(smoke_1 * 0.35 + smoke_2 * 0.65)

    # A：多尺度反色 Voronoi 细胞核 + 细腻噪点，用于风格化锐利破碎与火星剥离。
    f1_a, _ = tileable_voronoi(SIZE, 10, 10, seed=1212)
    f1_b, _ = tileable_voronoi(SIZE, 22, 22, seed=1313)
    fine_n = tileable_fbm(SIZE, 16, 16, 3, seed=1414, gain=0.5)
    cells = 1.0 - np.clip(f1_a * 1.15, 0.0, 1.0)
    sparks = 1.0 - np.clip(f1_b * 1.25, 0.0, 1.0)
    ch_a = normalize01(cells * 0.52 + sparks * 0.30 + fine_n * 0.18)

    return ch_r, ch_g, ch_b, ch_a


def build_slash_pattern() -> tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    """
    ZhenniSlashPattern (512x512 U向刀刃剖面 / V向沿弧无缝循环 线性 RGBA):
      R - 商业级二次元分层刀光笔触（外沿锐利主刃 + 次级并行速度线 + 内侧渐隐墨弧）
      G - 分叉焰舌轮廓遮罩（对应震尼图鉴中锐利鞭状紫焰的分叉造型）
      B - 沿弧奔涌的高对比等离子丝脉
      A - 锐利冲击速度丝/星芒放射丝（用于命中闪光与冲锋残影）
    """
    u = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)  # 0=柄侧内弧, 1=刃尖外弧
    v = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)  # 沿弧长无缝循环
    uu, vv = np.meshgrid(u, v)

    # 沿弧方向拉长的无缝扰动，让刀光笔触呈现手绘刷痕感。
    brush_low = tileable_fbm(SIZE, 4, 8, 4, seed=2101, gain=0.52) - 0.5
    brush_hi = tileable_fbm(SIZE, 12, 20, 4, seed=2202, gain=0.54, ridge=True)
    streak_v = tileable_fbm(SIZE, 24, 4, 4, seed=2303, gain=0.55)

    # R：主刃高亮带 + 双层速度丝 + 内侧气浪弧。
    u_w = uu + brush_low * 0.055
    main_edge = np.exp(-((u_w - 0.84) / 0.068) ** 2) * (0.85 + 0.25 * brush_hi)
    inner_body = smoothstep(0.14, 0.72, u_w) * (1.0 - smoothstep(0.86, 0.985, u_w)) * (0.45 + 0.55 * streak_v)
    speed_line1 = np.exp(-((u_w - 0.60) / 0.022) ** 2) * smoothstep(0.32, 0.78, brush_hi)
    speed_line2 = np.exp(-((u_w - 0.38) / 0.018) ** 2) * smoothstep(0.38, 0.82, streak_v)
    ch_r = normalize01(np.clip(main_edge * 1.15 + inner_body * 0.58 + speed_line1 * 0.65 + speed_line2 * 0.45, 0.0, 2.0))

    # G：风格化分叉火焰舌侵蚀遮罩（锐利弧形挑刺感）。
    lick_warp = tileable_fbm(SIZE, 6, 8, 4, seed=2404, gain=0.52) - 0.5
    lick_f1, lick_edge = tileable_voronoi(SIZE, 6, 12, seed=2505)
    lick_u = uu + lick_warp * 0.14 + (0.5 - lick_f1) * 0.09
    lick_v = (vv + uu * 0.42 + lick_warp * 0.08) % 1.0  # 斜向扫尾，形成刀气拖尾斜切感！
    whip_noise = sample_periodic_bilinear(tileable_fbm(SIZE, 8, 10, 5, seed=2606, gain=0.54, ridge=True), lick_u, lick_v)
    envelope = smoothstep(0.05, 0.42, uu) * (1.0 - smoothstep(0.84, 0.99, uu))
    ch_g = normalize01((whip_noise * 0.68 + (1.0 - lick_edge) * 0.32) * (0.35 + 0.65 * envelope))

    # B：高速斜切电浆细脉。
    _, v_cracks = tileable_voronoi(SIZE, 9, 14, seed=2707)
    plasma_v = sample_periodic_bilinear(np.exp(-v_cracks * 12.5), uu + brush_low * 0.07, (vv + uu * 0.35) % 1.0)
    plasma_band = smoothstep(0.22, 0.78, uu) * (1.0 - smoothstep(0.88, 0.99, uu))
    ch_b = normalize01(plasma_v * plasma_band * (0.6 + 0.6 * brush_hi))

    # A：高密度放射/冲刺速度针（适合星芒闪光、突刺音爆、瞬移残影）。
    needle_a = tileable_fbm(SIZE, 36, 3, 4, seed=2808, gain=0.58, ridge=True)
    needle_b = tileable_fbm(SIZE, 64, 5, 3, seed=2909, gain=0.55, ridge=True)
    taper = smoothstep(0.02, 0.25, vv) * (1.0 - smoothstep(0.75, 0.98, vv))
    needle_raw = np.power(needle_a, 2.2) * 0.7 + np.power(needle_b, 2.6) * 0.55
    ch_a = normalize01(needle_raw * (0.35 + 0.65 * taper))

    return ch_r, ch_g, ch_b, ch_a


def build_polar_vfx() -> tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    """
    ZhenniPolarVfx (512x512 中心对称极坐标 VFX 图集 线性 RGBA):
      R - 双层锐利冲击波压纹环（带高频风压波纹）
      G - 锐利异向冲击星芒（四主尖芒 + 八次尖芒 + 放射冲击针）
      B - 径向崩裂虚空地裂纹（重斧劈地 / 强化爆裂箭 / 瞬移着陆地裂）
      A - 震尼古代尖锐分段几何铭文环（呼应震尼头盔棱角的冷峻暗黑幻想几何阵）
    """
    lin = np.linspace(-1.0, 1.0, SIZE, dtype=np.float32)
    xx, yy = np.meshgrid(lin, lin)
    r = np.sqrt(xx * xx + yy * yy)
    theta = np.arctan2(yy, xx)  # -pi..pi
    ang01 = (theta + math.pi) / (2.0 * math.pi)

    # 周期角向噪声（避免 theta = +-pi 接缝！）。
    ring_noise = tileable_fbm(SIZE, 12, 4, 4, seed=3101, gain=0.54)
    ang_sample = sample_periodic_bilinear(ring_noise, ang01, np.clip(r * 0.85, 0.0, 0.999))
    ang_fine = sample_periodic_bilinear(tileable_fbm(SIZE, 28, 6, 3, seed=3202, gain=0.55, ridge=True), ang01, np.clip(r * 1.1, 0.0, 0.999))

    # R：外主冲击环 + 内次级压波 + 角向风刃波纹。
    rw = r + (ang_sample - 0.5) * 0.055
    outer_ring = np.exp(-((rw - 0.78) / 0.052) ** 2)
    inner_ring = np.exp(-((rw - 0.54) / 0.042) ** 2) * 0.62
    ripple = np.exp(-((rw - 0.88) / 0.022) ** 2) * 0.45
    radial_fade = 1.0 - smoothstep(0.90, 0.99, r)
    ch_r = normalize01((outer_ring * (0.72 + 0.45 * ang_fine) + inner_ring + ripple) * radial_fade)

    # G：横纵主十字尖芒 + 45度次尖芒 + 细腻冲击放射针。
    ax = np.abs(xx)
    ay = np.abs(yy)
    # 主水平超长星芒（呼应震尼头盔横向星光！）与垂直尖芒。
    horiz = np.exp(-ay * 26.0 / (0.14 + (1.0 - np.clip(ax, 0.0, 1.0)) * 0.85)) * (1.0 - smoothstep(0.15, 0.98, ax))
    vert = np.exp(-ax * 28.0 / (0.12 + (1.0 - np.clip(ay, 0.0, 1.0)) * 0.75)) * (1.0 - smoothstep(0.12, 0.82, ay))
    # 45 度菱形短尖芒。
    d1 = np.abs(xx + yy) * 0.70710678
    d2 = np.abs(xx - yy) * 0.70710678
    diag1 = np.exp(-d1 * 34.0) * (1.0 - smoothstep(0.08, 0.52, r))
    diag2 = np.exp(-d2 * 34.0) * (1.0 - smoothstep(0.08, 0.52, r))
    # 中心菱形亮核 + 放射速度针。
    diamond_core = np.exp(-((ax + ay) * 6.5) ** 1.6)
    rays = np.power(ang_fine, 3.0) * np.exp(-r * 2.2) * (1.0 - smoothstep(0.55, 0.96, r))
    ch_g = normalize01(np.clip(horiz * 1.1 + vert * 0.95 + (diag1 + diag2) * 0.65 + diamond_core * 1.2 + rays * 0.75, 0.0, 2.5))

    # B：径向崩裂虚空地裂（主辐射裂缝 + 分叉 Voronoi 次裂纹）。
    _, vor_e = tileable_voronoi(SIZE, 9, 9, seed=3303)
    cracks_vor = np.exp(-vor_e * 15.0)
    # 7 条不等距主径向裂隙（带角向抖动，自然不死板）。
    spoke_phase = theta * 7.0 + (ang_sample - 0.5) * 2.8 + r * 3.2
    spokes = np.exp(-np.abs(np.sin(spoke_phase * 0.5)) * 18.0) * smoothstep(0.06, 0.22, r)
    spoke2_phase = theta * 13.0 - (ang_sample - 0.5) * 3.4 - r * 4.5
    spokes2 = np.exp(-np.abs(np.sin(spoke2_phase * 0.5)) * 22.0) * smoothstep(0.18, 0.42, r) * 0.65
    crater_mask = (1.0 - smoothstep(0.62, 0.96, r)) * (0.25 + 0.75 * smoothstep(0.04, 0.16, r))
    center_burn = np.exp(-r * r * 14.0) * 0.65
    ch_b = normalize01((np.maximum(spokes, spokes2) * 0.78 + cracks_vor * (0.45 + 0.55 * spokes) * 0.68) * crater_mask + center_burn)

    # A：震尼冷峻尖锐几何铭文环（分段尖弧 + 四向棱角菱形刻痕 + 精密内刻线）。
    outer_arc = np.exp(-((r - 0.84) / 0.014) ** 2)
    outer_arc_gap = smoothstep(0.18, 0.24, np.abs(np.sin(theta * 4.0)))
    mid_arc = np.exp(-((r - 0.68) / 0.010) ** 2) * smoothstep(0.28, 0.34, np.abs(np.cos(theta * 4.0 + math.pi * 0.25)))
    inner_arc = np.exp(-((r - 0.46) / 0.008) ** 2) * smoothstep(0.22, 0.28, np.abs(np.sin(theta * 8.0)))

    # 八向尖锐楔形箭标（呼应震尼尖锐甲片风格）。
    sector = ((theta + math.pi) % (math.pi / 4.0)) - (math.pi / 8.0)
    wedge_r = np.abs(r - 0.76)
    wedge = np.exp(-((np.abs(sector) * 6.5 + wedge_r * 9.0) ** 2.2)) * smoothstep(0.65, 0.72, r) * (1.0 - smoothstep(0.81, 0.88, r))

    # 旋转菱形骨架（正方形 + 45度旋转正方形交错成八芒星骨架）。
    sq1 = np.maximum(ax, ay)
    sq2 = np.maximum(d1, d2)
    frame1 = np.exp(-((sq1 - 0.52) / 0.009) ** 2) * (1.0 - smoothstep(0.55, 0.75, r))
    frame2 = np.exp(-((sq2 - 0.52) / 0.009) ** 2) * (1.0 - smoothstep(0.55, 0.75, r))

    # 细刻度虚线环。
    ticks = np.exp(-((r - 0.76) / 0.018) ** 2) * smoothstep(0.72, 0.82, np.cos(theta * 32.0)) * 0.65
    rune_raw = outer_arc * outer_arc_gap + mid_arc * 0.85 + inner_arc * 0.7 + wedge * 0.95 + (frame1 + frame2) * 0.55 + ticks
    ch_a = normalize01(np.clip(rune_raw, 0.0, 1.5))

    return ch_r, ch_g, ch_b, ch_a


def main() -> None:
    root = os.path.dirname(os.path.abspath(__file__))
    out_runtime = os.path.normpath(os.path.join(root, "..", "..", "..", "..", "1.7", "Data", "RimUnity", "exports", "zhenni-vfx-textures"))

    specs = [
        ("ZhenniNoiseAtlas.png", build_noise_atlas),
        ("ZhenniSlashPattern.png", build_slash_pattern),
        ("ZhenniPolarVfx.png", build_polar_vfx),
    ]

    for filename, builder in specs:
        r, g, b, a = builder()
        save_rgba(os.path.join(out_runtime, filename), r, g, b, a)


if __name__ == "__main__":
    main()

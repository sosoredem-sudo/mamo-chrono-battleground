#!/usr/bin/env python3
"""
Generates smooth, beveled, UV-mapped, outward-normal Wavefront .obj meshes
with real multi-level LOD variants for MAMO: CHRONO BATTLEGROUND.

No cubes are generated for characters or props — all geometry uses smooth
lathed profiles, lofted elliptical cross-sections, fluted columns, and
chamfered architectural forms.
"""
import math
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


class MeshBuilder:
    def __init__(self, name: str):
        self.name = name
        self.verts = []
        self.uvs = []
        self.norms = []
        self.faces = []  # tuples of ((v, vt, vn), ...)

    @staticmethod
    def _norm3(v):
        l = math.sqrt(v[0]*v[0] + v[1]*v[1] + v[2]*v[2])
        if l < 1e-9:
            return (0.0, 1.0, 0.0)
        return (v[0]/l, v[1]/l, v[2]/l)

    def add_lathe(self, profile, segs=16, offset=(0.0, 0.0, 0.0), scale=(1.0, 1.0, 1.0),
                  rot_x=0.0, rot_z=0.0, close_bottom=True, close_top=True, uv_scale=(1.0, 1.0)):
        """
        profile: list of (radius_x, radius_z, y) or (radius, y) tuples from bottom to top.
        """
        pts = []
        for p in profile:
            if len(p) == 2:
                pts.append((p[0], p[0], p[1]))
            else:
                pts.append(p)

        cx, sx = math.cos(rot_x), math.sin(rot_x)
        cz, sz = math.cos(rot_z), math.sin(rot_z)

        def xform(x, y, z):
            x *= scale[0]
            y *= scale[1]
            z *= scale[2]
            # rot_z
            x1 = x * cz - y * sz
            y1 = x * sz + y * cz
            z1 = z
            # rot_x
            y2 = y1 * cx - z1 * sx
            z2 = y1 * sx + z1 * cx
            return (x1 + offset[0], y2 + offset[1], z2 + offset[2])

        def xform_n(nx, ny, nz):
            nx1 = nx * cz - ny * sz
            ny1 = nx * sz + ny * cz
            nz1 = nz
            ny2 = ny1 * cx - nz1 * sx
            nz2 = ny1 * sx + nz1 * cx
            return self._norm3((nx1 / max(scale[0], 1e-5), ny2 / max(scale[1], 1e-5), nz2 / max(scale[2], 1e-5)))

        # compute profile tangents for smooth vertical normals
        ny_arr = []
        nr_arr = []
        for i in range(len(pts)):
            i0 = max(0, i - 1)
            i1 = min(len(pts) - 1, i + 1)
            dr = (pts[i1][0] + pts[i1][1]) * 0.5 - (pts[i0][0] + pts[i0][1]) * 0.5
            dy = pts[i1][2] - pts[i0][2]
            l = math.sqrt(dr*dr + dy*dy)
            if l < 1e-6:
                nr_arr.append(1.0)
                ny_arr.append(0.0)
            else:
                # outward normal perpendicular to tangent (dr, dy) is (dy, -dr)
                nr_arr.append(dy / l)
                ny_arr.append(-dr / l)

        ring_start = []
        y_min = pts[0][2]
        y_span = max(pts[-1][2] - y_min, 1e-4)

        for ri, (rx, rz, y) in enumerate(pts):
            base_v = len(self.verts) + 1
            ring_start.append(base_v)
            v_coord = ((y - y_min) / y_span) * uv_scale[1]
            for s in range(segs + 1):
                u_frac = s / segs
                ang = u_frac * math.tau
                ca, sa = math.cos(ang), math.sin(ang)
                px = rx * ca
                pz = rz * sa
                self.verts.append(xform(px, y, pz))
                self.uvs.append((u_frac * uv_scale[0], v_coord))
                nx = nr_arr[ri] * ca
                nz = nr_arr[ri] * sa
                ny = ny_arr[ri]
                self.norms.append(xform_n(nx, ny, nz))

        # side quads -> triangles (counter-clockwise outward facing)
        stride = segs + 1
        for ri in range(len(pts) - 1):
            a0 = ring_start[ri]
            b0 = ring_start[ri + 1]
            for s in range(segs):
                v00 = a0 + s
                v01 = a0 + s + 1
                v10 = b0 + s
                v11 = b0 + s + 1
                self.faces.append(((v00, v00, v00), (v10, v10, v10), (v11, v11, v11)))
                self.faces.append(((v00, v00, v00), (v11, v11, v11), (v01, v01, v01)))

        if close_bottom and (pts[0][0] > 1e-4 or pts[0][1] > 1e-4):
            cv = len(self.verts) + 1
            self.verts.append(xform(0.0, pts[0][2], 0.0))
            self.uvs.append((0.5, 0.5))
            self.norms.append(xform_n(0.0, -1.0, 0.0))
            a0 = ring_start[0]
            for s in range(segs):
                v1 = a0 + s
                v2 = a0 + s + 1
                self.faces.append(((cv, cv, cv), (v1, v1, v1), (v2, v2, v2)))

        if close_top and (pts[-1][0] > 1e-4 or pts[-1][1] > 1e-4):
            cv = len(self.verts) + 1
            self.verts.append(xform(0.0, pts[-1][2], 0.0))
            self.uvs.append((0.5, 0.5))
            self.norms.append(xform_n(0.0, 1.0, 0.0))
            b0 = ring_start[-1]
            for s in range(segs):
                v1 = b0 + s
                v2 = b0 + s + 1
                self.faces.append(((cv, cv, cv), (v2, v2, v2), (v1, v1, v1)))

    def add_sphere(self, radius_x, radius_y, radius_z, segs=16, rings=10, offset=(0.0, 0.0, 0.0)):
        profile = []
        for r in range(rings + 1):
            t = r / rings
            phi = -math.pi * 0.5 + t * math.pi
            c = math.cos(phi)
            s = math.sin(phi)
            rx = max(radius_x * c, 0.002)
            rz = max(radius_z * c, 0.002)
            y = radius_y * s
            profile.append((rx, rz, y))
        self.add_lathe(profile, segs=segs, offset=offset, close_bottom=True, close_top=True)

    def add_extruded_polygon(self, poly_xz, y0, y1, offset=(0.0, 0.0, 0.0), bevel=0.0):
        """Extrude a 2D polygon in XZ from y0 to y1 with optional top/bottom bevel."""
        n = len(poly_xz)
        cx = sum(p[0] for p in poly_xz) / n
        cz = sum(p[1] for p in poly_xz) / n

        def inset(p, amt):
            dx = p[0] - cx
            dz = p[1] - cz
            l = math.sqrt(dx*dx + dz*dz)
            if l < 1e-5:
                return p
            f = max(0.2, (l - amt) / l)
            return (cx + dx * f, cz + dz * f)

        if bevel > 0.0:
            layers = [
                ([inset(p, bevel) for p in poly_xz], y0),
                (poly_xz, y0 + bevel),
                (poly_xz, y1 - bevel),
                ([inset(p, bevel) for p in poly_xz], y1),
            ]
        else:
            layers = [
                (poly_xz, y0),
                (poly_xz, y1),
            ]

        ring_idx = []
        for pts, y in layers:
            # separate vertices for flat-ish crisp normals
            ring_idx.append((pts, y))

        # Side quads
        for li in range(len(ring_idx) - 1):
            p_bot, yb = ring_idx[li]
            p_top, yt = ring_idx[li + 1]
            for i in range(n):
                j = (i + 1) % n
                v0 = (p_bot[i][0] + offset[0], yb + offset[1], p_bot[i][1] + offset[2])
                v1 = (p_bot[j][0] + offset[0], yb + offset[1], p_bot[j][1] + offset[2])
                v2 = (p_top[j][0] + offset[0], yt + offset[1], p_top[j][1] + offset[2])
                v3 = (p_top[i][0] + offset[0], yt + offset[1], p_top[i][1] + offset[2])
                # compute face normal
                e1 = (v1[0] - v0[0], v1[1] - v0[1], v1[2] - v0[2])
                e2 = (v3[0] - v0[0], v3[1] - v0[1], v3[2] - v0[2])
                fn = self._norm3((
                    e2[1]*e1[2] - e2[2]*e1[1],
                    e2[2]*e1[0] - e2[0]*e1[2],
                    e2[0]*e1[1] - e2[1]*e1[0],
                ))
                base = len(self.verts) + 1
                self.verts.extend([v0, v1, v2, v3])
                self.uvs.extend([(0, 0), (1, 0), (1, 1), (0, 1)])
                self.norms.extend([fn, fn, fn, fn])
                self.faces.append(((base, base, base), (base+2, base+2, base+2), (base+1, base+1, base+1)))
                self.faces.append(((base, base, base), (base+3, base+3, base+3), (base+2, base+2, base+2)))

        # Bottom & Top caps
        for pts, y, ny in ((ring_idx[0][0], ring_idx[0][1], -1.0), (ring_idx[-1][0], ring_idx[-1][1], 1.0)):
            c_idx = len(self.verts) + 1
            self.verts.append((cx + offset[0], y + offset[1], cz + offset[2]))
            self.uvs.append((0.5, 0.5))
            self.norms.append((0.0, ny, 0.0))
            b_idx = len(self.verts) + 1
            for px, pz in pts:
                self.verts.append((px + offset[0], y + offset[1], pz + offset[2]))
                self.uvs.append((0.5 + (px - cx), 0.5 + (pz - cz)))
                self.norms.append((0.0, ny, 0.0))
            for i in range(n):
                j = (i + 1) % n
                a = b_idx + i
                b = b_idx + j
                if ny > 0:
                    self.faces.append(((c_idx, c_idx, c_idx), (b, b, b), (a, a, a)))
                else:
                    self.faces.append(((c_idx, c_idx, c_idx), (a, a, a), (b, b, b)))

    def write(self, rel_path: str):
        out_path = os.path.join(ROOT, rel_path)
        os.makedirs(os.path.dirname(out_path), exist_ok=True)
        with open(out_path, "w", encoding="utf-8") as f:
            f.write(f"# {self.name} — generated procedurally (smooth non-cube geometry)\n")
            f.write(f"o {self.name}\n")
            for vx, vy, vz in self.verts:
                f.write(f"v {vx:.5f} {vy:.5f} {vz:.5f}\n")
            for u, v in self.uvs:
                f.write(f"vt {u:.5f} {v:.5f}\n")
            for nx, ny, nz in self.norms:
                f.write(f"vn {nx:.5f} {ny:.5f} {nz:.5f}\n")
            for tri in self.faces:
                s = " ".join(f"{a}/{b}/{c}" for (a, b, c) in tri)
                f.write(f"f {s}\n")
        return len(self.verts), len(self.faces)


def build_humanoid_rig(name: str, segs=16, is_bot=False):
    """
    Smooth sculpted humanoid figure (height ~1.78m, feet at Y=0).
    For MAMO holographic proxy: clean neutral athletic humanoid silhouette (no invented clothes/colors).
    For Chrono-Bot: armored domed helmet, shoulder pauldrons, tapered chest plate, core pack.
    """
    m = MeshBuilder(name)

    # Legs (left/right) — sculpted boot, calf, knee, thigh
    leg_profile = [
        (0.068, 0.115, 0.00),
        (0.072, 0.118, 0.05),
        (0.056, 0.072, 0.11),
        (0.054, 0.060, 0.24),
        (0.066, 0.072, 0.39),
        (0.062, 0.066, 0.47),
        (0.078, 0.084, 0.63),
        (0.086, 0.092, 0.80),
        (0.072, 0.078, 0.88),
    ]
    limb_segs = max(5, segs - 4)
    for side in (-1.0, 1.0):
        m.add_lathe(leg_profile, segs=limb_segs, offset=(side * 0.11, 0.0, 0.0))

    # Pelvis & Torso (tapered V-shape athletic silhouette)
    torso_profile = [
        (0.145, 0.095, 0.84),
        (0.165, 0.105, 0.93),
        (0.142, 0.095, 1.06),
        (0.172, 0.115, 1.22),
        (0.205, 0.130, 1.36),
        (0.190, 0.118, 1.44),
        (0.092, 0.080, 1.48),
    ]
    m.add_lathe(torso_profile, segs=segs)

    # Neck
    m.add_lathe([(0.056, 0.056, 1.46), (0.050, 0.052, 1.54), (0.052, 0.054, 1.57)], segs=limb_segs)

    # Head (smooth anatomical cranium / bot helmet)
    head_rings = max(3, segs // 2)
    detail_segs = max(5, segs - 4)
    detail_rings = max(3, segs // 3)
    if is_bot:
        # Domed combat android helmet with curved visor ridge
        m.add_sphere(0.112, 0.128, 0.124, segs=segs, rings=head_rings, offset=(0.0, 1.665, 0.01))
        m.add_lathe([(0.095, 0.045, -0.025), (0.115, 0.052, 0.00), (0.098, 0.040, 0.028)],
                    segs=detail_segs, offset=(0.0, 1.665, 0.085))
        # Armored shoulder pauldrons
        for side in (-1.0, 1.0):
            m.add_sphere(0.098, 0.088, 0.105, segs=detail_segs, rings=detail_rings,
                         offset=(side * 0.245, 1.39, 0.0))
        # Dorsal chrono-core backpack (tapered ovoid shell)
        m.add_sphere(0.118, 0.165, 0.082, segs=detail_segs, rings=detail_rings,
                     offset=(0.0, 1.24, -0.145))
    else:
        # Clean neutral humanoid head silhouette
        m.add_sphere(0.092, 0.118, 0.106, segs=segs, rings=head_rings, offset=(0.0, 1.67, 0.005))
        # Smooth shoulders
        for side in (-1.0, 1.0):
            m.add_sphere(0.072, 0.070, 0.072, segs=detail_segs, rings=detail_rings,
                         offset=(side * 0.225, 1.39, 0.0))

    # Arms (slight natural combat stance)
    arm_profile = [
        (0.036, 0.038, 0.00),
        (0.042, 0.044, 0.07),
        (0.038, 0.040, 0.16),
        (0.048, 0.050, 0.29),
        (0.044, 0.046, 0.34),
        (0.054, 0.056, 0.48),
        (0.056, 0.058, 0.57),
    ]
    for side in (-1.0, 1.0):
        m.add_lathe(arm_profile, segs=max(4, segs - 6), offset=(side * 0.285, 0.84, 0.015), rot_z=side * 0.11)

    return m


def build_chrono_carbine(name: str, segs=14):
    """Sleek sculpted Chrono energy rifle (forward along +Z)."""
    m = MeshBuilder(name)
    # Main sculpted barrel & receiver along +Z (rotate lathe from +Y to +Z via rot_x = +pi/2)
    barrel_profile = [
        (0.024, 0.036, -0.26),  # buttstock pad
        (0.028, 0.048, -0.14),  # stock comb
        (0.032, 0.052, 0.00),   # rear receiver
        (0.040, 0.058, 0.12),   # chrono core housing
        (0.036, 0.054, 0.24),   # forward receiver
        (0.026, 0.034, 0.32),   # handguard taper
        (0.020, 0.022, 0.50),   # fluted barrel
        (0.024, 0.026, 0.54),   # muzzle ring
        (0.016, 0.018, 0.59),   # muzzle tip
    ]
    m.add_lathe(barrel_profile, segs=segs, offset=(0.0, 0.04, 0.0), rot_x=math.pi * 0.5)
    # Chrono energy chamber sphere accent
    m.add_sphere(0.044, 0.044, 0.072, segs=max(8, segs - 2), rings=6, offset=(0.0, 0.055, 0.15))
    # Angled grip
    m.add_lathe([(0.018, 0.024, -0.11), (0.020, 0.026, -0.02), (0.018, 0.024, 0.02)],
                segs=max(8, segs - 4), offset=(0.0, 0.01, 0.02), rot_x=0.25)
    # Energy magazine canister
    m.add_lathe([(0.020, 0.030, -0.13), (0.024, 0.034, -0.06), (0.022, 0.032, 0.02)],
                segs=max(8, segs - 4), offset=(0.0, 0.01, 0.19), rot_x=-0.16)
    # Optic sight housing
    m.add_lathe([(0.018, 0.020, -0.07), (0.022, 0.024, 0.00), (0.020, 0.022, 0.08)],
                segs=max(8, segs - 4), offset=(0.0, 0.115, 0.12), rot_x=math.pi * 0.5)
    return m


def build_chrono_spire(name: str, segs=18):
    """Central arena landmark: tiered octagonal base + sculpted obelisk + floating astrolabe ring."""
    m = MeshBuilder(name)
    # Stepped flared pedestal
    m.add_lathe([
        (3.8, 0.0), (3.6, 0.45), (2.7, 0.65), (2.5, 1.1),
        (1.6, 1.4), (1.35, 2.2), (0.95, 5.5), (1.15, 7.2),
        (0.75, 9.8), (0.18, 12.2), (0.05, 12.8)
    ], segs=segs, uv_scale=(2.0, 3.0))
    # Tilted chrono halo ring built from spheres along an ellipse
    ring_segs = max(6, segs)
    node_segs = max(5, segs // 2)
    node_rings = max(3, segs // 3)
    for i in range(ring_segs):
        a = (i / ring_segs) * math.tau
        px = math.cos(a) * 2.8
        pz = math.sin(a) * 2.8
        py = 8.4 + math.sin(a) * 1.1
        m.add_sphere(0.24, 0.24, 0.24, segs=node_segs, rings=node_rings, offset=(px, py, pz))
    return m


def build_ruined_pillar(name: str, segs=12):
    """Fluted architectural column cover pillar (height 4.2m)."""
    m = MeshBuilder(name)
    m.add_lathe([
        (0.95, 0.00), (0.92, 0.28), (0.72, 0.45),
        (0.62, 0.80), (0.58, 2.20), (0.54, 3.55),
        (0.72, 3.85), (0.86, 4.05), (0.82, 4.22)
    ], segs=segs, uv_scale=(1.5, 2.0))
    return m


def build_tactical_barrier(name: str):
    """Beveled jersey-style tactical cover barrier (length 4.0m, height 1.35m)."""
    m = MeshBuilder(name)
    half_l = 2.0
    poly = [(-half_l, -0.52), (half_l, -0.52), (half_l * 0.96, -0.30), (half_l * 0.96, 0.30),
            (half_l, 0.52), (-half_l, 0.52), (-half_l * 0.96, 0.30), (-half_l * 0.96, -0.30)]
    m.add_extruded_polygon(poly, 0.0, 0.48, bevel=0.06)
    poly_top = [(-half_l * 0.94, -0.30), (half_l * 0.94, -0.30), (half_l * 0.94, 0.30), (-half_l * 0.94, 0.30)]
    m.add_extruded_polygon(poly_top, 0.42, 1.35, bevel=0.09)
    return m


def build_hex_platform(name: str, radius=4.5, height=0.85):
    """Chamfered hexagonal raised tactical platform."""
    m = MeshBuilder(name)
    poly = [(math.cos(i * math.tau / 6.0) * radius, math.sin(i * math.tau / 6.0) * radius) for i in range(6)]
    m.add_extruded_polygon(poly, 0.0, height, bevel=0.14)
    return m


def build_tactical_crate(name: str):
    """Chamfered octagonal supply pod (not a plain cube)."""
    m = MeshBuilder(name)
    pts = []
    for i in range(8):
        ang = (i + 0.5) * math.tau / 8.0
        r = 0.85 if i % 2 == 0 else 0.82
        pts.append((math.cos(ang) * r, math.sin(ang) * r))
    m.add_extruded_polygon(pts, 0.0, 1.05, bevel=0.12)
    m.add_lathe([(0.48, 1.05), (0.50, 1.13), (0.36, 1.20)], segs=8)
    return m


def build_medkit_pod(name: str):
    m = MeshBuilder(name)
    m.add_lathe([(0.16, 0.0), (0.36, 0.08), (0.40, 0.22), (0.34, 0.36), (0.14, 0.42)], segs=16)
    return m


def build_ammo_cell(name: str):
    m = MeshBuilder(name)
    m.add_lathe([(0.20, 0.0), (0.24, 0.08), (0.22, 0.22), (0.26, 0.32), (0.22, 0.46), (0.25, 0.54), (0.18, 0.62)], segs=14)
    return m


def build_arena_wall_segment(name: str):
    """Curved chamfered perimeter barrier wall segment."""
    m = MeshBuilder(name)
    poly = [(-4.8, -0.85), (4.8, -0.85), (5.0, -0.4), (5.0, 0.4), (4.8, 0.85), (-4.8, 0.85), (-5.0, 0.4), (-5.0, -0.4)]
    m.add_extruded_polygon(poly, 0.0, 5.2, bevel=0.22)
    return m


def main():
    outputs = [
        ("Assets/Characters/MAMO/MAMO_HolographicRig_LOD0.obj", build_humanoid_rig("MAMO_HolographicRig_LOD0", segs=16, is_bot=False)),
        ("Assets/Characters/MAMO/MAMO_HolographicRig_LOD1.obj", build_humanoid_rig("MAMO_HolographicRig_LOD1", segs=10, is_bot=False)),

        ("Assets/Models/Bots/ChronoBot_LOD0.obj", build_humanoid_rig("ChronoBot_LOD0", segs=16, is_bot=True)),
        ("Assets/Models/Bots/ChronoBot_LOD1.obj", build_humanoid_rig("ChronoBot_LOD1", segs=10, is_bot=True)),
        ("Assets/Models/Bots/ChronoBot_LOD2.obj", build_humanoid_rig("ChronoBot_LOD2", segs=6, is_bot=True)),

        ("Assets/Models/Weapons/ChronoCarbine_LOD0.obj", build_chrono_carbine("ChronoCarbine_LOD0", segs=14)),
        ("Assets/Models/Weapons/ChronoCarbine_LOD1.obj", build_chrono_carbine("ChronoCarbine_LOD1", segs=8)),

        ("Assets/Models/Arena/ChronoSpire_LOD0.obj", build_chrono_spire("ChronoSpire_LOD0", segs=18)),
        ("Assets/Models/Arena/ChronoSpire_LOD1.obj", build_chrono_spire("ChronoSpire_LOD1", segs=10)),
        ("Assets/Models/Arena/ChronoSpire_LOD2.obj", build_chrono_spire("ChronoSpire_LOD2", segs=6)),

        ("Assets/Models/Arena/RuinedArchPillar_LOD0.obj", build_ruined_pillar("RuinedArchPillar_LOD0", segs=16)),
        ("Assets/Models/Arena/RuinedArchPillar_LOD1.obj", build_ruined_pillar("RuinedArchPillar_LOD1", segs=10)),
        ("Assets/Models/Arena/RuinedArchPillar_LOD2.obj", build_ruined_pillar("RuinedArchPillar_LOD2", segs=6)),

        ("Assets/Models/Arena/TacticalBarrier_LOD0.obj", build_tactical_barrier("TacticalBarrier_LOD0")),
        ("Assets/Models/Arena/HexPlatform_LOD0.obj", build_hex_platform("HexPlatform_LOD0")),
        ("Assets/Models/Arena/TacticalCrate_LOD0.obj", build_tactical_crate("TacticalCrate_LOD0")),
        ("Assets/Models/Arena/ArenaDomeWall_LOD0.obj", build_arena_wall_segment("ArenaDomeWall_LOD0")),

        ("Assets/Models/Pickups/MedKitPod_LOD0.obj", build_medkit_pod("MedKitPod_LOD0")),
        ("Assets/Models/Pickups/AmmoCell_LOD0.obj", build_ammo_cell("AmmoCell_LOD0")),
    ]

    for rel, mesh in outputs:
        vc, fc = mesh.write(rel)
        print(f"OK  {rel:56s}  verts={vc:5d}  tris={fc:5d}")


if __name__ == "__main__":
    main()

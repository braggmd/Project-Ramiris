"""Tiny low-poly glTF 2.0 (.glb) kit for Ramiris proxies. Numpy only.
Parts are convex-ish solids; normals are flat (one per face) and face winding is fixed outward per part.
Units: metres, Y up, models face +Z (glTF convention). A character's left is +X."""
import json, struct, math
import numpy as np

def srgb_lin(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]

# ---------- primitives: each returns (V Nx3 float, F Mx3 int) ----------
def _cap(n0, n, rev=False):
    f = [(n0, n0 + i, n0 + i + 1) for i in range(1, n - 1)]
    return [(a, c, b) for a, b, c in f] if rev else f

def box(sx, sy, sz):
    x, y, z = sx / 2, sy / 2, sz / 2
    V = np.array([[-x, -y, -z], [x, -y, -z], [x, y, -z], [-x, y, -z], [-x, -y, z], [x, -y, z], [x, y, z], [-x, y, z]], float)
    F = [(0, 2, 1), (0, 3, 2), (4, 5, 6), (4, 6, 7), (0, 1, 5), (0, 5, 4), (3, 6, 2), (3, 7, 6), (0, 4, 7), (0, 7, 3), (1, 2, 6), (1, 6, 5)]
    return V, np.array(F)

def prism(n, r0, r1, h, sx=1.0, sz=1.0, rot=0.0):
    """n-sided tapered prism along +Y from 0 to h. r1=0 gives a cone."""
    V = []
    for y, r in ((0, r0), (h, r1)):
        for i in range(n):
            a = rot + 2 * math.pi * i / n; V.append([math.cos(a) * r * sx, y, math.sin(a) * r * sz])
    F = []
    for i in range(n):
        j = (i + 1) % n; F += [(i, j, n + j), (i, n + j, n + i)]
    F += _cap(0, n) + _cap(n, n)
    return np.array(V, float), np.array(F)

def ellipsoid(rx, ry, rz, rings=5, seg=8):
    V = [[0, -ry, 0]]
    for k in range(1, rings):
        t = -math.pi / 2 + math.pi * k / rings
        for i in range(seg):
            a = 2 * math.pi * i / seg; V.append([math.cos(t) * math.cos(a) * rx, math.sin(t) * ry, math.cos(t) * math.sin(a) * rz])
    V.append([0, ry, 0]); top = len(V) - 1; F = []
    for i in range(seg): F.append((0, 1 + i, 1 + (i + 1) % seg))
    for k in range(rings - 2):
        b = 1 + k * seg
        for i in range(seg):
            j = (i + 1) % seg; F += [(b + i, b + seg + i, b + seg + j), (b + i, b + seg + j, b + j)]
    b = 1 + (rings - 2) * seg
    for i in range(seg): F.append((b + i, top, b + (i + 1) % seg))
    return np.array(V, float), np.array(F)

def lofts(stations):
    """Blade loft. stations: list of (y, x_left, x_right, half_thick, x_spine). Lozenge section; ends capped.
    A station with x_left == x_right is a point (the tip)."""
    V = []
    for y, xl, xr, t, xs in stations:
        V += [[xl, y, 0], [xs, y, t], [xr, y, 0], [xs, y, -t]]
    F = []; n = len(stations)
    for s in range(n - 1):
        a, b = 4 * s, 4 * s + 4
        for i in range(4):
            j = (i + 1) % 4; F += [(a + i, a + j, b + j), (a + i, b + j, b + i)]
    F += [(0, 1, 2), (0, 2, 3), (4 * (n - 1), 4 * (n - 1) + 2, 4 * (n - 1) + 1), (4 * (n - 1), 4 * (n - 1) + 3, 4 * (n - 1) + 2)]
    C = [[(xl + xr) / 2 * .5 + xs * .5, y, 0] for y, xl, xr, t, xs in stations]
    I = []
    for s in range(n - 1): I += [[(C[s][k] + C[s + 1][k]) / 2 for k in range(3)]] * 8
    I += [[(C[0][k] * .5 + C[1][k] * .5) for k in range(3)]] * 2 + [[(C[-1][k] * .5 + C[-2][k] * .5) for k in range(3)]] * 2
    return np.array(V, float), np.array(F), np.array(I, float)

def extrude(poly, t):
    """Convex-ish 2D polygon in XY, extruded +-t/2 on Z."""
    n = len(poly); V = [[x, y, -t / 2] for x, y in poly] + [[x, y, t / 2] for x, y in poly]; F = []
    for i in range(n):
        j = (i + 1) % n; F += [(i, j, n + j), (i, n + j, n + i)]
    F += _cap(0, n) + _cap(n, n)
    return np.array(V, float), np.array(F)

def rotm(rx=0, ry=0, rz=0):
    """degrees, applied X then Y then Z."""
    rx, ry, rz = map(math.radians, (rx, ry, rz))
    X = np.array([[1, 0, 0], [0, math.cos(rx), -math.sin(rx)], [0, math.sin(rx), math.cos(rx)]])
    Y = np.array([[math.cos(ry), 0, math.sin(ry)], [0, 1, 0], [-math.sin(ry), 0, math.cos(ry)]])
    Z = np.array([[math.cos(rz), -math.sin(rz), 0], [math.sin(rz), math.cos(rz), 0], [0, 0, 1]])
    return Z @ Y @ X

def seg(p0, p1, r0, r1=None, n=6, sx=1.0, sz=1.0):
    """A limb between two points (a prism whose +Y runs from p0 to p1)."""
    p0, p1 = np.array(p0, float), np.array(p1, float); d = p1 - p0; L = np.linalg.norm(d)
    V, F = prism(n, r0, r0 if r1 is None else r1, L, sx, sz)
    y = d / L; ref = np.array([0, 0, 1.0]) if abs(y[2]) < .9 else np.array([1.0, 0, 0])
    x = np.cross(y, ref); x /= np.linalg.norm(x); z = np.cross(x, y)
    M = np.stack([x, y, z], 1)
    return V @ M.T + p0, F

class Part:
    def __init__(self, geo, mat, at=(0, 0, 0), rot=None):
        V, F = geo[0].copy(), geo[1]; I = geo[2].copy() if len(geo) > 2 else None
        if rot is not None:
            V = V @ np.asarray(rot).T
            if I is not None: I = I @ np.asarray(rot).T
        self.V = V + np.array(at, float); self.F = F; self.mat = mat
        self.I = None if I is None else I + np.array(at, float)

def P(geo, mat, at=(0, 0, 0), rx=0, ry=0, rz=0):
    return Part(geo, mat, at, rotm(rx, ry, rz) if (rx or ry or rz) else None)

SMOOTH_DEG = 0.0   # 12/09 grounded look: >0 smooths normals between faces of one part that meet under this angle (curved
                   # posts, rings and domes shade round; hard edges stay hard). 0 = the old faceted output.

def _smooth(pos, nn, cos_lim):
    keys = np.round(pos, 5); out = nn.copy(); groups = {}
    for i, k in enumerate(map(tuple, keys)): groups.setdefault(k, []).append(i)
    for idx in groups.values():
        if len(idx) < 2: continue
        n = nn[idx]; d = n @ n.T; m = (d >= cos_lim).astype(float)
        s = m @ n; s /= np.maximum(np.linalg.norm(s, axis=1, keepdims=True), 1e-9); out[idx] = s
    return out

def flat(parts):
    """-> {mat: (pos Nx3, nrm Nx3)} with outward winding per part."""
    out = {}
    for p in parts:
        V, F = p.V, p.F; c = V.mean(0); tris = V[F]
        nrm = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0]); ln = np.linalg.norm(nrm, axis=1); keep = ln > 1e-12
        tris, nrm, ln = tris[keep], nrm[keep], ln[keep]; nrm = nrm / ln[:, None]
        inner = c if p.I is None else p.I[keep]
        flip = np.einsum('ij,ij->i', nrm, tris.mean(1) - inner) < 0
        tris[flip] = tris[flip][:, ::-1]; nrm[flip] = -nrm[flip]
        pos = tris.reshape(-1, 3); nn = np.repeat(nrm, 3, 0)
        if SMOOTH_DEG > 0: nn = _smooth(pos, nn, math.cos(math.radians(SMOOTH_DEG)))
        a, b = out.get(p.mat, (np.zeros((0, 3)), np.zeros((0, 3))))
        out[p.mat] = (np.vstack([a, pos]), np.vstack([b, nn]))
    return out

class Node:
    def __init__(self, name, t=(0, 0, 0), parts=None, children=None, extras=None):
        self.name, self.t, self.parts, self.children, self.extras = name, np.array(t, float), parts or [], children or [], extras
        self.r = None  # optional rest rotation quaternion [x, y, z, w]

def write_glb(path, root, materials, scene_extras=None, animations=None):
    """materials: {name: {'color': '#hex', 'band': 'add|toon', ...}}
    animations: [{'name', 'channels': [(node_name, 'rotation'|'translation', times[N], values[N,4|3])], 'extras'?}], LINEAR."""
    blob = bytearray(); bviews = []; accs = []; meshes = []; nodes = []; used = []
    def add(arr):
        arr = np.ascontiguousarray(arr, np.float32); off = len(blob); blob.extend(arr.tobytes())
        while len(blob) % 4: blob.append(0)
        bviews.append({'buffer': 0, 'byteOffset': off, 'byteLength': arr.nbytes, 'target': 34962})
        accs.append({'bufferView': len(bviews) - 1, 'componentType': 5126, 'count': len(arr), 'type': 'VEC3',
                     'min': arr.min(0).tolist(), 'max': arr.max(0).tolist()}); return len(accs) - 1
    def walk(n):
        idx = len(nodes); d = {'name': n.name}; nodes.append(d)
        if np.any(n.t): d['translation'] = n.t.tolist()
        if n.r is not None: d['rotation'] = [float(x) for x in n.r]
        if n.extras: d['extras'] = n.extras
        if n.parts:
            prims = []
            for m, (pos, nrm) in flat(n.parts).items():
                if m not in used: used.append(m)
                prims.append({'attributes': {'POSITION': add(pos), 'NORMAL': add(nrm)}, 'material': used.index(m)})
            meshes.append({'name': n.name + '_mesh', 'primitives': prims}); d['mesh'] = len(meshes) - 1
        if n.children: d['children'] = [walk(c) for c in n.children]
        return idx
    walk(root)
    anims = []
    if animations:
        idx = {d['name']: i for i, d in enumerate(nodes)}
        def raw(arr, typ, mm=False):
            arr = np.ascontiguousarray(arr, np.float32); off = len(blob); blob.extend(arr.tobytes())
            while len(blob) % 4: blob.append(0)
            bviews.append({'buffer': 0, 'byteOffset': off, 'byteLength': arr.nbytes})
            a = {'bufferView': len(bviews) - 1, 'componentType': 5126, 'count': len(arr), 'type': typ}
            if mm: a['min'] = [float(arr.min())]; a['max'] = [float(arr.max())]
            accs.append(a); return len(accs) - 1
        for an in animations:
            samplers, chans, tcache = [], [], {}
            for node, path_, times, vals in an['channels']:
                key = tuple(np.round(times, 6))
                if key not in tcache: tcache[key] = raw(np.asarray(times, float), 'SCALAR', True)
                o = raw(np.asarray(vals, float), 'VEC4' if path_ == 'rotation' else 'VEC3')
                samplers.append({'input': tcache[key], 'output': o, 'interpolation': 'LINEAR'})
                chans.append({'sampler': len(samplers) - 1, 'target': {'node': idx[node], 'path': path_}})
            A = {'name': an['name'], 'samplers': samplers, 'channels': chans}
            if an.get('extras'): A['extras'] = an['extras']
            anims.append(A)
    mats = []
    for m in used:
        M = materials[m]; col = srgb_lin(M['color']) + [1.0]
        mat = {'name': 'toon_' + m, 'pbrMetallicRoughness': {'baseColorFactor': col, 'metallicFactor': 0.0, 'roughnessFactor': 1.0},
               'extras': {'ramiris_toon': {'shader': 'toon_band', 'color': M['color'], 'shade': M.get('shade'), 'rim': M.get('rim', 0.0)}}}
        if M.get('emit'):
            mat['emissiveFactor'] = srgb_lin(M['emit'])
        mats.append(mat)
    gl = {'asset': {'version': '2.0', 'generator': 'Ramiris art thread glb_kit.py (DRAFT)'}, 'scene': 0,
          'scenes': [{'name': root.name, 'nodes': [0], **({'extras': scene_extras} if scene_extras else {})}],
          'nodes': nodes, 'meshes': meshes, 'materials': mats, 'accessors': accs, 'bufferViews': bviews,
          'buffers': [{'byteLength': len(blob)}]}
    if anims: gl['animations'] = anims
    js = json.dumps(gl, separators=(',', ':')).encode()
    while len(js) % 4: js += b' '
    out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(blob)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(blob), 0x004E4942) + bytes(blob)
    open(path, 'wb').write(out)
    tris = sum(len(p.F) for p in iter_parts(root))
    return {'tris': int(tris), 'bytes': len(out), 'materials': ['toon_' + m for m in used]}

def iter_parts(n, off=np.zeros(3)):
    for p in n.parts: yield p
    for c in n.children: yield from iter_parts(c)

def world_tris(n, off=np.zeros(3), mats=None):
    """for the preview renderer: list of (tri 3x3 world, mat)"""
    o = off + n.t; out = []
    for p in n.parts:
        for m, (pos, nrm) in flat([p]).items():
            T = pos.reshape(-1, 3, 3) + o
            out += [(t, m) for t in T]
    for c in n.children: out += world_tris(c, o)
    return out

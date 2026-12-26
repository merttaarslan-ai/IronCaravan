"""Low-poly model kit for Iron Caravan 2. Everything is real geometry with flat colour keys,
so it can be exported to Unity. One colour key = one cell of a palette texture later."""
import bpy, bmesh, math, random, colorsys
from mathutils import Vector, Matrix, Euler, noise

K = '//Kaynak/' # downloaded packs, not in the repository
TRAIN = K + 'train-kit/Models/GLB format/'
TOWN = K + 'fantasy-town-kit/Models/GLB format/'
NATURE = K + 'nature-kit/Models/GLTF format/'


class Kit:
    """Collects faces with a colour key each."""
    def __init__(self):
        self.v, self.f, self.k, self.m = [], [], [], Matrix()

    def at(self, loc=(0, 0, 0), rot=(0, 0, 0)):
        self.m = Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
        return self

    def add(self, key, verts, faces):
        n = len(self.v)
        self.v += [self.m @ Vector(p) for p in verts]
        self.f += [[i + n for i in f] for f in faces]
        self.k += [key] * len(faces)
        return self

    def _bm(self, key, bm):
        bm.verts.index_update()
        self.add(key, [v.co.copy() for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces])
        bm.free()
        return self

    def box(self, key, foot, size, bevel=0.05, taper=1.0):
        """Standing on foot. The bevel catches light, which is what a plain cube lacks."""
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts:
            t = taper if v.co.z > 0 else 1
            v.co = Vector((v.co.x * size[0] * t, v.co.y * size[1] * t, (v.co.z + .5) * size[2]))
        b = min(bevel, min(size) * .3)
        if b > 0:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=1, affect='EDGES')
        for v in bm.verts: v.co += Vector(foot)
        return self._bm(key, bm)

    def cone(self, key, foot, r1, r2, h, n=10, axis='z'):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r1, radius2=max(r2, .001), depth=h)
        turn = {'z': Matrix(), 'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'y': Matrix.Rotation(-math.pi / 2, 4, 'X')}[axis]
        for v in bm.verts: v.co = turn @ (v.co + Vector((0, 0, h / 2))) + Vector(foot)
        return self._bm(key, bm)

    def blob(self, key, c, size, dent=.15, seed=0, sub=2):
        r = random.Random(seed)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
        for v in bm.verts:
            v.co *= 1 - dent * r.random()
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(c)
        return self._bm(key, bm)

    def beam(self, key, a, b, t):
        a, b = Vector(a), Vector(b)
        keep = self.m.copy()
        self.m = keep @ Matrix.Translation(a) @ (b - a).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        self.box(key, (0, 0, 0), (t, t, (b - a).length), .02)
        self.m = keep
        return self

    def roof(self, key, gable, foot, size, over=.35, thick=.16):
        """Ridge along x, sagging a little in the middle, with three rows of shingles."""
        lx, ly, h = size[0] / 2, size[1] / 2, size[2]
        x, y, z = foot
        self.add(gable, [(x + s * lx, y + a, z + b) for s in (-1, 1) for a, b in ((-ly, 0), (ly, 0), (0, h))],
                 [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)])
        for s in (-1, 1):
            rows = 3
            for i in range(rows):
                a, b = i / rows, (i + 1) / rows
                t0 = thick * 1.5
                oy = ly + over
                dz = h * over / ly
                def p(t): return y + s * oy * (1 - t), z - dz + (h + dz) * t
                (y0, z0), (y1, z1) = p(a), p(b)
                L = lx + over
                lift = t0 - i * .0
                v = [(x - L, y0, z0), (x + L, y0, z0), (x + L, y1, z1), (x - L, y1, z1)]
                v += [(q[0], q[1], q[2] + (lift if j < 2 else thick * .6)) for j, q in enumerate(v)]
                f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
                self.add(key, v, f if s < 0 else [tuple(reversed(q)) for q in f])
        return self.box(key, (x, y, z + h + thick * .3), (lx * 2 + over * 2 + .1, .34, .2), .05)

    def merge(self, other, loc=(0, 0, 0), rz=0, scale=1):
        m = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Scale(scale, 4)
        n = len(self.v)
        self.v += [m @ v for v in other.v]
        self.f += [[i + n for i in f] for f in other.f]
        self.k += other.k
        return self

    def mesh(self, name, fix=True):
        me = bpy.data.meshes.new(name)
        me.from_pydata(self.v, [], self.f)
        keys = sorted(set(self.k))
        me['keys'] = keys
        idx = {k: i for i, k in enumerate(keys)}
        for k in keys: me.materials.append(material(k))
        me.polygons.foreach_set('material_index', [idx[k] for k in self.k])
        if not fix:  # ready models already face the right way, loose faces would be flipped at random
            me.update(); return me
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        me.update()
        return me


# ---------- Colours ----------

STYLE = None


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)


def material(key):
    name = 'ic_' + key
    if name in bpy.data.materials: return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    s = STYLE
    m.use_nodes = True
    t, L = m.node_tree.nodes, m.node_tree.links
    t.clear()
    out = t.new('ShaderNodeOutputMaterial')
    col = srgb(s['pal'][key])
    m.diffuse_color = col
    glow = s.get('glow', {}).get(key, 0)
    if glow:
        sh = t.new('ShaderNodeEmission'); sh.inputs[0].default_value = col; sh.inputs[1].default_value = glow
    elif s['toon']:
        d = t.new('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (1, 1, 1, 1)
        r = t.new('ShaderNodeShaderToRGB'); ramp = t.new('ShaderNodeValToRGB')
        ramp.color_ramp.interpolation = 'CONSTANT'
        dark = srgb(s['shade'])
        ramp.color_ramp.elements[0].color = tuple(a * b for a, b in zip(col, dark))
        ramp.color_ramp.elements[1].color = col
        ramp.color_ramp.elements[1].position = .34
        sh = t.new('ShaderNodeEmission')
        L.new(d.outputs[0], r.inputs[0]); L.new(r.outputs[0], ramp.inputs[0]); L.new(ramp.outputs[0], sh.inputs[0])
    else:
        sh = t.new('ShaderNodeBsdfPrincipled')
        sh.inputs['Roughness'].default_value = .35 if key in ('brass', 'steel', 'iron', 'black', 'water', 'shallow') else .9
        sh.inputs['Specular IOR Level'].default_value = .5 if key in ('brass', 'steel', 'water', 'shallow') else .15
        sh.inputs['Metallic'].default_value = .6 if key == 'brass' else 0
        sh.inputs['Base Color'].default_value = col
        if key in s['gradient']:  # darker foot, lighter crown: one column of a gradient texture
            tc, sep, mix = t.new('ShaderNodeTexCoord'), t.new('ShaderNodeSeparateXYZ'), t.new('ShaderNodeValToRGB')
            lo, hi = s['gradient'][key]
            mix.color_ramp.elements[0].color, mix.color_ramp.elements[1].color = srgb(lo), srgb(hi)
            mix.color_ramp.elements[0].position, mix.color_ramp.elements[1].position = .15, .95
            L.new(tc.outputs['Generated'], sep.inputs[0]); L.new(sep.outputs[2], mix.inputs[0]); L.new(mix.outputs[0], sh.inputs['Base Color'])
    last = sh.outputs[0]
    if s['fog']:
        fc, near, far, most = s['fog']
        cam, rng = t.new('ShaderNodeCameraData'), t.new('ShaderNodeMapRange')
        rng.inputs['From Min'].default_value, rng.inputs['From Max'].default_value, rng.inputs['To Max'].default_value = near, far, most
        f, mx = t.new('ShaderNodeEmission'), t.new('ShaderNodeMixShader')
        f.inputs[0].default_value = srgb(fc)
        L.new(cam.outputs['View Z Depth'], rng.inputs[0]); L.new(rng.outputs[0], mx.inputs[0])
        L.new(last, mx.inputs[1]); L.new(f.outputs[0], mx.inputs[2]); last = mx.outputs[0]
    L.new(last, out.inputs[0])
    return m


# ---------- Ready-made models ----------

NAMED = {'leafsGreen': 'leaf', 'leafsDark': 'leaf2', 'leafsFall': 'leaf3', 'grass': 'leaf', 'woodBark': 'trunk', 'woodBarkDark': 'trunk',
         'woodBirch': 'trunk', 'wood': 'wood', 'woodDark': 'wood2', 'woodInner': 'plank', 'stone': 'rock', 'stoneDark': 'rock2', 'dirt': 'rock',
         'dirtDark': 'rock2', 'colorYellow': 'wheat', 'colorRed': 'red', 'colorPurple': 'flower', 'water': 'water', 'Water': 'water', '_defaultMat': 'plank'}


def classify(c):
    h, s, v = colorsys.rgb_to_hsv(*c)
    h *= 360
    if v < .34: return 'black'
    if s < .33 and 190 < h < 290: return 'iron' if v < .62 else 'stone2' if v < .8 else 'cream'
    if s < .15: return 'cream' if v > .8 else 'iron'
    if h < 10 or h > 335: return 'red'
    if h < 32: return 'wood' if v > .6 else 'wood2'
    if h < 62: return 'brass'
    if h < 185: return 'leaf2' if v < .72 else 'roofk'
    return 'blue'


def ready(path, name=None, over=None):
    """Imports one CC0 model as a single mesh that uses our colour keys."""
    cached = bpy.data.meshes.get('ready_' + (name or path.split('/')[-1]))
    if cached: return cached
    old = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path + '.glb')
    new = [o for o in bpy.data.objects if o not in old]
    bpy.context.view_layer.update()
    kit, pix = Kit(), {}
    for o in new:
        if o.type != 'MESH': continue
        me, uv = o.data, o.data.uv_layers.active
        for p in me.polygons:
            mat = me.materials[p.material_index] if me.materials else None
            base = mat.name.split('.')[0] if mat else ''
            if base in NAMED: key = NAMED[base]
            else:
                img = next((n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE'), None)
                if img.name not in pix: pix[img.name] = (img.size[0], img.size[1], img.pixels[:])
                w, h, px = pix[img.name]
                c = sum((uv.data[i].uv for i in p.loop_indices), Vector((0, 0))) / len(p.loop_indices)
                j = (min(h - 1, int((math.floor(c.y % 1 * 4) + .5) / 4 * h)) * w + min(w - 1, int((c.x % 1) * w))) * 4
                key = classify(px[j:j + 3])
            key = (over or {}).get(key, key)
            kit.add(key, [o.matrix_world @ me.vertices[i].co for i in p.vertices], [list(range(len(p.vertices)))])
    for o in new: bpy.data.objects.remove(o)
    return kit.mesh('ready_' + (name or path.split('/')[-1]), False)


# ---------- Our models. Trains head towards +x ----------

WHEELS = True  # off: the game turns the wheels and has them as models of their own


def wheel(k, key, x, y, r, w=.16):
    if not WHEELS: return
    k.cone(key, (x, y - w / 2, r), r, r, w, 14, 'y')
    k.cone('steel', (x, y - w / 2 - .03, r), r * .28, r * .28, w + .06, 8, 'y')


def coupling(k, half):
    for s in (-1, 1): k.box('iron', (s * (half + .12), 0, .72), (.34, .18, .16), .03)


def loco():
    k = Kit()
    k.box('black', (0, 0, .86), (4.7, 1.5, .26))
    for y in (-.72, .72):
        for x in (-1.25, .05): wheel(k, 'red', x, y, .62)
        for x in (1.15, 1.85): wheel(k, 'red', x, y, .36)
        s = 1 if y > 0 else -1
        if WHEELS: k.box('steel', (-.35, y + s * .14, .52), (2.5, .07, .13), .02)
        k.box('black', (1.4, y + s * .1, .5), (.85, .34, .46))
        k.box('red', (.75, y + s * .14, 1.14), (2.9, .42, .1))
        k.beam('brass', (-.6, y + s * .12, 2.15), (1.95, y + s * .12, 2.15), .07)
    k.cone('black', (-.7, 0, 1.95), .82, .82, 2.45, 16, 'x')
    for x in (-.35, .45, 1.2): k.cone('brass', (x, 0, 1.95), .86, .86, .1, 16, 'x')
    k.cone('iron', (1.7, 0, 1.95), .9, .9, .5, 16, 'x')
    k.cone('red', (2.2, 0, 1.95), .66, .56, .12, 14, 'x').cone('brass', (2.3, 0, 1.95), .16, .1, .12, 8, 'x')
    k.cone('black', (1.78, 0, 2.65), .25, .25, .65, 12).cone('black', (1.78, 0, 3.3), .28, .55, .45, 12).cone('brass', (1.78, 0, 3.72), .58, .58, .1, 12)
    k.cone('brass', (.85, 0, 2.6), .42, .38, .35, 12).blob('brass', (.85, 0, 2.95), (.38, .38, .26), 0)
    k.cone('red', (.05, 0, 2.62), .34, .3, .32, 12).blob('red', (.05, 0, 2.94), (.3, .3, .2), 0)
    k.box('brass', (2.2, 0, 2.72), (.34, .46, .5), .06).cone('glow', (2.37, 0, 2.98), .18, .18, .06, 10, 'x')
    k.box('red', (-1.5, 0, 1.1), (1.75, 2.0, 1.15), .07)
    k.box('brass', (-1.5, 0, 2.2), (1.8, 2.06, .09), .02)
    for x in (-2.28, -.72):
        for y in (-.92, .92): k.box('red', (x, y, 2.25), (.16, .16, .95), .03)
    k.box('glow', (-.74, 0, 2.3), (.06, 1.5, .6), 0)
    k.box('black', (-1.5, 0, 3.18), (2.2, 2.5, .16), .06).box('black', (-1.5, 0, 3.32), (2.0, 1.7, .16), .06)
    for i in range(-3, 4): k.beam('red', (2.3, i * .22, .85), (2.95 - abs(i) * .12, i * .3, .16), .12)
    k.box('red', (2.32, 0, .82), (.16, 1.7, .24))
    coupling(k, 2.35)
    return k.mesh('M_loco')


def wagon(kind):
    k = Kit()
    k.box('iron', (0, 0, .78), (4.5, 1.5, .2))
    for x in (-1.45, 1.45):
        k.box('black', (x, 0, .4), (1.3, 1.1, .3))
        for y in (-.72, .72):
            for d in (-.42, .42): wheel(k, 'iron', x + d, y, .34, .12)
    coupling(k, 2.25)
    if kind == 'passenger':
        k.box('red', (0, 0, .98), (4.4, 2.05, .95), .06).box('brass', (0, 0, 1.9), (4.44, 2.1, .08), .02)
        k.box('cream', (0, 0, 1.96), (4.3, 1.98, .95), .05)
        for s in (-1, 1):
            for i in range(5): k.box('glow', (-1.64 + i * .82, s * 1.0, 2.1), (.52, .06, .62), 0)
        k.box('black', (0, 0, 2.9), (4.8, 2.35, .16), .07).box('black', (0, 0, 3.04), (4.3, 1.3, .3), .1)
        k.cone('brass', (1.3, 0, 3.3), .12, .16, .22, 8)
    elif kind == 'armored':
        k.box('iron', (0, 0, .98), (4.4, 2.05, 1.55), .1).box('black', (0, 0, 2.5), (4.2, 1.8, .16), .05)
        k.box('red', (0, 0, 1.16), (4.46, 2.12, .2), .02)
        for s in (-1, 1):
            for i in range(4):
                x = -1.68 + i * 1.12
                k.box('black', (x, s * 1.03, 1.98), (.6, .06, .16), 0).box('steel', (x + .56, s * 1.03, 1.4), (.12, .1, 1.08), .02)
        k.cone('iron', (0, 0, 2.64), .85, .72, .5, 10).cone('red', (0, 0, 3.14), .42, .36, .14, 8)
        for y in (-.18, .18): k.cone('black', (.5, y, 2.92), .09, .09, 1.1, 6, 'x')
    else:
        k.box('wood2', (0, 0, .98), (4.4, 2.05, .12), .03)
        for s in (-1, 1):
            for j in range(3): k.box('wood', (0, s * 1.0, 1.1 + j * .33), (4.4, .12, .3), .03)
            for x in (-2.1, -.7, .7, 2.1): k.box('iron', (x, s * 1.08, 1.0), (.14, .1, 1.12), .02)
            for j in range(3): k.box('wood', (s * 2.16, 0, 1.1 + j * .33), (.12, 1.95, .3), .03)
        r = random.Random(4)
        if kind == 'coal':
            k.box('black', (0, 0, 1.1), (4.1, 1.85, .6))
            for i in range(26):
                k.blob('black', (r.uniform(-1.8, 1.8), r.uniform(-.7, .7), 1.75 + r.random() * .25), (.36, .33, .28), .3, i, 1)
        elif kind == 'cargo':
            for i in range(8):
                x, y = -1.5 + (i % 4), (-.46 if i < 4 else .46)
                crate(k, x, y, 1.1, .86)
            crate(k, -.95, .1, 1.97, .8); crate(k, .5, -.1, 1.97, .8)
    return k.mesh('M_wagon_' + kind)


def crate(k, x, y, z, s):
    k.box('plank', (x, y, z), (s, s, s), 0)
    for a in (-1, 1):
        for b in (-1, 1): k.box('wood', (x + a * s * .46, y + b * s * .46, z), (s * .14, s * .14, s * 1.01), 0)
        k.box('wood', (x, y + a * s * .48, z + s * .86), (s, s * .1, s * .14), 0)
        k.box('wood', (x + a * s * .48, y, z + s * .86), (s * .1, s, s * .14), 0)


def track(ballast=True):
    """One metre of track: ballast, one and a bit sleepers, two rails."""
    k = Kit()
    if ballast: k.box('ballast', (0, 0, -.2), (1.02, 2.9, .3), 0, .86)
    k.box('wood2', (0, 0, .06), (.34, 2.2, .14), .03)
    for y in (-.72, .72): k.box('steel', (0, y, .18), (1.02, .12, .14), 0)
    return k.mesh('M_track' if ballast else 'M_track_bridge')


def bridge(length, depth):
    k = Kit()
    for y in (-1.5, 1.5):
        k.box('wood2', (0, y, -.55), (length, .4, .5))
        k.box('wood', (0, y, .95), (length, .16, .16), .02)
        n = int(length / 1.5)
        for i in range(n + 1): k.box('wood', (-length / 2 + i * length / n, y, -.1), (.16, .16, 1.15), .02)
    for i in range(int(length / .6)): k.box('wood', (-length / 2 + .3 + i * .6, 0, -.1), (.48, 3.3, .12), .02)
    for x in (-length * .27, length * .27):
        k.box('rock', (x, 0, -depth - .4), (1.9, 3.9, 1.5), .15, .85)
        for y in (-1.35, 1.35):
            k.beam('wood2', (x, y * 1.15, -depth + .9), (x, y, -.5), .36)
            for s in (-1, 1): k.beam('wood2', (x, y, -depth + 1.1), (x + s * 1.9, y, -.5), .24)
        k.beam('wood2', (x, -1.5, -depth + 1.2), (x, 1.5, -.7), .22)
    for s in (-1, 1): k.box('rock', (s * (length / 2 + .3), 0, -depth - .2), (1.5, 4.3, depth + .1), .12)
    return k.mesh('M_bridge')


def house(seed=0, shop=False):
    r = random.Random(seed)
    k = Kit()
    L, W, H = 5.2 + r.random() * 1.6, 4.0, 2.7 + r.random() * .5
    k.box('rock', (0, 0, -.4), (L + .3, W + .3, .8), .08)
    k.box('wall', (0, 0, .3), (L, W, H), .04)
    for x in (-L / 2, L / 2):
        for y in (-W / 2, W / 2): k.box('wood2', (x, y, .3), (.26, .26, H), .03)
    for y in (-W / 2, W / 2): k.box('wood2', (0, y, H * .98 + .2), (L, .2, .24), .02)
    k.roof('roof' if seed % 2 == 0 else 'roof2', 'wall', (0, 0, H + .3), (L + .1, W + .1, 2.3))
    for s in (-1, 1):
        for x in (-L * .3, L * .3):
            k.box('wood', (x, s * (W / 2 + .03), 1.15), (1.1, .12, 1.2), .03).box('glow', (x, s * (W / 2 + .08), 1.28), (.82, .08, .92), 0)
            k.box('wood', (x, s * (W / 2 + .13), 1.28), (.07, .05, .92), 0).box('wood', (x, s * (W / 2 + .25), 1.02), (1.1, .34, .13), .02)
        k.box('glow', (s * (L / 2 + .04), 0, H + .9), (.08, .6, .7), 0)
    k.box('wood2', (0, -W / 2 - .05, .3), (1.05, .16, 1.95), .03).box('rock', (0, -W / 2 - .5, -.1), (1.4, .9, .34), .05)
    k.box('rock', (L * .28, W * .18, H + 1.2), (.75, .75, 2.1), .06).box('rock2', (L * .28, W * .18, H + 3.3), (.95, .95, .2), .04)
    return k.mesh('M_house_%d' % seed)


def station():
    k = Kit()
    k.box('rock', (0, 0, -.6), (17, 5.2, 1.5), .1).box('plank', (0, 2.0, .9), (17, 1.1, .1), .02)
    k.box('wall', (0, -1.0, .9), (8.2, 2.9, 2.9), .05)
    for x in (-4.1, -1.4, 1.4, 4.1): k.box('wood2', (x, .47, .9), (.24, .16, 2.9), .02)
    k.roof('roof', 'wall', (0, -1.0, 3.8), (8.3, 3.1, 1.9), .5)
    k.box('roof2', (0, 1.35, 3.35), (9.4, 2.4, .16), .04)
    for x in (-4.3, -1.5, 1.5, 4.3):
        k.box('wood2', (x, 2.25, .9), (.2, .2, 2.5), .03).beam('wood2', (x, 2.25, 2.6), (x, 1.5, 3.35), .13)
    for x in (-2.8, 2.8): k.box('wood', (x, .48, 1.7), (1.5, .12, 1.35), .03).box('glow', (x, .55, 1.84), (1.2, .08, 1.05), 0)
    k.box('wood2', (0, .5, .95), (1.2, .14, 2.1), .03)
    k.box('wall', (-2.6, -1.0, 4.4), (1.7, 1.7, 2.5), .05).cone('cream', (-2.6, -.12, 6.2), .55, .55, .1, 14, 'y')
    k.cone('roof', (-2.6, -1.0, 6.9), 1.5, 0, 1.6, 4)
    for x in (-7, 7): lamp(k, x, 1.6, .95)
    for i, x in enumerate((5.6, 6.5, 5.9)): crate(k, x, -.2 - (i == 2) * .9, .95, .8)
    k.box('wood', (-6, .6, 1.3), (1.6, .5, .12), .03).box('wood2', (-6, .6, .95), (1.2, .35, .36), .02)
    return k.mesh('M_station')


def lamp(k, x, y, z):
    k.cone('black', (x, y, z), .16, .07, 2.7, 8).box('black', (x, y, z + 2.65), (.38, .38, .08), .02)
    k.box('glow', (x, y, z + 2.73), (.3, .3, .42), .03).cone('black', (x, y, z + 3.15), .34, .02, .26, 4)


def mill_tower():
    k = Kit()
    k.cone('rock', (0, 0, -.6), 2.7, 2.5, 1.7, 8).cone('wall', (0, 0, 1.1), 2.3, 1.55, 5.6, 8)
    k.cone('wood2', (0, 0, 3.6), 2.05, 2.05, .2, 8).cone('roof', (0, 0, 6.7), 2.05, .1, 2.0, 8)
    for a in (-90, 180, 30):
        k.at(rot=(0, 0, a)).box('glow', (1.98, 0, 2.2), (.12, .6, .8), 0).box('wood2', (1.95, 0, 2.1), (.12, .85, 1.05), .02)
    k.at(rot=(0, 0, -90)).box('wood2', (2.35, 0, .3), (.3, 1.1, 1.9), .03)
    return k.at().mesh('M_mill')


def mill_blades():
    """Turns around y."""
    k = Kit()
    k.cone('wood2', (0, -.3, 0), .34, .34, 2.4, 8, 'y')
    for i in range(4):
        k.at(rot=(0, i * 90 + 18, 0)).box('wood2', (0, -.2, 0), (.18, .16, 4.3), .02).box('cream', (.5, -.2, 1.1), (.85, .06, 3.0), .0)
        for z in (1.1, 1.85, 2.6, 3.35, 4.1): k.box('wood', (.5, -.25, z), (.95, .07, .09), 0)
        k.box('wood', (.93, -.25, 1.1), (.08, .07, 3.05), 0)
    return k.at().mesh('M_blades')


def pine(seed):
    r = random.Random(seed); k = Kit(); h = 1
    k.cone('trunk', (0, 0, -.3), .26, .18, 1.5, 6)
    z, rad = 1.0, 1.5
    for i in range(4):
        k.at((r.uniform(-.06, .06), r.uniform(-.06, .06), 0), (r.uniform(-4, 4), r.uniform(-4, 4), r.random() * 90))
        k.cone('leaf2', (0, 0, z), rad, rad * .28, 1.45, 8); z += 1.0; rad *= .76
    return k.at().mesh('M_pine_%d' % seed)


def tree(seed, key='leaf'):
    r = random.Random(seed); k = Kit()
    k.cone('trunk', (0, 0, -.3), .28, .17, 2.3, 5).beam('trunk', (0, 0, 1.3), (.7, .2, 2.2), .15)
    k.blob(key, (0, 0, 3.2), (1.5, 1.45, 1.35), .2, seed)
    k.blob(key, (.95, .3, 2.6), (.95, .9, .8), .2, seed + 1).blob(key, (-.8, -.4, 2.7), (.9, .95, .8), .2, seed + 2)
    return k.mesh('M_tree_%s_%d' % (key, seed))


def rock(seed):
    r = random.Random(seed); k = Kit()
    k.blob('rock', (0, 0, .35), (1.4, 1.05, .95), .28, seed, 1).blob('rock2', (1.2, .5, .1), (.7, .6, .5), .3, seed + 9, 1)
    return k.mesh('M_rock_%d' % seed)


def tuft(seed):
    r = random.Random(seed); k = Kit()
    for i in range(7):
        a, d, h = r.random() * 6.28, r.random() * .28, .45 + r.random() * .45
        x, y = math.cos(a) * d, math.sin(a) * d
        k.add('tuft', [(x - .07, y, 0), (x + .07, y, 0), (x + math.cos(a) * .2, y + math.sin(a) * .2, h)], [(0, 1, 2)])
    return k.mesh('M_tuft_%d' % seed)


def sheep():
    k = Kit()
    k.blob('wool', (0, 0, .78), (.72, .48, .46), .12, 3).box('black', (.75, 0, .82), (.36, .28, .34), .07)
    k.blob('wool', (.58, 0, 1.12), (.26, .24, .16), .1, 4, 1)
    for x in (-.35, .35):
        for y in (-.22, .22): k.box('black', (x, y, 0), (.12, .12, .45), 0)
    return k.mesh('M_sheep')


def fence():
    k = Kit()
    for x in (-1, 1): k.box('wood', (x, 0, -.2), (.16, .16, 1.15), .03)
    for z in (.35, .7): k.box('wood', (0, 0, z), (2.0, .08, .13), .02)
    return k.mesh('M_fence')


def wheat():
    k = Kit(); r = random.Random(2)
    for i in range(16):
        x, y, h = r.uniform(-.5, .5), r.uniform(-.5, .5), .7 + r.random() * .3
        k.box('wheat', (x, y, 0), (.07, .07, h), 0).box('brass', (x, y, h), (.13, .13, .26), 0)
    return k.mesh('M_wheat')


def puff(seed): return Kit().blob('smoke', (0, 0, 0), (1, 1, .9), .14, seed).mesh('M_puff_%d' % seed)


# ---------- Ready-made sets, turned to head towards +x and brought to our scale ----------

def ready_house(seed):
    """Two tiles long, one deep, from the CC0 town kit."""
    name = 'K_house_%d' % seed
    if name in bpy.data.meshes: return bpy.data.meshes[name]
    k = Kit(); wood = '-wood' if seed % 2 else ''
    key = 'roof' if seed % 2 == 0 else 'roof2'
    def put(model, loc, rot):
        me = ready(TOWN + model, over={'roofk': key, 'leaf2': key, 'leaf': key})
        k.at(loc, (0, 0, rot))
        keys = me['keys']
        for p in me.polygons: k.add(keys[p.material_index], [me.vertices[i].co for i in p.vertices], [list(range(len(p.vertices)))])
    for i, x in enumerate((-.5, .5)):
        put('wall%s%s' % (wood, '-door' if i else '-window-shutters'), (x, 0, 0), -90)
        put('wall%s-window-shutters' % wood, (x, 0, 0), 90)
        put('roof-gable', (x, 0, 1), 0)
    put('wall%s-window-small' % wood, (.5, 0, 0), 0); put('wall%s-window-small' % wood, (-.5, 0, 0), 180)
    put('chimney', (.5, .1, 1.1), 0)
    me = k.at().mesh(name, False)
    return me

"""The pictures of the workshop: every wagon on its three levels, from the models of the game.
blender -b --factory-startup -P resim_vagon.py -- <out folder>"""
import sys, os, math, types
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy, bmesh
import ic_kit as I
from mathutils import Vector
out = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
mesh = I.Kit.mesh
lib = types.ModuleType('lib'); lib.__file__ = os.path.join(HERE, 'ic_models.py')
exec(compile(open(lib.__file__, encoding='utf-8').read().split('# ---------- To Unity ----------')[0], 'ic_models', 'exec'), lib.__dict__)
I.WHEELS = True
I.STYLE = dict(toon=True, shade='a9a0c8', pal=lib.PAL, gradient={}, glow=dict(glow=1), fog=None)
S = bpy.context.scene
ink = bpy.data.materials.new('ink'); ink.use_nodes = True; n = ink.node_tree; n.nodes.clear()
e, o = n.nodes.new('ShaderNodeEmission'), n.nodes.new('ShaderNodeOutputMaterial'); e.inputs[0].default_value = I.srgb('2d2438'); n.links.new(e.outputs[0], o.inputs[0]); ink.use_backface_culling = True

def put(k, line=.045):
    ob = bpy.data.objects.new('m', mesh(k, 'm')); S.collection.objects.link(ob)
    hull = ob.copy(); hull.data = ob.data.copy(); S.collection.objects.link(hull); hull.visible_shadow = False
    for i in range(len(hull.data.materials)): hull.data.materials[i] = ink
    bm = bmesh.new(); bm.from_mesh(hull.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0005); bm.normal_update()
    for v in bm.verts: v.co += v.normal * line
    bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(hull.data); bm.free()
    return [ob, hull]

def crates(k, places, colour):
    c = lib.Kit()
    for x, y, z in places: I.crate(c, x, y, z, .84)
    c.k = [colour if q == 'plank' else q for q in c.k]
    return k.merge(c)

front, rear = [(x, y) for x in (-.46, .46) for y in (.49, 1.47)], [(x, y) for x in (-.46, .46) for y in (-1.47, -.49)]
def cargo(level):
    k = lib.Wagon_Cargo()
    low, high = 1.31, 2.16
    if level == 1: return crates(k, [(x, y, low) for x, y in front] + [(.46, -.49, low)], 'plank')
    k.merge(lib.Up_Cargo2())
    if level == 3: k.merge(lib.Up_Cargo3())
    for z in (low, high)[:level - 1]: crates(crates(k, [(x, y, z) for x, y in front], 'plank'), [(x, y, z) for x, y in rear], 'teal')
    return k
def with_parts(body, *parts):
    k = body()
    for p in parts: k.merge(p())
    return k
def armored(level):
    return with_parts(lib.Wagon_Armored, *[(), (lib.Up_Armored2,), (lib.Up_Armored2, lib.Up_Armored3)][level - 1])
WAGONS = dict(Cargo=cargo, Armored=armored,
    Passenger=lambda l: with_parts(lib.Wagon_Passenger, *[(), (lib.Up_Passenger2, lib.Up_Luggage), (lib.Up_Passenger2, lib.Up_Passenger3)][l - 1]),
    Locomotive=lambda l: with_parts(lib.Locomotive, *[(), (lib.Up_Loco2,), (lib.Up_Loco2, lib.Up_Loco3, lib.Up_Clock)][l - 1]))

sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 4; sun.angle = .02; so = bpy.data.objects.new('s', sun); S.collection.objects.link(so)
so.rotation_euler = Vector((.8, -.25, -1)).to_track_quat('-Z', 'Y').to_euler()
w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True
(w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground')).inputs[1].default_value = .1
cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.clip_end = 300; cam.ortho_scale = 6.3; co = bpy.data.objects.new('c', cam); S.collection.objects.link(co); S.camera = co
p = math.radians(35); f = Vector((math.cos(p) * .7071, math.cos(p) * .7071, -math.sin(p))); co.location = Vector((0, 0, 2.45)) - f * 90; co.rotation_euler = f.to_track_quat('-Z', 'Y').to_euler()
S.render.engine = 'BLENDER_EEVEE'; S.render.resolution_x, S.render.resolution_y = 384, 384; S.view_settings.view_transform = 'Standard'
S.render.film_transparent = True; S.render.image_settings.color_mode = 'RGBA'
for kind, make in WAGONS.items():
    for level in (1, 2, 3):
        obs = put(make(level))
        S.render.filepath = os.path.join(out, f'Wagon_{kind}_{level}.png'); bpy.ops.render.render(write_still=True)
        for ob in obs: bpy.data.objects.remove(ob)
print('ALL DONE')

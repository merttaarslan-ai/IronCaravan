"""All models of Iron Caravan 2. Writes Assets/_Project/Art/Models/*.fbx and Blender/IronCaravan_Models.blend.
blender -b --factory-startup -P ic_models.py -- [sheet.png]

Written the way Unity sees it: x is Unity X, y is Unity Z (forward), z is up. Colours go into the vertices.
The UV tells the shader what a face is: u = 0 plain, 1 glowing, 2 takes the tint of its material."""
import sys, os, math, random
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy
import ic_kit as I
from mathutils import Matrix

OUT = os.path.join(HERE, '..', 'Assets', '_Project', 'Art', 'Models')
PAL = dict(black='2d2a3a', iron='4c4a60', steel='8d949c', red='d93a2f', brass='ffcb45', cream='fff1d6', wood='b8693c', wood2='7a4030', plank='eeb066',
           wall='fff1d6', plaster='f7d9a6', brick='c9553a', rock='a99ab0', rock2='84789a', trunk='7a4030', glow='fff2a0', wool='ffffff', smoke='ffffff',
           skin='f2b48a', hide='8a4f35', salt='ffffff', dirt='dd9c4c', soil='a8663c', wheat='ffdf6b', wheat2='f2b632', glass='6fc3cf', teal='2f7f8c', roof2='2f7f8c',
           leaf2='2f8a72', leaf='e0702f', tuft='dd9c4c', ore='b5483a', ballast='e3a756', tint='ffffff', tint2='d6d0de', roof='ffffff', wheel='d93a2f',
           hot='ff7a2e', gold='ffb13d', coat='2f7f8c', flare='ff3b2f', go='7be08a', redsmoke='ff9a86', blue='325b92')
GLOWING = ('glow', 'flare', 'go', 'hot')
TINTED = ('tint', 'tint2', 'roof')
I.STYLE = dict(toon=False, pal=PAL, gradient={}, fog=None)
Kit = I.Kit
Kit.mesh = lambda self, name, fix=True: self  # the functions of ic_kit now hand back their kit
RAIL = .2  # top of the rail in the game
I.WHEELS = False
MODELS = {}


def model(group, outline=True):
    def keep(f):
        MODELS.setdefault(group, []).append((f.__name__, f))
        return f
    return keep


def forward(k, up=0.0): return Kit().merge(k, (0, 0, up), 90)  # ic_kit trains head towards +x, the game towards +y
def recolour(k, **keys):
    k.k = [keys.get(c, c) for c in k.k]
    return k


# ---------- Trains and people ----------

@model('Trains')
def Locomotive(): return forward(I.loco(), RAIL)
@model('Trains')
def Wagon_Cargo(): return forward(I.wagon('empty'), RAIL)
@model('Trains')
def Wagon_Armored(): return forward(I.wagon('armored'), RAIL)
@model('Trains')
def Wagon_Passenger(): return forward(I.wagon('passenger'), RAIL)
@model('Trains')
def Wagon_Plain(): return forward(Kit().box('iron', (0, 0, .78), (4.5, 1.5, .2)), RAIL)


def axle(key, r, w, spokes):
    """Two wheels on one axle, around the origin. Spokes on both faces: without them nobody sees it turn.
    The right wheel is a quarter ahead of the left one, as on every steam engine."""
    k = Kit().cone('black', (-.72, 0, 0), .07, .07, 1.44, 6, 'x')
    for s in (-1, 1):
        x = s * .72
        k.cone(key, (x - w / 2, 0, 0), r, r, w, 16, 'x').cone('black', (x - w / 2 - .012, 0, 0), r * .8, r * .8, w + .024, 16, 'x')
        for i in range(spokes):
            a = math.pi * 2 * i / spokes + (math.pi / 2 if s > 0 else 0); c, n = math.cos(a) * r * .84, math.sin(a) * r * .84
            for side in (-1, 1): k.beam(key, (x + side * (w / 2 + .02), 0, 0), (x + side * (w / 2 + .02), c, n), r * .17)
        k.cone('steel', (x - w / 2 - .06, 0, 0), r * .26, r * .26, w + .12, 8, 'x')
    return k


@model('Trains')
def Axle_Drive(): return axle('red', .62, .16, 6)
@model('Trains')
def Axle_Front(): return axle('red', .36, .16, 5)
@model('Trains')
def Axle_Wagon(): return axle('steel', .34, .12, 5)


@model('Trains')
def Side_Rod():
    """Joins the two driving wheels. The origin is the middle between its pins."""
    k = Kit().box('steel', (0, 0, -.065), (.08, 1.5, .13), .02)
    for y in (-.65, .65): k.cone('brass', (-.07, y, 0), .13, .13, .14, 10, 'x')
    return k


# What a wagon gets on level 2 and 3. Written like ic_kit, head towards +x.

@model('Upgrades')
def Up_Cargo2():
    """The divider."""
    return forward(Kit().box('wood2', (0, 0, 1.1), (.13, 1.86, 1.25), .02).box('brass', (0, 0, 2.33), (.22, 2.2, .12), .03), RAIL)
@model('Upgrades')
def Up_Cargo3():
    """Higher sides with brass corners."""
    k = Kit()
    for j in range(2):
        for s in (-1, 1): k.box('wood', (0, s * 1.0, 2.09 + j * .33), (4.4, .12, .3), .03).box('wood', (s * 2.16, 0, 2.09 + j * .33), (.12, 1.95, .3), .03)
    for x in (-2.1, 2.1):
        for s in (-1, 1): k.box('brass', (x, s * 1.05, 1.0), (.22, .2, 1.95), .04)
    return forward(k.box('brass', (0, 0, 2.4), (.22, 2.2, .45), .03), RAIL)
@model('Upgrades')
def Up_Passenger2():
    """The rail on the roof."""
    k = Kit()
    for x in (-1.2, 0, 1.2): k.box('brass', (x, 0, 3.3), (.08, 1.9, .1), 0)
    for s in (-1, 1):
        k.beam('brass', (-1.9, s * .95, 3.55), (1.9, s * .95, 3.55), .09)
        for x in (-1.9, 0, 1.9): k.beam('brass', (x, s * .95, 3.1), (x, s * .95, 3.6), .09)
    return forward(k, RAIL)
@model('Upgrades')
def Up_Luggage(): return forward(Kit().box('wood', (-1.2, .2, 3.36), (1.0, 1.1, .55), .06).box('teal', (.1, -.2, 3.36), (.9, .9, .7), .06).box('wood2', (1.2, .15, 3.36), (.8, 1.2, .45), .06), RAIL)
@model('Upgrades')
def Up_Passenger3():
    """A glass parlour roof and awnings."""
    k = Kit().box('cream', (0, 0, 3.3), (3.5, 1.15, .2), .03).box('glow', (0, 0, 3.48), (3.3, 1.2, .42), .02).box('teal', (0, 0, 3.9), (3.7, 1.5, .16), .06).box('brass', (0, 0, 4.05), (3.3, .3, .1), .03)
    for x in (-1.1, 0, 1.1): k.box('brass', (x, 0, 3.48), (.1, 1.26, .42), 0)
    for s in (-1, 1):
        for i in range(5): k.box('teal', (-1.64 + i * .82, s * 1.12, 2.62), (.66, .3, .1), .02)
    return forward(k, RAIL)
@model('Upgrades')
def Up_Armored2():
    """Plates over the wheels and the couplings."""
    k = Kit()
    for s in (-1, 1):
        for i in range(3): k.box('steel', (-1.45 + i * 1.45, s * 1.16, .62), (1.3, .14, 1.0), .05).box('brass', (-1.45 + i * 1.45, s * 1.25, 1.42), (1.1, .06, .1), 0)
        k.box('steel', (s * 2.28, 0, .8), (.16, 1.9, 1.5), .05)
    return forward(k, RAIL)
@model('Upgrades')
def Up_Armored3(): return forward(Kit().box('iron', (-1.35, 0, 2.6), (1.35, 1.6, .75), .06).box('brass', (-1.35, 0, 3.33), (1.45, 1.7, .1), .03), RAIL)
@model('Upgrades')
def Up_Loco2():
    """Big brass cylinders and steam pipes."""
    k = Kit().cone('brass', (-.35, 0, 1.95), .9, .9, .35, 16, 'x').cone('brass', (1.0, 0, 1.95), .9, .9, .3, 16, 'x')
    for s in (-1, 1): k.cone('brass', (1.25, s * 1.02, .62), .3, .3, 1.0, 10, 'x').beam('brass', (1.5, s * .95, 1.0), (1.72, s * .6, 2.6), .14)
    return forward(k, RAIL)
@model('Upgrades')
def Up_Loco3():
    """The glass of the Time Compass, and a clock on both sides of the cab: the turret may cover the one on the roof."""
    k = Kit().cone('glass', (.45, 0, 2.7), .3, .3, .7, 10).cone('brass', (.45, 0, 3.4), .34, .2, .16, 10)
    for s in (-1, 1):
        y = s * 1.0 if s > 0 else -1.1
        k.cone('brass', (-1.5, y, 1.66), .5, .5, .1, 16, 'y').cone('cream', (-1.5, y + (.06 if s > 0 else -.04), 1.66), .4, .4, .08, 16, 'y')
        z = s * 1.17
        k.beam('black', (-1.5, z, 1.66), (-1.5, z, 1.96), .07).beam('red', (-1.5, z, 1.66), (-1.28, z, 1.6), .07)
    return forward(k, RAIL)
@model('Upgrades')
def Up_Clock(): return forward(Kit().cone('brass', (-1.5, 0, 3.48), .75, .75, .22, 16).cone('cream', (-1.5, 0, 3.7), .62, .62, .06, 16).beam('red', (-1.5, 0, 3.8), (-1.05, -.2, 3.8), .1).beam('black', (-1.5, 0, 3.8), (-1.6, .4, 3.8), .1), RAIL)


@model('Trains')
def Crate():
    k = Kit()
    I.crate(k, 0, 0, 0, .84)
    return recolour(k, plank='tint', wood='wood2')


@model('Trains')
def Puff(): return I.puff(1)


@model('Trains')
def Passenger():
    k = Kit().cone('tint', (0, 0, .32), .36, .22, .85, 8)
    for s in (-1, 1): k.box('tint2', (s * .31, 0, .6), (.14, .18, .5), .03).box('black', (s * .12, .02, 0), (.16, .26, .34), .02)
    k.box('skin', (0, 0, 1.17), (.3, .3, .3), .06).cone('black', (0, 0, 1.46), .3, .28, .06, 8).cone('black', (0, 0, 1.5), .19, .17, .2, 8)
    return k.box('wood2', (.5, .1, .05), (.18, .46, .34), .03)


@model('Trains')
def Bandit():
    k = Kit()
    for x in (-.22, .22):
        for y in (-.72, .72): k.beam('hide', (x, y, 1.05), (x, y + .12, .12), .2).box('black', (x, y + .14, 0), (.22, .26, .16), .02)
    k.box('hide', (0, 0, .9), (.66, 1.95, .72), .12).beam('hide', (0, .8, 1.3), (0, 1.3, 2.1), .42).beam('hide', (0, 1.2, 2.1), (0, 1.85, 1.8), .32)
    k.beam('black', (0, .6, 1.5), (0, 1.1, 2.35), .16).beam('black', (0, -.95, 1.45), (0, -1.3, .6), .18)
    k.box('red', (0, -.05, 1.58), (.74, .84, .1), .02)
    for s in (-1, 1): k.beam('black', (s * .22, 0, 1.75), (s * .44, .15, 1.0), .22).beam('teal', (s * .32, 0, 2.3), (s * .3, .5, 1.95), .18)
    k.box('teal', (0, -.05, 1.66), (.6, .42, .78), .08).box('red', (0, -.03, 2.4), (.48, .48, .2), .05).box('skin', (0, -.03, 2.56), (.32, .32, .28), .05)
    return k.cone('black', (0, -.03, 2.82), .52, .5, .07, 10).cone('black', (0, -.03, 2.87), .27, .2, .28, 8)


@model('Trains')
def Platform():
    k = Kit().box('rock', (0, 0, -.1), (4, 24, .5), .05).box('plank', (-1.4, 0, .4), (1.2, 24, .08), .02)
    for y in (-10.5, -3.5, 3.5, 10.5): I.lamp(k, 1.6, y, .4)
    for y in (-7, 0, 7):
        k.box('wood', (1.45, y, .84), (.6, 1.9, .12), .03).box('wood', (1.75, y, 1.0), (.1, 1.9, .5), .03)
        for s in (-.7, .7): k.box('black', (1.5, y + s, .4), (.45, .1, .46), 0)
    return k


# ---------- Towns. Houses: door at -y, roof takes the colour of the city ----------

def window(k, x, y, z, sideways=False, w=.95, h=1.1):
    """On a wall that faces -y or +y; sideways: on one that faces x."""
    keep, k.m = k.m, k.m @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.pi / 2 if sideways else 0, 4, 'Z')
    k.box('wood2', (0, 0, 0), (w + .24, .16, h + .24), 0).box('glow', (0, 0, .12), (w, .24, h), 0).box('wood2', (0, 0, .12), (.08, .28, h), 0)
    k.box('wood', (0, 0, -.1), (w + .4, .44, .13), 0)
    k.m = keep


def house(w, l, h, rise, wall='wall', floors=1, timber='wood2'):
    k = Kit().box('rock', (0, 0, -.5), (w + .3, l + .3, .85), .06).box(wall, (0, 0, .2), (w, l, h), 0)
    for x in (-1, 1):
        for y in (-1, 1): k.box(timber, (x * w / 2, y * l / 2, .2), (.26, .26, h), 0)
    roof = Kit().roof('roof', wall, (0, 0, 0), (l + .1, w + .1, rise), .45, .18)
    k.merge(roof, (0, 0, h + .2), 90)
    k.box('wood2', (0, -l / 2 - .04, .3), (1.1, .18, 2.0), 0).box('rock', (0, -l / 2 - .6, -.1), (1.7, 1.0, .35), .04)
    k.box('brass', (.36, -l / 2 - .16, 1.2), (.1, .1, .1), 0)
    for f in range(floors):
        z = 1.15 + f * 2.5
        for s in (-1, 1):
            n = 2 if l > 5 else 1
            for i in range(n): window(k, s * w / 2, (i - (n - 1) / 2) * l / n, z, True)
            if f or w > 5.2: window(k, s * (w / 2 - 1.15), -l / 2, z)
            window(k, s * w * .24, l / 2, z)
    window(k, 0, -l / 2 - .02, h + .35, w=.6, h=.6)
    k.box('rock', (w * .24, l * .22, h + .6), (.8, .8, rise + .7), .05).box('rock2', (w * .24, l * .22, h + rise + 1.3), (1.0, 1.0, .2), .03)
    return k


@model('Town')
def House_Small(): return house(5, 5.6, 2.9, 2.3)
@model('Town')
def House_Long(): return house(5.4, 8.6, 2.9, 2.5, 'plaster')
@model('Town')
def House_Tall(): return house(5.2, 6.2, 5.3, 2.4, 'wall', 2)
@model('Town')
def Cabin(): return house(4.4, 5.2, 2.5, 2.6, 'wood', 1)


@model('Town')
def House_Shop():
    k = house(6, 6.2, 3.1, 2.1, 'plaster')
    for i in range(6): k.box('red' if i % 2 else 'cream', (-2.5 + i, -3.75, 2.55), (1.0, 1.4, .14), 0)
    for s in (-1, 1): k.box('wood2', (s * 2.9, -4.35, 0), (.14, .14, 2.55), 0)
    for i in range(3): I.crate(k, -2.4 + i * .85, -4.3, 0, .72)
    return recolour(k)


@model('Town')
def Barn():
    k = Kit().box('rock', (0, 0, -.4), (7.2, 10.2, .7), .05).box('brick', (0, 0, .2), (7, 10, 3.9), 0)
    k.merge(Kit().roof('roof', 'brick', (0, 0, 0), (10.1, 7.1, 3.0), .5, .2), (0, 0, 4.1), 90)
    k.box('cream', (0, -5.02, .25), (3.4, .14, 3.4), 0).box('wood2', (0, -5.06, .4), (3.0, .16, 3.1), 0)
    for s in (-1, 1): k.beam('cream', (-1.4 * s, -5.2, .5), (1.4 * s, -5.2, 3.4), .18)
    k.box('cream', (0, -5.06, 4.9), (1.3, .14, 1.3), 0).box('wood2', (0, -5.1, 5.0), (1.0, .16, 1.1), 0)
    for s in (-1, 1):
        for y in (-3, 0, 3): window(k, s * 3.5, y, 1.7, True)
    return k


@model('Town')
def StationHouse():
    """Platform side at -x."""
    k = Kit().box('rock', (0, 0, -.4), (6.6, 14.6, .8), .08).box('wall', (0, 0, .3), (5.6, 13.6, 3.6), 0)
    k.merge(Kit().roof('roof', 'wall', (0, 0, 0), (13.7, 5.7, 2.4), .5, .2), (0, 0, 3.9), 90)
    for y in (-6.8, -2.1, 2.1, 6.8):
        for s in (-1, 1): k.box('wood2', (s * 2.8, y, .3), (.28, .28, 3.6), 0)
    k.box('wall', (0, 0, 3.9), (3.7, 3.7, 5.0), .05).box('wood2', (0, 0, 8.7), (4.1, 4.1, .25), .03).cone('roof', (0, 0, 8.9), 3.1, .05, 2.7, 4)
    k.m = Matrix(); k.merge(Kit().cone('red', (0, 0, 11.5), .05, .05, 1.2, 5), (0, 0, 0))
    for rz in (0, 90, 180, 270):
        face = Kit().cone('wood2', (0, -2.0, 7.2), 1.1, 1.1, .16, 14, 'y').cone('cream', (0, -2.08, 7.2), .92, .92, .16, 14, 'y')
        face.box('black', (0, -2.14, 7.15), (.12, .06, .75), 0).box('black', (.22, -2.14, 7.12), (.5, .06, .12), 0)
        k.merge(face, (0, 0, 0), rz)
    for y in (-4.6, 4.6): k.box('wood2', (-2.84, y, .3), (.18, 1.7, 2.5), 0)
    for y in (-6, -3, 3, 6): window(k, -2.8, y * .97, 1.3, True, .8)
    for y in (-5, -1.8, 1.8, 5): window(k, 2.8, y, 1.3, True)
    for s in (-1, 1):
        for x in (-1.4, 1.4): window(k, x, s * 6.8, 1.3)
    awning = Kit().box('red', (0, 0, 0), (2.4, 13.2, .16), .04)
    k.merge(awning, (-3.95, 0, 3.35))
    for i in range(7): k.box('cream', (-5.16, -6 + i * 2, 3.06), (.08, 1.0, .34), 0)
    for y in (-6.3, -2.1, 2.1, 6.3): k.box('wood2', (-4.9, y, -.2), (.2, .2, 3.6), .02).beam('wood2', (-4.9, y, 2.5), (-4.1, y, 3.35), .14)
    return k


@model('Town')
def Ironworks():
    k = Kit().box('rock', (0, 0, -.4), (14.4, 18.4, .8), .08).box('brick', (0, 0, .2), (14, 18, 5.6), 0)
    for x in (-3.5, 3.5): k.merge(Kit().roof('roof', 'brick', (0, 0, 0), (18.1, 7.1, 2.6), .35, .2), (x, 0, 5.8), 90)
    for y, h in ((5, 16), (-3, 13)):
        k.cone('brick', (9.3, y, -.2), 1.6, 1.0, h, 10).cone('cream', (9.3, y, h - 2.4), 1.2, 1.16, .5, 10).cone('black', (9.3, y, h - .3), 1.15, 1.2, .8, 10)
    k.box('wood2', (-3.5, -9.02, .2), (3.6, .2, 3.8), 0).box('glow', (-3.5, -9.1, .3), (2.8, .2, 2.4), 0)
    for s in (-1, 1):
        for y in (-6.5, -2.2, 2.2, 6.5): window(k, s * 7, y, 1.9, True, 1.5, 2.0)
    for x in (2, 5): window(k, x, -9, 1.9, False, 1.3, 2.0)
    return k


@model('Town')
def Well():
    k = Kit().cone('rock', (0, 0, -.2), 1.15, 1.1, 1.1, 9).cone('teal', (0, 0, .82), .85, .85, .1, 9)
    for s in (-1, 1): k.box('wood2', (s, 0, 0), (.2, .2, 2.4), 0)
    k.beam('wood', (-1, 0, 1.9), (1, 0, 1.9), .16).box('wood', (.1, 0, 1.2), (.4, .4, .4), .03)
    return k.roof('roof', 'wood', (0, 0, 2.4), (2.2, 1.8, .8), .25, .12)


@model('Town')
def WaterTower():
    k = Kit()
    for x in (-1.5, 1.5):
        for y in (-1.5, 1.5): k.beam('wood2', (x * 1.2, y * 1.2, -.2), (x, y, 5.9), .36)
        k.beam('wood2', (x * 1.1, -1.65, 2), (x * 1.04, 1.55, 4.6), .2).beam('wood2', (-1.65, x * 1.1, 2), (1.55, x * 1.04, 4.6), .2)
    k.box('wood', (0, 0, 5.8), (4.6, 4.6, .3), .04).cone('plank', (0, 0, 6.1), 2.2, 2.3, 3.2, 12)
    for z in (6.6, 8.4): k.cone('iron', (0, 0, z), 2.34, 2.34, .2, 12)
    return k.cone('roof', (0, 0, 9.3), 2.7, .1, 1.6, 12)


@model('Town')
def Windmill(): return I.mill_tower()
@model('Town')
def WindmillBlades(): return I.mill_blades()


@model('Town')
def Silo():
    k = Kit().cone('rock', (0, 0, -.3), 2.2, 2.1, .7, 12).cone('cream', (0, 0, .4), 2, 2, 6.6, 12).cone('roof', (0, 0, 7), 2.3, .2, 1.7, 12)
    for z in (1.4, 3.4, 5.4): k.cone('steel', (0, 0, z), 2.06, 2.06, .16, 12)
    return k


@model('Town')
def Lamp():
    k = Kit(); I.lamp(k, 0, 0, 0); return k
@model('Town')
def Fence(): return forward(I.fence())
@model('Town')
def Sheep(): return forward(I.sheep())


@model('Town')
def Bridge(): return forward(I.bridge(13, 3.2), .05)


@model('Town')
def Pier():
    k = Kit()
    for i in range(26): k.box('plank' if i % 3 else 'wood', (0, i - 12.5, .6), (3, .9, .18), 0)
    for y in range(-12, 13, 6):
        for x in (-1.35, 1.35): k.cone('wood2', (x, y, -3), .2, .2, 4.6, 7)
    return k


@model('Town')
def Boat():
    k = Kit().box('red', (0, 0, -.25), (2.0, 5.0, .8), .25).box('cream', (0, 0, .5), (2.1, 5.1, .16), .05).box('wood', (0, .2, .62), (1.3, 1.5, 1.1), .05)
    k.box('glow', (0, -.56, 1.0), (.8, .06, .45), 0).box('teal', (0, .2, 1.72), (1.6, 1.9, .14), .03)
    return k.cone('wood2', (0, 1.5, .6), .08, .06, 3.2, 6).add('cream', [(0, 1.45, 1.3), (0, 1.45, 3.7), (0, -.9, 1.9), (.06, 1.45, 1.3), (.06, 1.45, 3.7), (.06, -.9, 1.9)],
                                                            [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)])


# ---------- Nature. tint: the region decides ----------

for i in range(3):
    def pine(i=i): return recolour(Kit().merge(I.pine(i), scale=1 + i * .18), leaf2='tint')
    def tree(i=i): return recolour(I.tree(i), leaf='tint')
    def rock(i=i):
        k = Kit()
        size = ((1.6, 1.3, 1.1), (1.2, 1.1, 2.0), (2.1, 1.5, .9))[i]
        k.blob('tint', (0, 0, size[2] * .45), size, .25, i, 1).blob('tint2', (size[0], .7, .2), (.75, .7, .65), .25, i + 9, 1)
        return k
    pine.__name__, tree.__name__, rock.__name__ = f'Pine_{i}', f'Tree_{i}', f'Boulder_{i}'
    for f in (pine, tree, rock): model('Nature')(f)


@model('Nature')
def Bush(): return Kit().blob('tint', (0, 0, .4), (.95, .85, .65), .2, 3, 1).blob('tint', (.8, .3, .25), (.6, .55, .45), .2, 4, 1)
@model('Nature')
def Grass(): return recolour(I.tuft(1), tuft='tint2')


@model('Nature')
def TelegraphPole():
    k = Kit().cone('wood2', (0, 0, -.3), .17, .12, 6.7, 7)
    for z in (5.3, 5.9):
        k.box('wood2', (0, 0, z), (1.5, .14, .14), 0)
        for x in (-.65, -.35, .35, .65): k.cone('cream', (x, 0, z + .14), .07, .05, .18, 5)
    return k


# ---------- Freight stops: local x points away from the track ----------

@model('Freight')
def SaltPile(): return Kit().cone('salt', (0, 0, -.2), 4.5, .3, 4.2, 10).cone('salt', (5, 2, -.2), 3.2, .2, 3, 9).cone('salt', (1, 5.5, -.2), 2.6, .2, 2.4, 9)


@model('Freight')
def Dock():
    k = Kit()
    for i in range(14): k.box('plank' if i % 3 else 'wood', (0, i - 6.5, .86), (4.6, .94, .14), 0)
    for i in range(5):
        for x in (-2, 0, 2): k.box('wood2', (x, i * 3.2 - 6.4, -.3), (.28, .28, 1.2), 0)
    k.box('cream', (-2.2, 0, .98), (.18, 14, .05), 0)
    for i in range(5): k.box('plank', (.9, 7.4 + i * .75, -.1), (2.2, .76, .92 - i * .17), 0)
    k.box('iron', (.9, -5.4, 1), (1.0, 1.0, .34), .04).box('wood', (.9, -5.4, 1.3), (.4, .4, 4.4), .04).beam('wood', (.9, -5.4, 5.5), (-1.5, -4.6, 6.1), .32)
    k.beam('wood', (.9, -5.4, 3.6), (-.5, -4.95, 5.8), .22).beam('black', (-1.4, -4.64, 6), (-1.4, -4.64, 3.6), .08).box('brass', (-1.4, -4.64, 3.2), (.3, .3, .42), .04)
    for y in (-2.9, 6.4): I.lamp(k, 2, y, 1)
    for y in (4.2, 5.1): k.cone('wood', (1.5, y, 1), .36, .36, .9, 9).cone('iron', (1.5, y, 1.36), .39, .39, .13, 9)
    return k


@model('Freight')
def Sawmill():
    k = Kit().box('plank', (0, 0, -.2), (7, 10, .45), .04)
    for x in (-3, 3):
        for y in (-4.5, -1.5, 1.5, 4.5): k.box('wood2', (x, y, .2), (.32, .32, 3.6), 0)
    k.merge(Kit().roof('teal', 'plank', (0, 0, 0), (9.8, 6.6, 2.0), .6, .2), (0, 0, 3.8), 90)
    k.box('wood', (3.1, 0, .2), (.14, 9.4, 3.6), 0).box('wood2', (-.6, 0, .25), (1.4, 6, .8), .04)
    k.cone('steel', (-.64, .4, 1.1), 1.0, 1.0, .08, 16, 'x').cone('wood', (-.6, -3.6, 1.4), .38, .36, 3.4, 9, 'y').cone('cream', (-.6, -3.63, 1.4), .3, .3, .04, 9, 'y')
    return k.cone('wheat', (1.4, 2.6, .2), 1.2, .05, .9, 9)


@model('Freight')
def LogPile():
    k = Kit()
    for row in range(3):
        for i in range(4 - row):
            x, z = (i - (3 - row) / 2) * .74, .36 + row * .63
            k.cone('wood', (x, -2.2, z), .37, .35, 4.4, 9, 'y')
            for y in (-2.23, 2.2): k.cone('plank', (x, y, z), .27, .27, .04, 9, 'y')
    for x in (-1.65, 1.65):
        for y in (-1.4, 1.4): k.box('wood2', (x, y, -.1), (.18, .18, 1.6), 0)
    return k


@model('Freight')
def Stump(): return Kit().cone('trunk', (0, 0, -.1), .5, .36, .6, 8).cone('plank', (0, 0, .5), .3, .3, .03, 8)


@model('Freight')
def HayBale():
    k = Kit().cone('wheat', (-.6, 0, .74), .75, .75, 1.2, 12, 'x')
    for x in (-.35, .25): k.cone('wheat2', (x, 0, .74), .79, .79, .1, 12, 'x')
    return k


@model('Freight')
def OreHeap():
    k = Kit().cone('iron', (0, 0, -.2), 2.4, .5, 1.6, 9)
    for i in range(14):
        a, d = i * 2.4, .5 + i * .13
        k.blob('ore' if i % 3 == 0 else 'rock2', (math.cos(a) * d, math.sin(a) * d, 1.5 - d * .6), (.38, .38, .36), .25, i, 1)
    return k


@model('Freight')
def MineCart():
    k = Kit()
    for x in (-.45, .45): k.box('steel', (x, 0, .08), (.1, 4.2, .1), 0)
    for i in range(5): k.box('wood2', (0, -1.8 + i * .9, -.02), (1.4, .26, .1), 0)
    for x in (-.45, .45):
        for y in (-.5, .5): k.cone('black', (x - .06, y, .36), .24, .24, .12, 10, 'x')
    k.box('red', (0, 0, .5), (1.2, 1.7, .75), .06, 1.1).box('iron', (0, 0, 1.2), (1.4, 1.95, .1), .02)
    for i, y in enumerate((-.45, .05, .5)): k.blob('ore' if i else 'iron', (y * .4, y, 1.28), (.42, .42, .36), .25, i, 1)
    return k


@model('Freight')
def Headframe():
    k = Kit().box('rock', (0, 0, -.2), (4.4, 4.4, .7), .06)
    for x in (-1, 1):
        for y in (-1, 1): k.beam('wood2', (x * 1.8, y * 1.8, .4), (x * .8, y * .8, 8), .34).box('wood2', (x, y, 8), (.2, .2, 2), 0)
        k.beam('wood', (x * 1.5, -1.5, 2.8), (x * 1.1, 1.1, 5.6), .2).beam('wood', (-1.5, x * 1.5, 2.8), (1.5, x * 1.5, 2.8), .22).beam('wood', (-1.1, x * 1.1, 5.6), (1.1, x * 1.1, 5.6), .22)
    k.box('plank', (0, 0, 7.9), (2.3, 2.3, .22), .03).cone('iron', (-.1, 0, 8.95), 1, 1, .24, 14, 'x').cone('red', (-.14, 0, 8.95), .75, .75, .32, 12, 'x')
    k.beam('black', (0, 0, .5), (0, 0, 9.6), .08)
    return k.merge(Kit().roof('red', 'plank', (0, 0, 0), (2.6, 2.4, 1.0), .35, .14), (0, 0, 10), 90)


@model('Freight')
def MineHill():
    """Tunnel mouth at -x, towards the track."""
    k = Kit()
    lumps = [((4, 0, 1), (14, 13, 13)), ((2, -12, 0), (10, 10, 8)), ((3, 13, 0), (11, 10, 9)), ((13, 5, 2), (11, 11, 16)), ((-7, -9, 0), (5, 5, 4)), ((-6, 10, 0), (5, 5, 4.5))]
    for i, (at, size) in enumerate(lumps): k.blob('tint2' if i % 2 else 'tint', at, size, .16, i + 3)
    k.box('tint2', (-6.5, 0, -.2), (9, 7, 5.4), .4).box('black', (-11.08, 0, 0), (.1, 3.4, 3.6), 0)
    for y in (-1.9, 1.9): k.box('wood2', (-11.5, y, -.1), (.8, .5, 4.1), .04)
    k.box('wood2', (-11.5, 0, 3.8), (.9, 5, .6), .04)
    I_lamp = Kit(); I.lamp(I_lamp, 0, 0, 0)
    return k.merge(I_lamp, (-12.8, 3.2, 0))


def field(crop):
    k = Kit()
    if crop:
        r = random.Random(2)
        k.box('soil', (0, 0, -.5), (11.4, 13.4, .56), 0)
        for i in range(8):
            for j in range(12):
                x, y, h = -4.9 + i * 1.4 + r.uniform(-.15, .15), -6 + j * 1.09 + r.uniform(-.15, .15), .75 + r.random() * .25
                k.box('wheat2', (x, y, 0), (.5, .5, h), 0, .8).box('wheat', (x, y, h), (.6, .6, .3), 0, .6)
    else:
        k.box('soil', (0, 0, -.5), (11.4, 13.4, .56), 0)
        for i in range(8): k.box('dirt', (-4.9 + i * 1.4, 0, 0), (.7, 13, .2), 0, .8)
    return k


@model('Freight')
def Field_Crop(): return field(True)
@model('Freight')
def Field_Soil(): return field(False)


# ---------- To Unity ----------

def build(name, k):
    import bmesh
    me = bpy.data.meshes.new(name)
    me.from_pydata([(-v.x, -v.y, v.z) for v in k.v], [], k.f)  # the importer turns this half circle back
    bm = bmesh.new(); bm.from_mesh(me)
    if name != 'Grass': bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    col, uv = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'), me.uv_layers.new(name='Kind')
    for p in me.polygons:
        key = k.k[p.index]
        c, u = I.srgb(PAL[key]), 1 if key in GLOWING else 2 if key in TINTED else 0
        for li in p.loop_indices: col.data[li].color, uv.data[li].uv = c, (u, 0)
    me.materials.append(MAT)
    return bpy.data.objects.new(name, me)


bpy.ops.wm.read_factory_settings(use_empty=True)
MAT = bpy.data.materials.new('Toon'); MAT.use_nodes = True
nt = MAT.node_tree; nt.nodes.clear()
vc, em, mo = nt.nodes.new('ShaderNodeVertexColor'), nt.nodes.new('ShaderNodeBsdfDiffuse'), nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(vc.outputs[0], em.inputs[0]); nt.links.new(em.outputs[0], mo.inputs[0])
os.makedirs(OUT, exist_ok=True)
everything = []
for group, models in MODELS.items():
    c = bpy.data.collections.new(group); bpy.context.scene.collection.children.link(c)
    objs = []
    for name, f in models:
        o = build(name, f()); c.objects.link(o); objs.append(o)
        print('MODEL', group, name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(v, 1) for v in o.dimensions])
    for o in bpy.data.objects: o.select_set(o in objs)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, group + '.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=True, mesh_smooth_type='FACE', colors_type='LINEAR')
    everything += objs
# a shelf of all models, to look at and to edit by hand
x = y = row = 0
for o in everything:
    d = max(o.dimensions.x, o.dimensions.y) + 2
    if x + d > 110: x, y, row = 0, y - row - 3, 0
    row = max(row, d)
    o.location = (x + d / 2, y - d / 2, 0); x += d
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
s = bpy.context.scene
cam = bpy.data.cameras.new('Cam'); cam.type = 'ORTHO'; cam.ortho_scale = 122; cam.clip_end = 600
co = bpy.data.objects.new('Cam', cam); s.collection.objects.link(co); s.camera = co
co.rotation_euler = (math.radians(55), 0, 0); co.location = (55, (y - row) / 2 - 200 * math.sin(math.radians(55)), 200 * math.cos(math.radians(55)))
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 3.5; so = bpy.data.objects.new('Sun', sun); so.rotation_euler = (.6, .4, .3); s.collection.objects.link(so)
w = bpy.data.worlds.new('W'); s.world = w; w.use_nodes = True
(w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground')).inputs[0].default_value = (.5, .5, .55, 1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'IronCaravan_Models.blend'))
if args:
    s.render.engine = 'BLENDER_EEVEE'; s.render.resolution_x, s.render.resolution_y = 1900, 1300; s.view_settings.view_transform = 'Standard'
    s.render.filepath = args[0]; bpy.ops.render.render(write_still=True)
print('ALL DONE', len(everything))

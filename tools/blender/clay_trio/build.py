"""Blender 5: three separate hollow slip-painted vessels. Author in Unity metres."""
from math import pi, sin, cos, atan2, hypot, exp
from pathlib import Path
import bpy
from mathutils import Vector

out = Path(__file__).resolve().parents[3] / "pet-prototype/Assets/Resources/Cozy"
vertices, faces, colors = [], [], []


def add(p, rgb, alpha=1):
    x, y, z = p
    vertices.append((-x, -z, y))
    def linear(v):
        v = min(1, max(0, v))
        return v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4
    colors.append((*map(linear, rgb), alpha))
    return len(vertices)-1


def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], [tuple(reversed(face)) for face in faces])
    attr = mesh.color_attributes.new(name="Clay", type='BYTE_COLOR', domain='POINT')
    attr.data.foreach_set("color", [c for col in colors for c in col])
    for p in mesh.polygons:
        p.use_smooth = True
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    vertices.clear()
    faces.clear()
    colors.clear()


def unit(a, b):
    return Vector((sin(a)*cos(b), sin(b), cos(a)*cos(b)))


def surface(a, b, lift=0):
    d = unit(a, b)
    x, y, z = d
    # Subtle thumb pressure. Keep the original stacking planes and both poles.
    wobble = (.009*sin(4*x+seed)*cos(5*z+3*y)+.004*sin(8*z-4*x+seed)*sin(7*y)) * cos(b)**2
    d.y = max(-.96, min(.96, y))*.97
    return d*(radius*(1+wobble)+lift)


# Back centre is grid (54, 27). Offset each punch, keeping the total luminous area
# near the old pair on the large and medium vessels. Radii in metres.
segments, rings = 108, 54
vent_layouts = (
    ((48, 27, .021), (57, 32, .014), (60, 22, .015)),
    ((59, 24, .021), (49, 30, .0155)),
    ((52, 28, .022),),
)


def lip(center, row, bore, t):
    latitude = (row/rings-.5)*pi
    width = bore/radius*(1+.032*sin(3*t+row)+.016*cos(5*t+center))
    return center*2*pi/segments+width*cos(t)/cos(latitude), latitude+width*sin(t)/.97


def shell():
    vents = vent_layouts[seed]
    pad = 2
    ids = {}
    for j in range(rings+1):
        for i in range(segments if 0 < j < rings else 1):
            a, b = i*2*pi/segments, (j/rings-.5)*pi
            for center, row, bore in vents:
                dx, dy = i-center, j-row
                if max(abs(dx), abs(dy)) == pad:
                    a,b = lip(center,row,bore,atan2(dy,dx))
            x, y, z = unit(a, b)
            fleck = .023*sin(x*6+y*5+seed)*sin(7*z+seed)+.012*cos(15*x-13*y)*sin(17*z+9*y)
            shade = fleck*1.45+.026*y-.047*exp(-((y+.83)/.11)**2)+.009*sin(34*x+15*z)*cos(29*y+seed)
            tint = [v+shade*k for v, k in zip(base, (1,.86,.69))]
            ids[i,j] = add(surface(a,b), tint, .9)
            add(surface(a,b,-.025), (1,.63,.24), 0)

    def index(i,j):
        return ids[0 if j in (0,rings) else i%segments,j]

    for j in range(rings):
        for i in range(segments):
            if any(row-pad <= j < row+pad and c-pad <= i < c+pad for c,row,_ in vents):
                continue
            q = list(dict.fromkeys([index(i,j),index(i+1,j),index(i+1,j+1),index(i,j+1)]))
            faces.extend((q, [k+1 for k in reversed(q)]))
    for c,row,_ in vents:
        loop = [(c-pad+i,row-pad) for i in range(2*pad)]+[(c+pad,row-pad+i) for i in range(2*pad)]
        loop += [(c+pad-i,row+pad) for i in range(2*pad)]+[(c-pad,row+pad-i) for i in range(2*pad)]
        # Separate lip normals keep the side of the bore from flattening the surrounding clay.
        edge = []
        for p in loop:
            k = index(*p)
            edge.append(len(vertices))
            vertices.extend(vertices[k:k+2])
            colors.extend(colors[k:k+2])
        for a,b in zip(edge,edge[1:]+edge[:1]):
            faces.append([a,b,b+1,a+1])


def stroke(path, width, crack=False):
    # Glaze follows the fired shell. Alpha encodes the existing CozyToon fire response.
    last = None
    for i,(x,y) in enumerate(path):
        t = i/(len(path)-1)
        before, after = path[max(i-1,0)], path[min(i+1,len(path)-1)]
        dx,dy = after[0]-before[0],after[1]-before[1]
        w = width*(.16+.84*sin(pi*t)**.46)*(1+.11*sin(19*t+seed))/hypot(dx,dy)
        strip = []
        for k in (-1,0,1):
            if crack:
                pigment, alpha = ((1,.76,.32),.035) if k==0 else ((.71,.36,.19),.62)
            else:
                pigment, alpha = ((.98,.59,.31),.44) if k==-1 else ((.85,.48,.29),.60)
            strip.append(add(surface(x-k*dy*w,y+k*dx*w,.00065 if crack else .00043),pigment,alpha))
        if last:
            for k in range(2):
                faces.append([last[k],strip[k],strip[k+1],last[k+1]])
        last = strip


def split(points,width):
    path = []
    for a,b in zip(points,points[1:]):
        for i in range(5):
            path.append(tuple(x+(y-x)*i/5 for x,y in zip(a,b)))
    stroke(path+[points[-1]],width,True)


def markings():
    # A short hairline grows from one lip only; leave the smallest back clean.
    if seed < 2:
        direction = -1 if seed == 0 else 1
        x,y = lip(*vent_layouts[seed][0], -3*pi/4 if seed == 0 else -pi/4)
        split([(x,y),(x+direction*.036,y-.085),(x+direction*.115,y-.104),
               (x+direction*.14,y-.17),(x+direction*.21,y-.23)],.014)
    if seed < 2:
        x,y,size = [(-1.11,-.09,.44),(.88,.41,.29)][seed]
        curve = []
        for i in range(121):
            u = i/120
            a = u*2.63*pi-1.45
            r = (.105+.895*u)*size
            curve.append((x+r*cos(a),y+.96*r*sin(a)))
        stroke(curve,.067 if seed==0 else .049)
    else:
        # Well behind the cheek, so a front view cannot read it as a smile.
        stroke([(1.54+.24*cos(i*.075),.05+.17*sin(i*.075)) for i in range(46)],.042)
    lines = [
        [(-1.2,-.43),(-1.04,-.53),(-1,-.64),(-.81,-.66),(-.68,-.76),(-.51,-.72),(-.33,-.78)],
        [(.38,-.79),(.56,-.62),(.7,-.64),(.83,-.52),(.98,-.53),(1.05,-.39),(1.21,-.29)],
        [(.46,-.72),(.57,-.61),(.74,-.62),(.88,-.51),(.91,-.36)]]
    split(lines[seed],.026)
    x,y = lines[seed][3]
    split([(x,y),(x-.05,y+.105),(x-.14,y+.14),(x-.15,y+.22)],.011)


def oval(name, center, normal, axes, rgb):
    right = Vector((0,1,0)).cross(normal).normalized()
    up = normal.cross(right)
    prev = None
    for j in range(13):
        ring = []
        for i in range(20 if 0<j<12 else 1):
            x,y,z = unit(i*pi/10,(j/12-.5)*pi)
            ring.append(add(center+radius*(right*x*axes[0]+up*y*axes[1]+normal*z*axes[2]),rgb))
        if prev:
            for i in range(20):
                q = (prev[i%len(prev)],prev[(i+1)%len(prev)],ring[(i+1)%len(ring)],ring[i%len(ring)])
                faces.append(list(dict.fromkeys(q)))
        prev = ring
    finish(name)


for seed,(asset,radius,base) in enumerate([
        ("ClayLarge",.2,(.936,.69,.51)),("ClayMedium",.165,(.95,.74,.56)),("ClaySmall",.14,(.966,.765,.589))]):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    shell()
    markings()
    finish("Shell")
    for side, name in [(-1,"EyeLeft"),(1,"EyeRight")]:
        pos = surface(.4*side,.1)
        n = pos.normalized()
        oval(name,pos+n*.002,n,(.135,.23,.05),(.2,.11,.07))
    oval("Foot",Vector(),Vector((0,0,1)),(.25,.16,.30),(.93,.71,.53))
    bpy.ops.export_scene.fbx(filepath=str(out/(asset+".fbx")),object_types={'MESH'},apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',
                             bake_space_transform=True,mesh_smooth_type='FACE',colors_type='SRGB',add_leaf_bones=False)

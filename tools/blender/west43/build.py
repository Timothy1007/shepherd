"""Blender 5.2: blender -b -t 4 -P build.py. West V4.3 game meshes."""
import bpy
from mathutils import Vector as V
from math import cos, sin, pi, tau
from pathlib import Path
from random import Random

out = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = Random(430)
r = rng.uniform
verts, faces, colors = [], [], []


def tint(code, factor):
    def lin(v):
        v /= 255
        return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    return tuple(min(1, lin((code >> b) & 255) * factor) for b in (16, 8, 0)) + (1,)


def face(points, color, light=1):
    faces.append(tuple(range(len(verts), len(verts) + len(points))))
    verts.extend(points)
    colors.append(tint(color, light))


def fuse_bark(obj):
    from mathutils.noise import noise
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    # Fuse buttresses to trunk before carving grain so seams do not restart at each root.
    obj.data.remesh_voxel_size = .066
    bpy.ops.object.voxel_remesh()
    smooth = obj.modifiers.new("Branch junctions", "SMOOTH")
    smooth.factor = .83
    smooth.iterations = 12
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    mesh = obj.data
    mesh.update()
    grain = []
    for v in mesh.vertices:
        x,y,z = v.co
        p = V((x+.17*sin(z*1.1+y), y+.22*sin(z*.86+x), z*.22))
        fold = noise(p*1.7)
        ridge = abs(noise(p*3.6))
        grain.append((v.normal.copy()*(.105*fold + .058*ridge), fold, ridge, noise(p*9)))
    col = mesh.color_attributes.get('Color') or mesh.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='POINT')
    for v,(offset,fold,ridge,detail) in zip(mesh.vertices,grain):
        v.co += offset
        z = v.co.z
        f = .87 + .3*fold + .44*ridge + .17*detail - .24*max(0,1-z*.55)
        col.data[v.index].color = tint(0xab6546 if z<7 else 0x965640, f)
    for poly in mesh.polygons:
        poly.use_smooth = True
    mod = obj.modifiers.new("Preserve silhouette", "DECIMATE")
    mod.ratio = .098
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.select_set(False)


def batch(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    col = mesh.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='POINT')
    for poly, color in zip(mesh.polygons, colors):
        for idx in poly.vertices:
            col.data[idx].color = color
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.0001)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if name == 'SunlitCrown':
        # Share skylight across nearby leaflets while retaining true twig normals.
        normals = [v.normal.copy() for v in mesh.vertices]
        for poly in mesh.polygons:
            if poly.area > .025 and poly.normal.z > .3:
                for idx in poly.vertices:
                    normals[idx] = (normals[idx]*.23 + V((0,0,.77))).normalized()
        mesh.normals_split_custom_set_from_vertices(normals)
    if name == 'Heartwood':
        fuse_bark(obj)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    graph = mat.node_tree
    vc = graph.nodes.new('ShaderNodeVertexColor')
    vc.layer_name = 'Color'
    shader = graph.nodes.get('Principled BSDF')
    graph.links.new(vc.outputs[0], shader.inputs['Base Color'])
    shader.inputs['Roughness'].default_value = .94
    shader.inputs['Specular IOR Level'].default_value = .1
    if name == 'SunlitCrown':
        graph.links.new(vc.outputs[0],shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value = .27
    obj.data.materials.append(mat)
    verts.clear()
    faces.clear()
    colors.clear()


def limb(points, n=11, color=0xa86140):
    # Parallel transport keeps the bark flutes continuous through crooked elbows.
    spine = [V(p[:3]) for p in points]
    normal = V((1, .13, .04))
    phase = r(0, 6)
    grain = [r(.86, 1.14) for _ in range(n)]
    for i, p in enumerate(spine):
        tangent = (spine[min(i+1, len(spine)-1)] - spine[max(i-1, 0)]).normalized()
        side = tangent.cross(normal).normalized()
        normal = side.cross(tangent).normalized()
        ring = []
        for j in range(n):
            a = tau*j/n + .095*i
            rib = 1 + .055*cos(5*a+phase) + .035*sin(3*a)
            ring.append(p + (normal*cos(a) + side*sin(a))*points[i][3]*rib)
        if i:
            for j in range(n):
                f = [.69, .85, .97, 1.03][min(i-1, 3)] if p.z < 3 else 1
                face([last[j-1], last[j], ring[j], ring[j-1]], color, f*grain[j])
        else:
            face(ring[::-1], color, .7)
        last = ring
    face(last, color)


# Front view from west. Screen right = south. Tunnel centred 2 m south of pivot.
limb([(-1,0,-.28,1.88),(-1,0,.6,1.65),(-1.28,0,2,1.73),(-1.18,0,3.4,1.73),
      (-.4,0,4.7,1.96),(-.05,0,5.95,2.06),(.48,0,7.35,1.63),(.38,0,8.85,1.07),
      (-.4,.1,10.2,.58),(-.8,0,11,.25)],32)
limb([(4.42,.4,-.26,1.02),(4.38,.3,.85,.87),(4.46,.24,2.27,.76),(4.15,.21,3.25,.72),
      (2.97,.26,4.19,1.03),(1.62,.19,5.04,1.3),(.22,.15,5.9,1.19)],20)
for ox, radius, count in [(-1,1.57,10),(4.2,.74,7)]:
    for i in range(count):
        a = i*tau/count
        if (ox < 0 and cos(a) > .17) or (ox > 0 and cos(a) < -.12):
            continue
        length = r(1.6,3.5) if ox < 0 else r(1,2)
        limb([(ox+cos(a+.11*d)*d, sin(a+.11*d)*d, h, w*radius)
              for d,h,w in [(radius+length,-.09,.05),(radius+length*.6,.14,.17),(radius+.12,.47,.39),
                            (radius*.96,1.7,.27),(radius*.48,r(2.8,3.1) if ox>0 else r(2.9,4.4),.13)]],10,0xa76240)

# Unequal scaffold heights preserve windows of sky under the canopy.
arms = [
 [(-.3,0,5.3,1.33),(-2,-.2,6.66,1.05),(-3,-.3,7.12,.79),(-4.5,-.6,7.26,.58),(-5.6,-.6,8.15,.36),(-6,-.5,9,.11)],
 [(.15,0,6.25,1.23),(1.85,.1,7.16,1),(3.3,.12,8.41,.83),(3.89,.3,9.7,.56),(4.85,.3,10.8,.26)],
 [(.3,.1,6.7,.94),(1,-1.1,7.5,.8),(2.1,-2.1,8.7,.55),(2.8,-2.8,9.3,.26)],
 [(1,0,7.4,.77),(3.7,.4,8.27,.51),(5.38,.1,8.56,.39),(6,.12,9.16,.12)],
 [(.42,0,8.15,.86),(-1.6,.2,9.46,.62),(-2.7,.55,10.77,.29)],
 [(-.3,0,6.33,1),(-1.2,1.4,7.4,.72),(-2,2.7,8.65,.39),(-1.9,3.1,9.7,.21)],
 [(0,0,7.6,.83),(.5,1.6,8.46,.61),(1.6,3,9.65,.36),(2,3.6,10.3,.14)],
 [(.38,0,8.4,.91),(1.1,.2,9.69,.65),(1,0,10.9,.39),(.6,-.2,11.68,.12)],
 [(-1,0,6.55,.63),(-2,-1.32,7.5,.43),(-2.45,-2.8,8,.28),(-3,-3.4,9.35,.12)]]
crowns = []
for k, arm in enumerate(arms):
    limb(arm,16)
    x,y,z,w = arm[-1]
    crowns.append((x,y,z+.16,r(1.35,1.73)))
    for j in range(4):
        a = j*1.57+k
        dx,dy = cos(a)*r(.88,1.86),sin(a)*r(.87,1.69)
        tip = (x+dx,y+dy,z+r(-.46,.97))
        limb([(*arm[-2][:3],.29),(x+.55*dx,y+.55*dy,z-.6,.18),(*tip,.075)],8)
        crowns.append((*tip,r(1.05,1.48)))
batch('Heartwood')
def spray(p, angle, span, color, light):
    # One slightly cupped silhouette per leaflet. No solid interior.
    for i in range(-2,3):
        a = angle + i*.52 + r(-.11,.11)
        size = span*(1-.135*abs(i))*r(.8,1.15)
        d = V((cos(a),sin(a),r(-.38,.68)))*size
        side = V((-sin(a),cos(a),0))*size*.28
        mid = p + d*.56 + V((0,0,size*.15))
        face([p,mid-side,p+d,mid+side],color,light*r(.83,1.16))


for x,y,z,size in crowns:
    origin = V((x,y,z))
    for j in range(15):
        a = j*2.4 + .3*x
        radius = size*(.18+.82*(j/14)**.6)
        end = origin + V((cos(a)*radius,sin(a)*radius*.83, .47-.45*(radius/size)**2+r(-.2,.22)))
        joint = origin.lerp(end,.55) + V((0,0,.09))
        limb([(*origin,.044),(*joint,.031),(*end,.013)],5,0x734933)
        for f in [.45,.74,1]:
            p = joint.lerp(end,(f-.45)/.55)
            p.z += r(-.04,.06)
            level = p.z + .29*sin(p.x*1.68+p.y) + r(-.24,.24)
            palette = [0x286b55,0x348554,0x689d43,0x94b339,0xc5b942,0xe7ae39]
            code = palette[max(0,min(5,int((level-8.05)*1.07)))]
            spray(p,a+r(-1.4,1.4),size*r(.35,.56),code,1.05)
batch('SunlitCrown')

for x,y,z in [(-5.3,-.62,7.95),(-4.3,-.77,7.23),(-3.97,-.79,7.23),(5.45,-.12,8.6),(2.35,-2.5,9.12)]:
    end=z-r(.96,1.69)
    limb([(x,y,z,.039),(x+.05,y,end,.021)],6,0x64402e)
    limb([(x+.05,y,end-.68,.02),(x+.05,y,end-.4,.21),(x+.05,y,end-.1,.135),(x+.05,y,end,.034)],9,0xec8230)
    limb([(x+.05,y,end-.6,.116),(x+.05,y,end-.43,.219)],9,0xffdb82)
batch('SeedPods')

# Check the traversable rectangle on the evaluated wood mesh.
from mathutils.bvhtree import BVHTree
deps = bpy.context.evaluated_depsgraph_get()
wood = BVHTree.FromObject(bpy.data.objects['Heartwood'], deps)
for i in range(25):
    for j in range(27):
        assert wood.ray_cast(V((.8+i*.1,-6,j*.1)), V((0,1,0)),12)[0] is None, (i,j)

from mathutils import Matrix
from math import atan2

# Hero tree was drawn facing west. Move root and branch silhouettes to the tested greybox clearances.
for obj in list(bpy.context.scene.objects):
    for v in obj.data.vertices:
        x,y,z = v.co
        if z < 6.3 and x > 1.5:
            z += max(0,1-abs(z-3.4)/2.9)*1.13
            y += min(1,max(0,(x-2.7)))*max(0,min(1,(z-1.5)/2))*1.34
        if z < 5:
            y *= 1.0 + .56*max(0,1-z/5)
        if z > 6:
            z += max(0,1-abs(z-8.8)/3.7)*1.36
        v.co = (x*.98 if z>7 else x,y,z)
    obj.data.transform(Matrix.Rotation(pi/2,4,'Z'))
    obj.data.update()

# Local Blender X,Y are negative Unity X,Z. All pieces share ground pivots.
def grove(name, bottle, seed):
    rng.seed(seed)
    h = 4.5 if bottle else 2.22
    w = 1.24 if bottle else .235
    limb([(0,0,-.34,w*1.22),(0,0,.16,w*1.13),(-.08,.03,h*.48,w),
          (-.26,0,h*.86,w*.79),(-.17,0,h*1.1,w*.52)],16,0x975c40)
    for j in range(7):
        a=j*.898
        limb([(cos(a)*w*1.95,sin(a)*w*1.95,-.12,.035),
              (cos(a)*w,sin(a)*w,.16,w*.36),(cos(a)*w*.68,sin(a)*w*.68,h*.43,w*.17)],7)
    tips=[]
    for i in range(8):
        a=i*2.4
        span=r(1.18,2.48) if bottle else r(.85,1.76)
        z=h+r(.6,1.86) if bottle else h+r(.26,1.08)
        p=V((cos(a)*span-.17,sin(a)*span,z))
        mid=V((p.x*.58,p.y*.58,z*.83))
        limb([(-.17,0,h*r(.68,.93),w*.52),(*mid,.22 if bottle else .096),(*p,.045)],9)
        for k in range(3):
            t=p+V((cos(a+2*k)*.57,sin(a+2*k)*.57,r(-.08,.34)))
            limb([(*mid,.073),(*t,.025)],6)
            tips.append(t)
    batch(name+'Wood')
    for tip in tips:
        for i in range(12):
            a=i*2.4
            size=r(.32,.67)*(1.22 if bottle else 1)
            p=tip+V((cos(a)*size,sin(a)*size,.33-size*.36+r(-.12,.14)))
            limb([(*tip,.022),(*p,.009)],4,0x835135)
            palette=[0x346c4b,0x598b43,0x8fa639,0xb9b63b,0xe6a938]
            level=int((p.z-h-.26)*2.2+r(-.5,.6))
            spray(p,a,size*r(.71,1.03),palette[min(4,max(0,level))],1)
    batch(name+'Leaves')


grove('Old',True,35)
grove('Flat',False,84)
grove('Thorn',False,395)

def strata(name,levels,shades):
    n=22
    for k,(z,rad,dx) in enumerate(levels):
        ring=[]
        for j in range(n):
            a=tau*j/n
            warp=1+.06*sin(a*3+z)+.037*sin(a*7+.8)
            ring.append((dx+rad*warp*cos(a),rad*warp*sin(a),z+.022*sin(a*2+z)+.013*cos(a*4)))
        if k:
            for i in range(n):
                face([prev[i-1],prev[i],ring[i],ring[i-1]],shades[k-1],r(.91,1.08))
        else:
            face(ring[::-1],shades[0])
        prev=ring
    face(ring,shades[-1],1.09)
    batch(name)


sand=[0x98422c,0xc95b35,0xe88549,0x9e412c,0xb65434,0xdb7040,0xf39853,0xffb466]
strata('Fin',[(-.22,1.05,0),(.12,1,0),(.26,1.02,0),(.29,.94,0),(.31,.92,0),
              (.73,.85,.09),(.76,.91,.09),(.97,.77,.14),(1,.66,.14)],sand)
strata('Hoodoo',[(-.23,1.15,0),(.12,.91,0),(.28,.77,.09),(.34,.68,.09),(.61,.56,.13),
                 (.72,1.21,.19),(.82,1.32,.18),(.95,1.24,.16),(1,1,.16)],sand)
strata('Seal',[(-.26,1.12,0),(.18,1.03,0),(.3,.96,0),(.34,.88,.01),(.36,.98,.02),
               (.58,.89,.02),(.65,.95,.02),(.92,.83,.06),(1,.65,.06)],sand)
strata('Ash',[(-.2,1.15,0),(.25,1.09,0),(.29,.96,0),(.62,.93,0),(.67,.85,0),(.94,.81,0),(1,.72,0)],
       [0x685e5c,0xb2a6a1,0x817773,0xbdb1ab,0x948c86,0xe8ded2])

def box(x,y,z,w,d,h,col):
    rr=[(x+u*w/2,y+v*d/2,z-h/2) for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    top=[(a,b,c+h) for a,b,c in rr]
    for j in range(4):
        face([rr[j-1],rr[j],top[j],top[j-1]],col,.88+.04*j)
    face(rr[::-1],col,.65)
    face(top,col,1.1)


# Clay plaster houses with projecting rafters, parapets and a woven sunshade.
for style in range(2):
    clay=0xd97949 if style else 0xe89e61
    box(0,0,.39,.96,.93,1.02,clay)
    box(0,0,.11,1,.97,.19,0xad5036)
    for y in [-.47,.47]:
        box(0,y,.73,.98,.022,.065,0xffda8a)
        box(0,y,.82,.98,.022,.06,0x9b3e2d)
        for x in [-.32,.32]:
            box(x,y,.49,.15,.04,.23,0x814133)
            box(x,y*1.03,.49,.111,.03,.184,0x372732)
            box(x,y*1.05,.376,.2,.085,.03,0xf3b86c)
    for x in [-.45,.45]:
        box(x,0,.95,.08,1,.14,clay)
        box(x*1.08,0,.53,.028,.2,.19,0x563036)
    box(0,0,.89,1.02,1,.06,0x9a4b31)
    for i in range(7):
        box(-.42+i*.14,0,.864,.043,1.1,.047,0x57352b)
    box(0,.48,.34,.26,.04,.68,0x56312c)
    for i in range(6):
        box(-.15+.06*i,.554,.67,.061,.21,.03,0xffcc73 if i%3==0 else (0x286067 if style else 0xb74632))
    box(.28,-.21,1.06,.16,.16,.31,clay)
    batch('Hut'+str(style))

# A small lookout deck with a rolled-up ladder, no suggestion of an active climb.
for i in range(10):
    box(0,-1.34+i*.298,0,3+r(-.13,.1),.286,.16,0xb86b39 if i%2 else 0xd1894b)
for y in [-1.26,1.26]:
    box(0,y,-.16,3.17,.16,.21,0x733a25)
    limb([(0,y,-1.58,.14),(1.32,y,-.15,.115)],8,0x7d4129)
    for x in [-1.3,1.3]:
        box(x,y,.6,.14,.14,1.52,0x6c3426)
        box(x,y,1.2,.17,.17,.13,0xffbd56)
    box(0,y,.91,2.7,.1,.13,0x914929)
for i in range(12):
    y=-1.5+i*.25
    col=[0xe8a139,0xe8a139,0xfdd379,0xba4d2f][i%4]
    def sail(u,v):
        return (u,v,2.32-.56*u-.41*cos(v*1.02))
    face([sail(-1,y),sail(1.62,y),sail(1.62,y+.25),sail(-1,y+.25)],col)
    face([sail(1.62,y),sail(1.62,y+.25),(1.62,y+.25,1.08-.41*cos((y+.25)*1.02))],col)
batch('Perch')

def oval(center,size,col):
    x,y,z=center
    w,d,h=size
    for i in range(7):
        t=(i/6-.5)*pi
        ring=[(x+w*cos(t)*cos(a*tau/10),y+d*cos(t)*sin(a*tau/10),z+sin(t)*h) for a in range(10)]
        if i:
            for j in range(10):
                face([prev[j-1],prev[j],ring[j],ring[j-1]],col,.84+i*.04)
        prev=ring


for grazing in [0,1]:
    fur,cream,dark=0xd6833e,0xffe1a2,0x402531
    oval((0,0,.78),(.215,.48,.24),fur)
    oval((0,.04,.674),(.199,.411,.17),cream)
    for side in [-1,1]:
        for front in [-1,1]:
            x=.13*side
            y=front*.31
            foot=y+.13*side*front
            limb([(x,foot,0,.048),(x,foot,.11,.031),(x,y+.08,.39,.048),(x,y,.72,.099)],7,fur)
            limb([(x,foot,-.023,.046),(x,foot,.108,.036)],6,dark)
        limb([(side*.19,.29,.73,.043),(side*.223,0,.69,.027),(side*.18,-.25,.72,.01)],6,0x763129)
    limb([(0,.4,.84,.05),(0,.59,.72,.037),(0,.625,.66,.01)],6,dark)
    y,z=(-.75,.39) if grazing else (-.5,1.27)
    limb([(0,-.3,.8,.19),(0,y,z,.12)],10,fur)
    oval((0,y,z),(.125,.163,.145),fur)
    oval((0,y-.116,z-.093),(.096,.128,.108),cream)
    oval((0,y-.196,z-.147),(.077,.062,.063),dark)
    for side in [-1,1]:
        oval((side*.105,y-.088,z+.01),(.028,.039,.038),dark)
        limb([(side*.075,y,z+.066,.054),(side*.18,y+.03,z+.138,.057),(side*.25,y+.065,z+.187,.004)],7,fur)
        limb([(side*.061,y,z+.116,.038),(side*.12,y+.15,z+.31,.029),
              (side*.137,y+.19,z+.46,.016),(side*.11,y+.148,z+.57,.003)],7,dark)
    batch('Gazelle'+str(grazing))

# A weathered running gazelle projected onto the western fin in Unity.
for path in [
    [(-.65,.11),(-.1,.05),(.33,.13),(.19,-.12),(-.42,-.19)],
    [(.09,.07),(.47,.55),(.38,.05)],
    [(.32,.54),(.51,.57),(.79,.44),(.4,.405)],
    [(.49,.52),(.23,.86),(.29,.67),(.08,.91),(.4,.48)],
    [(-.55,.03),(-.78,-.35),(-1.07,-.54),(-.68,-.37),(-.34,0)],
    [(-.43,-.08),(-.29,-.54),(-.36,-.55),(-.56,-.08)],
    [(.11,0),(.61,-.18),(.98,-.13),(.59,-.25),(.07,-.12)],
    [(.16,-.06),(.47,-.48),(.63,-.51),(.4,-.54),(.035,-.05)]]:
    face([(x,0,z) for x,z in path],0xffdf99)
batch('OchreMark')

out=out.parents[2]/'pet-prototype'/'Assets'/'Resources'/'Cozy'
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'WestGrove.fbx'),use_selection=True,object_types={'MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',
    bake_space_transform=True,mesh_smooth_type='FACE',colors_type='SRGB',add_leaf_bones=False)

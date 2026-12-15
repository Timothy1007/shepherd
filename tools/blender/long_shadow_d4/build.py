"""Build the D4 Long Shadow pair in Blender 5.2, with vertex paint for CozyToon."""
import bpy, math
from pathlib import Path
from math import sin,cos,pi
from mathutils import Vector, Matrix
base=Path(__file__).resolve().parent
dest=base.parents[2]/'pet-prototype/Assets/Resources/Cozy'
bpy.ops.wm.read_factory_settings(use_empty=True)
cream='ffdfa1'; milk='fff0c7'; fur='d88a50'; ear='aa4b39'; ink='301c29'; gold='ffc353'; jade='269899'; navy='154453'; wine='782c36'; red='cc4830'
def linear(h):
    return tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
def make(singer):
    name='LongShadowSingerD4' if singer else 'LongShadowGuardD4'
    verts=[]; faces=[]; colors=[]
    def add(p,col):
        verts.append(tuple(p));colors.append(linear(col));return len(verts)-1
    def stitch(a,b):
        for j in range(len(a)):
            k=(j+1)%len(a)
            faces.append((a[j],a[k],b[k],b[j]))
    def rings(rows):
        for a,b in zip(rows,rows[1:]):stitch(a,b)
        faces.extend([tuple(reversed(rows[0])),tuple(rows[-1])])
    def oval(p,r,col,angle=0,n=12,m=8,transform=None):
        T=transform or Matrix.Rotation(angle,3,'Y')
        rows=[]
        for j in range(m+1):
            v=(j/m-.5)*3.08
            rows.append([add(Vector(p)+T@Vector((r[0]*cos(v)*cos(a),r[1]*cos(v)*sin(a),r[2]*sin(v))),col) for a in [i*2*pi/n for i in range(n)]])
        rings(rows)
    def rod(a,b,r,col,end=None,n=9):
        d=Vector(b)-Vector(a)
        T=Vector((0,0,1)).rotation_difference(d).to_matrix()
        rings([[add(Vector(p)+T@Vector((s*cos(i*2*pi/n),s*sin(i*2*pi/n),0)),col) for i in range(n)] for p,s in [(a,r),(b,end or r)]])
    def cloth(profile,col,wave=.01,skew=0):
        rows=[]
        for z,w,d in profile:
            row=[]
            for i in range(40):
                a=i*pi/20
                f=1+.032*cos(10*a)
                row.append(add((w*cos(a)*f,d*sin(a)*f,z+wave*sin(5*a)+skew*cos(a)),col))
            rows.append(row)
        rings(rows)
    mantle=jade if singer else red
    shade=navy if singer else wine
    # Staggered boots, wraps and a flared split-colour tunic.
    for side in [-1,1]:
        x=side*(.19 if singer else .225); y=.065*side
        rod((x,y,.13),(x*.85,0,1.08),.104,fur,.15)
        oval((x,y-.06,.112),(.145,.205,.115),ink)
        rod((x,y,.08),(x,y,.337),.122,shade,.115)
        for j in range(2):rod((x,y,.262+j*.055),(x,y,.293+j*.055),.123,gold if j else cream)
    z=.43 if singer else .67
    w=.51 if singer else .425
    cloth([(z,w,.36),(z+.16,w*.95,.35),(1.22,.31,.27),(1.64,.367,.26)],shade,.022)
    cloth([(z+.047,w+.006,.369),(z+.103,w,.367)],cream,.022)
    cloth([(z+.13,w*.989,.364),(z+.16,w*.973,.36)],gold,.022)
    for side in [-1,1]:
        # bent elbows and cuffs
        p=(side*.375,0,1.51); q=(side*.464,-.1,1.15)
        hand=(side*.27,-.418,1.22+side*.06) if singer else ((-.62,-.36,1.34) if side<0 else (.458,-.24,.98))
        rod(p,q,.14,shade,.108)
        oval(q,(.108,.115,.118),shade)
        rod(q,hand,.107,shade,.079)
        def at(t):return Vector(q).lerp(Vector(hand),t)
        rod(at(.59),at(.79),.111,gold,.106)
        oval(hand,(.105,.108,.126),fur)
        oval(Vector(hand)+Vector((-side*.061,-.063,.03)),(.055,.055,.075),cream)
    cloth([(1.175,.55,.387),(1.39,.538,.375),(1.642,.377,.297),(1.72,.225,.23)],mantle,.026,.086)
    cloth([(1.18,.564,.399),(1.225,.56,.398)],gold,.026,.086)
    cloth([(1.24,.559,.396),(1.335,.554,.392)],shade,.026,.086)
    for i in range(22):
        a=i*pi/11
        oval((.562*cos(a),.407*sin(a),1.29+.026*sin(5*a)+.086*cos(a)),(.033,.032,.043),cream if i%2 else gold,n=6,m=4)
    rod((0,0,1.46),(0,0,2.12),.164,cream,.204)
    for i,col in enumerate([shade,gold,red if singer else jade]):
        oval((0,0,1.655+i*.072),(.372-i*.036,.324-i*.029,.105),col)
    for i in range(13):
        a=pi*i/12
        oval((.31*cos(a),-.348*sin(a),1.64-.21*sin(a)),(.042,.044,.044),gold if i%2 else cream,n=8,m=5)
    oval((0,-.39,1.393),(.104,.046,.116),gold)
    oval((0,-.426,1.399),(.066,.033,.075),wine if singer else navy)
    if singer:
        # Clay whistle held at the chest.
        oval((0,-.475,1.212),(.214,.108,.119),red,-.2)
        rod((.112,-.475,1.24),(.234,-.47,1.316),.073,gold,.049)
        for i in range(3):oval((i*.068-.079,-.579,1.223+i*.012),(.019,.012,.02),ink,n=7,m=4)
    else:
        rod((-.652,-.356,0),(-.602,-.36,2.38),.039,'68352a',.054)
        for j in range(4): rod((-.606,-.36,2.024+j*.081),(-.606,-.36,2.09+j*.081),.061,jade if j%2 else gold)
        for j in range(12):
            def hook(k):
                a=pi*k/15
                return (-.764+.162*cos(a),-.36,2.37+.18*sin(a))
            rod(hook(j),hook(j+1),.054,'8c482b')
        oval(hook(12),(.068,.063,.075),gold)
    start=len(verts)
    oval((0,0,2.159),(.437,.374,.419),cream if singer else fur,n=24,m=15)
    for s in (-1,1):
        # Tapered folded ears with a recessed warm lining.
        sections=[(.28,2.26,.117),(.48,2.4,.157),(.7,2.48,.19),(.91,2.49,.128),(1.099,2.43,.015)]
        rows=[]
        for x,h,r in sections:
            if not singer:h-=(x-.32)*.49
            row=[]
            for j in range(16):
                a=2*pi*j/16
                row.append(add((s*x,.054+x*.052+r*.64*cos(a),h+s*r*sin(a)),ear if 6<=j<=10 else (cream if singer else fur)))
            rows.append(row)
        rings(rows)
        oval((s*.391,-.11,2.146),(.088,.083,.097),gold)
        oval((s*.405,-.11,2.014),(.054,.06,.105),jade if not singer else red)
        oval((s*.213,-.239,2.073),(.203,.152,.18),milk if singer else cream)
        oval((s*.177,-.35,2.167),(.057,.035,.081),ink,s*.13)
        oval((s*.165,-.382,2.199),(.016,.012,.02),milk,n=7,m=5)
        oval((s*.196,-.326,2.288),(.073,.026,.023),wine,-s*.25)
        oval((s*.282,-.363,2.072),(.065,.02,.033),'f68861')
    oval((0,-.347,2.046),(.164,.109,.119),milk)
    oval((0,-.452,2.09),(.067,.034,.043),ink)
    for s in [-1,1]:
        rod((0,-.454,2.049),(s*.047,-.453,2.016),.009,wine)
        rod((s*.047,-.453,2.016),(s*.092,-.432,2.039),.009,wine)
    oval((0,.027,2.438),(.398,.35,.165),shade)
    oval((0,.012,2.495),(.36,.326,.152),mantle)
    oval((0,.0,2.427),(.418,.363,.064),gold)
    oval((0,-.367,2.414),(.087,.036,.11),wine if singer else navy)
    oval((0,-.4,2.424),(.047,.02,.067),gold)
    if singer:
        for j in range(5):
            a=j*2*pi/5
            oval((.215+.076*cos(a),-.262,2.559+.076*sin(a)),(.06,.039,.062),red)
        oval((.215,-.302,2.559),(.054,.044,.054),gold)
    pivot=Vector((0,0,2.09))
    T=Matrix.Rotation(-.29,3,'X')@Matrix.Rotation(.086 if singer else -.045,3,'Y')
    for j in range(start,len(verts)):verts[j]=T@(Vector(verts[j])-pivot)+pivot
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(x,y,z) for x,y,z in verts],[],faces)
    mesh.update()
    attr=mesh.color_attributes.new(name='Col',type='BYTE_COLOR',domain='POINT')
    for el,col in zip(attr.data,colors):el.color=col
    for f in mesh.polygons:f.use_smooth=True
    ob=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,colors_type='SRGB',bake_anim=False,axis_forward='-Z',axis_up='Y')
    ob.location.x=1.3 if singer else -1.3
make(False)
make(True)
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D': a.spaces.active.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(base/'LongShadowD4.blend'))

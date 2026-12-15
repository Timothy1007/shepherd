from math import sin,cos,radians
from pathlib import Path
lines=['units("mm")']
def part(m,expr,x=0,y=0,z=0,rot=None):
    if rot:expr+=f" | rot{rot}"
    lines.append(f"{m}{len(lines)} = {expr} | move({x:.4f},{y:.4f},{z:.4f})")
def block(m,w,d,h,x,y,z,b=0,rot=None):
    part(m,f"box({w},{d},{h})"+(f" | bevel(all,{b},segs=2)" if b else ""),x,y,z,rot)
def disk(m,r,h,x,y,z,axis='z'):
    part(m,f"cyl({r},{h},segs=24,axis={axis})",x,y,z)
block('wood',460,240,32,0,0,16,7)
block('gold',436,216,3,0,0,33,1)
block('black',414,196,30,0,0,49,6)
block('gold',389,172,2,0,0,64,0.6)
block('black',383,166,2,0,0,65,0.6)
block('steel',91,57,2,-120,-9,67,0.8)
for x in [-158,-84]:
    for y in [-30,12]: disk('black',2,1,x,y,68)
# Continuous arch with a flared column and a scalloped throat
profile=[(-176,141),(-125,141),(-123,183),(-118,199),(-105,208),(-67,215),(-20,217),(20,214),(49,205),(64,191),(73,165),(74,126),(69,96),(58,69),(164,69),(151,108),(148,213),(142,235),(125,252),(91,266),(35,275),(-20,277),(-77,273),(-137,263),(-166,250),(-178,230)]
part('black',f'extrude2d({profile},-30,30) | bevel(all,4,segs=2)',0,5,0,(90,0,0))
block('gold',111,74,6,111,5,70,2)
block('black',117,80,6,111,5,67,2)
block('steel',5,54,86,-177,5,191,2)
for z in (145,153,225):block('gold',48,2,3,-150,-25,z)
for x,z in [(-150,190),(111,137),(111,217),(-16,247)]:
    disk('gold',17,3,x,-26,z,'y')
    disk('black',14,3,x,-28,z,'y')
    block('gold',15,2,15,x,-30,z,0,(0,45,0))
    disk('steel',3,3,x,-32,z,'y')
for i in range(-4,5):
    x=-16+i*21
    if i:block('gold',7,2,7,x,-26,247-i*i*.61,0,(0,45,0))
for z in (230,264):
    for i in range(-4,4):
        block('gold',22,2,2,-16+(i+.5)*21,-26,z-(i+.5)**2*.61,0,(0,3.3*(i+.5),0))
for x in [87,135]:block('gold',2,2,94,x,-26,147)
for x in [-159,-141]:
    disk('steel',4,60,x,-9,118)
    disk('gold',6,7,x,-9,134)
disk('steel',1,23,-159,-9,79)
block('steel',12,26,5,-141,-14,71,1)
disk('steel',11,70,167,5,207,'x')
part('black','pipe(72,57,21,segs=48)',179,5,207,(0,90,0))
part('gold','pipe(69,66,2,segs=48)',190,5,207,(0,90,0))
for i in range(8):
    a=i*45
    block('gold',9,9,53,179,5-34*sin(radians(a)),207+34*cos(radians(a)),2,(a,0,0))
disk('gold',18,25,180,5,207,'x')
disk('black',12,6,195,5,207,'x')
disk('gold',6,5,199,5,207,'x')
disk('steel',2,50,16,5,292)
for z in (277,310):disk('wood',17,5,16,5,z)
disk('red',14,29,16,5,294)
for x in [-190,190]:
    for y in [-95,95]:disk('gold',5,2,x,y,34)
Path("C.sculta").write_text("\n".join(lines))

# Renders the cup of cappuccino with Blender. Takes about a minute.
# /// script
# requires-python = "==3.13.*"
# dependencies = ["bpy==5.2.6", "numpy", "scipy", "pillow"]
# ///
import bpy,math,tempfile
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as g
from mathutils import Vector
size,samples=900,64
temp=tempfile.TemporaryDirectory(); work=Path(temp.name)

r=np.random.default_rng(7)
def n(a): a=a-a.mean(); return a/a.std()
def smooth(h,w,sy,sx): return n(g(r.standard_normal((h,w)),(sy,sx),mode='wrap'))
# Latte art: a tulip of white foam in brown crema.
N=1024; y,x=np.mgrid[-1:1:N*1j,-1:1:N*1j]
wx,wy=smooth(N,N,45,45)*.012,smooth(N,N,45,45)*.012; X,Y=x+wx,y+wy
def heart(cx,cy,s,stretch=1):
    u=(X-cx)/s/stretch; q=-(Y-cy)/s; q=q-.55*np.sqrt(np.abs(u)+1e-6)*1.0+.18
    return u*u*1.05+q*q*1.15
m=np.zeros((N,N))
for cy,s,st in [(.18,.66,1.08),(.02,.47,1.02),(-.2,.33,1),(-.40,.2,1)]:
    q=heart(0,cy,s,st); m=np.where(q<1.16,0,m); m=np.where((q<.98),1,m); m=np.where((q<.42)&(s>.3),.15,m)
m=g(m,3.2); R=np.sqrt(x*x+y*y)
crema=np.array([150,88,42])*(1+.02*smooth(N,N,14,14)+.025*smooth(N,N,2,2)-.35*np.clip((R-.7)/.3,0,1))[...,None]
foam=np.array([250,236,214])*(1+.012*smooth(N,N,2,2))[...,None]
rgb=crema*(1-m[...,None])+foam*m[...,None]
Image.fromarray((rgb+r.random((N,N,1))-.5).clip(0,255).astype('uint8')).save(work/'latte.png')

bpy.ops.wm.read_factory_settings(use_empty=True)
S=bpy.context.scene
def mat(name,color,rough,metal=0,coat=0,img=None):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value=(*color,1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; b.inputs['Coat Weight'].default_value=coat; b.inputs['Coat Roughness'].default_value=.05
    if img:
        t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(img); m.node_tree.links.new(t.outputs[0],b.inputs['Base Color'])
    return m
def lathe(name,prof,m,n=160,close=False):
    v=[];f=[]
    for r,z in prof:
        for i in range(n):
            a=2*math.pi*i/n; v.append((r*math.cos(a),r*math.sin(a),z))
    k=len(prof)
    for j in range(k-1):
        for i in range(n): f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
    me=bpy.data.meshes.new(name); me.from_pydata(v,[],f); me.update(); me.shade_smooth()
    o=bpy.data.objects.new(name,me); S.collection.objects.link(o); me.materials.append(m)
    s=o.modifiers.new('s','SUBSURF'); s.levels=s.render_levels=2; return o
P=mat('porcelain',(.86,.84,.79),.18,coat=.6); G=mat('gold',(.85,.55,.2),.22,1); C=mat('silver',(.75,.73,.7),.18,1)
L=mat('latte',(1,1,1),.35,coat=.25,img=str(work/'latte.png'))
# Saucer, cup, and gold rims (radius, height)
lathe('saucer',[(0.001,.10),(.55,.10),(.62,.16),(.70,.13),(1.0,.17),(1.3,.27),(1.52,.40),(1.58,.42),(1.57,.38),(1.3,.20),(.9,.06),(.8,0),(.6,0)],P)
lathe('saucerrim',[(1.525,.418),(1.555,.440),(1.59,.432),(1.592,.405)],G)
lathe('cup',[(.001,.16),(.5,.16),(.55,.2),(.72,.4),(.9,.75),(.99,1.1),(1.02,1.32),(1.0,1.36),(.965,1.32),(.93,1.1),(.84,.78),(.6,.4),(.001,.35)],P)
lathe('cuprim',[(1.028,1.31),(1.018,1.36),(.995,1.375),(.968,1.355),(.962,1.32)],G)
# Latte, with a small meniscus
me=lathe('latte',[(.001,1.165),(.3,1.166),(.6,1.165),(.88,1.163),(.925,1.172),(.945,1.195)],L).data
uv=me.uv_layers.new()
for l in me.loops:
    c=me.vertices[l.vertex_index].co; uv.data[l.index].uv=(c.x/1.9+.5,c.y/1.9+.5)
def tube(name,pts,m,r):
    c=bpy.data.curves.new(name,'CURVE'); c.dimensions='3D'; c.bevel_depth=1; c.bevel_resolution=8; c.resolution_u=24; c.use_fill_caps=True
    s=c.splines.new('BEZIER'); s.bezier_points.add(len(pts)-1)
    for p,q,k in zip(s.bezier_points,pts,r): p.co=q; p.radius=k; p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new(name,c); S.collection.objects.link(o); c.materials.append(m); return o
A=math.radians(28)
def rot(r,z,t=0): return (r*math.cos(A)-t*math.sin(A), r*math.sin(A)+t*math.cos(A), z)
tube('handle',[rot(1.07,1.12),rot(1.22,1.2),rot(1.46,1.0),rot(1.36,.68),rot(.95,.55)],P,[.10,.095,.09,.085,.09])
# Spoon on the saucer
b=lathe('bowl',[(.001,0),(.10,.012),(.17,.05),(.2,.095),(.188,.1),(.155,.062),(.09,.028),(.001,.018)],C)
b.scale=(1.35,.95,1); ang=math.radians(-84); b.rotation_euler=(0,0,ang); 
D=Vector((math.cos(ang),math.sin(ang),0)); base=Vector((-1.25,.42,.37)); b.location=base
s=tube('stem',[base-D*-.24+Vector((0,0,.09)),base+D*.55+Vector((0,0,.13)),base+D*.95+Vector((0,0,.17)),base+D*1.3+Vector((0,0,.22))],C,[.035,.03,.04,.075])
# Table that only catches the shadow
bpy.ops.mesh.primitive_plane_add(size=20); p=bpy.context.object; p.is_shadow_catcher=True
def area(loc,power,sz,col):
    l=bpy.data.lights.new('a','AREA'); l.energy=power; l.size=sz; l.color=col; o=bpy.data.objects.new('a',l); o.location=loc
    o.rotation_euler=(Vector((0,0,.5))-Vector(loc)).to_track_quat('-Z','Y').to_euler(); S.collection.objects.link(o)
area((-3.2,4.2,7),700,2.6,(1,.93,.82)); area((5,-2,5),110,4,(.85,.92,1)); area((0,-6,3),60,3,(1,.95,.9))
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.5,.5,.52,1); w.node_tree.nodes['Background'].inputs[1].default_value=.35
c=bpy.data.cameras.new('c'); c.type='PERSP'; c.lens=110; o=bpy.data.objects.new('c',c); o.location=(0.1,-.14,15.2); S.collection.objects.link(o); S.camera=o
S.render.engine='CYCLES'; S.cycles.samples=samples; S.cycles.use_denoising=True; S.cycles.device='CPU'
S.render.film_transparent=True; S.render.resolution_x=S.render.resolution_y=size; S.view_settings.view_transform='AgX'; S.view_settings.exposure=.45; S.view_settings.look='AgX - Medium High Contrast'
S.render.image_settings.file_format='PNG'; S.render.image_settings.color_mode='RGBA'; S.render.filepath=str(work/'cup.png')
bpy.ops.render.render(write_still=True)

# Fade the shadow before the edges of the picture.
a=np.asarray(Image.open(work/'cup.png')).astype(float); y,x=np.mgrid[0:size,0:size]
f=np.clip(np.minimum(np.minimum(x,size-1-x),np.minimum(y,size-1-y))/110,0,1); a[...,3]*=f*f*(3-2*f)
Image.fromarray(a.round().astype('uint8')).save(Path(__file__).parent.parent/'src/Mastermind/Image/Cup.png',optimize=True)

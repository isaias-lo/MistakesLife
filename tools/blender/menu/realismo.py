import os, sys, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from escenas import *

def nodos(m):
    m.use_nodes=True; return m.node_tree, m.node_tree.nodes.get("Principled BSDF")

def ruido(nt, escala=8.0, detalle=8.0):
    tc=nt.nodes.new("ShaderNodeTexCoord"); n=nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value=escala; n.inputs["Detail"].default_value=detalle
    nt.links.new(tc.outputs["Object"],n.inputs["Vector"]); return n

def variar(m, fuerza=0.15, escala=6.0, bump=0.15):
    nt,b=nodos(m)
    if b is None: return
    n=ruido(nt,escala)
    inp=b.inputs["Base Color"]
    mix=nt.nodes.new("ShaderNodeMix"); mix.data_type='RGBA'; mix.blend_type='MULTIPLY'; mix.inputs[0].default_value=fuerza
    if inp.is_linked: nt.links.new(inp.links[0].from_socket, mix.inputs[6])
    else: mix.inputs[6].default_value=inp.default_value[:]
    nt.links.new(n.outputs["Color"],mix.inputs[7]); nt.links.new(mix.outputs[2],inp)
    if bump>0 and not b.inputs["Normal"].is_linked:
        bp=nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value=bump; bp.inputs["Distance"].default_value=0.02
        n2=ruido(nt,escala*8,4); nt.links.new(n2.outputs["Fac"],bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"],b.inputs["Normal"])

def pasto(m):
    nt,b=nodos(m)
    n=ruido(nt,40,10); r=nt.nodes.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].color=(0.07,0.16,0.04,1); r.color_ramp.elements[1].color=(0.22,0.36,0.10,1)
    nt.links.new(n.outputs["Fac"],r.inputs["Fac"]); nt.links.new(r.outputs["Color"],b.inputs["Base Color"])
    bp=nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value=0.6
    n2=ruido(nt,300,6); nt.links.new(n2.outputs["Fac"],bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"],b.inputs["Normal"])
    b.inputs["Roughness"].default_value=0.9

def vidrio(m, noche=False):
    nt,b=nodos(m)
    b.inputs["Base Color"].default_value=(0.05,0.07,0.09,1); b.inputs["Roughness"].default_value=0.04
    b.inputs["Metallic"].default_value=0.6
    if noche:
        b.inputs["Emission Color"].default_value=(1.0,0.70,0.38,1); b.inputs["Emission Strength"].default_value=random.choice([0,3,5,6])

def agua(m):
    nt,b=nodos(m)
    b.inputs["Base Color"].default_value=(0.10,0.45,0.60,1); b.inputs["Roughness"].default_value=0.02
    b.inputs["Transmission Weight"].default_value=0.6
    bp=nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value=0.25
    n=ruido(nt,6,3); nt.links.new(n.outputs["Fac"],bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"],b.inputs["Normal"])

def follaje(m):
    variar(m, fuerza=0.35, escala=3.0, bump=0.8)

def mejorar(objs, noche=False):
    hechos=set()
    for o in objs:
        for s in getattr(o,'material_slots',[]):
            m=s.material
            if not m or m.name in hechos: continue
            hechos.add(m.name); k=m.name.lower()
            if "pasto" in k or "cesped" in k: pasto(m)
            elif "vidrio" in k: vidrio(m, noche)
            elif "agua" in k: agua(m)
            elif "follaje" in k: follaje(m)
            elif any(x in k for x in ("muro","pintura_casa","tejas","radier","vereda","hormigon","solera","zinc","zocalo","cemento","piedra","torre_blanca","medianera")): variar(m)

def cielo_real(elev, az, fuerza=1.0):
    w=bpy.data.worlds.new("Sky"); w.use_nodes=True; nt=w.node_tree
    sky=nt.nodes.new("ShaderNodeTexSky")
    for t in ("MULTIPLE_SCATTERING","NISHITA","HOSEK_WILKIE"):
        try: sky.sky_type=t; break
        except Exception: pass
    try:
        sky.sun_elevation=math.radians(elev); sky.sun_rotation=math.radians(az)
    except Exception: pass
    nt.links.new(sky.outputs["Color"],nt.nodes["Background"].inputs["Color"]); nt.nodes["Background"].inputs["Strength"].default_value=fuerza
    bpy.context.scene.world=w

def asfalto(nombre, centro, tam, color=(0.09,0.09,0.10)):
    o=bloque(nombre,centro,tam,color,0.85); m=o.data.materials[0]; variar(m,0.3,30,0.3); return o

def poste_luz(x,y,altura=7.5,color=(1,0.62,0.30),energia=600):
    cil=bpy.ops.mesh.primitive_cylinder_add(radius=0.09,depth=altura,location=(x,y,altura/2)); p=bpy.context.object
    p.data.materials.append(c.material("poste",(0.35,0.36,0.37),aspereza=0.6))
    bloque("brazo",(x,y-0.8,altura),(0.08,1.6,0.08),(0.35,0.36,0.37))
    l=bloque("foco",(x,y-1.5,altura-0.08),(0.5,0.25,0.1),(1,0.8,0.5)); mm=l.data.materials[0]; b=mm.node_tree.nodes["Principled BSDF"]
    b.inputs["Emission Color"].default_value=(*color,1); b.inputs["Emission Strength"].default_value=20 if energia>0 else 0
    if energia>0:
        lt=bpy.data.lights.new("L","SPOT"); lt.energy=energia*4; lt.color=color; lt.spot_size=math.radians(110); lt.shadow_soft_size=0.3
        o=bpy.data.objects.new("L",lt); o.location=(x,y-1.5,altura-0.2); bpy.context.scene.collection.objects.link(o)

def cable(p0,p1,caida=0.8,radio=0.012):
    cu=bpy.data.curves.new("cable","CURVE"); cu.dimensions='3D'; cu.bevel_depth=radio
    sp=cu.splines.new('POLY'); N=16; sp.points.add(N)
    for i in range(N+1):
        t=i/N; x=p0[0]+(p1[0]-p0[0])*t; y=p0[1]+(p1[1]-p0[1])*t; z=p0[2]+(p1[2]-p0[2])*t-caida*4*t*(1-t)
        sp.points[i].co=(x,y,z,1)
    o=bpy.data.objects.new("cable",cu); bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(c.material("cable",(0.03,0.03,0.03),aspereza=0.5))

def gente(x,y,giro,polera,pantalon,mujer=False,pelo="gente.pelo_corto"):
    p=persona(x,y,giro,mujer=mujer,pelo=pelo); colorear_persona(p,polera,pantalon); return p

def todos(): return [o for o in bpy.data.objects]

def rica(ruta, ancho=1080, alto=1000, muestras=96):
    c.escena_vacia(); random.seed(2)
    cielo_real(7,-50,0.28)
    s=sol(3.2, elev=7, az=-50, color=(1,0.74,0.50))
    piso((0.20,0.30,0.12)); pasto(bpy.data.materials[-1])
    asfalto("calle",(0,30,0.0),(500,9,0.05))
    bloque("vereda1",(0,25,0.07),(500,2.2,0.14),(0.55,0.53,0.50),0.9); variar(bpy.data.materials[-1])
    bloque("vereda2",(0,35.2,0.07),(500,2.2,0.14),(0.55,0.53,0.50),0.9)
    cordillera(y=-1300, alto=520, color=(0.42,0.46,0.56))
    poner("vivienda.casa_piscina",0,0,0)
    poner("vivienda.casa_piscina",-32,0,0)
    for x,y,g in ((-42,-55,0),(-8,-95,8),(34,-70,-6),(70,-120,4),(-85,-130,0),(110,-90,0)):
        poner("vivienda.depto_amenities",x,y,0,g)
    _,a1=poner("barrio.auto",8,28.5,0,0); mat_color(a1,"pintura",(0.03,0.04,0.06))
    _,a2=poner("barrio.auto",-14,31.5,0,180); mat_color(a2,"pintura",(0.85,0.85,0.86))
    for x in (-24,-10,18,30): poner("barrio.arbol",x,24.5,0)
    for x in (-20,12): poste_luz(x,24.3,energia=0)
    gente(3.5,25.2,100,(0.85,0.82,0.76),(0.20,0.22,0.30),True,"gente.pelo_largo")
    gente(13,35,-80,(0.12,0.20,0.32),(0.15,0.15,0.17))
    mejorar(todos())
    cam=camara((12,45,3.6),(-1,4,6.2),lente=27,ancho=ancho,alto=alto,muestras=muestras)
    cam.data.dof.use_dof=True; cam.data.dof.focus_distance=40; cam.data.dof.aperture_fstop=8
    foto(ruta)

def apretada(ruta, ancho=1080, alto=1000, muestras=96):
    c.escena_vacia(); random.seed(5)
    cielo_real(-1.5,-120,0.6)
    bpy.context.scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value=0.8
    sol(0.6, elev=3, az=-120, color=(1,0.5,0.32))
    piso((0.28,0.25,0.20)); variar(bpy.data.materials[-1],0.4,2,0.3)
    asfalto("calle",(0,9,0.0),(400,7,0.05))
    bloque("vereda",(0,4.8,0.07),(400,1.6,0.14),(0.42,0.40,0.38),0.9); variar(bpy.data.materials[-1],0.35)
    bloque("vereda2",(0,13.3,0.07),(400,1.6,0.14),(0.42,0.40,0.38),0.9)
    x=-30; rnd=random.Random(5)
    while x<34:
        mid="barrio.almacen" if abs(x-2.0)<3 else rnd.choice(["barrio.casa_humilde","barrio.casa_humilde","barrio.casa_media"])
        _,n=poner(mid,x,0,0,0); mat_color(n,"pintura",rnd.choice([(0.70,0.42,0.30),(0.55,0.62,0.66),(0.78,0.70,0.48),(0.48,0.56,0.42),(0.80,0.55,0.55)]))
        x+=5.6
    for x in (-40,0,40): poner("vivienda.depto_block",x,-30,0,0)
    poner("barrio.paradero",9,6.2,0,0)
    postes=[(-24,4.3),(0,4.3),(24,4.3)]
    for px,py in postes: poste_luz(px,py,energia=700,color=(1,0.58,0.28))
    for i in range(len(postes)-1):
        for dz in (7.0,6.6,6.2):
            cable((postes[i][0],postes[i][1]+0.3,dz),(postes[i+1][0],postes[i+1][1]+0.3,dz),0.7)
    for k in range(3):
        cable((-30,4.6,6.8-k*0.3),(40,14,7.2-k*0.3),1.2,0.01)
    gente(8.2,6.8,-15,(0.55,0.25,0.18),(0.20,0.22,0.30))
    gente(10.2,6.9,10,(0.20,0.30,0.45),(0.15,0.15,0.17),True,"gente.pelo_largo")
    gente(-6,5.0,90,(0.65,0.60,0.20),(0.25,0.22,0.20))
    _,a=poner("barrio.auto",-14,10.8,0,0); mat_color(a,"pintura",(0.55,0.12,0.10))
    mejorar(todos(), noche=True)
    cam=camara((3,17.5,1.65),(8,0,3.0),lente=26,ancho=ancho,alto=alto,muestras=muestras)
    cam.data.dof.use_dof=True; cam.data.dof.focus_distance=11; cam.data.dof.aperture_fstop=5.6
    foto(ruta)

if __name__=="__main__":
    q=sys.argv[1]; w=int(sys.argv[2]); m=int(sys.argv[3])
    globals()[q](f"/tmp/menu_video/X_{q}.png",w,int(w*1000/1080),m)

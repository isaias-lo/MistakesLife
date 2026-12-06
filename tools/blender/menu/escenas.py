import os, sys, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from persona import persona
import bmesh

PIEL=(0.72,0.52,0.40); PELO=(0.06,0.045,0.035)

def colorear_persona(p, polera, pantalon, zapatos=(0.08,0.07,0.06)):
    mat_color(p,"piel",PIEL); mat_color(p,"pelo",PELO); mat_color(p,"pestanas",PELO)
    mat_color(p,"polera",polera); mat_color(p,"pantalon",pantalon); mat_color(p,"zapatos",zapatos)
    mat_color(p,"iris",(0.18,0.10,0.05))

def cordillera(y=-900, ancho=2600, alto=420, semilla=3, color=(0.36,0.33,0.38)):
    random.seed(semilla)
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=160, y_subdivisions=30, size=1, location=(0,y,0))
    g=bpy.context.object; g.scale=(ancho,260,1); bpy.ops.object.transform_apply(scale=True)
    picos=[(random.uniform(-ancho/2,ancho/2), random.uniform(0.55,1.0)*alto, random.uniform(160,380)) for _ in range(22)]
    import math as _m
    for v in g.data.vertices:
        h=0
        for px,ph,pw in picos:
            d=(v.co.x-px)/pw
            h=max(h, ph*_m.exp(-d*d*2.2))
        fondo=((y+130)-v.co.y)/260
        v.co.z=h*(0.25+0.75*fondo)+12*_m.sin(v.co.x*0.05)*_m.cos(v.co.y*0.07)
    m=bpy.data.materials.new("cerro"); m.use_nodes=True
    nt=m.node_tree; b=nt.nodes["Principled BSDF"]
    geo=nt.nodes.new("ShaderNodeNewGeometry"); sep=nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp=nt.nodes.new("ShaderNodeValToRGB")
    nt.links.new(geo.outputs["Position"],sep.inputs[0])
    mr=nt.nodes.new("ShaderNodeMapRange"); mr.inputs["From Min"].default_value=0; mr.inputs["From Max"].default_value=alto
    nt.links.new(sep.outputs["Z"],mr.inputs["Value"]); nt.links.new(mr.outputs["Result"],ramp.inputs["Fac"])
    ramp.color_ramp.elements[0].color=(*color,1); ramp.color_ramp.elements[0].position=0.80
    ramp.color_ramp.elements[1].color=(0.93,0.94,0.97,1); ramp.color_ramp.elements[1].position=0.86
    nt.links.new(ramp.outputs["Color"],b.inputs["Base Color"]); b.inputs["Roughness"].default_value=0.9
    g.data.materials.append(m); bpy.ops.object.shade_smooth()

def bruma(densidad=0.0012, color=(0.85,0.80,0.75)):
    w=bpy.context.scene.world; nt=w.node_tree
    vol=nt.nodes.new("ShaderNodeVolumePrincipled"); vol.inputs["Density"].default_value=densidad
    vol.inputs["Color"].default_value=(*color,1)
    nt.links.new(vol.outputs["Volume"],nt.nodes["World Output"].inputs["Volume"])

def cielo_grad(arriba, horizonte, fuerza=1.0):
    m=bpy.data.worlds.new("Cielo"); m.use_nodes=True; nt=m.node_tree
    bg=nt.nodes["Background"]; tc=nt.nodes.new("ShaderNodeTexCoord"); sep=nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp=nt.nodes.new("ShaderNodeValToRGB")
    nt.links.new(tc.outputs["Generated"],sep.inputs[0]); nt.links.new(sep.outputs["Z"],ramp.inputs["Fac"])
    ramp.color_ramp.elements[0].position=0.0; ramp.color_ramp.elements[0].color=(*horizonte,1)
    ramp.color_ramp.elements[1].position=0.4; ramp.color_ramp.elements[1].color=(*arriba,1)
    nt.links.new(ramp.outputs["Color"],bg.inputs["Color"]); bg.inputs["Strength"].default_value=fuerza
    bpy.context.scene.world=m

def ventanas_luz(objs, fuerza=6, color=(1.0,0.72,0.40)):
    for o in objs:
        for s in getattr(o,'material_slots',[]):
            m=s.material
            if m and any(k in m.name.lower() for k in ("vidrio","ventana","cristal")) and m.use_nodes:
                b=m.node_tree.nodes.get("Principled BSDF")
                if b:
                    b.inputs["Emission Color"].default_value=(*color,1); b.inputs["Emission Strength"].default_value=fuerza

CASA='vivienda.casa_piscina'
def rica(ruta, ancho=1080, alto=1000, muestras=48, con_persona=False):
    c.escena_vacia()
    cielo_grad((0.30,0.45,0.72),(1.0,0.72,0.48),1.0)
    sol(4.5, elev=14, az=-50, color=(1,0.80,0.58))
    piso((0.24,0.36,0.16))
    bloque("calle",(0,22,0.0),(400,10,0.04),(0.16,0.16,0.17),0.6)
    cordillera(y=-1300, alto=520)
    poner(CASA,0,0,0)
    for x,y,g in ((-42,-55,0),(-8,-95,8),(34,-70,-6),(70,-120,4),(-85,-130,0),(110,-90,0)):
        poner("vivienda.depto_amenities",x,y,0,g)
    _,auto=poner("barrio.auto",7,26,0,-25); mat_color(auto,"pintura",(0.04,0.05,0.07))
    for x in (-18,20):
        poner("barrio.arbol",x,14,0)
    if con_persona:
        p=persona(10.5,30,15); colorear_persona(p,(0.10,0.13,0.20),(0.12,0.12,0.14))
    if con_persona=="retrato":
        cam=camara((11.4,32.4,1.58),(10.5,30,1.52),lente=60,ancho=ancho,alto=alto,muestras=muestras)
        cam.data.dof.use_dof=True; cam.data.dof.focus_distance=2.55; cam.data.dof.aperture_fstop=2.0
        foto(ruta); return
    camara((11,36,3.2),(-3,0,7.5),lente=24,ancho=ancho,alto=alto,muestras=muestras)
    foto(ruta)

def apretada(ruta, ancho=1080, alto=1000, muestras=48, con_persona=False):
    c.escena_vacia()
    cielo_grad((0.10,0.14,0.30),(0.85,0.45,0.35),0.7)
    sol(1.2, elev=6, az=-120, color=(1,0.55,0.35))
    piso((0.33,0.30,0.25))
    bloque("calle",(0,9,0.0),(400,7,0.04),(0.18,0.18,0.19),0.7)
    bloque("vereda",(0,4.8,0.05),(400,1.6,0.1),(0.42,0.40,0.38),0.9)
    todos=[]
    x=-26
    rnd=random.Random(5)
    while x<30:
        mid=rnd.choice(["barrio.casa_humilde","barrio.casa_humilde","barrio.almacen"]) if abs(x)>3 else "barrio.almacen"
        _,n=poner(mid,x,0,0,0); todos+=n
        mat_color(n,"pintura",rnd.choice([(0.70,0.42,0.30),(0.55,0.62,0.66),(0.78,0.70,0.48),(0.48,0.56,0.42)]))
        x+=5.6
    for x in (-40,0,40):
        _,n=poner("vivienda.depto_block",x,-30,0,0); todos+=n
    _,n=poner("barrio.paradero",8,6.2,0,0)
    for x in (-12,14):
        luz_punto((x,6,5),300,(1,0.75,0.45),0.3)
    ventanas_luz(todos)
    if con_persona:
        p=persona(9,6.9,-10); colorear_persona(p,(0.55,0.25,0.18),(0.20,0.22,0.30))
    if con_persona=="retrato":
        luz_punto((10,9,2.2),40,(1,0.8,0.6),0.5)
        cam=camara((8.4,9.3,1.58),(9,6.9,1.52),lente=60,ancho=ancho,alto=alto,muestras=muestras)
        cam.data.dof.use_dof=True; cam.data.dof.focus_distance=2.55; cam.data.dof.aperture_fstop=2.0
        foto(ruta); return
    camara((4,15,1.6),(9,0,3.0),lente=24,ancho=ancho,alto=alto,muestras=muestras)
    foto(ruta)

if __name__=="__main__":
    q=sys.argv[1]; m=int(sys.argv[2]) if len(sys.argv)>2 else 12
    w,h=(int(1080*m/48),int(1000*m/48)) if m<48 else (1080,1000)
    cp=sys.argv[3] if len(sys.argv)>3 else False
    if cp=="si": cp=True
    {"rica":rica,"apretada":apretada}[q](f"/tmp/menu_video/{q}_{m}{'_'+str(cp) if cp else ''}.png",ancho=max(w,360),alto=max(h,333),muestras=m,con_persona=cp)

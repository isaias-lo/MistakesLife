import sys, os, math, bpy
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import comun as c
from armar_modelos import DESTINO
from mathutils import Vector

def poner(mid, x=0, y=0, z=0, giro=0, escala=1.0):
    antes=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(DESTINO, mid + ".fbx"))
    nuevos=[o for o in bpy.data.objects if o not in antes]
    raiz=bpy.data.objects.new("R_"+mid, None); bpy.context.scene.collection.objects.link(raiz)
    for o in nuevos:
        if o.parent is None:
            o.parent=raiz
    raiz.location=(x,y,z); raiz.rotation_euler=(0,0,math.radians(giro)); raiz.scale=(escala,)*3
    return raiz, nuevos

def cielo(top=(0.55,0.68,0.85), fuerza=0.8):
    m=bpy.data.worlds.new("Cielo"); m.use_nodes=True
    bg=m.node_tree.nodes["Background"]; bg.inputs["Color"].default_value=(*top,1); bg.inputs["Strength"].default_value=fuerza
    bpy.context.scene.world=m

def sol(energia=3.5, elev=35, az=-35, color=(1,0.95,0.88)):
    l=bpy.data.lights.new("Sol","SUN"); l.energy=energia; l.angle=math.radians(3); l.color=color
    o=bpy.data.objects.new("Sol",l); o.rotation_euler=(math.radians(90-elev),0,math.radians(az))
    bpy.context.scene.collection.objects.link(o); return o

def luz_punto(pos, energia=50, color=(1,0.75,0.45), radio=0.2):
    l=bpy.data.lights.new("P","POINT"); l.energy=energia; l.color=color; l.shadow_soft_size=radio
    o=bpy.data.objects.new("P",l); o.location=pos; bpy.context.scene.collection.objects.link(o)

def piso(color=(0.45,0.45,0.42), tam=400, z=-0.02, aspereza=0.9):
    bpy.ops.mesh.primitive_plane_add(size=tam, location=(0,0,z))
    p=bpy.context.object; p.data.materials.append(c.material("piso_"+str(color),color,aspereza=aspereza)); return p

def bloque(nombre, centro, tam, color, aspereza=0.8):
    bpy.ops.mesh.primitive_cube_add(location=centro); o=bpy.context.object; o.scale=(tam[0]/2,tam[1]/2,tam[2]/2)
    o.data.materials.append(c.material(nombre,color,aspereza=aspereza)); return o

def camara(pos, mira, lente=35, ancho=1080, alto=960, muestras=32):
    esc=bpy.context.scene
    cam=bpy.data.cameras.new("Cam"); cam.lens=lente; cam.clip_end=3000
    o=bpy.data.objects.new("Cam",cam); o.location=pos; esc.collection.objects.link(o)
    d=Vector(mira)-Vector(pos); o.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
    esc.camera=o
    esc.render.engine="CYCLES"; esc.cycles.device="CPU"; esc.cycles.samples=muestras; esc.cycles.use_denoising=True
    esc.render.resolution_x=ancho; esc.render.resolution_y=alto
    esc.view_settings.view_transform="AgX"
    return o

def foto(ruta):
    bpy.context.scene.render.filepath=ruta; bpy.ops.render.render(write_still=True)

def mat_color(objs, nombre_parcial, color):
    for o in objs:
        for s in getattr(o,'material_slots',[]):
            m=s.material
            if m and nombre_parcial in m.name and m.use_nodes:
                b=m.node_tree.nodes.get("Principled BSDF")
                if not b: continue
                inp=b.inputs["Base Color"]
                if inp.is_linked:
                    src=inp.links[0].from_socket
                    mix=m.node_tree.nodes.new("ShaderNodeMix"); mix.data_type='RGBA'; mix.blend_type='MULTIPLY'
                    mix.inputs[0].default_value=1.0
                    m.node_tree.links.new(src, mix.inputs[6]); mix.inputs[7].default_value=(*color,1)
                    m.node_tree.links.new(mix.outputs[2], inp)
                else:
                    inp.default_value=(*color,1)

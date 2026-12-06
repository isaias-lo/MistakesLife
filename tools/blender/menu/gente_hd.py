import os
"""Personas para el video del menú: cuerpo con proporciones reales, ropa por capas (polera o chaqueta,
pantalón o falda, zapatos), la cabeza y el pelo del juego (gente.*.fbx) y un esqueleto que camina."""
import sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix
from kit import poner, c

H_CABEZA = 1.5 + 0.92 * 0.124  # centro de la cabeza (igual que en el juego)


def _mat(nombre, color, asp=0.8, tela=True):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    N = m.node_tree.nodes; L = m.node_tree.links
    b = N["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = asp
    if tela:  # trama fina de tela y arrugas suaves
        no = N.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 40; no.inputs["Detail"].default_value = 6
        w = N.new("ShaderNodeTexWave"); w.inputs["Scale"].default_value = 3; w.inputs["Distortion"].default_value = 8
        bu = N.new("ShaderNodeBump"); bu.inputs["Strength"].default_value = 0.25
        mx = N.new("ShaderNodeMath"); mx.operation = 'ADD'
        L.new(no.outputs["Fac"], mx.inputs[0]); L.new(w.outputs["Fac"], mx.inputs[1])
        L.new(mx.outputs[0], bu.inputs["Height"]); L.new(bu.outputs[0], b.inputs["Normal"])
        mc = N.new("ShaderNodeMix"); mc.data_type = 'RGBA'; mc.blend_type = 'MULTIPLY'; mc.inputs[0].default_value = 0.25
        mc.inputs[6].default_value = (*color, 1)
        L.new(no.outputs["Color"], mc.inputs[7]); L.new(mc.outputs[2], b.inputs["Base Color"])
    else:
        b.inputs["Subsurface Weight"].default_value = 0.08
        b.inputs["Subsurface Radius"].default_value = (0.9, 0.4, 0.25)
    return m


def _esqueleto(mujer, alto):
    s = alto / 1.70
    hom = 0.175 if mujer else 0.195
    cad = 0.10 if mujer else 0.092
    P = {"pelvis": (0, 0, 0.95), "cintura": (0, 0.0, 1.08), "pecho": (0, 0, 1.28), "cuello": (0, 0.01, 1.50), "nuca": (0, 0.0, 1.58)}
    R = {"pelvis": 0.165 if mujer else 0.15, "cintura": 0.125 if mujer else 0.14, "pecho": 0.165 if mujer else 0.185, "cuello": 0.058, "nuca": 0.05}
    for lado, sg in (("I", 1), ("D", -1)):
        P["clav" + lado] = (sg * 0.09, 0.01, 1.43); R["clav" + lado] = 0.075
        P["hom" + lado] = (sg * hom, 0.01, 1.41); R["hom" + lado] = 0.066
        P["cod" + lado] = (sg * (hom + 0.03), 0.04, 1.13); R["cod" + lado] = 0.045
        P["mun" + lado] = (sg * (hom + 0.035), -0.01, 0.88); R["mun" + lado] = 0.03
        P["mano" + lado] = (sg * (hom + 0.04), -0.015, 0.79); R["mano" + lado] = 0.042
        P["cad" + lado] = (sg * cad, 0, 0.90); R["cad" + lado] = 0.115 if mujer else 0.105
        P["rod" + lado] = (sg * (cad - 0.005), -0.015, 0.50); R["rod" + lado] = 0.058
        P["pant" + lado] = (sg * (cad - 0.006), 0.0, 0.33); R["pant" + lado] = 0.06 if mujer else 0.062
        P["tob" + lado] = (sg * (cad - 0.008), 0.01, 0.085); R["tob" + lado] = 0.045
        P["pie" + lado] = (sg * (cad - 0.006), -0.13, 0.035); R["pie" + lado] = 0.05
    P = {k: Vector(v) * s for k, v in P.items()}
    R = {k: v * s for k, v in R.items()}
    A = [("pelvis", "cintura"), ("cintura", "pecho"), ("pecho", "cuello"), ("cuello", "nuca")]
    for l in "ID":
        A += [("pecho", "clav" + l), ("clav" + l, "hom" + l), ("hom" + l, "cod" + l), ("cod" + l, "mun" + l), ("mun" + l, "mano" + l),
              ("pelvis", "cad" + l), ("cad" + l, "rod" + l), ("rod" + l, "pant" + l), ("pant" + l, "tob" + l), ("tob" + l, "pie" + l)]
    return P, R, A


# huesos: nombre, desde, hasta, padre
HUESOS = [("cadera", "pelvis", "cintura", None), ("espalda", "cintura", "pecho", "cadera"), ("cuello", "pecho", "nuca", "espalda")]
for _l in "ID":
    HUESOS += [("brazo" + _l, "hom" + _l, "cod" + _l, "espalda"), ("antebrazo" + _l, "cod" + _l, "mun" + _l, "brazo" + _l),
               ("mano" + _l, "mun" + _l, "mano" + _l, "antebrazo" + _l),
               ("muslo" + _l, "cad" + _l, "rod" + _l, "cadera"), ("pierna" + _l, "rod" + _l, "tob" + _l, "muslo" + _l),
               ("pie" + _l, "tob" + _l, "pie" + _l, "pierna" + _l)]


def _dist_seg(p, a, b):
    ab = b - a
    t = np.clip(((p - a) @ ab) / max(ab @ ab, 1e-9), 0, 1)
    return np.linalg.norm(p - (a + t[:, None] * ab), axis=1)


def persona(nombre, pos=(0, 0, 0), giro=0.0, mujer=False, alto=1.70, ropa=None, pelo="gente.pelo_corto", piel=(0.72, 0.52, 0.40),
            pelo_color=(0.05, 0.035, 0.025), semilla=1):
    rng = random.Random(semilla)
    ropa = dict(dict(arriba=(0.25, 0.38, 0.32), abajo=(0.12, 0.15, 0.24), zapatos=(0.08, 0.07, 0.07), chaqueta=False, falda=False, mochila=None), **(ropa or {}))
    P, R, A = _esqueleto(mujer, alto)
    s = alto / 1.70
    if ropa["chaqueta"]:
        for k in R:
            if k[:3] in ("pec", "cin", "hom", "cla", "cod"):
                R[k] *= 1.10
    claves = list(P)
    me = bpy.data.meshes.new(nombre)
    me.from_pydata([P[k] for k in claves], [(claves.index(a), claves.index(b)) for a, b in A], [])
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.modifiers.new("piel", "SKIN")
    for i, k in enumerate(claves):
        ancho = R[k]
        prof = R[k] * (0.80 if k in ("pecho", "cintura", "pelvis") else 0.92)
        if k.startswith("pie"):
            prof = R[k] * 0.7
        me.skin_vertices[0].data[i].radius = (ancho, prof)
    me.skin_vertices[0].data[0].use_root = True
    ob.modifiers.new("suave", "SUBSURF").levels = 2
    bpy.context.view_layer.objects.active = ob
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    # materiales por zona
    mats = [_mat(nombre + "_arriba", ropa["arriba"]), _mat(nombre + "_abajo", ropa["abajo"]), _mat(nombre + "_zapatos", ropa["zapatos"], 0.5),
            _mat(nombre + "_piel", piel, 0.55, tela=False)]
    for m in mats:
        ob.data.materials.append(m)
    manga = 0.90 * s if ropa["chaqueta"] else (1.20 * s if not mujer else 1.30 * s)
    for poly in ob.data.polygons:
        x, y, z = poly.center
        if z < 0.10 * s:
            poly.material_index = 2
        elif abs(x) > 0.15 * s and z > 0.75 * s:
            poly.material_index = 0 if z > manga else 3
        elif z > 1.47 * s:
            poly.material_index = 3
        elif z < (0.86 * s if ropa["chaqueta"] else 0.93 * s):
            poly.material_index = 1
        else:
            poly.material_index = 0
    ob.data.shade_smooth()
    # falda: un cono de tela sobre las piernas
    extra = []
    if ropa["falda"]:
        bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=0.24 * s, radius2=0.16 * s, depth=0.42 * s, location=(0, 0, 0.74 * s), end_fill_type='NOTHING')
        f = bpy.context.object; f.data.materials.append(mats[1]); f.data.shade_smooth(); extra.append(("cadera", f))
    if ropa["mochila"]:
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0.16 * s, 1.20 * s))
        mo = bpy.context.object; mo.scale = (0.30 * s, 0.14 * s, 0.40 * s)
        bv = mo.modifiers.new("b", "BEVEL"); bv.width = 0.05; bv.segments = 4
        mo.data.materials.append(_mat(nombre + "_mochila", ropa["mochila"], 0.6)); mo.data.shade_smooth(); extra.append(("espalda", mo))
    # esqueleto
    arm = bpy.data.armatures.new(nombre + "_esq")
    ao = bpy.data.objects.new(nombre + "_esq", arm)
    bpy.context.scene.collection.objects.link(ao)
    bpy.context.view_layer.objects.active = ao
    bpy.ops.object.mode_set(mode='EDIT')
    for n, a, b, padre in HUESOS:
        e = arm.edit_bones.new(n)
        e.head = P[a]; e.tail = P[b] if (P[b] - P[a]).length > 1e-3 else P[a] + Vector((0, -0.05, 0))
        if n.startswith("mano"):
            e.tail = P[a] + (P[b] - P[a]) * 1.8
        e.roll = 0
        if padre:
            e.parent = arm.edit_bones[padre]
            e.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    # pesos: cada punto sigue a los dos huesos más cercanos
    V = np.array([v.co[:] for v in ob.data.vertices])
    D = np.stack([_dist_seg(V, np.array(P[a]), np.array(P[b] if n[:4] != "mano" else P[a] + (P[b] - P[a]) * 1.8)) for n, a, b, _ in HUESOS], 1)
    # el centro del cuerpo no sigue a los brazos ni las piernas de más
    W = 1.0 / np.maximum(D, 0.004) ** 6
    idx = np.argsort(-W, 1)[:, :2]
    grupos = [ob.vertex_groups.new(name=n) for n, *_ in HUESOS]
    for i in range(len(V)):
        w = W[i, idx[i]]; w = w / w.sum()
        for j, ww in zip(idx[i], w):
            grupos[j].add([i], float(ww), 'REPLACE')
    md = ob.modifiers.new("esq", "ARMATURE"); md.object = ao
    ob.parent = ao
    bpy.context.view_layer.update()
    for hueso, o in extra:
        mw = o.matrix_world.copy()
        o.parent = ao; o.parent_type = 'BONE'; o.parent_bone = hueso
        bpy.context.view_layer.update()
        o.matrix_world = mw
    # cabeza, ojos, cejas y pelo del juego, pegados al hueso del cuello
    piezas = ["gente.cabeza", "gente.ojos", "gente.cejas_finas" if mujer else "gente.cejas_gruesas"] + ([pelo] if pelo else [])
    for pid in piezas:
        raiz, objs = poner(pid, 0, 0, H_CABEZA * s, 180, s)
        for o in objs:
            for sl in o.material_slots:
                mm = sl.material
                if mm and "pelo" in mm.name:
                    from kit import mat_color
                    mat_color([o], "pelo", pelo_color)
                if mm and "piel" in mm.name:
                    from kit import mat_color
                    mat_color([o], "piel", piel)
        bpy.context.view_layer.update()
        mw = raiz.matrix_world.copy()
        raiz.parent = ao; raiz.parent_type = 'BONE'; raiz.parent_bone = "cuello"
        bpy.context.view_layer.update()
        raiz.matrix_world = mw
    ao.location = pos; ao.rotation_euler = (0, 0, math.radians(giro))
    return ao


def curvas(ob):
    """Las curvas de animación de un objeto (sirve con las acciones por capas de Blender 4.4+)."""
    if not ob.animation_data or not ob.animation_data.action:
        return []
    act = ob.animation_data.action
    try:
        return list(act.fcurves)
    except AttributeError:
        out = []
        for layer in act.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:
                    out += list(cb.fcurves)
        return out


def caminar(ao, desde=1, ciclo=32, velocidad=1.04, fase=0.0, cuadros=240, alto=1.70, correr=False):
    """Ciclo de caminata (o trote): piernas y brazos van y vuelven, la cadera sube y baja; el cuerpo avanza
    en línea recta a velocidad pareja."""
    import math as m
    pb = ao.pose.bones
    for b in pb:
        b.rotation_mode = 'XYZ'
    muslo, rod, brazo, ante0, salto = (38, 85, 34, 75, 0.05) if correr else (24, 48, 24, 14, 0.018)
    n = 8
    for i in range(n + 1):
        t = i / n
        a = 2 * m.pi * (t + fase)
        f = desde + t * ciclo
        for l, sg in (("I", 1), ("D", -1)):
            ph = a + (0 if sg > 0 else m.pi)
            pb["muslo" + l].rotation_euler.x = m.radians(muslo) * m.sin(ph)
            fl = max(0, m.sin(ph + 1.2))
            pb["pierna" + l].rotation_euler.x = -m.radians(8 + rod * fl ** 2)
            pb["pie" + l].rotation_euler.x = m.radians(10) * m.sin(ph - 0.8)
            pb["brazo" + l].rotation_euler.x = -m.radians(brazo) * m.sin(ph)
            pb["brazo" + l].rotation_euler.y = 0
            pb["brazo" + l].rotation_euler.z = sg * m.radians(4)
            pb["antebrazo" + l].rotation_euler.x = -m.radians(ante0 + 10 * max(0, -m.sin(ph)))
            for hb in ("muslo", "pierna", "pie", "brazo", "antebrazo"):
                pb[hb + l].keyframe_insert("rotation_euler", frame=f)
        pb["cadera"].location = (0, 0, salto * abs(m.cos(a)) * (alto / 1.7))
        pb["cadera"].rotation_euler = (0, m.radians(3) * m.sin(a), m.radians(4) * m.sin(a))
        pb["espalda"].rotation_euler = (m.radians(8 if correr else 3), 0, -m.radians(6) * m.sin(a))
        pb["cadera"].keyframe_insert("location", frame=f)
        pb["cadera"].keyframe_insert("rotation_euler", frame=f)
        pb["espalda"].keyframe_insert("rotation_euler", frame=f)
    for fc in curvas(ao):
        fc.modifiers.new('CYCLES')
    d = Vector((0, -1, 0)); d.rotate(ao.rotation_euler)
    p0 = ao.location.copy()
    ao.keyframe_insert("location", frame=desde)
    ao.location = p0 + d * velocidad * (cuadros / 24.0)
    ao.keyframe_insert("location", frame=desde + cuadros)
    ao.location = p0
    for fc in curvas(ao):
        if fc.data_path == "location":
            for k in fc.keyframe_points:
                k.interpolation = 'LINEAR'
            fc.extrapolation = 'LINEAR'


def quieto_vivo(ao, periodo=240, semilla=0):
    """De pie y vivo: respira, cambia el peso de pierna y mira a un lado de vez en cuando. Se repite justo
    cada `periodo` cuadros, así el video da la vuelta sin saltos."""
    import math as m
    rng = random.Random(semilla)
    pose_quieta(ao, semilla)
    pb = ao.pose.bones
    base = {k: pb[k].rotation_euler.copy() for k in ("cadera", "espalda", "cuello", "brazoI", "brazoD")}
    f0 = rng.random()
    for i in range(13):
        t = i / 12
        a = 2 * m.pi * (t + f0)
        f = 1 + t * periodo
        pb["cadera"].rotation_euler.z = base["cadera"].z + m.radians(3) * m.sin(a)
        pb["espalda"].rotation_euler.x = base["espalda"].x + m.radians(1.2) * m.sin(4 * a)  # respira
        pb["cuello"].rotation_euler.z = m.radians(18) * m.sin(2 * a) * (1 if semilla % 2 else -1)
        pb["cuello"].rotation_euler.x = m.radians(4) * m.sin(a)
        pb["brazoI"].rotation_euler.x = base["brazoI"].x + m.radians(3) * m.sin(2 * a + 1)
        for k in ("cadera", "espalda", "cuello", "brazoI"):
            pb[k].keyframe_insert("rotation_euler", frame=f)
    for fc in curvas(ao):
        fc.modifiers.new('CYCLES')


def pose_quieta(ao, semilla=0):
    """De pie, natural: peso en una pierna, brazos sueltos."""
    rng = random.Random(semilla)
    pb = ao.pose.bones
    for b in pb:
        b.rotation_mode = 'XYZ'
    pb["cadera"].rotation_euler = (0, math.radians(3), math.radians(rng.uniform(-5, 5)))
    pb["muslo" + "I"].rotation_euler.x = math.radians(4)
    pb["pierna" + "I"].rotation_euler.x = -math.radians(8)
    for l, sg in (("I", 1), ("D", -1)):
        pb["brazo" + l].rotation_euler = (math.radians(rng.uniform(-6, 6)), 0, sg * math.radians(3))
        pb["antebrazo" + l].rotation_euler.x = -math.radians(rng.uniform(8, 25))


if __name__ == "__main__":
    from kit import *
    c.escena_vacia()
    cielo(fuerza=0.6); sol(2.5, elev=30, az=-30, color=(1, 0.9, 0.8))
    piso((0.35, 0.34, 0.32))
    gente = [
        persona("p1", (-1.2, 0, 0), 0, False, 1.74, dict(arriba=(0.10, 0.17, 0.30), abajo=(0.13, 0.13, 0.14), chaqueta=True), "gente.pelo_corto", (0.62, 0.43, 0.32)),
        persona("p2", (0, 0, 0), 0, True, 1.60, dict(arriba=(0.62, 0.30, 0.22), abajo=(0.16, 0.20, 0.30), mochila=(0.15, 0.15, 0.16)), "gente.pelo_largo", (0.80, 0.60, 0.48), (0.10, 0.06, 0.03)),
        persona("p3", (1.2, 0, 0), 0, True, 1.65, dict(arriba=(0.85, 0.82, 0.75), abajo=(0.30, 0.22, 0.20), falda=True), "gente.pelo_mono", (0.55, 0.38, 0.28)),
    ]
    caminar(gente[0], cuadros=1)
    pose_quieta(gente[1], 2)
    caminar(gente[2], fase=0.25, cuadros=1)
    bpy.context.scene.frame_set(9)
    camara((0.8, -5.5, 1.5), (0, 0, 1.0), lente=40, ancho=640, alto=560, muestras=32)
    foto("/tmp/menu_video/T_gente.png")

import os
"""Árbol de alta definición para el video del menú: ramas que se dividen (curvas afinadas) y miles de hojas
con forma real. Tipos: "platano" (plátano oriental, el árbol de las veredas de Santiago, corteza
manchada) y "jacaranda" (copa ancha y más rala, hojas finas)."""
import sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix, Quaternion

_TEX = {}


def _textura_hoja(tipo):
    if tipo in _TEX:
        return _TEX[tipo]
    n = 256
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (x - n / 2) / (n / 2)
    v = (y - n * 0.12) / (n * 0.8)          # el tallo abajo
    r = np.hypot(u, v); th = np.arctan2(u, v)
    if tipo == "platano":
        # hoja palmeada de 5 lóbulos
        borde = 0.55 + 0.38 * np.abs(np.cos(2.5 * th)) ** 0.7
        borde *= np.where(np.abs(th) < 2.2, 1.0, 0.0)
        a = (r < borde).astype(np.float32)
        venas = np.zeros_like(r)
        for k in (-2, -1, 0, 1, 2):
            ang = k * 0.62
            venas += np.exp(-((th - ang) * r * 30) ** 2) * (r < borde)
    else:
        # foliolo alargado
        a = (((u / 0.33) ** 2 + ((v - 0.45) / 0.55) ** 2) < 1).astype(np.float32)
        venas = np.exp(-(u * 40) ** 2) * a
    tallo = ((np.abs(u) < 0.025) & (v < 0.05) & (v > -0.15)).astype(np.float32)
    a = np.clip(a + tallo, 0, 1)
    col = np.zeros((n, n, 4), np.float32)
    base = np.array([0.20, 0.34, 0.08]) if tipo == "platano" else np.array([0.22, 0.36, 0.10])
    sombra = 1.0 - 0.25 * np.clip(r, 0, 1)
    for i in range(3):
        col[..., i] = base[i] * sombra * (1 - 0.35 * np.clip(venas, 0, 1)) + 0.25 * np.clip(venas, 0, 1) * (0.55, 0.62, 0.30)[i]
    col[..., 3] = a
    img = bpy.data.images.new("hoja_" + tipo, n, n, alpha=True)
    img.pixels = col[::-1].ravel()
    img.pack()
    _TEX[tipo] = img
    return img


def _mat_hoja(tipo):
    m = bpy.data.materials.new("hoja_" + tipo)
    m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = _textura_hoja(tipo)
    at = N.new("ShaderNodeAttribute"); at.attribute_name = "tono"
    mul = N.new("ShaderNodeMix"); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
    L.new(t.outputs["Color"], mul.inputs[6]); L.new(at.outputs["Color"], mul.inputs[7])
    L.new(mul.outputs[2], b.inputs["Base Color"])
    L.new(t.outputs["Alpha"], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.55
    # luz que atraviesa la hoja a contraluz
    b.inputs["Subsurface Weight"].default_value = 0.0
    b.inputs["Transmission Weight"].default_value = 0.0
    tr = N.new("ShaderNodeBsdfTranslucent")
    L.new(mul.outputs[2], tr.inputs["Color"])
    mix = N.new("ShaderNodeMixShader"); mix.inputs[0].default_value = 0.28
    out = N["Material Output"]
    # el alfa también para la parte translúcida
    tp = N.new("ShaderNodeBsdfTransparent")
    mix2 = N.new("ShaderNodeMixShader")
    L.new(b.outputs[0], mix.inputs[1]); L.new(tr.outputs[0], mix.inputs[2])
    L.new(t.outputs["Alpha"], mix2.inputs[0]); L.new(tp.outputs[0], mix2.inputs[1]); L.new(mix.outputs[0], mix2.inputs[2])
    L.new(mix2.outputs[0], out.inputs["Surface"])
    return m


def _mat_corteza(tipo):
    m = bpy.data.materials.new("corteza_" + tipo)
    m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    b = N["Principled BSDF"]
    co = N.new("ShaderNodeTexCoord")
    vo = N.new("ShaderNodeTexVoronoi"); vo.inputs["Scale"].default_value = 3.0 if tipo == "platano" else 9.0
    no = N.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 6; no.inputs["Detail"].default_value = 10
    L.new(co.outputs["Object"], vo.inputs["Vector"]); L.new(co.outputs["Object"], no.inputs["Vector"])
    rampa = N.new("ShaderNodeValToRGB")
    e = rampa.color_ramp.elements
    if tipo == "platano":  # parches que se descascaran: crema, oliva, gris y café
        rampa.color_ramp.interpolation = 'CONSTANT'
        e[0].color = (0.30, 0.27, 0.21, 1); e[1].position = 0.75; e[1].color = (0.55, 0.52, 0.40, 1)
        e.new(0.25).color = (0.40, 0.41, 0.29, 1); e.new(0.5).color = (0.48, 0.46, 0.38, 1)
        dist = N.new("ShaderNodeVectorMath"); dist.operation = 'ADD'
        L.new(co.outputs["Object"], dist.inputs[0]); L.new(no.outputs["Color"], dist.inputs[1])
        L.new(dist.outputs[0], vo.inputs["Vector"])
        sep = N.new("ShaderNodeSeparateColor")
        L.new(vo.outputs["Color"], sep.inputs[0]); L.new(sep.outputs[0], rampa.inputs[0])
    else:
        e[0].color = (0.10, 0.08, 0.07, 1); e[1].color = (0.24, 0.20, 0.17, 1)
        L.new(vo.outputs["Distance"], rampa.inputs[0])
    mix = N.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 0.6
    L.new(rampa.outputs[0], mix.inputs[6]); L.new(no.outputs["Color"], mix.inputs[7])
    L.new(mix.outputs[2], b.inputs["Base Color"])
    bump = N.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.4
    L.new(no.outputs["Fac"], bump.inputs["Height"]); L.new(bump.outputs[0], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.9
    return m


def arbol(nombre="arbol", pos=(0, 0, 0), tipo="platano", alto=11.0, semilla=1, hojas=1.0):
    rng = random.Random(semilla)
    P = dict(platano=dict(prof=6, ang=(28, 52), hijos=(2, 4), largo=0.70, radio=0.66, subir=0.05, tronco=0.36, copa_desde=0.28),
             jacaranda=dict(prof=6, ang=(30, 55), hijos=(2, 3), largo=0.74, radio=0.60, subir=0.02, tronco=0.30, copa_desde=0.30))[tipo]
    cu = bpy.data.curves.new(nombre + "_ramas", "CURVE")
    cu.dimensions = '3D'; cu.bevel_depth = 1.0; cu.bevel_resolution = 4; cu.use_fill_caps = True
    puntas = []

    def rama(p0, d, largo, radio, nivel):
        pasos = 5
        sp = cu.splines.new('POLY'); sp.points.add(pasos); sp.use_smooth = True
        p = Vector(p0); d = d.normalized()
        for i in range(pasos + 1):
            t = i / pasos
            sp.points[i].co = (*p, 1)
            sp.points[i].radius = radio * (1 - 0.35 * t)
            # se curva un poco, al azar, y busca la luz
            d = (d + Vector((rng.uniform(-.18, .18), rng.uniform(-.18, .18), rng.uniform(-.08, .1) + P["subir"]))).normalized()
            p = p + d * (largo / pasos)
            if nivel >= 3 and i >= 1:
                puntas.append((p.copy(), nivel, d.copy()))
        if nivel >= P["prof"] or radio < 0.012:
            puntas.append((p.copy(), nivel + 1, d.copy()))
            return
        n = rng.randint(*P["hijos"])
        eje = d.orthogonal().normalized()
        for k in range(n):
            ang = math.radians(rng.uniform(*P["ang"]))
            gir = Quaternion(d, 2 * math.pi * k / n + rng.uniform(-.5, .5))
            nd = (Quaternion(gir @ eje, ang) @ d)
            rama(p, nd, largo * P["largo"] * rng.uniform(0.85, 1.1), radio * P["radio"], nivel + 1)

    # tronco: sube recto hasta donde abre la copa
    h_tronco = alto * P["copa_desde"]
    rama(Vector(pos), Vector((rng.uniform(-.04, .04), rng.uniform(-.04, .04), 1)), h_tronco, P["tronco"], 0) if False else None
    sp = cu.splines.new('POLY'); sp.points.add(3); sp.use_smooth = True
    for i in range(4):
        z = h_tronco * i / 3
        sp.points[i].co = (pos[0] + rng.uniform(-.05, .05) * i, pos[1] + rng.uniform(-.05, .05) * i, pos[2] + z, 1)
        sp.points[i].radius = P["tronco"] * (1.25 - 0.25 * i / 3) if i else P["tronco"] * 1.45
    base = Vector(sp.points[3].co[:3])
    for k in range(3):
        a = 2 * math.pi * k / 3 + rng.uniform(-.4, .4)
        d = Vector((math.cos(a) * 0.55, math.sin(a) * 0.55, 1))
        rama(base, d, alto * 0.30, P["tronco"] * 0.62, 1)
    ob = bpy.data.objects.new(nombre + "_ramas", cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(_mat_corteza(tipo))

    # hojas: grupos alrededor de cada punta
    bm = bmesh.new()
    tono = bm.loops.layers.color.new("tono")
    tam = 0.20 if tipo == "platano" else 0.07
    por_punta = int((16 if tipo == "platano" else 40) * hojas)
    for p, nivel, d in puntas:
        if nivel < 3:
            continue
        c_t = (rng.uniform(0.75, 1.15), rng.uniform(0.85, 1.12), rng.uniform(0.7, 1.0), 1)
        for _ in range(por_punta):
            off = Vector((rng.gauss(0, .35), rng.gauss(0, .35), rng.gauss(0.05, .25)))
            c0 = p + off
            q = Quaternion((rng.random() - .5, rng.random() - .5, rng.random() - .5, rng.random() - .5)).normalized()
            # las hojas tienden a mirar hacia arriba
            n = (q @ Vector((0, 0, 1)))
            if n.z < 0:
                q = Quaternion((1, 0, 0), math.pi) @ q
            s = tam * rng.uniform(0.75, 1.25)
            vx = q @ Vector((s, 0, 0)); vy = q @ Vector((0, s * 1.15, 0))
            vs = [bm.verts.new(c0 - vx - vy * 0.15), bm.verts.new(c0 + vx - vy * 0.15), bm.verts.new(c0 + vx + vy), bm.verts.new(c0 - vx + vy)]
            f = bm.faces.new(vs)
            jit = rng.uniform(0.85, 1.12)
            for lp in f.loops:
                lp[tono] = (c_t[0] * jit, c_t[1] * jit, c_t[2] * jit, 1)
    me = bpy.data.meshes.new(nombre + "_hojas")
    bm.to_mesh(me); bm.free()
    uv = me.uv_layers.new()
    for poly in me.polygons:
        for j, li in enumerate(poly.loop_indices):
            uv.data[li].uv = ((0, 0), (1, 0), (1, 1), (0, 1))[j]
    oh = bpy.data.objects.new(nombre + "_hojas", me)
    bpy.context.scene.collection.objects.link(oh)
    oh.data.materials.append(_mat_hoja(tipo))
    return ob, oh


if __name__ == "__main__":
    from kit import *
    c.escena_vacia()
    from realismo import cielo_real, pasto
    cielo_real(25, -40, 0.25)
    sol(3.5, elev=25, az=-40, color=(1, 0.85, 0.7))
    piso((0.2, 0.3, 0.12)); pasto(bpy.data.materials[-1])
    arbol("a1", (0, 0, 0), "platano", 11, 3)
    arbol("a2", (9, -6, 0), "jacaranda", 8, 4)
    camara((4, 26, 4.5), (3, 0, 5.5), lente=35, ancho=640, alto=640, muestras=48)
    foto("/tmp/menu_video/T_arbol.png")

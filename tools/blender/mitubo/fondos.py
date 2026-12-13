"""Fondos de las miniaturas de MiTubo (pedido de Isaias del 11-12-2026: que se vean como el boceto v3).

Cada tema tiene su rincón de la pieza, como lo graba el celular en el trípode: el muro de atrás con
su repisa, su luz y las cosas de ese tema a los lados. La persona va al medio: Unity la pone encima
con su misma cara y cuerpo del 3D (MiTuboScreen.cs, Thumbnail). Uso:

    python3.13 tools/blender/mitubo/fondos.py [tema]

Sin tema arma los nueve. Salen en unity/Assets/MistakesLife/Resources/MiTubo/fondo.<tema>.jpg (se
renderiza en PNG y se pasa a JPG con Pillow para que pese poco).
"""
import importlib.util
import math
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.path.dirname(AQUI)
sys.path.insert(0, BLENDER)
sys.path.insert(0, os.path.join(BLENDER, "modelos"))
sys.path.insert(0, os.path.join(BLENDER, "menu"))
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
import comun as c  # noqa: E402
import barrio as b  # noqa: E402
from kit import camara, foto  # noqa: E402

SALIDA = os.path.join(BLENDER, "..", "..", "unity", "Assets", "MistakesLife", "Resources", "MiTubo")
TEMAS = ["cocina", "tecnologia", "humor", "musica", "viajes", "finanzas", "deporte", "juegos", "bienestar"]

# Colores del muro de cada tema (lineales de Blender): apagados, nunca de juguete.
MUROS = {
    "cocina": (0.42, 0.30, 0.20), "tecnologia": (0.16, 0.19, 0.24), "humor": (0.46, 0.36, 0.16),
    "musica": (0.22, 0.13, 0.17), "viajes": (0.26, 0.33, 0.36), "finanzas": (0.30, 0.31, 0.27),
    "deporte": (0.22, 0.30, 0.22), "juegos": (0.10, 0.11, 0.17), "bienestar": (0.40, 0.36, 0.28),
}

# Color de la tira de luz de atrás: el toque de cada tema.
LUCES = {
    "cocina": (1.0, 0.62, 0.30), "tecnologia": (0.30, 0.55, 1.0), "humor": (1.0, 0.80, 0.25),
    "musica": (0.85, 0.30, 0.90), "viajes": (0.35, 0.80, 0.95), "finanzas": (0.40, 0.95, 0.55),
    "deporte": (0.40, 1.0, 0.45), "juegos": (0.55, 0.30, 1.0), "bienestar": (1.0, 0.85, 0.60),
}

# Lo de cada tema en las dos repisas (izquierda y derecha de quien graba): (modelo, repisa, corrimiento en x).
# La persona tapa el medio; lo que se ve son los lados del muro, como en el boceto.
COSAS = {
    "cocina": [("escena.casa.dos_tazas", "izq", 0.0), ("mueble.cocina", "piso_der", 0.0)],
    "tecnologia": [("escena.casa.router", "izq", 0.0), ("escena.casa.notebook", "der", 0.0)],
    "humor": [("escena.casa.libreto_teatro", "izq", 0.0), ("mueble.planta", "piso_der", 0.0)],
    "musica": [("escena.casa.parlante", "izq", 0.0), ("escena.casa.guitarra", "piso_der", 0.0)],
    "viajes": [("escena.casa.postal_amigo_lejos", "izq", 0.0), ("escena.casa.maleta", "piso_der", 0.0)],
    "finanzas": [("escena.casa.libreta_ahorro", "izq", 0.0), ("escena.casa.cuentas", "der", 0.0)],
    "deporte": [("escena.casa.zapatillas", "izq", 0.0), ("escena.casa.pelota_futbol", "der", 0.0)],
    "juegos": [("escena.casa.parlante", "izq", 0.0), ("escena.casa.notebook", "der", 0.0)],
    "bienestar": [("escena.casa.velas", "izq", 0.0), ("mueble.planta", "piso_der", 0.0)],
}

# Las repisas (centro en Unity x, alto) y el muro de atrás.
REPISAS = {"izq": (-0.6, 1.05), "der": (1.2, 1.05)}
MURO_Z = 2.62


def poner(modelo, pos, giro=0, sobre=None):
    antes = set(bpy.data.objects)
    spec = importlib.util.spec_from_file_location("m", os.path.join(BLENDER, "modelos", modelo + ".py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    m.armar()
    nuevos = [o for o in bpy.data.objects if o not in antes and o.parent is None]
    p = c.unity(*pos)
    a = math.radians(giro)
    for o in nuevos:
        lx, ly, lz = o.location
        o.rotation_euler.z += a
        o.location = (lx * math.cos(a) - ly * math.sin(a) + p[0], lx * math.sin(a) + ly * math.cos(a) + p[1], lz + p[2])
    if sobre is None or not nuevos:
        return
    # Que apoye en la repisa: se mide lo más bajo de lo que se armó y se sube hasta el alto pedido.
    bpy.context.view_layer.update()
    puntos = [o.matrix_world @ Vector(v) for raiz in nuevos for o in [raiz, *raiz.children_recursive]
              if o.type == "MESH" for v in o.bound_box]
    bajo = min(q.z for q in puntos)
    centro_x = (min(q.x for q in puntos) + max(q.x for q in puntos)) / 2
    centro_y = (min(q.y for q in puntos) + max(q.y for q in puntos)) / 2
    for o in nuevos:
        o.location.z += sobre - bajo
        o.location.x += p[0] - centro_x
        o.location.y += p[1] - centro_y


def emision(nombre, color, fuerza):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    n = mat.node_tree.nodes
    e = n.new("ShaderNodeEmission")
    e.inputs[1].default_value = fuerza
    e.inputs[0].default_value = (*color, 1)
    mat.node_tree.links.new(e.outputs[0], n["Material Output"].inputs[0])
    return mat


def fondo(tema):
    c.escena_vacia()
    b.sala((0.30, 0.24, 0.18), MUROS[tema], alto=2.4)
    madera = (0.45, 0.32, 0.20)
    for lado, (x, alto) in REPISAS.items():
        b.caja("Repisa " + lado, (x, alto, MURO_Z), (0.8, 0.03, 0.22), madera)
    b.caja("Marco", (-0.62, 1.55, MURO_Z + 0.1), (0.36, 0.46, 0.02), (0.06, 0.06, 0.07))
    b.caja("Cuadro", (-0.62, 1.55, MURO_Z + 0.08), (0.3, 0.4, 0.01), tuple(min(1.0, x * 0.5 + 0.25) for x in LUCES[tema]))
    b.caja("Tira de luz", (0.3, 1.82, MURO_Z + 0.11), (3.4, 0.02, 0.02), emision("Tira", LUCES[tema], 10))
    for modelo, repisa, corrimiento in COSAS[tema]:
        if repisa == "piso_der":
            poner(modelo, (1.2 + corrimiento, 0, MURO_Z - 0.3), 0, sobre=0.0)
        else:
            x, alto = REPISAS[repisa]
            poner(modelo, (x + corrimiento, 0, MURO_Z - 0.02), 0, sobre=alto + 0.015)

    luz = bpy.data.lights.new("Aro", "AREA")
    luz.energy = 30
    luz.size = 1.0
    luz.color = (1, 0.97, 0.92)
    objeto = bpy.data.objects.new("Aro", luz)
    objeto.location = (-0.3, -0.4, 1.5)
    objeto.rotation_euler = (math.radians(-80), 0, 0)
    bpy.context.scene.collection.objects.link(objeto)
    relleno = bpy.data.lights.new("Relleno", "AREA")
    relleno.energy = 55
    relleno.size = 3
    relleno.color = (1, 0.92, 0.82)
    objeto2 = bpy.data.objects.new("Relleno", relleno)
    objeto2.location = (1.5, 0.5, 2.3)
    bpy.context.scene.collection.objects.link(objeto2)

    # Como el plano medio del boceto: el celular en el trípode, a 1,35 m de quien graba.
    x0, y0, cara = -0.3, -1.9, 1.36
    camara((x0 + 0.05, y0 + 1.35, cara - 0.05), (x0 - 0.05, y0, cara - 0.15), lente=30, ancho=640, alto=360, muestras=48)
    for o in list(bpy.data.objects):
        if o.name == "Piso.001":
            bpy.data.objects.remove(o)
    os.makedirs(SALIDA, exist_ok=True)
    png = os.path.join(SALIDA, "fondo." + tema + ".png")
    foto(png)
    from PIL import Image
    Image.open(png).convert("RGB").save(png[:-4] + ".jpg", quality=88)
    os.remove(png)


if __name__ == "__main__":
    for tema in (sys.argv[1:] or TEMAS):
        fondo(tema)

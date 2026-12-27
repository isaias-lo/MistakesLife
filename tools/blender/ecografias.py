"""Las ecografías de "Tu embarazo" (D8-5c, idea 83): una por mes, del 2 al 9, cada vez más grande.

La guagua se esculpe en Blender con bolas que se funden (metaballs), con las proporciones reales de cada
mes: al segundo mes la cabeza es casi la mitad del largo y al noveno un cuarto; los brazos y las piernas
crecen hasta alcanzar al cuerpo. Se mira de perfil, acostada de espaldas, como en la ecografía de verdad.
Después la foto pasa a lo que muestra el aparato: el abanico del ultrasonido, el líquido negro alrededor,
el brillo donde rebota el sonido (los bordes) y el grano. No lleva letras: el mes lo escribe el juego.

Uso (con el Python que tiene bpy y Pillow):
    python tools/blender/ecografias.py          # las ocho
    python tools/blender/ecografias.py 5        # solo la del mes 5

Quedan en unity/Assets/MistakesLife/Resources/Ecografias/mes_<n>.jpg (4:3).
"""

import math
import os
import sys
import tempfile

import bpy
import numpy as np
from PIL import Image, ImageFilter

AQUI = os.path.dirname(os.path.abspath(__file__))
DESTINO = os.path.normpath(os.path.join(AQUI, "..", "..", "unity", "Assets", "MistakesLife", "Resources", "Ecografias"))
ANCHO, ALTO = 1024, 768

# Por mes: cuánto de la foto ocupa, radio de la cabeza, largo del tronco, grosor del tronco y largo de las extremidades
# (en la misma unidad: el largo de coronilla a cola es cerca de 2).
MESES = {
    2: (0.34, 0.50, 0.75, 0.33, 0.22),
    3: (0.52, 0.47, 0.95, 0.31, 0.48),
    4: (0.68, 0.43, 1.05, 0.31, 0.68),
    5: (0.80, 0.41, 1.10, 0.33, 0.78),
    6: (0.90, 0.40, 1.12, 0.36, 0.82),
    7: (0.98, 0.40, 1.12, 0.39, 0.84),
    8: (1.06, 0.40, 1.12, 0.42, 0.84),
    9: (1.12, 0.41, 1.12, 0.45, 0.84),
}


def bolas(mes):
    """Las bolas (x a lo largo, y hacia el fondo, z arriba, radio) de la guagua de ese mes."""
    _, r, largo, grueso, brazo = MESES[mes]
    lista = []

    def tramo(a, b, ra, rb, n=6):
        for i in range(n):
            t = i / (n - 1)
            lista.append((*(a[k] + (b[k] - a[k]) * t for k in range(3)), ra + (rb - ra) * t))

    # La cabeza, mirando hacia arriba, con el mentón hacia el pecho. La nuca es más larga que la cara.
    cx, cz = -0.55 - r * 0.55, 0.12
    lista += [(cx, 0, cz, r), (cx - r * 0.28, 0, cz - r * 0.12, r * 0.92)]
    cara = min(1.0, max(0.0, (mes - 2) / 2.0))
    if cara > 0:
        lista += [
            (cx - r * 0.22, 0, cz + r * 0.62, r * 0.40),                      # frente
            (cx + r * 0.20, 0, cz + r * (0.80 + 0.22 * cara), r * 0.15),      # nariz
            (cx + r * 0.44, 0, cz + r * (0.74 + 0.10 * cara), r * 0.17),      # labios
            (cx + r * 0.70, 0, cz + r * 0.62, r * 0.20),                      # mentón
        ]
    # El cuello y el tronco, con la espalda curva y la guata hacia arriba.
    inicio = -0.42
    tramo((cx + r * 0.7, 0, cz - r * 0.12), (inicio + 0.12, 0, -0.06), r * 0.5, grueso * 0.8, 4)
    for i in range(8):
        t = i / 7
        curva = -0.10 - 0.10 * math.sin(math.pi * t) + 0.16 * t * t
        lista.append((inicio + largo * t, 0, curva, grueso * (0.82 + 0.30 * math.sin(math.pi * min(1, t * 1.05)) - 0.12 * t)))
    cola = (inicio + largo, 0, 0.0)
    # Brazo: hombro, codo y mano que sube hacia la cara. Dos, uno más al fondo.
    g = 0.085 + 0.045 * (mes - 2) / 7
    for lado in (-1, 1):
        fondo = lado * grueso * 0.75
        hombro = (inicio + 0.12, fondo, 0.05)
        codo = (inicio + 0.12 + brazo * 0.42, fondo * 1.1, 0.05 + brazo * 0.42)
        mano = (codo[0] - brazo * 0.52, fondo * 0.5 * (1 if lado < 0 else 1.4), codo[2] + brazo * 0.28 + 0.04 * lado)
        tramo(hombro, codo, g * 1.15, g)
        tramo(codo, mano, g, g * 0.85)
        if mes >= 4:
            lista.append((*mano, g * 1.15))
        # Pierna: la rodilla recogida hacia la guata y el pie abajo.
        cadera = (cola[0] - 0.08, fondo * 0.8, 0.02)
        rodilla = (cadera[0] + brazo * 0.30 + 0.05 * lado, fondo, cadera[2] + brazo * 0.62)
        pie = (rodilla[0] + brazo * 0.50, fondo * 0.7, rodilla[2] - brazo * 0.42 + 0.06 * lado)
        tramo(cadera, rodilla, g * 1.6, g * 1.2)
        tramo(rodilla, pie, g * 1.15, g * 0.9)
        if mes >= 4:
            lista.append((pie[0] + g * 0.5, pie[1], pie[2] + g * 1.0, g * 0.85))
            lista.append((pie[0] + g * 0.6, pie[1], pie[2] + g * 1.9, g * 0.65))
    return lista


def esculpir(mes):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    escena = bpy.context.scene
    meta = bpy.data.metaballs.new("Guagua")
    meta.resolution = meta.render_resolution = 0.028
    meta.threshold = 0.35
    obj = bpy.data.objects.new("Guagua", meta)
    escena.collection.objects.link(obj)
    for x, y, z, radio in bolas(mes):
        bola = meta.elements.new()
        bola.co = (x, y, z)
        bola.radius = radio * 1.45
        bola.stiffness = 2.2

    # Lo que rebota el sonido: brilla el borde y lo que mira al transductor (arriba); lo de adentro queda gris.
    mat = bpy.data.materials.new("Eco")
    mat.use_nodes = True
    n, l = mat.node_tree.nodes, mat.node_tree.links
    n.clear()
    capa = n.new("ShaderNodeLayerWeight")
    capa.inputs["Blend"].default_value = 0.35
    geo = n.new("ShaderNodeNewGeometry")
    sep = n.new("ShaderNodeSeparateXYZ")
    l.new(geo.outputs["Normal"], sep.inputs[0])
    arriba = n.new("ShaderNodeMath"); arriba.operation = "MULTIPLY_ADD"
    arriba.inputs[1].default_value = 0.26; arriba.inputs[2].default_value = 0.30
    l.new(sep.outputs["Z"], arriba.inputs[0])
    borde = n.new("ShaderNodeMath"); borde.operation = "MULTIPLY_ADD"
    borde.inputs[1].default_value = 0.42
    l.new(capa.outputs["Facing"], borde.inputs[0]); l.new(arriba.outputs[0], borde.inputs[2])
    emite = n.new("ShaderNodeEmission")
    l.new(borde.outputs[0], emite.inputs["Color"])
    sale = n.new("ShaderNodeOutputMaterial")
    l.new(emite.outputs[0], sale.inputs["Surface"])
    meta.materials.append(mat)

    cam = bpy.data.cameras.new("Camara")
    cam.type = "ORTHO"
    cam.ortho_scale = 3.7 / MESES[mes][0]
    camara = bpy.data.objects.new("Camara", cam)
    camara.location = (-0.05, -8, 0.15)
    camara.rotation_euler = (math.radians(90), 0, 0)
    escena.collection.objects.link(camara)
    escena.camera = camara
    escena.render.engine = "CYCLES"
    escena.cycles.samples = 16
    escena.render.film_transparent = True
    escena.view_settings.view_transform = "Raw"
    escena.render.resolution_x, escena.render.resolution_y = ANCHO, ALTO
    escena.render.image_settings.color_mode = "RGBA"
    ruta = os.path.join(tempfile.mkdtemp(), "eco.png")
    escena.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    return Image.open(ruta).convert("RGBA")


def borroso(a, radio):
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radio)), np.float32) / 255


def ecografia(mes):
    foto = np.asarray(esculpir(mes), np.float32) / 255
    cuerpo, alfa = foto[..., 0], foto[..., 3]
    rng = np.random.default_rng(100 + mes)
    yy, xx = np.mgrid[0:ALTO, 0:ANCHO].astype(np.float32)

    # El tejido alrededor y la bolsa de líquido, negra, que envuelve a la guagua.
    escala = MESES[mes][0]
    fx, fy = (xx - ANCHO * 0.51) / (ANCHO * (0.17 + 0.32 * escala)), (yy - ALTO * 0.53) / (ALTO * (0.15 + 0.30 * escala))
    # Las ondas de la pared: ruido chico agrandado en decimales (con 8 bits quedaban escalones).
    chico = Image.fromarray(rng.random((9, 12)).astype(np.float32), mode="F")
    ondas = np.asarray(chico.resize((ANCHO, ALTO), Image.BICUBIC), np.float32)
    ondas = (ondas - ondas.mean()) / (ondas.std() + 1e-6)
    distancia = np.sqrt(fx * fx + fy * fy) + ondas * 0.035
    fuera = np.clip((distancia - 0.96) / 0.10, 0, 1)
    vetas = borroso(rng.random((ALTO, ANCHO)).astype(np.float32), 9)
    vetas = np.clip(0.5 + (vetas - vetas.mean()) / (vetas.std() + 1e-6) * 0.16, 0, 1)
    pared = np.exp(-((distancia - 1.02) / 0.045) ** 2) * 0.30
    imagen = 0.035 + fuera * (0.10 + 0.22 * vetas) + pared
    suave = borroso(alfa, 2.2)
    imagen = imagen * (1 - suave) + borroso(cuerpo * alfa, 2.2) * (0.72 + 0.35 * vetas)

    # El grano del ultrasonido: manchitas que siguen el arco del abanico.
    grano = borroso(rng.random((ALTO, ANCHO)).astype(np.float32), 1.3)
    grano = (grano - grano.mean()) / grano.std()
    imagen *= np.clip(1 + 0.19 * grano, 0.3, 1.9)

    # El abanico: sale de un punto sobre la foto, y se apaga hacia el fondo.
    ox, oy = ANCHO / 2, -ALTO * 0.30
    radio = np.hypot(xx - ox, yy - oy)
    angulo = np.degrees(np.arctan2(xx - ox, yy - oy))
    dentro = np.clip((44 - np.abs(angulo)) / 0.6, 0, 1) * np.clip((radio - ALTO * 0.36) / 4, 0, 1) * np.clip((ALTO * 1.27 - radio) / 4, 0, 1)
    imagen *= dentro * (1.08 - 0.28 * np.clip((radio - ALTO * 0.36) / (ALTO * 0.9), 0, 1))

    gris = np.clip(imagen, 0, 1) ** 0.92
    color = np.stack([gris * 1.0, gris * 0.97, gris * 0.90], axis=-1) + np.array([0.030, 0.034, 0.040])
    # La escala de grises al costado, como en el aparato.
    barra = np.linspace(0.95, 0.05, 260)[:, None, None]
    color[60:320, 36:52] = barra
    return Image.fromarray((np.clip(color, 0, 1) * 255).astype(np.uint8))


if __name__ == "__main__":
    os.makedirs(DESTINO, exist_ok=True)
    for mes in [int(a) for a in sys.argv[1:]] or sorted(MESES):
        ruta = os.path.join(DESTINO, "mes_%d.jpg" % mes)
        ecografia(mes).save(ruta, quality=90)
        print("mes", mes, "->", ruta)

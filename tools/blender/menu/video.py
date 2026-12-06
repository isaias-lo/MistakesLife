import os
"""Video del menú A: un bucle de 15 segundos (360 cuadros, 24 por segundo) por mitad.

Para que el bucle dé la vuelta sin saltos: quien camina entra y sale de cuadro dentro de los 15 segundos
(o sale de detrás del paradero; la vereda de arriba muestra unos 15 m), los autos pasan de un borde al otro, quienes esperan se mueven con
ritmos que se repiten justo cada 360 cuadros y el viento mueve las hojas en un círculo de 360 cuadros.

Uso: python video.py rica|apretada <desde> <hasta> [ancho] [muestras]
"""
import sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from realismo2 import *
import gente_hd as G

T = 360


def viento(fuerza=0.05):
    """Mueve las hojas con un ruido que gira en círculo cada T cuadros: el cuadro 241 es igual al 1."""
    em = bpy.data.objects.new("viento", None); bpy.context.scene.collection.objects.link(em)
    for i, eje in enumerate(("cos", "sin")):
        d = em.driver_add("location", i).driver
        d.type = 'SCRIPTED'
        d.expression = f"0.6*{eje}(2*pi*frame/{T})"
    tex = bpy.data.textures.new("viento", "CLOUDS"); tex.noise_scale = 1.5
    for o in bpy.data.objects:
        if o.name.endswith("_hojas"):
            md = o.modifiers.new("viento", "DISPLACE")
            md.texture = tex; md.texture_coords = 'OBJECT'; md.texture_coords_object = em
            md.strength = fuerza; md.mid_level = 0.5


def auto_que_pasa(mid, color, y, x0, x1, giro):
    raiz, partes = poner(mid, x0, y, 0, giro)
    mat_color(partes, "pintura", color)
    raiz.keyframe_insert("location", frame=1)
    raiz.location.x = x1
    raiz.keyframe_insert("location", frame=1 + T)
    for fc in G.curvas(raiz):
        for k in fc.keyframe_points:
            k.interpolation = 'LINEAR'
    return raiz


def rica_video():
    c.escena_vacia(); random.seed(2)
    cielo_real(7, -50, 0.28)
    sol(3.2, elev=7, az=-50, color=(1, 0.74, 0.50))
    piso((0.20, 0.30, 0.12)); pasto(bpy.data.materials[-1])
    asfalto("calle", (0, 30, 0.0), (500, 9, 0.05))
    bloque("vereda1", (0, 25, 0.07), (500, 2.2, 0.14), (0.55, 0.53, 0.50), 0.9); variar(bpy.data.materials[-1])
    bloque("vereda2", (0, 35.2, 0.07), (500, 2.2, 0.14), (0.55, 0.53, 0.50), 0.9)
    cordillera(y=-1300, alto=520, color=(0.42, 0.46, 0.56))
    poner("vivienda.casa_piscina", 0, 0, 0)
    poner("vivienda.casa_piscina", -32, 0, 0)
    for x, y, g in ((-42, -55, 0), (-8, -95, 8), (34, -70, -6), (70, -120, 4), (-85, -130, 0), (110, -90, 0)):
        poner("vivienda.depto_amenities", x, y, 0, g)
    _, a1 = poner("barrio.auto", 8, 28.5, 0, 0); mat_color(a1, "pintura", (0.03, 0.04, 0.06))
    # un auto blanco pasa por la pista del frente (unos 28 km/h)
    auto_que_pasa("barrio.auto", (0.85, 0.85, 0.86), 31.5, 60, -40, 180)
    for i, (x, tipo, h) in enumerate(((-24, "platano", 12), (-10, "jacaranda", 8.5), (18, "platano", 11), (30, "platano", 12.5))):
        AR.arbol(f"arbol{i}", (x, 24.3, 0.14), tipo, h, 10 + i)
    for x in (-20, 12): poste_luz(x, 24.3, energia=0)
    cambiar_arboles(30, ((0, -40), 70))
    # dos personas se cruzan por la vereda: entran y salen de cuadro en los 10 segundos
    p1 = G.persona("m1", (-2.0, 34.7, 0.14), 90, True, 1.66, dict(arriba=(0.85, 0.82, 0.76), abajo=(0.20, 0.22, 0.30)), "gente.pelo_largo", PIELES[0], (0.12, 0.08, 0.05), 1)
    G.caminar(p1, velocidad=1.3, cuadros=T)  # de x=-2 a 17.5: fuera de cuadro al empezar y al terminar
    p2 = G.persona("h1", (16.5, 35.8, 0.14), -90, False, 1.78, dict(arriba=(0.12, 0.20, 0.32), abajo=(0.15, 0.15, 0.17), chaqueta=True), "gente.pelo_corto", PIELES[1], semilla=2)
    G.caminar(p2, velocidad=1.3, fase=0.4, cuadros=T)
    mejorar(todos())
    viento(0.06)
    cam = camara((12, 45, 3.6), (-1, 4, 6.2), lente=27)
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 22; cam.data.dof.aperture_fstop = 8


def apretada_video():
    c.escena_vacia(); random.seed(5)
    cielo_real(-1.5, -120, 0.6)
    bpy.context.scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    sol(0.6, elev=3, az=-120, color=(1, 0.5, 0.32))
    piso((0.28, 0.25, 0.20)); variar(bpy.data.materials[-1], 0.4, 2, 0.3)
    asfalto("calle", (0, 9, 0.0), (400, 7, 0.05))
    bloque("vereda", (0, 4.8, 0.07), (400, 1.6, 0.14), (0.42, 0.40, 0.38), 0.9); variar(bpy.data.materials[-1], 0.35)
    bloque("vereda2", (0, 13.3, 0.07), (400, 1.6, 0.14), (0.42, 0.40, 0.38), 0.9)
    x = -30; rnd = random.Random(5)
    while x < 34:
        mid = "barrio.almacen" if abs(x - 2.0) < 3 else rnd.choice(["barrio.casa_humilde", "barrio.casa_humilde", "barrio.casa_media"])
        _, n = poner(mid, x, 0, 0, 0); mat_color(n, "pintura", rnd.choice([(0.70, 0.42, 0.30), (0.55, 0.62, 0.66), (0.78, 0.70, 0.48), (0.48, 0.56, 0.42), (0.80, 0.55, 0.55)]))
        x += 5.6
    for x in (-40, 0, 40): poner("vivienda.depto_block", x, -30, 0, 0)
    poner("barrio.paradero", 9, 6.2, 0, 0)
    postes = [(-24, 4.3), (0, 4.3), (24, 4.3)]
    for px, py in postes: poste_luz(px, py, energia=700, color=(1, 0.58, 0.28))
    for i in range(len(postes) - 1):
        for dz in (7.0, 6.6, 6.2):
            cable((postes[i][0], postes[i][1] + 0.3, dz), (postes[i + 1][0], postes[i + 1][1] + 0.3, dz), 0.7)
    for k in range(3):
        cable((-30, 4.6, 6.8 - k * 0.3), (40, 14, 7.2 - k * 0.3), 1.2, 0.01)
    AR.arbol("arbolp", (19.5, 4.4, 0.14), "platano", 7.5, 21, hojas=0.8)
    # esperan la micro: se mueven poco, como quien espera
    e1 = G.persona("e1", (8.2, 6.9, 0.14), 180 - 15, False, 1.70, dict(arriba=(0.55, 0.25, 0.18), abajo=(0.20, 0.22, 0.30)), "gente.pelo_corto", PIELES[2], semilla=3)
    G.quieto_vivo(e1, T, 3)
    e2 = G.persona("e2", (10.2, 7.0, 0.14), 180 + 10, True, 1.58, dict(arriba=(0.20, 0.30, 0.45), abajo=(0.15, 0.15, 0.17), chaqueta=True), "gente.pelo_largo", PIELES[3], (0.06, 0.04, 0.03), 4)
    G.quieto_vivo(e2, T, 4)
    # alguien que vuelve del trabajo sale de detrás del paradero y cruza la calle hacia acá
    w1 = G.persona("w1", (9.4, 5.4, 0.14), 180 + 12, False, 1.68, dict(arriba=(0.65, 0.60, 0.20), abajo=(0.25, 0.22, 0.20), mochila=(0.12, 0.12, 0.13)), "gente.pelo_rapado", PIELES[4], semilla=5)
    G.caminar(w1, velocidad=1.25, cuadros=T)
    _, a = poner("barrio.auto", -14, 10.8, 0, 0); mat_color(a, "pintura", (0.55, 0.12, 0.10))
    # un auto pasa con las luces de la tarde
    auto_que_pasa("barrio.auto", (0.20, 0.24, 0.30), 7.6, -40, 60, 0)
    mejorar(todos(), noche=True)
    viento(0.04)
    cam = camara((3, 17.5, 1.65), (8, 0, 3.0), lente=26)
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 11; cam.data.dof.aperture_fstop = 5.6


if __name__ == "__main__":
    q = sys.argv[1]; a = int(sys.argv[2]); b = int(sys.argv[3])
    ancho = int(sys.argv[4]) if len(sys.argv) > 4 else 780
    muestras = int(sys.argv[5]) if len(sys.argv) > 5 else 24
    globals()[q + "_video"]()
    esc = bpy.context.scene
    esc.render.resolution_x = ancho; esc.render.resolution_y = int(ancho * 1000 / 1080)
    esc.cycles.samples = muestras; esc.cycles.use_denoising = True
    esc.render.use_persistent_data = True
    esc.render.fps = 24
    esc.frame_start = a; esc.frame_end = b
    esc.render.image_settings.file_format = 'PNG'
    esc.render.filepath = f"/tmp/menu_video/video/{q}/f_"
    esc.render.use_overwrite = False; esc.render.use_placeholder = True
    bpy.ops.render.render(animation=True)

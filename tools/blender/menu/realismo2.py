import os
"""Menú A, segunda pasada: árboles con ramas y hojas reales y personas que caminan (gente_hd)."""
import sys, random, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from realismo import *
import arbol_hd as AR
import gente_hd as G


def cambiar_arboles(semilla=30, solo_cerca=None):
    """Saca las copas de bolitas que traen los modelos del juego y pone árboles de verdad en su lugar."""
    bpy.context.view_layer.update()
    troncos = []
    for o in list(bpy.data.objects):
        n = o.name.split(".")[0]
        if n in ("Copa", "Rama", "Tronco"):
            if n == "Tronco":
                p = o.matrix_world.translation
                troncos.append((p.x, p.y))
            o.hide_render = True; o.hide_viewport = True
    rng = random.Random(semilla)
    for i, (x, y) in enumerate(troncos):
        if solo_cerca and (Vector((x, y)) - Vector(solo_cerca[0])).length > solo_cerca[1]:
            continue
        AR.arbol(f"jardin{i}", (x, y, 0), rng.choice(["platano", "jacaranda", "jacaranda"]), rng.uniform(6.5, 9), semilla + i, hojas=0.8)
    return len(troncos)

PIELES = [(0.80, 0.60, 0.48), (0.66, 0.46, 0.34), (0.55, 0.38, 0.28), (0.72, 0.52, 0.40), (0.45, 0.30, 0.22)]


def rica2(ruta, ancho=1080, alto=1000, muestras=96, cuadro=10):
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
    _, a2 = poner("barrio.auto", -14, 31.5, 0, 180); mat_color(a2, "pintura", (0.85, 0.85, 0.86))
    # árboles de vereda: plátanos orientales y un jacarandá
    for i, (x, tipo, h) in enumerate(((-24, "platano", 12), (-10, "jacaranda", 8.5), (18, "platano", 11), (30, "platano", 12.5))):
        AR.arbol(f"arbol{i}", (x, 24.3, 0.14), tipo, h, 10 + i)
    for x in (-20, 12): poste_luz(x, 24.3, energia=0)
    cambiar_arboles(30, ((0, -40), 70))
    # gente: una mujer que pasea, un hombre que camina hacia su auto
    p1 = G.persona("m1", (0.5, 34.7, 0.14), 90, True, 1.66, dict(arriba=(0.85, 0.82, 0.76), abajo=(0.20, 0.22, 0.30)), "gente.pelo_largo", PIELES[0], (0.12, 0.08, 0.05), 1)
    G.caminar(p1, fase=0.1)
    p2 = G.persona("h1", (6.5, 35.9, 0.14), 90, False, 1.78, dict(arriba=(0.12, 0.20, 0.32), abajo=(0.15, 0.15, 0.17), chaqueta=True), "gente.pelo_corto", PIELES[1], semilla=2)
    G.caminar(p2, fase=0.6)
    mejorar(todos())
    bpy.context.scene.frame_set(cuadro)
    cam = camara((12, 45, 3.6), (-1, 4, 6.2), lente=27, ancho=ancho, alto=alto, muestras=muestras)
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 22; cam.data.dof.aperture_fstop = 8
    foto(ruta)


def apretada2(ruta, ancho=1080, alto=1000, muestras=96, cuadro=10):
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
    # un árbol de vereda que plantó un vecino
    AR.arbol("arbolp", (19.5, 4.4, 0.14), "platano", 7.5, 21, hojas=0.8)
    # en el paradero: esperan la micro; otra persona vuelve del trabajo con mochila
    e1 = G.persona("e1", (8.2, 6.9, 0.14), 180 - 15, False, 1.70, dict(arriba=(0.55, 0.25, 0.18), abajo=(0.20, 0.22, 0.30)), "gente.pelo_corto", PIELES[2], semilla=3)
    G.pose_quieta(e1, 3)
    e2 = G.persona("e2", (10.2, 7.0, 0.14), 180 + 10, True, 1.58, dict(arriba=(0.20, 0.30, 0.45), abajo=(0.15, 0.15, 0.17), chaqueta=True), "gente.pelo_largo", PIELES[3], (0.06, 0.04, 0.03), 4)
    G.pose_quieta(e2, 4)
    w1 = G.persona("w1", (3.0, 5.1, 0.14), 90, False, 1.68, dict(arriba=(0.65, 0.60, 0.20), abajo=(0.25, 0.22, 0.20), mochila=(0.12, 0.12, 0.13)), "gente.pelo_rapado", PIELES[4], semilla=5)
    G.caminar(w1, fase=0.3)
    _, a = poner("barrio.auto", -14, 10.8, 0, 0); mat_color(a, "pintura", (0.55, 0.12, 0.10))
    mejorar(todos(), noche=True)
    bpy.context.scene.frame_set(cuadro)
    cam = camara((3, 17.5, 1.65), (8, 0, 3.0), lente=26, ancho=ancho, alto=alto, muestras=muestras)
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 11; cam.data.dof.aperture_fstop = 5.6
    foto(ruta)


if __name__ == "__main__":
    q = sys.argv[1]; w = int(sys.argv[2]); m = int(sys.argv[3])
    globals()[q](f"/tmp/menu_video/Y_{q}.png", w, int(w * 1000 / 1080), m)

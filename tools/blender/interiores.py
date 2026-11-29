"""Las 9 viviendas de Chile por dentro (D7a-5e): lo que se ve en "Tu casa" cuando arriendas una.

Cada interior es una maqueta cortada, con las medidas reales de su aviso (m² de country.json):
muros de 2,3 a 2,6 m de alto, los muros de adelante y de la derecha se esconden solos cuando
quedan entre la cámara y la pieza (HomeScene.HideWallsInFront: todo lo que se llama "Muro ..."),
y los tabiques de adentro van cortados a 1,1 m, como en una maqueta de arquitecto, para ver todas
las piezas desde arriba.

Cada interior trae sus anclas ("ancla.cama", "ancla.mesa"...): puntos vacíos que viajan en el .fbx
y que Unity usa para poner los muebles y los objetos de la escena (Anchors.cs, RoomBuilder.cs).
Así cada vivienda acomoda los muebles en su propio plano, sin números en el código de Unity.

Coordenadas de Unity (x a la derecha, z hacia el fondo), en metros. El living va siempre a la
izquierda (pegado al muro izquierdo, donde está la puerta de entrada, y al del fondo) y los
dormitorios a la derecha, para que la cámara, que mira desde adelante a la derecha, vea todo.
"""

import math

import numpy as np

import barrio as br
import comun as c

GROSOR = 0.12
TABIQUE = 1.1

# Lo que se repite en todas: un material por nombre (pesa menos en el celular).
BLANCO_MURO = (0.90, 0.89, 0.85)
ALUMINIO = (0.80, 0.80, 0.78)
VIDRIO = (0.55, 0.68, 0.76)
LOZA = (0.94, 0.94, 0.92)
CROMO = (0.72, 0.73, 0.74)


def _m(nombre, color, aspereza=0.8):
    return br.mat(nombre, color, aspereza)


# ---------------------------------------------------------------- texturas

def _textura_baldosa(nombre, color, junta, baldosas=4, tamano=256, semilla=5, variacion=0.05):
    """Cerámica o porcelanato: baldosas con su junta y un tono que cambia apenas de una a otra."""
    lado = tamano // baldosas
    tamano = lado * baldosas
    pix = np.ones((tamano, tamano, 4))
    rng = np.random.default_rng(semilla)
    tonos = 1 + (rng.random((baldosas, baldosas)) - 0.5) * 2 * variacion
    yy, xx = np.indices((tamano, tamano))
    tono = tonos[yy // lado, xx // lado]
    manchas = c._ruido(tamano, tamano, 24, semilla + 1) * 0.06
    pix[..., :3] = np.clip(np.array(color)[None, None, :] * (tono + manchas - 0.03)[..., None], 0, 1)
    en_junta = ((yy % lado) < 2) | ((xx % lado) < 2)
    pix[en_junta, :3] = junta
    return c.imagen(nombre, pix)


def _textura_tablas(nombre, claro, oscuro, tablas=6, tamano=512, semilla=9):
    """Piso de tablas (flotante, parquet o madera): veta, junta entre tablas y uniones salteadas."""
    veta = c.textura_madera(nombre + "_veta", claro, oscuro, semilla=semilla, tamano=tamano)
    pix = np.array(veta.pixels[:]).reshape(tamano, tamano, 4)
    import bpy
    bpy.data.images.remove(veta)  # solo servía de base: no se exporta aparte
    ancho = tamano // tablas
    yy, xx = np.indices((tamano, tamano))
    fila = yy // ancho
    pix[(yy % ancho) < 2, :3] *= 0.55
    corte = (xx + (fila * 197) % tamano) % tamano
    pix[corte < 2, :3] *= 0.6
    rng = np.random.default_rng(semilla)
    tonos = 1 + (rng.random(tablas + 1) - 0.5) * 0.12
    pix[..., :3] *= tonos[fila][..., None]
    return c.imagen(nombre, np.clip(pix, 0, 1))


def _textura_flexit(nombre="flexit"):
    """Palmeta de vinilo (flexit) de 30 cm, beige y gris como en las piezas de las poblaciones."""
    pix = np.ones((256, 256, 4))
    yy, xx = np.indices((256, 256))
    cuadro = ((yy // 64) + (xx // 64)) % 2
    a, b = np.array((0.70, 0.66, 0.58)), np.array((0.58, 0.57, 0.55))
    base = np.where(cuadro[..., None] == 1, a, b)
    gastado = c._ruido(256, 256, 40, 21) * 0.10 + c._ruido(256, 256, 4, 22) * 0.05
    pix[..., :3] = np.clip(base * (0.95 + gastado[..., None] - 0.05), 0, 1)
    pix[((yy % 64) < 1) | ((xx % 64) < 1), :3] *= 0.75
    return c.imagen(nombre, pix)


def _con_textura(nombre, hacer, aspereza=0.8):
    import bpy
    existente = bpy.data.materials.get(nombre)
    if existente is not None:
        return existente
    return c.material(nombre, (1, 1, 1), aspereza=aspereza, textura=hacer())


# ---------------------------------------------------------------- piezas del plano

def piso(nombre, x0, x1, z0, z1, mat, escala=1.0):
    """El piso de un ambiente, con su cara de arriba en y = 0."""
    obj = c.caja(nombre, ((x0 + x1) / 2, -0.05, (z0 + z1) / 2), (x1 - x0, 0.1, z1 - z0), mat)
    c.uv_cubo(obj, escala)
    return obj


def muro(nombre, a, b, fijo, eje, alto, mat, huecos=(), grosor=GROSOR):
    """Muro recto de a hasta b. eje "x": corre a lo largo de x en z = fijo; eje "z": a lo largo
    de z en x = fijo. `huecos` son (centro, ancho, y_abajo, y_arriba): ventanas y puertas.
    """
    def trozo(u0, u1, y0, y1):
        if u1 - u0 < 0.01 or y1 - y0 < 0.01:
            return
        u, y = (u0 + u1) / 2, (y0 + y1) / 2
        if eje == "x":
            obj = c.caja(nombre, (u, y, fijo), (u1 - u0, y1 - y0, grosor), mat)
        else:
            obj = c.caja(nombre, (fijo, y, u), (grosor, y1 - y0, u1 - u0), mat)
        c.uv_cubo(obj, 1.2)

    u = a
    for centro, ancho, y0, y1 in sorted(huecos):
        trozo(u, centro - ancho / 2, 0, alto)
        trozo(centro - ancho / 2, centro + ancho / 2, 0, y0)
        trozo(centro - ancho / 2, centro + ancho / 2, y1, alto)
        u = centro + ancho / 2
    trozo(u, b, 0, alto)


def tabique(a, b, fijo, eje, mat, puertas=()):
    """Tabique de adentro cortado a 1,1 m (maqueta), con vanos de puerta: (centro, ancho)."""
    muro("Tabique", a, b, fijo, eje, TABIQUE, mat, [(p, w, 0.0, TABIQUE + 1) for p, w in puertas], grosor=0.1)
    tapa = _m("tapa_tabique", (0.30, 0.29, 0.28), 0.9)
    u = a
    for p, w in sorted(puertas) + [(b + 10, 0)]:
        u1 = min(p - w / 2, b)
        if u1 - u > 0.01:
            m = (u + u1) / 2
            centro = (m, TABIQUE + 0.005, fijo) if eje == "x" else (fijo, TABIQUE + 0.005, m)
            tam = (u1 - u, 0.01, 0.1) if eje == "x" else (0.1, 0.01, u1 - u)
            c.caja("Corte del tabique", centro, tam, tapa)
        u = p + w / 2


def ventana(eje, fijo, centro, ancho, y0, y1, adentro, marco=ALUMINIO, rejas=False):
    """Ventana en un hueco de muro: marco, vidrio, travesaño y un alféizar hacia adentro.
    `adentro` es +1 o -1: hacia dónde queda la pieza desde el muro.
    """
    aluminio = _m("aluminio_ventana", marco, 0.4)
    vidrio = _m("vidrio_interior", VIDRIO, 0.08)
    alto, y = y1 - y0, (y0 + y1) / 2

    def caja(nombre, u, yy, du, dy, dn, n):
        if eje == "x":
            return c.caja(nombre, (u, yy, fijo + n), (du, dy, dn), aluminio if nombre != "Vidrio" else vidrio)
        return c.caja(nombre, (fijo + n, yy, u), (dn, dy, du), aluminio if nombre != "Vidrio" else vidrio)

    caja("Vidrio", centro, y, ancho, alto, 0.01, 0.0)
    for borde in (-1, 1):
        caja("Marco ventana", centro + borde * (ancho / 2 - 0.025), y, 0.05, alto, GROSOR, 0.0)
        caja("Marco ventana", centro, y + borde * (alto / 2 - 0.025), ancho, 0.05, GROSOR, 0.0)
    caja("Marco ventana", centro, y, 0.04, alto, 0.06, 0.0)
    caja("Alfeizar", centro, y0 - 0.02, ancho + 0.1, 0.04, 0.22, adentro * (GROSOR / 2 + 0.05))
    if rejas:
        fierro = _m("fierro_proteccion", (0.14, 0.14, 0.15), 0.5)
        n = max(3, int(ancho / 0.12))
        for i in range(1, n):
            u = centro - ancho / 2 + i * ancho / n
            if eje == "x":
                c.caja("Proteccion", (u, y, fijo - adentro * 0.09), (0.014, alto, 0.014), fierro)
            else:
                c.caja("Proteccion", (fijo - adentro * 0.09, y, u), (0.014, alto, 0.014), fierro)


def puerta(eje, fijo, centro, ancho, color, alto=2.0):
    """Puerta cerrada en su vano, con marco y manilla (la de entrada o la de una pieza)."""
    hoja = _m("puerta_" + "%.2f_%.2f_%.2f" % color, color, 0.55)
    marco = _m("marco_puerta_interior", (0.86, 0.84, 0.80), 0.6)
    manilla = _m("manilla_interior", CROMO, 0.3)
    if eje == "z":
        c.caja("Puerta", (fijo, alto / 2, centro), (0.05, alto, ancho), hoja)
        for b in (-1, 1):
            c.caja("Marco puerta", (fijo, alto / 2, centro + b * (ancho / 2 + 0.03)), (GROSOR + 0.02, alto, 0.06), marco)
        c.caja("Marco puerta", (fijo, alto + 0.03, centro), (GROSOR + 0.02, 0.06, ancho + 0.12), marco)
        c.cilindro("Manilla", (fijo + 0.06, 1.0, centro - ancho * 0.38), 0.02, 0.06, manilla, eje="x")
    else:
        c.caja("Puerta", (centro, alto / 2, fijo), (ancho, alto, 0.05), hoja)
        for b in (-1, 1):
            c.caja("Marco puerta", (centro + b * (ancho / 2 + 0.03), alto / 2, fijo), (0.06, alto, GROSOR + 0.02), marco)
        c.caja("Marco puerta", (centro, alto + 0.03, fijo), (ancho + 0.12, 0.06, GROSOR + 0.02), marco)
        c.cilindro("Manilla", (centro + ancho * 0.38, 1.0, fijo - 0.06), 0.02, 0.06, manilla, eje="z")


def guardapolvo(x0, x1, z_fondo, x_izq, z0, z1, color=(0.80, 0.78, 0.74)):
    """El guardapolvo de 8 cm al pie del muro del fondo y del izquierdo."""
    mat = _m("guardapolvo_%.2f" % color[0], color, 0.6)
    c.caja("Guardapolvo", ((x0 + x1) / 2, 0.04, z_fondo - 0.01), (x1 - x0, 0.08, 0.02), mat)
    c.caja("Guardapolvo", (x_izq + 0.01, 0.04, (z0 + z1) / 2), (0.02, 0.08, z1 - z0), mat)


def enchufe(eje, fijo, u, y=0.3):
    mat = _m("enchufe", (0.93, 0.92, 0.88), 0.5)
    if eje == "x":
        c.caja("Enchufe", (u, y, fijo - 0.01), (0.07, 0.11, 0.02), mat)
    else:
        c.caja("Enchufe", (fijo + 0.01, y, u), (0.02, 0.11, 0.07), mat)


def interruptor(eje, fijo, u):
    enchufe(eje, fijo, u, y=1.1)


# ---------------------------------------------------------------- muebles fijos

def refrigerador(x, z_fondo, alto=1.65, ancho=0.6, color=(0.90, 0.90, 0.89)):
    cuerpo = _m("refrigerador_%.2f" % color[0], color, 0.35)
    c.caja("Refrigerador", (x, alto / 2, z_fondo - 0.33), (ancho, alto, 0.62), cuerpo, bisel=0.02)
    c.caja("Linea del refrigerador", (x, alto * 0.68, z_fondo - 0.645), (ancho - 0.02, 0.008, 0.01), _m("junta_refri", (0.55, 0.55, 0.56), 0.5))
    c.caja("Manilla del refrigerador", (x - ancho / 2 + 0.06, alto * 0.82, z_fondo - 0.66), (0.025, 0.3, 0.025), _m("manilla_interior", CROMO, 0.3))


def mueble_lavaplatos(x0, x1, z_fondo, cubierta=(0.35, 0.34, 0.33), puertas=(0.92, 0.91, 0.88)):
    """Mueble bajo con lavaplatos de acero y llave, y el mueble colgado arriba (alacena)."""
    ancho = x1 - x0
    xm = (x0 + x1) / 2
    c.caja("Mueble de cocina", (xm, 0.43, z_fondo - 0.3), (ancho, 0.86, 0.58), _m("puertas_cocina_%.2f" % puertas[0], puertas, 0.5))
    c.caja("Cubierta", (xm, 0.88, z_fondo - 0.3), (ancho + 0.02, 0.04, 0.62), _m("cubierta_%.2f" % cubierta[0], cubierta, 0.4))
    c.caja("Lavaplatos", (xm, 0.895, z_fondo - 0.32), (min(0.7, ancho - 0.1), 0.012, 0.42), _m("acero", (0.70, 0.71, 0.72), 0.25))
    c.cilindro("Llave", (xm, 1.0, z_fondo - 0.08), 0.015, 0.22, _m("manilla_interior", CROMO, 0.3))
    c.caja("Llave", (xm, 1.1, z_fondo - 0.15), (0.03, 0.03, 0.16), _m("manilla_interior", CROMO, 0.3))
    for k in range(max(1, int(ancho / 0.45))):
        n = max(1, int(ancho / 0.45))
        c.caja("Puerta del mueble", (x0 + (k + 0.5) * ancho / n, 0.45, z_fondo - 0.595), (ancho / n - 0.02, 0.7, 0.01), _m("filo_cocina", tuple(v * 0.9 for v in puertas), 0.5))


def alacena(x0, x1, z_fondo, color=(0.92, 0.91, 0.88)):
    c.caja("Alacena", ((x0 + x1) / 2, 1.85, z_fondo - 0.17), (x1 - x0, 0.7, 0.32), _m("alacena_%.2f" % color[0], color, 0.5))


def bano(x0, x1, z0, z1, ceramica, tina=True):
    """Baño completo: cerámica en el piso, WC, lavamanos con espejo y ducha o tina al fondo."""
    piso("Piso del baño", x0, x1, z0, z1, ceramica, escala=1.2)
    loza = _m("loza", LOZA, 0.2)
    # Tina o receptáculo de ducha contra el fondo, a todo el ancho.
    if tina:
        c.caja("Tina", ((x0 + x1) / 2, 0.25, z1 - 0.36), (x1 - x0 - 0.04, 0.5, 0.7), loza, bisel=0.03)
        c.caja("Agua de la tina", ((x0 + x1) / 2, 0.47, z1 - 0.36), (x1 - x0 - 0.2, 0.01, 0.55), _m("fondo_tina", (0.82, 0.86, 0.87), 0.15))
    else:
        c.caja("Receptaculo", ((x0 + x1) / 2, 0.04, z1 - 0.42), (x1 - x0 - 0.04, 0.08, 0.8), loza)
    c.caja("Cortina de baño", (x0 + 0.05, 1.3, z1 - 0.75), (0.02, 1.4, 0.04), _m("cortina_bano", (0.62, 0.70, 0.74), 0.8))
    # WC al lado derecho, lavamanos al izquierdo.
    xw = x1 - 0.3
    zw = z0 + (z1 - z0 - 0.75) / 2
    c.caja("Estanque", (x1 - 0.1, 0.62, zw), (0.18, 0.4, 0.42), loza, bisel=0.02)
    c.cilindro("Taza", (xw, 0.2, zw), 0.19, 0.4, loza, lados=16)
    c.caja("Tapa", (xw - 0.02, 0.41, zw), (0.42, 0.03, 0.36), loza, bisel=0.01)
    xl = x0 + 0.28
    c.cilindro("Pedestal", (xl, 0.38, zw), 0.07, 0.76, loza, lados=12)
    c.caja("Lavamanos", (xl, 0.8, zw), (0.4, 0.1, 0.48), loza, bisel=0.02)


def escalera(x0, x1, z0, z1, alto_piso, mat, sube_hacia=1):
    """Escalera recta de 15 peldaños que sube hacia el fondo (+z) o hacia adelante (-z)."""
    n = 14
    largo = z1 - z0
    for i in range(n):
        y = (i + 1) * alto_piso / (n + 1)
        if sube_hacia > 0:
            zc = z0 + (i + 0.5) * largo / n
        else:
            zc = z1 - (i + 0.5) * largo / n
        c.caja("Peldaño", ((x0 + x1) / 2, y / 2, zc), (x1 - x0, y, largo / n), mat)
    baranda = _m("baranda_escalera", (0.25, 0.22, 0.20), 0.5)
    pasamanos = c.caja("Pasamanos", (x0 + 0.03, alto_piso / 2 + 0.9, (z0 + z1) / 2), (0.05, 0.05, math.hypot(largo, alto_piso)), baranda)
    c.girar_x(pasamanos, sube_hacia * math.degrees(math.atan2(alto_piso, largo)))


def chimenea(x, z_fondo, ancho=1.4):
    piedra = _m("piedra_chimenea", (0.55, 0.53, 0.50), 0.95)
    c.caja("Chimenea", (x, 0.55, z_fondo - 0.25), (ancho, 1.1, 0.5), piedra)
    c.caja("Hogar", (x, 0.42, z_fondo - 0.48), (ancho * 0.55, 0.55, 0.06), _m("hollin", (0.08, 0.08, 0.08), 0.95))
    c.caja("Repisa de la chimenea", (x, 1.12, z_fondo - 0.27), (ancho + 0.2, 0.06, 0.56), _m("repisa_chimenea", (0.36, 0.26, 0.18), 0.6))
    c.caja("Ducto", (x, 1.8, z_fondo - 0.18), (0.6, 1.3, 0.36), piedra)


def comedor(x, z, sillas=4, largo=1.5, color=(0.42, 0.30, 0.20)):
    """Mesa de comedor de 75 cm con sus sillas (la mesa baja del living es la del ancla.mesa)."""
    madera = _m("comedor_%.2f" % color[0], color, 0.55)
    c.caja("Cubierta del comedor", (x, 0.74, z), (largo, 0.04, 0.85), madera, bisel=0.01)
    for dx in (-1, 1):
        for dz in (-1, 1):
            c.caja("Pata del comedor", (x + dx * (largo / 2 - 0.06), 0.36, z + dz * 0.36), (0.05, 0.72, 0.05), madera)
    por_lado = sillas // 2
    for lado in (-1, 1):
        for k in range(por_lado):
            sx = x - largo / 2 + (k + 0.5) * largo / por_lado
            sz = z + lado * 0.6
            c.caja("Asiento", (sx, 0.45, sz), (0.42, 0.04, 0.42), madera)
            c.caja("Respaldo", (sx, 0.68, sz + lado * 0.19), (0.42, 0.42, 0.03), madera)
            for px in (-1, 1):
                c.caja("Pata de silla", (sx + px * 0.18, 0.22, sz), (0.03, 0.44, 0.03), madera)


def cortina(eje, fijo, centro, ancho, y_arriba, adentro, color):
    tela = _m("cortina_%.2f_%.2f" % color[:2], color, 0.9)
    for lado in (-1, 1):
        u = centro + lado * (ancho / 2 + 0.1)
        if eje == "x":
            c.caja("Cortina", (u, y_arriba / 2 + 0.3, fijo - adentro * 0.12), (0.28, y_arriba - 0.5, 0.04), tela)
        else:
            c.caja("Cortina", (fijo + adentro * 0.12, y_arriba / 2 + 0.3, u), (0.04, y_arriba - 0.5, 0.28), tela)


def pasto(x0, x1, z0, z1):
    piso("Piso de pasto", x0, x1, z0, z1, _m("pasto_interior", (0.42, 0.56, 0.34), 0.95), escala=2.0)


def baranda(x0, x1, z, alto=1.0, eje="x", base=0.0):
    """Baranda de aluminio de 1 m: pasamanos, travesaño abajo y barrotes cada 12 cm (como pide la
    norma chilena para que no pase un niño)."""
    metal = _m("aluminio_baranda", (0.62, 0.63, 0.64), 0.4)
    largo = x1 - x0
    medio = (x0 + x1) / 2
    def caja(nombre, u, y, du, dy):
        if eje == "x":
            c.caja(nombre, (u, base + y, z), (du, dy, 0.04), metal)
        else:
            c.caja(nombre, (z, base + y, u), (0.04, dy, du), metal)
    caja("Pasamanos", medio, alto, largo, 0.05)
    caja("Travesaño", medio, 0.1, largo, 0.03)
    n = max(2, int(largo / 0.12))
    for i in range(n + 1):
        caja("Barrote", x0 + i * largo / n, alto / 2 + 0.05, 0.018, alto - 0.1)


def ventanal(x0, x1, z, alto):
    """Ventanal corredera de piso a cielo en el muro de adelante. Se llama "Muro ventanal" para que
    se esconda como un muro cuando queda entre la cámara y la casa."""
    vidrio = _m("vidrio_interior", VIDRIO, 0.08)
    c.caja("Muro ventanal", ((x0 + x1) / 2, alto / 2, z), (x1 - x0, alto, 0.03), vidrio)
    c.caja("Riel del ventanal", ((x0 + x1) / 2, 0.02, z), (x1 - x0, 0.04, 0.1), _m("aluminio_ventana", ALUMINIO, 0.4))


# ---------------------------------------------------------------- las anclas

ANCLAS = (
    "ancla.cama", "ancla.escritorio", "ancla.mesa", "ancla.sillon", "ancla.tele", "ancla.planta",
    "ancla.alfombra", "ancla.cuadro_izquierda", "ancla.cuadro_derecha", "ancla.ventana",
    "ancla.muro_lateral", "ancla.puerta", "ancla.mochila", "ancla.piso", "ancla.mecedora",
    "ancla.cocina", "ancla.ropero", "ancla.gente",
)


def anclas(puntos, espaldas=None):
    """Pone todas las anclas: cada interior tiene que traerlas todas (Unity las busca por nombre).

    `espaldas` dice, para un mueble que va contra un muro del costado, hacia dónde queda su
    espalda: {"ancla.escritorio": (1, 0, 0)} lo apoya en el muro de la derecha. Viaja como otro
    punto, "ancla.escritorio.espalda", a 1 m en esa dirección (Anchors.cs lo gira). Sin espalda,
    el mueble se apoya en el muro del fondo.
    """
    faltan = [a for a in ANCLAS if a not in puntos]
    if faltan:
        raise ValueError("Faltan anclas: " + ", ".join(faltan))
    for nombre in ANCLAS:
        c.ancla(nombre, puntos[nombre])
    for nombre, (dx, dy, dz) in (espaldas or {}).items():
        x, y, z = puntos[nombre]
        c.ancla(nombre + ".espalda", (x + dx, y + dy, z + dz))


def cascara(ancho, fondo, alto, muro_mat, huecos_fondo=(), huecos_izq=(), frente=True, derecho=True, huecos_frente=()):
    """Los 4 muros de afuera. El del fondo y el izquierdo llevan las ventanas y la puerta; el de
    adelante y el derecho van enteros (se esconden en la vista de siempre)."""
    x0, x1, z0, z1 = -ancho / 2, ancho / 2, -fondo / 2, fondo / 2
    g = GROSOR
    muro("Muro del fondo", x0 - g, x1 + g, z1 + g / 2, "x", alto, muro_mat, huecos_fondo)
    muro("Muro izquierdo", z0, z1, x0 - g / 2, "z", alto, muro_mat, huecos_izq)
    if frente:
        muro("Muro del frente", x0 - g, x1 + g, z0 - g / 2, "x", alto, muro_mat, huecos_frente)
    if derecho:
        muro("Muro derecho", z0, z1, x1 + g / 2, "z", alto, muro_mat)
    return x0, x1, z0, z1


# ---------------------------------------------------------------- las 9 viviendas

def pieza_en_casa():
    """La pieza de 3 × 4 m (12 m²) en la ampliación de madera de una casa de Puente Alto o La Pintana.

    Tablas de pino por dentro, piso de flexit gastado, una ventana chica con cortina, la puerta
    hacia el pasaje, un enchufe con alargador y una repisa con el hervidor (el baño y la cocina
    son de la casa, compartidos).
    """
    ancho, fondo, alto = 3.0, 4.0, 2.3
    pino = c.material("pino_interior", (1, 1, 1), aspereza=0.85, textura=c.textura_madera("pino_interior", (0.72, 0.58, 0.42), (0.56, 0.44, 0.31), semilla=19, vertical=True))
    x0, x1, z0, z1 = cascara(ancho, fondo, alto, pino,
                             huecos_fondo=[(0.15, 0.7, 1.2, 1.8)],
                             huecos_izq=[(-1.2, 0.75, 0.0, 1.95)])
    piso("Piso", x0, x1, z0, z1, _con_textura("flexit", _textura_flexit, 0.7), escala=1.2)
    ventana("x", z1 + GROSOR / 2, 0.15, 0.7, 1.2, 1.8, -1)
    cortina("x", z1, 0.15, 0.7, 1.9, -1, (0.62, 0.40, 0.36))
    puerta("z", x0 - GROSOR / 2, -1.2, 0.75, (0.55, 0.46, 0.34), alto=1.95)
    guardapolvo(x0, x1, z1, x0, z0, z1, color=(0.48, 0.37, 0.26))
    # Repisa con hervidor, taza y la ampolleta colgando del techo de zinc (no se ve el techo).
    repisa = _m("repisa_pino", (0.66, 0.53, 0.38), 0.7)
    c.caja("Repisa", (1.25, 0.72, 0.55), (0.42, 0.04, 0.7), repisa)
    for dz in (-0.3, 0.3):
        c.caja("Pata de la repisa", (1.25, 0.35, 0.55 + dz), (0.38, 0.7, 0.03), repisa)
    c.cilindro("Hervidor", (1.25, 0.84, 0.4), 0.08, 0.2, _m("hervidor", (0.85, 0.85, 0.86), 0.3), lados=14)
    c.cilindro("Taza", (1.25, 0.785, 0.7), 0.04, 0.09, _m("taza_roja", (0.72, 0.22, 0.20), 0.4), lados=12)
    enchufe("x", z1, -0.5)
    c.caja("Alargador", (0.4, 0.015, 1.4), (1.6, 0.012, 0.012), _m("cable_blanco", (0.92, 0.92, 0.90), 0.6))
    c.caja("Alargador", (1.2, 0.02, 1.0), (0.1, 0.03, 0.06), _m("cable_blanco", (0.92, 0.92, 0.90), 0.6))
    interruptor("z", x0, -0.65)

    anclas({
        "ancla.cama": (-0.55, 0.0, 1.0),
        "ancla.escritorio": (0.95, 0.0, 1.7),
        "ancla.mesa": (0.6, 0.0, -1.35),
        "ancla.sillon": (1.15, 0.0, -0.1),
        "ancla.tele": (0.95, 1.95, 1.88),
        "ancla.planta": (1.15, 0.0, -0.4),
        "ancla.alfombra": (0.3, 0.0, -0.6),
        "ancla.cuadro_izquierda": (-1.1, 1.7, 1.94),
        "ancla.cuadro_derecha": (-0.45, 1.85, 1.94),
        "ancla.ventana": (0.15, 0.0, 2.0),
        "ancla.muro_lateral": (-1.5, 0.0, 0.55),
        "ancla.puerta": (-1.5, 0.0, -1.2),
        "ancla.mochila": (-1.15, 0.0, -0.3),
        "ancla.piso": (0.1, 0.0, -0.5),
        "ancla.mecedora": (1.0, 0.0, -0.4),
        "ancla.cocina": (0.95, 0.0, 1.7),
        "ancla.ropero": (0.95, 0.0, 1.7),
        "ancla.gente": (-0.3, 0.0, -0.4),
    })


def _depto_o_casa(ancho, fondo, alto, living_hasta, muro_color, piso_living, piso_dorm, ceramica_bano,
                  tabla_puerta=(0.78, 0.66, 0.50), puerta_entrada=(0.45, 0.33, 0.24), rejas=False,
                  cocina_color=(0.92, 0.91, 0.88), cubierta=(0.35, 0.34, 0.33), dormitorio_desde=0.4,
                  frente=True, extra_bano=True, tina=True, ventana_dorm=0.9):
    """Plano de las viviendas de 1 a 3 dormitorios: living-comedor con cocina americana a la
    izquierda (pegado a la entrada) y a la derecha el dormitorio principal al fondo, el baño y el
    pasillo al medio y el segundo dormitorio adelante. Devuelve las medidas para las anclas.
    """
    muro_mat = _m("muro_%.2f_%.2f_%.2f" % muro_color, muro_color, 0.9)
    lx1 = living_hasta
    x0, x1, z0, z1 = -ancho / 2, ancho / 2, -fondo / 2, fondo / 2
    zb0 = dormitorio_desde - 1.4
    xb = lx1 + 1.4
    huecos_fondo = [(x0 + 1.25, 0.9, 1.15, 2.0), (lx1 + (x1 - lx1) * 0.62, ventana_dorm, 1.0, 2.0)]
    cascara(ancho, fondo, alto, muro_mat, huecos_fondo=huecos_fondo,
            huecos_izq=[(z0 + 1.1, 0.9, 0.0, 2.05)], frente=frente)
    piso("Piso", x0, lx1, z0, z1, piso_living, escala=1.8)
    piso("Piso del dormitorio", lx1, x1, dormitorio_desde, z1, piso_dorm, escala=1.8)
    piso("Piso del dormitorio", lx1, x1, z0, zb0, piso_dorm, escala=1.8)
    piso("Piso del pasillo", lx1, xb, zb0, dormitorio_desde, piso_living, escala=1.8)
    if extra_bano:
        bano(xb, x1, zb0, dormitorio_desde, ceramica_bano, tina=tina)
    for centro, w, y0, y1 in huecos_fondo:
        ventana("x", z1 + GROSOR / 2, centro, w, y0, y1, -1, rejas=False)
    puerta("z", x0 - GROSOR / 2, z0 + 1.1, 0.9, puerta_entrada, alto=2.05)
    # Tabiques: entre el living y los dormitorios (abierto al pasillo), y los de cada pieza.
    tabla = _m("tabique_%.2f" % muro_color[0], tuple(v * 0.97 for v in muro_color), 0.9)
    tabique(z0, z1, lx1, "z", tabla, puertas=[((zb0 + dormitorio_desde) / 2, dormitorio_desde - zb0)])
    tabique(lx1, x1, dormitorio_desde, "x", tabla, puertas=[(lx1 + 0.7, 0.8)])
    tabique(lx1, x1, zb0, "x", tabla, puertas=[(lx1 + 0.7, 0.8)])
    if extra_bano:
        tabique(zb0, dormitorio_desde, xb, "z", tabla, puertas=[((zb0 + dormitorio_desde) / 2, 0.7)])
    guardapolvo(x0, x1, z1, x0, z0, z1)
    # Cocina americana contra el fondo, desde la esquina: refrigerador, lavaplatos bajo la ventana.
    refrigerador(x0 + 0.35, z1)
    mueble_lavaplatos(x0 + 0.7, x0 + 1.75, z1, cubierta=cubierta, puertas=cocina_color)
    alacena(x0 + 0.7, x0 + 2.85, z1, color=cocina_color)
    enchufe("x", z1, lx1 - 0.5)
    enchufe("x", z1, x1 - 0.4)
    interruptor("z", x0, z0 + 1.75)
    return dict(x0=x0, x1=x1, z0=z0, z1=z1, lx1=lx1, zd=dormitorio_desde, zb0=zb0, alto=alto)


def _anclas_plano(p, cama_x=None, tele_x=None, mesa=None, sillon=None, planta=None, gente=None, mecedora=None):
    x0, x1, z0, z1, lx1, zd = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"], p["zd"]
    cama_x = cama_x if cama_x is not None else lx1 + 1.15
    lmx = (x0 + lx1) / 2
    mesa = mesa or (lmx + 0.3, 0.0, z1 - 2.6)
    anclas({
        "ancla.cama": (cama_x, 0.0, z1 - 1.0),
        # El escritorio de la niñez va contra el muro de la derecha, al pie de la cama.
        "ancla.escritorio": (x1 - 0.32, 0.0, zd + 0.8),
        "ancla.mesa": mesa,
        "ancla.sillon": sillon or (lx1 - 0.45, 0.0, mesa[2]),
        "ancla.tele": (tele_x if tele_x is not None else lx1 - 0.85, 1.15, z1 - 0.12),
        "ancla.planta": planta or (x0 + 0.4, 0.0, z0 + 2.0),
        "ancla.alfombra": (mesa[0], 0.0, mesa[2] - 0.1),
        "ancla.cuadro_izquierda": (cama_x - 0.45, 1.75, z1 - 0.06),
        "ancla.cuadro_derecha": (cama_x + 0.25, 1.9, z1 - 0.06),
        "ancla.ventana": (x0 + 1.25, 0.0, z1),
        "ancla.muro_lateral": (x0, 0.0, (z0 + z1) / 2 + 0.5),
        "ancla.puerta": (x0, 0.0, z0 + 1.1),
        "ancla.mochila": (x0 + 0.35, 0.0, z0 + 1.9),
        "ancla.piso": (lmx, 0.0, z0 + 1.2),
        "ancla.mecedora": mecedora or (lx1 - 0.6, 0.0, z0 + 0.8),
        "ancla.cocina": (x0 + 2.3, 0.0, z1 - 0.3),
        "ancla.ropero": (x1 - 0.55, 0.0, z1 - 0.3),
        "ancla.gente": gente or (lmx - 0.1, 0.0, mesa[2] - 1.15),
    }, espaldas={"ancla.escritorio": (1.0, 0.0, 0.0)})


def _tablas(nombre, claro, oscuro, tablas=6, semilla=9):
    return _con_textura(nombre, lambda: _textura_tablas(nombre, claro, oscuro, tablas=tablas, semilla=semilla), 0.6)


def _ceramica(nombre, color, junta, baldosas=4, semilla=5):
    return _con_textura(nombre, lambda: _textura_baldosa(nombre, color, junta, baldosas=baldosas, semilla=semilla), 0.5)


def depto_block():
    """Departamento de 45 m² en un block de vivienda social de 4 pisos (Bajos de Mena, La Pintana).

    7,0 × 6,4 m: living-comedor con cocina americana de 27 m², dos dormitorios chicos y un baño
    con tina. Cerámica beige en el living, flexit en las piezas, muros de látex con la mancha de
    humedad del rincón que tienen casi todos los blocks en invierno.
    """
    p = _depto_o_casa(7.0, 6.4, 2.35, 0.7, (0.88, 0.85, 0.78),
                      _ceramica("ceramica_beige", (0.80, 0.74, 0.64), (0.55, 0.52, 0.48), baldosas=4, semilla=3),
                      _con_textura("flexit", _textura_flexit, 0.7),
                      _ceramica("ceramica_bano_block", (0.86, 0.88, 0.88), (0.6, 0.6, 0.6), baldosas=6, semilla=4),
                      cocina_color=(0.86, 0.80, 0.68), cubierta=(0.42, 0.36, 0.30))
    humedad = _m("mancha_humedad", (0.62, 0.62, 0.56), 0.95)
    c.caja("Mancha de humedad", (p["x1"] - 0.5, 2.0, p["z1"] - 0.005), (0.8, 0.5, 0.01), humedad)
    c.caja("Mancha de humedad", (p["x1"] - 0.25, 1.6, p["z1"] - 0.005), (0.3, 0.4, 0.01), humedad)
    _anclas_plano(p, tele_x=-0.15, mesa=(-1.1, 0.0, 0.6), sillon=(0.3, 0.0, 0.6), gente=(-1.3, 0.0, -0.7))


def casa_villa():
    """Casa pareada de villa de un piso, 55 m² (Puente Alto): 7,6 × 7,2 m.

    Living-comedor con cocina de 33 m², dos dormitorios y baño. Cerámica café, muros color
    durazno, rejas por dentro en la ventana de la cocina y estufa de rincón.
    """
    p = _depto_o_casa(7.6, 7.2, 2.4, 0.8, (0.90, 0.80, 0.68),
                      _ceramica("ceramica_cafe", (0.66, 0.52, 0.40), (0.45, 0.40, 0.35), baldosas=4, semilla=7),
                      _ceramica("ceramica_cafe", (0.66, 0.52, 0.40), (0.45, 0.40, 0.35), baldosas=4, semilla=7),
                      _ceramica("ceramica_bano_villa", (0.80, 0.86, 0.84), (0.55, 0.58, 0.58), baldosas=6, semilla=8),
                      dormitorio_desde=0.6, cocina_color=(0.78, 0.62, 0.44), cubierta=(0.30, 0.28, 0.26))
    comedor(-2.0, -1.0, sillas=4, largo=1.2, color=(0.40, 0.28, 0.18))
    _anclas_plano(p, tele_x=-0.2, mesa=(-0.9, 0.0, 1.0), sillon=(0.35, 0.0, 1.0), gente=(-0.2, 0.0, -0.5),
                  planta=(-3.4, 0.0, -2.9))


def depto_dos_dormitorios():
    """Departamento de 55 m² en una torre de 15 pisos de Maipú: 7,8 × 6,4 m más el balcón.

    Piso flotante, muros blancos, cocina americana con barra, dos dormitorios y baño. El living da
    al balcón por un ventanal de piso a cielo, con baranda de aluminio.
    """
    p = _depto_o_casa(7.8, 6.4, 2.4, 1.3, BLANCO_MURO,
                      _tablas("flotante_roble", (0.74, 0.62, 0.48), (0.60, 0.48, 0.36), tablas=7, semilla=11),
                      _tablas("flotante_roble", (0.74, 0.62, 0.48), (0.60, 0.48, 0.36), tablas=7, semilla=11),
                      _ceramica("ceramica_bano_gris", (0.78, 0.78, 0.77), (0.6, 0.6, 0.6), baldosas=5, semilla=12),
                      frente=False, cocina_color=(0.95, 0.95, 0.94), cubierta=(0.22, 0.22, 0.23), tina=True)
    muro_mat = _m("muro_%.2f_%.2f_%.2f" % BLANCO_MURO, BLANCO_MURO, 0.9)
    x0, x1, z0, lx1 = p["x0"], p["x1"], p["z0"], p["lx1"]
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.4, muro_mat)
    muro("Muro del frente", x0 - GROSOR, x0 + 0.3, z0 - GROSOR / 2, "x", 2.4, muro_mat)
    ventanal(x0 + 0.3, lx1, z0 - GROSOR / 2, 2.3)
    # Balcón de 1,4 m de fondo con baranda de aluminio, una silla y una maceta.
    losa = _ceramica("ceramica_balcon", (0.62, 0.60, 0.57), (0.45, 0.45, 0.45), baldosas=4, semilla=13)
    piso("Piso del balcón", x0, lx1, z0 - 1.5, z0 - GROSOR, losa, escala=1.6)
    baranda(x0, lx1, z0 - 1.5)
    c.cilindro("Maceta del balcon", (lx1 - 0.35, 0.2, z0 - 1.2), 0.18, 0.4, _m("maceta_terracota", (0.62, 0.38, 0.26), 0.85), lados=14)
    c.esfera("Arbusto", (lx1 - 0.35, 0.6, z0 - 1.2), 0.26, _m("follaje_terraza", (0.30, 0.46, 0.28), 0.9))
    # Barra de la cocina americana.
    c.caja("Barra", (x0 + 2.4, 0.95, p["z1"] - 1.25), (1.4, 0.05, 0.45), _m("cubierta_0.22", (0.22, 0.22, 0.23), 0.4))
    c.caja("Barra", (x0 + 2.4, 0.47, p["z1"] - 1.25), (1.3, 0.92, 0.35), _m("puertas_cocina_0.95", (0.95, 0.95, 0.94), 0.5))
    comedor(x0 + 1.4, z0 + 1.2, sillas=4, largo=1.2, color=(0.30, 0.22, 0.16))
    _anclas_plano(p, tele_x=lx1 - 0.9, mesa=(-1.6, 0.0, 0.0), sillon=(lx1 - 0.45, 0.0, 0.0), gente=(-0.6, 0.0, -0.6),
                  planta=(x0 + 0.45, 0.0, p["z0"] + 2.3), mecedora=(lx1 - 0.6, 0.0, p["z0"] + 0.6))


def casa_pareada():
    """Casa pareada de 2 pisos, 75 m² (Maipú). Se ve el primer piso (living-comedor, cocina y
    baño de visita) y, a la derecha, el dormitorio del segundo piso sobre su losa a 2,5 m, con la
    escalera recta de madera que sube por el lado del living hasta él.

    6,6 × 6,0 m por piso. Piso flotante, muros crema.
    """
    ancho, fondo, alto = 6.6, 6.0, 2.5
    muro_color = (0.92, 0.88, 0.78)
    muro_mat = _m("muro_crema", muro_color, 0.9)
    x0, x1, z0, z1 = -ancho / 2, ancho / 2, -fondo / 2, fondo / 2
    lx1 = 0.3          # el living va hasta aquí; a la derecha, la escalera, el baño y arriba el dormitorio
    zl = 0.7           # desde aquí hacia el fondo está la losa del segundo piso
    flotante = _tablas("flotante_haya", (0.78, 0.64, 0.46), (0.64, 0.50, 0.34), tablas=7, semilla=15)
    huecos_fondo = [(x0 + 1.25, 0.9, 1.15, 2.0)]
    cascara(ancho, fondo, alto, muro_mat, huecos_fondo=huecos_fondo, huecos_izq=[(z0 + 1.1, 0.9, 0.0, 2.05)])
    piso("Piso", x0, x1, z0, z1, flotante, escala=1.8)
    ventana("x", z1 + GROSOR / 2, x0 + 1.25, 0.9, 1.15, 2.0, -1)
    puerta("z", x0 - GROSOR / 2, z0 + 1.1, 0.9, (0.38, 0.27, 0.19), alto=2.05)
    guardapolvo(x0, x1, z1, x0, z0, z1)
    refrigerador(x0 + 0.35, z1)
    mueble_lavaplatos(x0 + 0.7, x0 + 1.75, z1, puertas=(0.70, 0.55, 0.40), cubierta=(0.28, 0.27, 0.26))
    alacena(x0 + 0.7, x0 + 2.85, z1, color=(0.70, 0.55, 0.40))
    comedor(x0 + 1.3, z0 + 1.3, sillas=4, largo=1.2, color=(0.36, 0.26, 0.18))
    tabla = _m("tabique_crema", tuple(v * 0.97 for v in muro_color), 0.9)
    # La escalera sube pegada al living, de adelante hacia el fondo, y llega al borde de la losa.
    madera = _m("peldano_madera", (0.52, 0.38, 0.26), 0.6)
    escalera(lx1, lx1 + 0.9, zl - 3.5, zl, alto, madera, sube_hacia=1)
    # Baño de visita adelante a la derecha, al lado de la escalera.
    bano(lx1 + 0.9, x1, z0, z0 + 1.6, _ceramica("ceramica_bano_gris", (0.78, 0.78, 0.77), (0.6, 0.6, 0.6), baldosas=5, semilla=12), tina=False)
    tabique(lx1 + 0.9, x1, z0 + 1.6, "x", tabla, puertas=[(lx1 + 1.5, 0.7)])
    tabique(z0, z0 + 1.6, lx1 + 0.9, "z", tabla)
    # El dormitorio de arriba: losa, alfombra, baranda hacia la escalera y el muro del fondo alto.
    losa = c.caja("Losa del segundo piso", ((lx1 + x1) / 2, alto + 0.08, (zl + z1) / 2), (x1 - lx1, 0.16, z1 - zl), _m("losa", (0.80, 0.79, 0.76), 0.9))
    c.uv_cubo(losa, 1.0)
    alfombra = _m("alfombra_muro_a_muro", (0.62, 0.58, 0.54), 0.95)
    c.caja("Piso del segundo piso", ((lx1 + x1) / 2, alto + 0.165, (zl + z1) / 2), (x1 - lx1, 0.01, z1 - zl), alfombra)
    muro("Muro del fondo", lx1 - GROSOR, x1 + GROSOR, z1 + GROSOR / 2, "x", alto + 2.4, muro_mat,
         [((lx1 + x1) / 2, x1 - lx1 + 2 * GROSOR + 0.02, 0.0, alto), (lx1 + 2.2, 0.9, alto + 1.1, alto + 2.0)])
    ventana("x", z1 + GROSOR / 2, lx1 + 2.2, 0.9, alto + 1.1, alto + 2.0, -1)
    c.caja("Tabique del segundo piso", (lx1 - GROSOR / 2, alto + 0.17 + 0.55, (zl + z1) / 2), (0.1, 1.1, z1 - zl), tabla)
    baranda(lx1 + 0.9, x1, zl + 0.03, alto=1.0, base=alto + 0.17)
    lmx = (x0 + lx1) / 2
    arriba = alto + 0.17
    anclas({
        "ancla.cama": (lx1 + 1.25, arriba, z1 - 1.0),
        "ancla.escritorio": (x1 - 0.32, arriba, zl + 0.7),
        "ancla.mesa": (lmx + 0.5, 0.0, 0.7),
        "ancla.sillon": (lx1 - 0.45, 0.0, 0.5),
        "ancla.tele": (lx1 - 0.9, 1.15, z1 - 0.12),
        "ancla.planta": (x0 + 0.4, 0.0, z0 + 2.2),
        "ancla.alfombra": (lmx + 0.5, 0.0, 0.6),
        "ancla.cuadro_izquierda": (lx1 + 0.8, arriba + 1.6, z1 - 0.06),
        "ancla.cuadro_derecha": (lx1 + 1.6, arriba + 1.75, z1 - 0.06),
        "ancla.ventana": (x0 + 1.25, 0.0, z1),
        "ancla.muro_lateral": (x0, 0.0, 0.6),
        "ancla.puerta": (x0, 0.0, z0 + 1.1),
        "ancla.mochila": (x0 + 0.35, 0.0, z0 + 1.9),
        "ancla.piso": (lmx, 0.0, -0.9),
        "ancla.mecedora": (lx1 - 0.6, 0.0, z0 + 0.6),
        "ancla.cocina": (x0 + 2.3, 0.0, z1 - 0.3),
        "ancla.ropero": (x1 - 0.55, arriba, z1 - 0.3),
        "ancla.gente": (lmx + 0.1, 0.0, -0.5),
    }, espaldas={"ancla.escritorio": (1.0, 0.0, 0.0)})


def casa_patio():
    """Casa de un piso con patio grande, 100 m² (Maipú). Se ve la parte de adelante: living-comedor,
    cocina, el dormitorio principal, un baño y, adelante, el patio con pasto, parrilla y tendedero.

    8,4 × 6,8 m de casa. Cerámica imitación madera, muros color arena.
    """
    p = _depto_o_casa(8.4, 6.8, 2.45, 1.4, (0.90, 0.84, 0.72),
                      _ceramica("ceramica_madera", (0.70, 0.56, 0.42), (0.52, 0.42, 0.32), baldosas=3, semilla=17),
                      _tablas("flotante_nogal", (0.62, 0.48, 0.34), (0.48, 0.36, 0.25), tablas=7, semilla=18),
                      _ceramica("ceramica_bano_blanca", (0.88, 0.88, 0.86), (0.62, 0.62, 0.62), baldosas=6, semilla=19),
                      frente=False, dormitorio_desde=0.5, cocina_color=(0.94, 0.93, 0.90), cubierta=(0.20, 0.20, 0.21))
    muro_mat = _m("muro_%.2f_%.2f_%.2f" % (0.90, 0.84, 0.72), (0.90, 0.84, 0.72), 0.9)
    x0, x1, z0, lx1 = p["x0"], p["x1"], p["z0"], p["lx1"]
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.45, muro_mat)
    muro("Muro del frente", x0 - GROSOR, x0 + 0.4, z0 - GROSOR / 2, "x", 2.45, muro_mat)
    ventanal(x0 + 0.4, lx1, z0 - GROSOR / 2, 2.2)
    # El patio: radier con la parrilla y el tendedero, y pasto.
    piso("Piso del patio", x0, lx1, z0 - 1.6, z0 - GROSOR, _m("radier", (0.66, 0.65, 0.62), 0.95), escala=2.0)
    pasto(lx1, x1 + 1.0, z0 - 2.4, z0 - GROSOR)
    pasto(x0 - 0.6, lx1, z0 - 2.4, z0 - 1.6)
    fierro = _m("fierro_parrilla", (0.12, 0.12, 0.13), 0.6)
    c.caja("Parrilla", (x0 + 0.7, 0.75, z0 - 0.9), (0.8, 0.08, 0.5), fierro)
    for dx in (-0.35, 0.35):
        c.caja("Pata de la parrilla", (x0 + 0.7 + dx, 0.37, z0 - 0.9), (0.04, 0.74, 0.04), fierro)
    c.caja("Carbon", (x0 + 0.7, 0.8, z0 - 0.9), (0.7, 0.02, 0.4), _m("carbon", (0.20, 0.18, 0.17), 0.95))
    cordel = _m("cordel", (0.85, 0.85, 0.82), 0.8)
    for dx in (0.0, 2.6):
        c.cilindro("Poste del tendedero", (lx1 + 0.6 + dx, 0.9, z0 - 1.8), 0.025, 1.8, _m("fierro_tendedero", (0.55, 0.55, 0.56), 0.5), lados=8)
    c.caja("Cordel", (lx1 + 1.9, 1.75, z0 - 1.8), (2.6, 0.01, 0.01), cordel)
    for k, color in enumerate(((0.30, 0.42, 0.62), (0.80, 0.78, 0.72), (0.62, 0.28, 0.26))):
        c.caja("Ropa tendida", (lx1 + 1.0 + k * 0.8, 1.48, z0 - 1.8), (0.45, 0.55, 0.02), _m("ropa_tendida_%d" % k, color, 0.9))
    comedor(x0 + 2.2, z0 + 1.4, sillas=6, largo=1.6, color=(0.38, 0.27, 0.18))
    _anclas_plano(p, tele_x=lx1 - 0.9, mesa=(-1.6, 0.0, 0.6), sillon=(lx1 - 0.45, 0.0, 0.6), gente=(-0.7, 0.0, -0.6),
                  planta=(x0 + 0.45, 0.0, p["z0"] + 2.6), mecedora=(x0 + 1.6, 0.0, p["z0"] - 0.9))


def depto_conserje():
    """Departamento de 100 m² con conserje en una torre de 20 pisos de Las Condes. Se ven 60 m²:
    el living-comedor grande con cocina abierta de isla, el dormitorio en suite y, adelante, la
    terraza de 1,8 m con baranda de aluminio. 9,0 × 6,6 m.

    Piso de madera (parquet de roble), muros blancos, cielo de 2,6 m.
    """
    p = _depto_o_casa(9.0, 6.6, 2.6, 2.2, (0.93, 0.92, 0.89),
                      _tablas("parquet_roble", (0.68, 0.52, 0.36), (0.52, 0.38, 0.25), tablas=8, semilla=23),
                      _tablas("parquet_roble", (0.68, 0.52, 0.36), (0.52, 0.38, 0.25), tablas=8, semilla=23),
                      _ceramica("porcelanato_bano", (0.86, 0.85, 0.82), (0.74, 0.73, 0.70), baldosas=3, semilla=24),
                      frente=False, dormitorio_desde=0.3, cocina_color=(0.97, 0.97, 0.96), cubierta=(0.90, 0.90, 0.88),
                      puerta_entrada=(0.30, 0.22, 0.16), ventana_dorm=1.6)
    muro_mat = _m("muro_%.2f_%.2f_%.2f" % (0.93, 0.92, 0.89), (0.93, 0.92, 0.89), 0.9)
    x0, x1, z0, z1, lx1 = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"]
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.6, muro_mat)
    ventanal(x0 - GROSOR, lx1, z0 - GROSOR / 2, 2.5)
    piso("Piso de la terraza", x0, lx1 + 1.2, z0 - 1.9, z0 - GROSOR, _tablas("deck", (0.55, 0.42, 0.30), (0.42, 0.31, 0.22), tablas=6, semilla=25), escala=1.6)
    baranda(x0, lx1 + 1.2, z0 - 1.9)
    baranda(z0 - 1.9, z0 - GROSOR, lx1 + 1.2, eje="z")
    madera = _m("terraza_mesa", (0.30, 0.24, 0.18), 0.6)
    c.cilindro("Mesa de terraza", (x0 + 1.0, 0.37, z0 - 1.0), 0.35, 0.03, madera, eje="y", lados=20)
    c.cilindro("Pie de la mesa", (x0 + 1.0, 0.18, z0 - 1.0), 0.04, 0.36, madera, eje="y", lados=8)
    for k in range(3):
        c.cilindro("Macetero", (x0 + 2.6 + k * 0.9, 0.3, z0 - 1.6), 0.2, 0.6, _m("macetero_gris", (0.45, 0.45, 0.44), 0.9), eje="y", lados=14)
        c.esfera("Arbusto", (x0 + 2.6 + k * 0.9, 0.8, z0 - 1.6), 0.3, _m("follaje_terraza", (0.30, 0.46, 0.28), 0.9))
    # Isla de cocina y comedor de 6.
    c.caja("Isla", (x0 + 2.0, 0.46, z1 - 1.5), (1.8, 0.92, 0.8), _m("puertas_cocina_0.97", (0.97, 0.97, 0.96), 0.5))
    c.caja("Cubierta de la isla", (x0 + 2.0, 0.94, z1 - 1.5), (1.9, 0.04, 0.9), _m("cuarzo", (0.90, 0.90, 0.88), 0.25))
    comedor(x0 + 1.6, z0 + 1.6, sillas=6, largo=1.8, color=(0.24, 0.18, 0.14))
    _anclas_plano(p, tele_x=lx1 - 1.0, mesa=(-0.9, 0.0, 0.3), sillon=(lx1 - 0.45, 0.0, 0.3), gente=(-0.6, 0.0, -0.9),
                  planta=(x0 + 0.45, 0.0, z0 + 2.9), mecedora=(lx1 - 0.6, 0.0, z0 + 0.6))


def casa_condominio():
    """Casa de 180 m² en un condominio de Las Condes. Se ve el living con chimenea, el comedor, la
    cocina y el dormitorio principal en suite; adelante, la terraza de madera y el jardín.

    9,6 × 7,0 m. Piso de madera, muros blanco hueso, cielo de 2,6 m.
    """
    p = _depto_o_casa(9.6, 7.0, 2.6, 2.6, (0.94, 0.92, 0.86),
                      _tablas("madera_rauli", (0.62, 0.44, 0.30), (0.48, 0.32, 0.21), tablas=7, semilla=27),
                      _tablas("madera_rauli", (0.62, 0.44, 0.30), (0.48, 0.32, 0.21), tablas=7, semilla=27),
                      _ceramica("porcelanato_bano", (0.86, 0.85, 0.82), (0.74, 0.73, 0.70), baldosas=3, semilla=24),
                      frente=False, dormitorio_desde=0.6, cocina_color=(0.42, 0.34, 0.26), cubierta=(0.88, 0.87, 0.84),
                      puerta_entrada=(0.26, 0.19, 0.14), ventana_dorm=1.4)
    muro_mat = _m("muro_%.2f_%.2f_%.2f" % (0.94, 0.92, 0.86), (0.94, 0.92, 0.86), 0.9)
    x0, x1, z0, z1, lx1 = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"]
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.6, muro_mat)
    ventanal(x0 - GROSOR, lx1, z0 - GROSOR / 2, 2.5)
    chimenea(lx1 - 1.0, z1, ancho=1.3)
    piso("Piso de la terraza", x0, lx1, z0 - 1.8, z0 - GROSOR, _tablas("deck", (0.55, 0.42, 0.30), (0.42, 0.31, 0.22), tablas=6, semilla=25), escala=1.6)
    pasto(x0 - 0.8, x1 + 1.0, z0 - 2.8, z0 - 1.8)
    pasto(lx1, x1 + 1.0, z0 - 1.8, z0 - GROSOR)
    for k, x in enumerate((x0 + 0.8, x0 + 2.0)):
        c.caja("Reposera", (x, 0.2, z0 - 1.0), (0.6, 0.12, 1.4), _m("reposera", (0.88, 0.86, 0.82), 0.8))
        c.caja("Respaldo", (x, 0.4, z0 - 0.4), (0.6, 0.45, 0.12), _m("reposera", (0.88, 0.86, 0.82), 0.8))
    comedor(x0 + 1.9, z0 + 1.6, sillas=6, largo=1.9, color=(0.30, 0.22, 0.16))
    c.caja("Isla", (x0 + 2.2, 0.46, z1 - 1.5), (1.6, 0.92, 0.75), _m("puertas_cocina_0.42", (0.42, 0.34, 0.26), 0.5))
    c.caja("Cubierta de la isla", (x0 + 2.2, 0.94, z1 - 1.5), (1.7, 0.04, 0.85), _m("cuarzo", (0.90, 0.90, 0.88), 0.25))
    _anclas_plano(p, tele_x=x0 + 3.6, mesa=(lx1 - 1.0, 0.0, 0.4), sillon=(lx1 - 0.45, 0.0, -0.6), gente=(-0.4, 0.0, -1.0),
                  planta=(lx1 - 0.45, 0.0, z1 - 0.5), mecedora=(x0 + 1.5, 0.0, z0 - 1.0))


def casa_piscina():
    """Casa grande de 300 m² con jardín y piscina (Las Condes). Se ve el ala del living: living y
    comedor de doble espacio, cocina, el dormitorio principal en suite y, adelante, la terraza de
    porcelanato con la piscina de 6 × 3 m y el pasto. 10,0 × 7,2 m de casa.
    """
    p = _depto_o_casa(10.0, 7.2, 2.7, 3.0, (0.95, 0.94, 0.91),
                      _ceramica("porcelanato_living", (0.86, 0.84, 0.80), (0.78, 0.76, 0.72), baldosas=2, semilla=29),
                      _tablas("madera_roble_claro", (0.76, 0.62, 0.46), (0.62, 0.48, 0.34), tablas=7, semilla=30),
                      _ceramica("porcelanato_bano", (0.86, 0.85, 0.82), (0.74, 0.73, 0.70), baldosas=3, semilla=24),
                      frente=False, dormitorio_desde=0.6, cocina_color=(0.20, 0.20, 0.21), cubierta=(0.92, 0.92, 0.90),
                      puerta_entrada=(0.24, 0.18, 0.13), ventana_dorm=1.6)
    muro_mat = _m("muro_%.2f_%.2f_%.2f" % (0.95, 0.94, 0.91), (0.95, 0.94, 0.91), 0.9)
    x0, x1, z0, z1, lx1 = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"]
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.7, muro_mat)
    ventanal(x0 - GROSOR, lx1, z0 - GROSOR / 2, 2.6)
    chimenea(lx1 - 1.1, z1, ancho=1.6)
    terraza = _ceramica("porcelanato_terraza", (0.80, 0.78, 0.74), (0.66, 0.65, 0.62), baldosas=2, semilla=31)
    piso("Piso de la terraza", x0 - 0.4, x1 + 0.6, z0 - 1.2, z0 - GROSOR, terraza, escala=1.6)
    # La piscina de 6 × 3 m con su borde, justo después de la terraza, y pasto alrededor.
    borde = _m("borde_piscina", (0.86, 0.84, 0.80), 0.8)
    px0, px1, pz0, pz1 = x0 + 0.8, x0 + 6.8, z0 - 4.5, z0 - 1.5
    c.caja("Borde de la piscina", ((px0 + px1) / 2, 0.02, pz1 + 0.15), (px1 - px0 + 0.6, 0.06, 0.3), borde)
    c.caja("Borde de la piscina", ((px0 + px1) / 2, 0.02, pz0 - 0.15), (px1 - px0 + 0.6, 0.06, 0.3), borde)
    c.caja("Borde de la piscina", (px0 - 0.15, 0.02, (pz0 + pz1) / 2), (0.3, 0.06, pz1 - pz0), borde)
    c.caja("Borde de la piscina", (px1 + 0.15, 0.02, (pz0 + pz1) / 2), (0.3, 0.06, pz1 - pz0), borde)
    c.caja("Agua de la piscina", ((px0 + px1) / 2, -0.12, (pz0 + pz1) / 2), (px1 - px0, 0.02, pz1 - pz0), _m("agua_piscina", (0.30, 0.62, 0.72), 0.05))
    c.caja("Fondo de la piscina", ((px0 + px1) / 2, -0.9, (pz0 + pz1) / 2), (px1 - px0, 0.04, pz1 - pz0), _m("fondo_piscina", (0.42, 0.72, 0.80), 0.4))
    pasto(x0 - 1.0, px0 - 0.3, pz0 - 0.3, z0 - 1.2)
    pasto(px1 + 0.3, x1 + 1.0, pz0 - 0.3, z0 - 1.2)
    for x in (px1 + 0.9, px1 + 1.8):
        c.caja("Reposera", (x, 0.2, z0 - 2.4), (0.6, 0.12, 1.4), _m("reposera", (0.88, 0.86, 0.82), 0.8))
        c.caja("Respaldo", (x, 0.4, z0 - 1.8), (0.6, 0.45, 0.12), _m("reposera", (0.88, 0.86, 0.82), 0.8))
    comedor(x0 + 1.9, z0 + 1.6, sillas=8, largo=2.2, color=(0.22, 0.17, 0.13))
    c.caja("Isla", (x0 + 2.4, 0.46, z1 - 1.5), (2.0, 0.92, 0.85), _m("puertas_cocina_0.20", (0.20, 0.20, 0.21), 0.5))
    c.caja("Cubierta de la isla", (x0 + 2.4, 0.94, z1 - 1.5), (2.1, 0.04, 0.95), _m("cuarzo", (0.90, 0.90, 0.88), 0.25))
    _anclas_plano(p, tele_x=x0 + 4.0, mesa=(lx1 - 1.1, 0.0, 0.4), sillon=(lx1 - 0.45, 0.0, -0.6), gente=(-0.9, 0.0, -1.0),
                  planta=(lx1 - 0.45, 0.0, z1 - 0.5), mecedora=(x0 + 1.4, 0.0, z0 - 0.7))

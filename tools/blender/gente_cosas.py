"""Lo que la gente de la escena tiene en las manos o usa mientras hace algo (D16b, "la escena 3D viva").

Medidas reales. Las cosas de la mano tienen el origen donde se agarran y miran como la persona: hacia
-z de Unity. Las de la cocina y la silla van sobre su mueble o sobre el piso.
"""

import math

import bpy

import comun as c


def celular():
    """Un celular de 7,2 x 15 cm, de pie, con la pantalla encendida hacia quien lo mira (+z)."""
    cuerpo = c.material("celular_cuerpo", (0.08, 0.09, 0.11), aspereza=0.35)
    pantalla = c.material("celular_pantalla", (0.62, 0.82, 0.93), aspereza=0.2)
    c.caja("Celular", (0, 0.045, 0), (0.072, 0.15, 0.010), cuerpo, bisel=0.004)
    c.caja("Pantalla del celular", (0, 0.045, 0.0052), (0.064, 0.138, 0.001), pantalla)


def libro():
    """Un libro abierto de 28 x 20 cm: el origen queda al medio de abajo del lomo y las páginas miran hacia +z."""
    tapa = c.material("libro_tapa", (0.42, 0.16, 0.14), aspereza=0.7)
    papel = c.material("libro_papel", (0.93, 0.90, 0.82), aspereza=0.9)
    tinta = c.material("libro_tinta", (0.45, 0.43, 0.40), aspereza=0.9)
    for lado in (-1, 1):
        for nombre, mat, x, prof, ancho, alto, z in (("Tapa", tapa, 0.072, 0.006, 0.144, 0.205, 0.0), ("Hojas", papel, 0.068, 0.012, 0.134, 0.190, 0.009)):
            o = c.caja(nombre, (lado * x, 0.10, z + 0.018), (ancho, alto, prof), mat, bisel=0.002)
            c.girar_y(o, -lado * 14)
        for fila in range(8):
            o = c.caja("Renglon", (lado * 0.068, 0.165 - fila * 0.018, 0.0340), (0.10 if fila % 4 != 3 else 0.06, 0.004, 0.0012), tinta)
            c.girar_y(o, -lado * 14)


def cuchara():
    """Cuchara de palo de 30 cm: el origen es donde se toma y la pala queda abajo."""
    palo = c.material("cuchara_palo", (0.66, 0.47, 0.29), aspereza=0.7)
    c.cilindro("Mango", (0, -0.08, 0), 0.007, 0.24, palo, lados=10)
    c.esfera("Pala", (0, -0.215, 0), 0.026, palo, escala=(1.0, 1.3, 0.35), lados=14)


def olla():
    """Olla de 24 cm con su comida, sobre el quemador: el origen es la base."""
    acero = c.material("olla_acero", (0.62, 0.64, 0.66), aspereza=0.3)
    asa = c.material("olla_asa", (0.10, 0.10, 0.11), aspereza=0.5)
    guiso = c.material("olla_guiso", (0.72, 0.36, 0.16), aspereza=0.6)
    c.cilindro("Olla", (0, 0.065, 0), 0.12, 0.13, acero, lados=32)
    c.aro("Borde de la olla", (0, 0.13, 0), 0.12, 0.005, acero, eje="y")
    c.cilindro("Guiso", (0, 0.1305, 0), 0.113, 0.002, guiso, lados=32)
    for x in (-0.142, 0.142):
        c.caja("Asa", (x, 0.105, 0), (0.05, 0.014, 0.07), asa, bisel=0.005)


def silla():
    """Silla de madera de comedor: asiento de 42 x 42 cm a 45 cm del piso, con el respaldo en +z."""
    veta = c.textura_madera("veta_silla", claro=(0.66, 0.50, 0.34), oscuro=(0.52, 0.38, 0.25), semilla=23)
    madera = c.material("madera_silla", (1, 1, 1), aspereza=0.55, textura=veta)
    piezas = [c.caja("Asiento", (0, 0.435, 0), (0.42, 0.03, 0.42), madera, bisel=0.01)]
    for x in (-0.185, 0.185):
        piezas.append(c.caja("Pata de adelante", (x, 0.21, -0.185), (0.035, 0.42, 0.035), madera, bisel=0.005, ahusado=0.75))
        piezas.append(c.caja("Pata de atras", (x, 0.45, 0.19), (0.035, 0.90, 0.03), madera, bisel=0.005))
    for y in (0.62, 0.74, 0.86):
        piezas.append(c.caja("Travesano", (0, y, 0.19), (0.34, 0.055, 0.018), madera, bisel=0.005))
    for p in piezas:
        c.uv_cubo(p, escala=0.5)


def cuaderno():
    """Cuaderno universitario abierto con apuntes y lápiz: el origen es el centro, sobre la mesa."""
    papel = c.material("cuaderno_papel", (0.95, 0.94, 0.89), aspereza=0.9)
    tapa = c.material("cuaderno_tapa", (0.16, 0.34, 0.52), aspereza=0.6)
    tinta = c.material("cuaderno_tinta", (0.32, 0.38, 0.58), aspereza=0.9)
    lapiz = c.material("lapiz_madera", (0.90, 0.70, 0.22), aspereza=0.5)
    c.caja("Tapa", (0, 0.002, 0), (0.42, 0.004, 0.275), tapa)
    for lado in (-1, 1):
        c.caja("Hojas", (lado * 0.103, 0.008, 0), (0.198, 0.008, 0.265), papel, bisel=0.002)
        for fila in range(9 if lado < 0 else 5):
            c.caja("Renglon", (lado * 0.103, 0.0125, 0.10 - fila * 0.024), (0.15, 0.001, 0.005), tinta)
    c.girar_y(c.cilindro("Lapiz", (0.16, 0.017, -0.05), 0.004, 0.16, lapiz, eje="z", lados=8), 28)


def cubos():
    """Cubos de madera para jugar en el suelo: el origen es el centro del juego."""
    for i, (x, y, z, giro, color) in enumerate(((-0.09, 0, 0.02, 12, (0.80, 0.30, 0.24)), (0.02, 0, 0.03, -8, (0.24, 0.50, 0.68)),
                                                (-0.035, 1, 0.025, 20, (0.90, 0.72, 0.28)), (0.17, 0, -0.06, 35, (0.36, 0.58, 0.36)), (-0.22, 0, -0.09, 50, (0.86, 0.78, 0.62)))):
        o = c.caja("Cubo", (x, 0.045 + y * 0.09, z), (0.09, 0.09, 0.09), c.material("cubo_%d" % i, color, aspereza=0.6), bisel=0.008)
        c.girar_y(o, giro)


def frazada():
    """La frazada sobre quien está enfermo en cama: 1,12 x 1,34 m con el bulto del cuerpo. El origen es el medio de la cama, en el piso."""
    ancho, largo = 40, 48
    puntos, caras = [], []
    for j in range(largo + 1):
        z = -0.95 + j / largo * 1.34
        for i in range(ancho + 1):
            x = -0.56 + i / ancho * 1.12
            alto = 0.555 + 0.31 * math.exp(-((x / 0.30) ** 4)) + 0.012 * math.sin(z * 17 + x * 9) + 0.01 * math.sin(x * 23)
            if z < -0.75:
                # Cae por los pies de la cama.
                alto = 0.545 + (alto - 0.545) * (1 + 0.25 * math.exp(-(((z + 0.8) / 0.08) ** 2))) * max(0.0, (z + 0.95) / 0.2) ** 0.5
            puntos.append(tuple(c.unity(x, alto, z)))
    for j in range(largo):
        for i in range(ancho):
            a = j * (ancho + 1) + i
            caras.append((a, a + 1, a + ancho + 2, a + ancho + 1))
    malla = bpy.data.meshes.new("Frazada")
    malla.from_pydata(puntos, [], caras)
    objeto = bpy.data.objects.new("Frazada", malla)
    bpy.context.scene.collection.objects.link(objeto)
    malla.materials.append(c.material("frazada_enfermo", (0.36, 0.27, 0.52), aspereza=0.95))
    for cara in malla.polygons:
        cara.use_smooth = True
    grosor = objeto.modifiers.new("Grosor", "SOLIDIFY")
    grosor.thickness = 0.03
    bpy.context.view_layer.objects.active = objeto
    bpy.ops.object.modifier_apply(modifier=grosor.name)


# ---------------------------------------------------------------- lo de la pega

def tabla():
    """Tabla con papeles de 23 x 32 cm: se toma del borde de abajo y los papeles miran a quien la lee (+z)."""
    cafe = c.material("tabla_madera", (0.50, 0.34, 0.20), aspereza=0.7)
    papel = c.material("tabla_papel", (0.95, 0.95, 0.92), aspereza=0.9)
    tinta = c.material("tabla_tinta", (0.35, 0.37, 0.42), aspereza=0.9)
    fierro = c.material("tabla_pinza", (0.60, 0.62, 0.65), aspereza=0.3)
    c.caja("Tabla", (0, 0.12, 0), (0.23, 0.32, 0.005), cafe, bisel=0.002)
    c.caja("Papeles", (0, 0.11, 0.0045), (0.205, 0.285, 0.004), papel)
    c.caja("Pinza", (0, 0.265, 0.007), (0.09, 0.025, 0.012), fierro, bisel=0.003)
    for fila in range(9):
        c.caja("Renglon", (-0.012 if fila % 3 else 0, 0.215 - fila * 0.024, 0.0072), (0.14 if fila % 3 else 0.165, 0.005, 0.001), tinta)


def bandeja():
    """Bandeja redonda de garzón (38 cm) con un plato y dos vasos: el origen es donde la sostiene la palma."""
    negro = c.material("bandeja_negra", (0.10, 0.11, 0.12), aspereza=0.45)
    loza = c.material("bandeja_loza", (0.93, 0.92, 0.89), aspereza=0.3)
    comida = c.material("bandeja_comida", (0.72, 0.42, 0.20), aspereza=0.7)
    verde = c.material("bandeja_ensalada", (0.36, 0.55, 0.26), aspereza=0.8)
    jugo = c.material("bandeja_jugo", (0.88, 0.45, 0.22), aspereza=0.2)
    c.cilindro("Bandeja", (0, 0.012, 0), 0.19, 0.010, negro, lados=36)
    c.aro("Borde de la bandeja", (0, 0.020, 0), 0.187, 0.006, negro, eje="y", lados=36)
    c.cilindro("Plato", (-0.055, 0.026, 0.02), 0.105, 0.014, loza, lados=28)
    c.esfera("Comida", (-0.075, 0.036, 0.03), 0.045, comida, escala=(1.0, 0.45, 0.8), lados=14)
    c.esfera("Ensalada", (-0.025, 0.036, 0.0), 0.034, verde, escala=(1.0, 0.5, 1.0), lados=12)
    for x, z in ((0.10, -0.045), (0.105, 0.05)):
        c.cilindro("Vaso", (x, 0.072, z), 0.030, 0.11, jugo, lados=16)


def pala():
    """Pala de 1,10 m: el origen es donde agarra la mano de arriba y la hoja queda abajo."""
    palo = c.material("pala_palo", (0.68, 0.50, 0.30), aspereza=0.7)
    fierro = c.material("pala_hoja", (0.42, 0.44, 0.47), aspereza=0.4)
    c.cilindro("Mango de la pala", (0, -0.34, 0), 0.016, 0.88, palo, lados=12)
    c.caja("Hoja de la pala", (0, -0.90, 0), (0.21, 0.28, 0.012), fierro, bisel=0.005, ahusado=0.72)
    c.cilindro("Cuello de la pala", (0, -0.75, 0), 0.021, 0.09, fierro, lados=12)


def llana():
    """Llana para estucar: se toma del mango y la plancha queda adelante (-z), contra el muro."""
    palo = c.material("llana_mango", (0.66, 0.44, 0.24), aspereza=0.7)
    fierro = c.material("llana_plancha", (0.66, 0.68, 0.70), aspereza=0.3)
    c.cilindro("Mango de la llana", (0, 0, 0), 0.015, 0.13, palo, eje="x", lados=12)
    for x in (-0.055, 0.055):
        c.caja("Brazo de la llana", (x, 0, -0.025), (0.012, 0.012, 0.05), fierro)
    c.caja("Plancha de la llana", (0, 0, -0.052), (0.26, 0.11, 0.004), fierro)


def casco():
    """Casco de seguridad: el origen es el centro de la cabeza (como el pelo) y la visera mira hacia -z."""
    import math

    import bpy

    blanco = c.material("casco_plastico", (0.93, 0.93, 0.90), aspereza=0.35)
    lados, filas = 32, 9
    ancho, fondo, base, alto = 0.112, 0.136, 0.052, 0.108
    puntos, caras = [], []
    for j in range(filas):
        a = (math.pi / 2) * j / filas
        for i in range(lados):
            b = 2 * math.pi * i / lados
            r = math.cos(a) ** 0.8
            puntos.append(c.unity(ancho * r * math.cos(b), base + alto * math.sin(a), 0.012 + fondo * r * math.sin(b)))
    puntos.append(c.unity(0, base + alto, 0.012))
    for j in range(filas - 1):
        for i in range(lados):
            k = (i + 1) % lados
            caras.append((j * lados + i, j * lados + k, (j + 1) * lados + k, (j + 1) * lados + i))
    for i in range(lados):
        caras.append(((filas - 1) * lados + i, (filas - 1) * lados + (i + 1) % lados, len(puntos) - 1))
    malla = bpy.data.meshes.new("Casco")
    malla.from_pydata(puntos, [], caras)
    malla.update()
    domo = c._objeto("Casco", malla, blanco)
    # El grosor le da su lado de adentro: Unity no dibuja el reverso de las caras.
    grosor = domo.modifiers.new("Grosor", "SOLIDIFY")
    grosor.thickness = 0.005
    grosor.offset = 0
    domo.data.shade_smooth()
    c.caja("Nervio del casco", (0, base + alto * 0.94, 0.012), (0.030, 0.020, 0.17), blanco, bisel=0.008)
    visera = c.cilindro("Visera", (0, base + 0.002, -0.090), 0.088, 0.007, blanco, lados=28)
    visera.scale = (1.0, 0.85, 1.0)


def arena():
    """Montón de arena de una obra, de 1,1 m: el origen es el centro, en el piso."""
    grano = c.material("arena_obra", (0.76, 0.66, 0.48), aspereza=0.98)
    for x, z, r, alto in ((0, 0, 0.55, 0.62), (0.28, 0.16, 0.36, 0.5), (-0.30, -0.10, 0.34, 0.45)):
        c.esfera("Arena", (x, -0.02, z), r, grano, escala=(1.0, alto, 0.85), lados=24)

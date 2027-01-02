"""El cenicero y la cajetilla de quien fuma, en la esquina libre de la mesa (escena.casa.cigarros).

Medidas reales: cenicero de vidrio de 9 cm y cajetilla de 20 (5,5 x 8,7 x 2,2 cm) sin marca, con la advertencia
que ocupa la mitad de la cara.
"""

import math

import comun as c

MESA = 0.44
X, Z = -0.515, -0.395


def armar():
    vidrio = c.material("vidrio_cenicero", (0.42, 0.52, 0.50), aspereza=0.12)
    fondo = c.material("fondo_cenicero", (0.24, 0.30, 0.29), aspereza=0.3)
    ceniza = c.material("ceniza", (0.52, 0.51, 0.49), aspereza=0.95)
    filtro = c.material("filtro_cigarro", (0.80, 0.52, 0.28), aspereza=0.8)
    papel = c.material("papel_cigarro", (0.95, 0.94, 0.91), aspereza=0.8)
    quemado = c.material("punta_quemada", (0.16, 0.14, 0.13), aspereza=0.95)

    c.cilindro("Base", (X, MESA + 0.006, Z), 0.043, 0.012, vidrio, lados=32)
    # Un solo borde redondo de vidrio, hecho de trozos, con el fondo hundido.
    for i in range(32):
        a = math.tau * i / 32
        trozo = c.caja("Borde", (X + 0.040 * math.cos(a), MESA + 0.019, Z + 0.040 * math.sin(a)), (0.008, 0.026, 0.0085), vidrio, bisel=0.0015)
        c.girar_y(trozo, math.degrees(-a))
    c.cilindro("Fondo", (X, MESA + 0.0125, Z), 0.036, 0.002, fondo, lados=32)
    c.cilindro("Ceniza", (X + 0.006, MESA + 0.0145, Z - 0.004), 0.021, 0.003, ceniza, lados=14)

    # Tres colillas aplastadas, cada una para su lado.
    for dx, dz, giro in ((-0.012, 0.010, 25), (0.010, 0.012, -50), (0.004, -0.014, 80)):
        g = math.radians(giro)
        ux, uz = math.cos(g), -math.sin(g)
        for nombre, mat, corre, largo in (("Filtro", filtro, 0.0, 0.018), ("Papel", papel, 0.012, 0.007), ("Punta", quemado, 0.0165, 0.003)):
            p = c.cilindro(nombre, (X + dx + ux * corre, MESA + 0.0195, Z + dz + uz * corre), 0.0038, largo, mat, eje="x", lados=10)
            c.girar_y(p, giro)

    # La cajetilla acostada: blanca, sin marca, con la tapa marcada y la advertencia en la mitad de abajo.
    px, pz, giro = -0.625, -0.392, 8
    caja = c.material("cajetilla", (0.93, 0.92, 0.89), aspereza=0.45)
    tapa = c.material("tapa_cajetilla", (0.62, 0.16, 0.16), aspereza=0.45)
    aviso = c.material("advertencia", (0.13, 0.13, 0.14), aspereza=0.55)
    linea = c.material("letra_advertencia", (0.90, 0.88, 0.80), aspereza=0.6)
    g = math.radians(giro)

    def puesta(nombre, dx, y, dz, tam, mat, bisel=0.0):
        pieza = c.caja(nombre, (px + dx * math.cos(g) + dz * math.sin(g), y, pz - dx * math.sin(g) + dz * math.cos(g)), tam, mat, bisel=bisel)
        c.girar_y(pieza, giro)

    puesta("Cajetilla", 0, MESA + 0.011, -0.0125, (0.055, 0.022, 0.062), caja, 0.0015)
    puesta("Tapa", 0, MESA + 0.011, 0.031, (0.0552, 0.0222, 0.0245), tapa, 0.0015)
    puesta("Advertencia", 0, MESA + 0.0224, -0.022, (0.050, 0.0008, 0.038), aviso)
    for i, ancho in enumerate((0.040, 0.034, 0.038)):
        puesta("Renglon", 0, MESA + 0.0231, -0.012 - i * 0.0095, (ancho, 0.0006, 0.0035), linea)

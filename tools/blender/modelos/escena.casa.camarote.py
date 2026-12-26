"""Compartes pieza con un hermano (escena.casa.camarote, pantallas de tu familia, boceto 5): el camarote.

Sobre tu cama de una plaza (mueble.cama: 0,90 x 1,90 m, cabecera hacia +z) va la cama de arriba de
un camarote de madera, como los que se venden en las tiendas de muebles: cuatro pilares de 1,65 m,
la cama de arriba con su colchón a 1,35 m del suelo, una baranda hacia la pieza (+x) y la escalera a
los pies. Arriba, la frazada de otro color y la mochila de tu hermano; abajo, a los pies, su pelota.
Las medidas son desde el ancla de la cama (ancla.cama), igual que mueble.cama.
"""

import comun as c

LARGO = 1.9
ANCHO = 0.9
ALTO_PILAR = 1.65
BASE_ARRIBA = 1.12
ALTO_BASE = 0.1
GROSOR_COLCHON = 0.14


def armar():
    veta = c.textura_madera("veta_camarote", claro=(0.66, 0.50, 0.34), oscuro=(0.48, 0.34, 0.22), semilla=29, vertical=True)
    madera = c.material("madera_camarote", (1, 1, 1), aspereza=0.55, textura=veta)

    # Los cuatro pilares, un poco por fuera de tu cama.
    px = ANCHO / 2 + 0.04
    pz = LARGO / 2 + 0.02
    for dx in (-px, px):
        for dz in (-pz, pz):
            pilar = c.caja("Pilar", (dx, ALTO_PILAR / 2, dz), (0.06, ALTO_PILAR, 0.06), madera, bisel=0.008)
            c.uv_cubo(pilar, escala=1.2)

    # La cama de arriba: el marco, las tablas y el colchón.
    marco = c.caja("Marco de arriba", (0, BASE_ARRIBA, 0), (ANCHO + 0.1, ALTO_BASE, LARGO + 0.06), madera, bisel=0.01)
    c.uv_cubo(marco, escala=1.6)
    colchon = c.material("colchon_arriba", (0.93, 0.92, 0.89), aspereza=0.9)
    arriba = BASE_ARRIBA + ALTO_BASE / 2
    c.caja("Colchon de arriba", (0, arriba + GROSOR_COLCHON / 2, 0), (ANCHO - 0.04, GROSOR_COLCHON, LARGO - 0.06), colchon, bisel=0.04, segmentos=4)

    # La frazada de tu hermano: verde a rayas, distinta de la tuya.
    tela = c.material("frazada_arriba", (1, 1, 1), aspereza=0.95,
                      textura=c.textura_tela("tela_frazada_arriba", (0.32, 0.52, 0.36), semilla=31, rayas=((0.90, 0.86, 0.70), 28)))
    cima = arriba + GROSOR_COLCHON
    largo_frazada = LARGO * 0.7
    fr = c.caja("Frazada de arriba", (0, cima - 0.03, -LARGO / 2 + largo_frazada / 2), (ANCHO + 0.02, 0.09, largo_frazada), tela, bisel=0.03, segmentos=4)
    c.uv_cubo(fr, escala=0.8)
    funda = c.material("funda_arriba", (1, 1, 1), aspereza=0.9, textura=c.textura_tela("tela_funda_arriba", (0.93, 0.90, 0.84), semilla=37))
    c.caja("Almohada de arriba", (0, cima + 0.05, LARGO / 2 - 0.24), (0.58, 0.12, 0.34), funda, bisel=0.05, segmentos=4)

    # La cabecera y los pies de arriba, y la baranda hacia la pieza (deja libre la entrada de la escalera).
    for dz, nombre in ((pz, "Cabecera de arriba"), (-pz, "Pies de arriba")):
        c.caja(nombre, (0, cima + 0.14, dz), (ANCHO + 0.08, 0.28, 0.04), madera, bisel=0.006)
    c.caja("Baranda", (px, cima + 0.2, 0.25), (0.04, 0.06, 1.2), madera, bisel=0.006)
    for dz in (-0.3, 0.25, 0.8):
        c.caja("Barrote", (px, cima + 0.08, dz), (0.035, 0.18, 0.035), madera, bisel=0.004)

    # La escalera a los pies, del lado de la pieza: dos largueros y cuatro peldaños.
    ex = px + 0.04
    for dz in (-pz + 0.06, -pz + 0.42):
        c.caja("Larguero", (ex, (cima + 0.1) / 2, dz), (0.04, cima + 0.1, 0.04), madera, bisel=0.005)
    for i in range(4):
        y = 0.3 + i * 0.28
        c.caja("Peldano", (ex, y, -pz + 0.24), (0.035, 0.035, 0.36), madera, bisel=0.004)

    # La mochila de tu hermano sobre su cama, y su pelota en el suelo, a los pies.
    lona = c.material("mochila_hermano", (0.78, 0.26, 0.24), aspereza=0.8)
    mochila = c.caja("Mochila de tu hermano", (0.05, cima + 0.14, -0.35), (0.3, 0.26, 0.16), lona, bisel=0.05, segmentos=3)
    c.girar_y(mochila, 20)
    c.caja("Bolsillo", (0.06, cima + 0.08, -0.44), (0.22, 0.12, 0.04), c.material("bolsillo_mochila", (0.62, 0.18, 0.18), aspereza=0.8), bisel=0.02)
    cuero = c.material("pelota", (0.95, 0.95, 0.93), aspereza=0.5)
    c.esfera("Pelota", (px + 0.35, 0.11, -pz - 0.15), 0.11, cuero)
    for ang in (0, 60, 120):
        parche = c.esfera("Parche", (px + 0.35, 0.11, -pz - 0.15), 0.112, c.material("parche_pelota", (0.12, 0.12, 0.12), aspereza=0.5), escala=(1.0, 0.25, 0.25))
        c.girar_z(parche, ang)

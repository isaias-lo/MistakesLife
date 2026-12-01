"""Con licencia médica (escena.casa.licencia_reposo, D8-2b): la pieza de alguien que hace reposo.

Junto a la cabecera de la cama, un velador con la licencia impresa con su timbre, los remedios,
el vaso de agua, el termómetro y la lámpara encendida. Sobre la cama, una bandeja con una taza
de té y un plato con galletas, y un cojín extra para estar sentado. Las medidas son desde el
ancla de la cama (ancla.cama): la cama va centrada en x = 0,3, mide 1,90 m a lo largo de z y su
colchón queda a 0,5 m; la cabecera está hacia +z. El velador va a la derecha, fuera de la cama de
dos plazas (1,60 m), para que calce con las dos camas de adulto.
"""

import comun as c
import papeles as p

ALTO_COLCHON = 0.5
VELADOR_X = 1.36
VELADOR_Z = 0.72
VELADOR_ALTO = 0.52


def licencia():
    """La licencia electrónica impresa: el encabezado azul, los renglones, el folio y el timbre."""
    pix = p.hoja(220, 160, p.PAPEL, 21)
    p.rect(pix, 0.04, 0.12, 0.06, 0.94, (0.16, 0.33, 0.58))
    p.renglones(pix, 0.18, 0.30, 0.08, 0.7, p.TINTA, 21, paso=0.05, grueso=0.35)
    p.borde(pix, 0.34, 0.52, 0.08, 0.92, (0.45, 0.5, 0.6), grueso=1)
    p.renglones(pix, 0.37, 0.5, 0.12, 0.85, p.TINTA, 22, paso=0.045, grueso=0.3)
    p.renglones(pix, 0.58, 0.82, 0.08, 0.9, p.TINTA, 23, paso=0.05, grueso=0.3)
    p.firma(pix, 0.9, 0.3, 0.35, semilla=21)
    p.sello(pix, 0.86, 0.74, 0.12, (0.72, 0.13, 0.12), semilla=21, opaco=0.7)
    return pix


def caja_remedio(color):
    pix = p.hoja(64, 128, (0.97, 0.97, 0.97), 31, grano=0.0)
    p.rect(pix, 0.0, 0.3, 0.0, 1.0, color)
    p.renglones(pix, 0.45, 0.85, 0.08, 0.7, (0.2, 0.2, 0.25), 31, paso=0.16, grueso=0.4)
    return pix


def velador():
    veta = c.textura_madera("veta_velador", claro=(0.60, 0.44, 0.30), oscuro=(0.44, 0.31, 0.20), semilla=13)
    madera = c.material("madera_velador", (1, 1, 1), aspereza=0.55, textura=veta)
    cuerpo = c.caja("Velador", (VELADOR_X, VELADOR_ALTO / 2, VELADOR_Z), (0.42, VELADOR_ALTO, 0.38), madera, bisel=0.01, segmentos=2)
    c.uv_cubo(cuerpo, escala=1.4)
    # El cajón y su tirador, hacia los pies de la cama (-z).
    c.caja("Cajon", (VELADOR_X, VELADOR_ALTO - 0.12, VELADOR_Z - 0.192), (0.36, 0.14, 0.008), madera, bisel=0.003)
    c.esfera("Tirador", (VELADOR_X, VELADOR_ALTO - 0.12, VELADOR_Z - 0.2), 0.012, c.material("tirador", (0.75, 0.68, 0.5), aspereza=0.3))


def sobre_el_velador():
    arriba = VELADOR_ALTO

    # La licencia, un poco girada, con el timbre a la vista.
    p.en_mesa("Licencia medica", p.mat_hoja("licencia_impresa", licencia()), VELADOR_X - 0.07, VELADOR_Z - 0.06, 0.16, 0.22, abajo=arriba, grueso=0.0012, giro=-12)

    # Los remedios: dos cajas y un frasco de jarabe.
    for i, (dx, dz, color, giro) in enumerate([(0.11, 0.1, (0.86, 0.38, 0.22), 18), (0.1, -0.02, (0.25, 0.55, 0.80), -8)]):
        blanco = c.material(f"caja_reposo_{i}", (0.97, 0.97, 0.97), aspereza=0.5)
        caja = c.caja("Caja de remedio", (VELADOR_X + dx, arriba + 0.0225, VELADOR_Z + dz), (0.1, 0.045, 0.06), blanco, bisel=0.0015)
        c.girar_y(caja, giro)
        tapa = p.en_mesa("Cara de la caja", p.mat_hoja(f"tapa_reposo_{i}", caja_remedio(color), aspereza=0.5), VELADOR_X + dx, VELADOR_Z + dz, 0.098, 0.058, abajo=arriba + 0.045, grueso=0.0006)
        c.girar_y(tapa, giro)
    ambar = c.material("jarabe", (0.55, 0.28, 0.08), aspereza=0.15)
    c.cilindro("Jarabe", (VELADOR_X - 0.14, arriba + 0.06, VELADOR_Z + 0.12), 0.028, 0.12, ambar, lados=18)
    c.cilindro("Tapa del jarabe", (VELADOR_X - 0.14, arriba + 0.13, VELADOR_Z + 0.12), 0.02, 0.02, c.material("tapa_jarabe", (0.95, 0.95, 0.94), aspereza=0.4), lados=14)

    # El vaso de agua a medio tomar.
    vidrio = c.material("vidrio_vaso", (0.80, 0.88, 0.92), aspereza=0.05)
    agua = c.material("agua_vaso", (0.62, 0.78, 0.86), aspereza=0.05)
    c.cilindro("Vaso", (VELADOR_X + 0.02, arriba + 0.055, VELADOR_Z + 0.13), 0.034, 0.11, vidrio, lados=18)
    c.cilindro("Agua", (VELADOR_X + 0.02, arriba + 0.035, VELADOR_Z + 0.13), 0.031, 0.065, agua, lados=18)

    # El termómetro digital, acostado.
    termo = c.caja("Termometro", (VELADOR_X - 0.02, arriba + 0.006, VELADOR_Z - 0.15), (0.13, 0.012, 0.022), c.material("termometro", (0.95, 0.95, 0.96), aspereza=0.3), bisel=0.004)
    c.girar_y(termo, 30)

    # La lámpara del velador, encendida (pantalla de tela cálida).
    pie = c.material("pie_lampara", (0.30, 0.28, 0.26), aspereza=0.4)
    c.cilindro("Base lampara", (VELADOR_X + 0.12, arriba + 0.01, VELADOR_Z + 0.02), 0.06, 0.02, pie, lados=20)
    c.cilindro("Pie lampara", (VELADOR_X + 0.12, arriba + 0.13, VELADOR_Z + 0.02), 0.01, 0.22, pie, lados=10)
    c.caja("Pantalla lampara", (VELADOR_X + 0.12, arriba + 0.27, VELADOR_Z + 0.02), (0.18, 0.15, 0.18), c.material("pantalla_lampara", (0.96, 0.86, 0.62), aspereza=0.9), bisel=0.01, ahusado=0.7)


def sobre_la_cama():
    # Un cojín extra apoyado en la cabecera, para estar sentado en cama.
    funda = c.material("cojin_reposo", (1, 1, 1), aspereza=0.9, textura=c.textura_tela("tela_cojin_reposo", (0.78, 0.70, 0.55), semilla=17))
    cojin = c.caja("Cojin", (0.3, ALTO_COLCHON + 0.2, 0.68), (0.5, 0.36, 0.14), funda, bisel=0.06, segmentos=4)
    c.girar_x(cojin, -18)

    # La bandeja con la taza de té y el plato con galletas, sobre la frazada.
    madera = c.material("bandeja", (0.70, 0.55, 0.38), aspereza=0.5)
    y = ALTO_COLCHON + 0.02  # la cara de arriba de la frazada queda a 0,51 m
    bandeja = c.caja("Bandeja", (0.32, y, -0.15), (0.44, 0.016, 0.3), madera, bisel=0.004)
    c.girar_y(bandeja, 8)
    for dx, dz, largo, ancho in ((0, 0.145, 0.44, 0.02), (0, -0.145, 0.44, 0.02)):
        borde = c.caja("Borde bandeja", (0.32 + dx, y + 0.02, -0.15 + dz), (largo, 0.03, ancho), madera, bisel=0.003)
        c.girar_y(borde, 8)
    loza = c.material("loza", (0.96, 0.95, 0.92), aspereza=0.3)
    te = c.material("te", (0.45, 0.22, 0.08), aspereza=0.1)
    c.cilindro("Taza", (0.24, y + 0.048, -0.12), 0.042, 0.08, loza, lados=20)
    c.cilindro("Te", (0.24, y + 0.08, -0.12), 0.038, 0.012, te, lados=20)
    c.cilindro("Asa", (0.29, y + 0.05, -0.12), 0.018, 0.012, loza, eje="z", lados=12)
    c.cilindro("Plato", (0.42, y + 0.014, -0.18), 0.075, 0.012, loza, lados=24)
    galleta = c.material("galleta", (0.80, 0.62, 0.38), aspereza=0.8)
    for i, (dx, dz) in enumerate(((-0.025, 0.0), (0.02, 0.02), (0.015, -0.03))):
        c.cilindro("Galleta", (0.42 + dx, y + 0.024 + i * 0.006, -0.18 + dz), 0.025, 0.007, galleta, lados=16)


def armar():
    velador()
    sobre_el_velador()
    sobre_la_cama()

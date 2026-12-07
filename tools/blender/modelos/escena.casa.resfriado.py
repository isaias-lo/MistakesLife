"""Con un resfrío o una influenza (escena.casa.resfriado, enfermedades comunes parte 1).

La caja de pañuelos desechables sobre la cama, los pañuelos usados arrugados alrededor y el
basurero chico junto a la cama, lleno de pañuelos. Sale las semanas después de que la médica dice
que es un resfrío o una influenza. Desde el ancla de la cama (ancla.cama): la cama va centrada en
x = 0,3 y su colchón queda a 0,5 m; la cabecera está hacia +z. El basurero va a la izquierda,
fuera de la cama de dos plazas (borde en x = -0,5), y lo de la derecha queda libre para el velador.
"""

import random

import comun as c

ALTO_COLCHON = 0.52


def pañuelo(nombre, centro, tamano, blanco, semilla):
    """Un pañuelo arrugado: una bolita de papel algo aplastada e irregular."""
    rnd = random.Random(semilla)
    escala = (1.0 + rnd.uniform(-0.2, 0.25), 0.7 + rnd.uniform(-0.1, 0.1), 1.0 + rnd.uniform(-0.2, 0.25))
    return c.esfera(nombre, centro, tamano, blanco, escala=escala, lados=10)


def armar():
    blanco = c.material("panuelo", (0.97, 0.97, 0.96), aspereza=0.95)
    carton = c.material("caja_panuelos", (0.42, 0.62, 0.78), aspereza=0.6)
    tapa = c.material("tapa_panuelos", (0.92, 0.94, 0.95), aspereza=0.6)

    # La caja de pañuelos, con uno asomando por la ranura.
    x, z = 0.02, 0.35
    caja = c.caja("Caja de panuelos", (x, ALTO_COLCHON + 0.05, z), (0.24, 0.1, 0.12), carton, bisel=0.006)
    c.girar_y(caja, 14)
    ranura = c.caja("Cara de arriba", (x, ALTO_COLCHON + 0.101, z), (0.2, 0.002, 0.08), tapa)
    c.girar_y(ranura, 14)
    asoma = c.caja("Panuelo que asoma", (x, ALTO_COLCHON + 0.13, z), (0.1, 0.06, 0.004), blanco, bisel=0.002)
    c.girar_y(asoma, 14)
    c.girar_x(asoma, 12)

    # Los pañuelos usados sobre la frazada.
    for i, (dx, dz) in enumerate(((0.14, 0.12), (0.22, 0.28), (-0.06, 0.08), (0.3, 0.05))):
        pañuelo("Panuelo usado", (x + dx, ALTO_COLCHON + 0.025, z - 0.2 + dz), 0.035, blanco, 40 + i)

    # El basurero chico junto a la cama, lleno hasta arriba.
    gris = c.material("basurero", (0.30, 0.32, 0.34), aspereza=0.5)
    bx, bz = -0.75, 0.45
    c.cilindro("Basurero", (bx, 0.13, bz), 0.12, 0.26, gris, lados=20)
    for i, (dx, dz) in enumerate(((0.0, 0.0), (0.05, 0.04), (-0.05, 0.03), (0.02, -0.05), (-0.03, -0.04))):
        pañuelo("Panuelo en el basurero", (bx + dx, 0.27 + (i % 2) * 0.02, bz + dz), 0.04, blanco, 60 + i)
    pañuelo("Panuelo en el suelo", (bx + 0.2, 0.02, bz - 0.12), 0.035, blanco, 70)

"""Con invalidez parcial y bastón (escena.casa.baston, D8-3b parte 3).

El bastón ortopédico de aluminio con altura regulable y mango curvo, apoyado en el borde de la
cama a la altura de la cabecera, a mano para levantarse. Desde el ancla de la cama (ancla.cama):
el borde derecho de la cama queda en x = 1,1.
"""

import comun as c

X = 1.16
Z = 0.55
LARGO = 0.88
GIRO = 10  # inclinado hacia la cama


def armar():
    aluminio = c.material("aluminio_baston", (0.30, 0.32, 0.36), aspereza=0.35)
    goma = c.material("goma_baston", (0.08, 0.08, 0.09), aspereza=0.85)
    mango = c.material("mango_baston", (0.12, 0.12, 0.13), aspereza=0.6)
    tubo = c.cilindro("Tubo baston", (X, LARGO / 2, Z), 0.011, LARGO, aluminio, lados=12)
    pie = c.cilindro("Goma baston", (X, 0.025, Z), 0.016, 0.05, goma, lados=12)
    curva = c.cilindro("Mango baston", (X - 0.06, LARGO, Z), 0.015, 0.14, mango, eje="x", lados=12)
    for parte in (tubo, pie, curva):
        c.girar_z(parte, GIRO)

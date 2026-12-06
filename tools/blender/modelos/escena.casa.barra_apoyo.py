"""Con invalidez y barra de apoyo (escena.casa.barra_apoyo, D8-3b parte 3).

Una barra de acero inoxidable de 80 cm atornillada al muro de la cabecera, a la derecha de la
cama y a 85 cm del piso, para afirmarse al pararse. Desde el ancla de la cama (ancla.cama): la
cabecera está hacia +z y el muro del fondo queda en z = 1,04.
"""

import comun as c

Y = 0.85
Z_MURO = 1.04
X0, X1 = 1.15, 1.95


def armar():
    acero = c.material("acero_barra", (0.80, 0.82, 0.85), aspereza=0.2)
    largo = X1 - X0
    c.cilindro("Barra", ((X0 + X1) / 2, Y, Z_MURO - 0.08), 0.016, largo, acero, eje="x", lados=16)
    for x in (X0, X1):
        c.cilindro("Brazo barra", (x, Y, Z_MURO - 0.04), 0.016, 0.08, acero, eje="z", lados=12)
        c.cilindro("Flanche", (x, Y, Z_MURO - 0.004), 0.035, 0.008, acero, eje="z", lados=20)

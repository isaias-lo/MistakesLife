"""Con fatiga crónica y silla con brazos (escena.casa.silla_brazos, D8-3b parte 3).

Una silla firme de madera con brazos y cojín, junto a la cama, para vestirse sentado sin
cansarse. Desde el ancla de la cama (ancla.cama): el borde derecho de la cama queda en x = 1,1.
"""

import comun as c

X = 1.55
Z = -0.35


def armar():
    madera = c.material("madera_silla_brazos", (1, 1, 1), aspereza=0.6, textura=c.textura_madera("madera_silla_brazos", (0.52, 0.36, 0.22), (0.36, 0.24, 0.14), semilla=61))
    tela = c.material("tela_silla_brazos", (1, 1, 1), aspereza=0.9, textura=c.textura_tela("tela_silla_brazos", (0.35, 0.5, 0.45), semilla=61))
    for dx in (-0.2, 0.2):
        for dz in (-0.2, 0.2):
            c.cilindro("Pata", (X + dx, 0.22, Z + dz), 0.018, 0.44, madera, lados=10)
        c.caja("Brazo", (X, 0.64, Z + dx), (0.46, 0.035, 0.05), madera, bisel=0.01)
        c.cilindro("Soporte brazo", (X - 0.18, 0.55, Z + dx), 0.012, 0.18, madera, lados=8)
    c.caja("Asiento", (X, 0.45, Z), (0.46, 0.04, 0.46), madera, bisel=0.01)
    c.caja("Cojin", (X, 0.49, Z), (0.42, 0.05, 0.42), tela, bisel=0.02, segmentos=3)
    c.caja("Respaldo", (X + 0.22, 0.74, Z), (0.04, 0.5, 0.44), madera, bisel=0.01)
    c.caja("Cojin respaldo", (X + 0.19, 0.74, Z), (0.03, 0.42, 0.38), tela, bisel=0.01)

"""Con visión reducida y bastón guiador (escena.casa.baston_guiador, D8-3b parte 3).

El bastón blanco plegable con franja roja abajo (avisa que la persona ve poco), apoyado en el
borde de la cama junto a la cabecera. Desde el ancla de la cama (ancla.cama).
"""

import comun as c

X = 1.16
Z = 0.7
LARGO = 1.1
GIRO = 12


def armar():
    blanco = c.material("blanco_guiador", (0.95, 0.95, 0.94), aspereza=0.4)
    rojo = c.material("rojo_guiador", (0.75, 0.1, 0.1), aspereza=0.4)
    negro = c.material("punta_guiador", (0.08, 0.08, 0.09), aspereza=0.8)
    partes = [
        c.cilindro("Tubo guiador", (X, LARGO / 2 + 0.03, Z), 0.0095, LARGO - 0.06, blanco, lados=12),
        c.cilindro("Franja roja", (X, 0.2, Z), 0.0098, 0.16, rojo, lados=12),
        c.cilindro("Punta guiador", (X, 0.02, Z), 0.013, 0.04, negro, lados=12),
        c.cilindro("Mango guiador", (X, LARGO - 0.06, Z), 0.013, 0.16, negro, lados=12),
    ]
    for parte in partes:
        c.girar_z(parte, GIRO)

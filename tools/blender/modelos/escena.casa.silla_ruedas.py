"""Con invalidez y silla de ruedas (escena.casa.silla_ruedas, D8-3b parte 3).

La silla de ruedas estándar plegable que compraste o te dio Senadis, junto a la cama, mirando
hacia ella para pasar de una a otra. Medidas de una silla de tienda: asiento de 46 cm de ancho a
50 cm del piso, ruedas traseras de 60 cm con su aro para empujarse, ruedas delanteras chicas,
apoyapiés y empuñaduras. Desde el ancla de la cama (ancla.cama): la cama va centrada en x = 0,3 y
su borde derecho queda en x = 1,1; la silla va a su derecha, a media cama.
"""

import comun as c

X = 1.62  # centro de la silla
Z = -0.35
ANCHO = 0.46


def armar():
    acero = c.material("acero_silla", (0.72, 0.74, 0.77), aspereza=0.3)
    goma = c.material("goma_silla", (0.08, 0.08, 0.09), aspereza=0.85)
    tela = c.material("tela_silla", (1, 1, 1), aspereza=0.9, textura=c.textura_tela("tela_silla", (0.12, 0.16, 0.28), semilla=31))
    plastico = c.material("plastico_silla", (0.1, 0.1, 0.11), aspereza=0.6)

    for lado in (-1, 1):
        z = Z + lado * (ANCHO / 2 + 0.05)
        # Rueda grande atrás (hacia +x, lejos de la cama), con su aro para empujarse.
        c.aro("Rueda", (X + 0.12, 0.3, z), 0.29, 0.018, goma, eje="z")
        c.aro("Aro empuje", (X + 0.12, 0.3, z + lado * 0.035), 0.25, 0.008, acero, eje="z")
        c.cilindro("Eje", (X + 0.12, 0.3, z), 0.03, 0.05, acero, eje="z", lados=12)
        for g in range(0, 180, 30):
            rayo = c.cilindro("Rayo", (X + 0.12, 0.3, z), 0.003, 0.56, acero, lados=4)
            c.girar_z(rayo, g)
        # Rueda chica adelante, con su horquilla.
        zc = Z + lado * (ANCHO / 2 - 0.03)
        c.aro("Ruedita", (X - 0.3, 0.075, zc), 0.06, 0.016, goma, eje="z", lados=20)
        c.cilindro("Horquilla", (X - 0.3, 0.17, zc), 0.01, 0.2, acero, lados=8)
        # Marco: tubo bajo el asiento, tubo del respaldo y empuñadura.
        zm = Z + lado * ANCHO / 2
        c.cilindro("Tubo asiento", (X - 0.06, 0.48, zm), 0.012, 0.5, acero, eje="x", lados=8)
        c.cilindro("Tubo respaldo", (X + 0.2, 0.72, zm), 0.012, 0.48, acero, lados=8)
        c.cilindro("Empunadura", (X + 0.28, 0.95, zm), 0.016, 0.12, plastico, eje="x", lados=10)
        c.caja("Apoyabrazo", (X - 0.02, 0.69, zm), (0.32, 0.035, 0.05), plastico, bisel=0.01)
        c.cilindro("Tubo pie", (X - 0.36, 0.3, zm), 0.01, 0.36, acero, lados=8)
        c.caja("Apoyapie", (X - 0.42, 0.12, Z + lado * 0.11), (0.14, 0.015, 0.18), plastico, bisel=0.004)
    c.caja("Asiento", (X - 0.06, 0.5, Z), (0.44, 0.03, ANCHO), tela, bisel=0.01)
    c.caja("Respaldo silla", (X + 0.2, 0.75, Z), (0.03, 0.36, ANCHO), tela, bisel=0.01)
    c.caja("Cojin", (X - 0.06, 0.535, Z), (0.4, 0.05, ANCHO - 0.04), tela, bisel=0.02, segmentos=3)

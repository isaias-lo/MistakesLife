"""El trípode con aro de luz y el celular para grabar (escena.casa.tripode_aro): sale cuando el
jugador abre su canal de MiTubo (paquete Creador de contenido, parte 2). De pie en el suelo, a
los pies de la cama y mirando hacia ella: tres patas de aluminio negro, el tubo del centro, el
aro de luz blanco de 34 cm (las medidas de un aro de 13 pulgadas de verdad) y el celular en su
soporte al medio del aro.
"""

import comun as c


def armar():
    negro = c.material("aluminio_negro", (0.08, 0.08, 0.09), aspereza=0.35)
    gris = c.material("plastico_gris", (0.32, 0.33, 0.36), aspereza=0.5)
    luz = c.material("aro_luz", (1.0, 0.98, 0.94), aspereza=0.15)
    pantalla = c.material("pantalla_celular", (0.06, 0.07, 0.10), aspereza=0.1)
    x, z = 1.25, -0.75
    alto_patas = 0.72

    # Tres patas que se abren desde el cuello del trípode hacia el suelo.
    pata = c.caja("Pata atras", (x + 0.17, alto_patas / 2, z), (0.022, alto_patas * 1.05, 0.022), negro)
    c.girar_z(pata, 24)
    for lado in (-1, 1):
        pata = c.caja("Pata adelante", (x - 0.08, alto_patas / 2, z + lado * 0.15), (0.022, alto_patas * 1.05, 0.022), negro)
        c.girar_x(pata, -lado * 22)
    c.cilindro("Cuello", (x, alto_patas, z), 0.03, 0.06, gris, lados=16)

    # El tubo del centro, con su perilla para subirlo.
    c.cilindro("Tubo", (x, alto_patas + 0.36, z), 0.013, 0.72, negro, lados=12)
    c.cilindro("Perilla", (x + 0.025, alto_patas + 0.2, z), 0.012, 0.03, gris, eje="x", lados=10)

    # Arriba: el aro de luz mirando hacia la cama y el celular al medio.
    centro = alto_patas + 0.72 + 0.17
    c.aro("Aro de luz", (x, centro, z), 0.17, 0.018, luz, eje="x", lados=48)
    c.aro("Borde del aro", (x + 0.012, centro, z), 0.17, 0.02, gris, eje="x", lados=48)
    c.caja("Brazo del soporte", (x, centro - 0.1, z), (0.012, 0.16, 0.012), negro)
    c.caja("Soporte del celular", (x - 0.004, centro, z), (0.012, 0.03, 0.09), gris)
    c.caja("Celular", (x - 0.012, centro, z), (0.009, 0.155, 0.075), negro, bisel=0.003)
    c.caja("Pantalla", (x - 0.017, centro, z), (0.002, 0.145, 0.067), pantalla)

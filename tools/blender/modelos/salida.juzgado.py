"""La sala del Juzgado de Policía Local (salida.juzgado, D8-E2c-2): donde el banco te lleva cuando dice
que fuiste descuidado con tu celular (Ley 20.009). Una sala sencilla de un juzgado de comuna, con
medidas reales: piso de parqué, muros claros con guardapolvo de madera, el estrado de la jueza o el
juez sobre su tarima (2,2 m de ancho, cubierta a 1,05 m) con el expediente, la hoja de la sentencia
y el timbre; detrás, el sillón de respaldo alto, el escudo y la bandera de Chile. A un costado, la
mesa de la secretaria con su computador. Adelante, las dos mesas de las partes: a la izquierda la
tuya, con tu papel y la constancia de la denuncia (tus pruebas, idea 51); a la derecha la del banco,
con su carpeta verde y su notebook. Una baranda de madera separa la sala del público.

Tú y quien juzga quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0; -1,2): ahí no va
nada. La baranda queda justo detrás de ustedes.
"""

import barrio as b

PISO = (0.42, 0.30, 0.20)
MURO = (0.86, 0.84, 0.78)
MADERA = (0.36, 0.22, 0.13)
MADERA_CLARA = (0.48, 0.32, 0.20)
PAPEL = (0.95, 0.95, 0.93)
CONSTANCIA = (0.98, 0.92, 0.75)
METAL = (0.15, 0.15, 0.17)
DORADO = (0.75, 0.62, 0.30)
SILLA = (0.30, 0.30, 0.32)


def armar():
    b.sala(PISO, MURO, zocalo=(0.30, 0.20, 0.13))
    # Las tablas del parqué.
    for i in range(-13, 14):
        b.caja("Junta del parqué", (i * 0.25, 0.002, 0.0), (0.004, 0.004, 5.5), (0.34, 0.24, 0.16))

    # El estrado: la tarima y el escritorio alto de quien juzga, al fondo.
    z = 2.0
    b.caja("Tarima", (0.0, 0.12, z + 0.3), (2.4, 0.24, 0.9), MADERA)
    b.caja("Frente del estrado", (0.0, 0.62, z), (2.2, 0.8, 0.12), MADERA_CLARA, bisel=0.01)
    b.caja("Cubierta del estrado", (0.0, 1.03, z + 0.2), (2.3, 0.05, 0.55), MADERA)
    b.caja("Panel del estrado", (0.0, 0.62, z - 0.065), (1.6, 0.5, 0.02), MADERA)
    b.caja("Expediente", (-0.35, 1.08, z + 0.17), (0.26, 0.05, 0.34), (0.78, 0.66, 0.40))
    b.caja("Hoja de la sentencia", (0.1, 1.06, z + 0.15), (0.21, 0.004, 0.28), PAPEL)
    b.caja("Timbre", (0.45, 1.1, z + 0.2), (0.06, 0.09, 0.06), METAL)
    b.cilindro("Mango del timbre", (0.45, 1.17, z + 0.2), 0.02, 0.05, MADERA_CLARA, lados=10)
    b.cilindro("Lámpara del estrado", (-0.8, 1.2, z + 0.25), 0.03, 0.3, DORADO, lados=10)

    # El sillón de respaldo alto de quien juzga.
    b.caja("Respaldo del sillón", (0.0, 1.25, z + 0.62), (0.6, 1.0, 0.08), (0.12, 0.10, 0.10), bisel=0.02)

    # El escudo en el muro del fondo y la bandera de Chile en su asta.
    b.cilindro("Escudo", (0.0, 2.3, 2.73), 0.14, 0.03, DORADO, eje="z", lados=32)
    b.cilindro("Asta de la bandera", (-1.35, 1.0, 2.55), 0.02, 2.0, DORADO, lados=10)
    b.caja("Bandera azul", (-1.2, 1.78, 2.55), (0.22, 0.24, 0.01), (0.05, 0.18, 0.55))
    b.caja("Bandera blanca", (-1.0, 1.78, 2.55), (0.2, 0.24, 0.01), (0.95, 0.95, 0.95))
    b.caja("Bandera roja", (-1.1, 1.55, 2.55), (0.42, 0.22, 0.01), (0.80, 0.10, 0.12))
    b.caja("Estrella", (-1.2, 1.78, 2.54), (0.06, 0.06, 0.005), (0.98, 0.98, 0.98))

    # La secretaria, al costado, con su computador.
    b.caja("Mesa de la secretaria", (1.75, 0.72, 1.5), (0.8, 0.05, 0.6), MADERA_CLARA)
    b.caja("Faldón de la mesa", (1.75, 0.36, 1.5), (0.75, 0.72, 0.55), MADERA)
    b.caja("Monitor", (1.75, 0.95, 1.65), (0.42, 0.28, 0.03), METAL)
    b.caja("Pie del monitor", (1.75, 0.78, 1.68), (0.08, 0.08, 0.08), METAL)
    b.silla((1.75, 0, 1.95), giro=180, color=(0.15, 0.2, 0.3))

    # Las mesas de las partes: la tuya a la izquierda, la del banco a la derecha.
    for x in (-0.75, 0.75):
        b.caja("Mesa de una parte", (x, 0.72, 0.85), (0.9, 0.05, 0.5), MADERA_CLARA)
        b.caja("Faldón de la mesa", (x, 0.4, 0.62), (0.85, 0.6, 0.02), MADERA)
        b.silla((x, 0, 0.45), giro=180, color=SILLA)
    b.caja("Tu papel", (-0.65, 0.75, 0.85), (0.21, 0.004, 0.28), PAPEL)
    b.caja("Constancia de la denuncia", (-0.95, 0.752, 0.8), (0.21, 0.004, 0.28), CONSTANCIA)
    b.caja("Carpeta del banco", (0.95, 0.755, 0.85), (0.3, 0.03, 0.24), (0.10, 0.25, 0.18))
    b.caja("Notebook del banco", (0.55, 0.755, 0.9), (0.32, 0.015, 0.22), (0.2, 0.2, 0.22))
    b.caja("Pantalla del notebook", (0.55, 0.86, 1.0), (0.32, 0.21, 0.012), (0.2, 0.2, 0.22))

    # La baranda que separa la sala del público, detrás de donde quedan ustedes.
    b.reja((-1.8, 0, 0.05), (1.8, 0, 0.05), alto=0.8, paso=0.14, color=MADERA)
    b.caja("Pasamanos de la baranda", (0.0, 0.82, 0.05), (3.6, 0.05, 0.07), MADERA_CLARA)

    # El reloj, la planta del rincón y la luz del cielo.
    b.caja("Reloj", (1.6, 2.2, 2.73), (0.3, 0.3, 0.03), (0.95, 0.95, 0.93))
    b.caja("Aguja del reloj", (1.6, 2.24, 2.71), (0.01, 0.1, 0.004), (0.10, 0.10, 0.10))
    b.maceta((-2.6, 0, 2.2), escala=1.5)
    b.caja("Tubo fluorescente", (0.0, 2.75, 1.2), (1.2, 0.06, 0.2), b.mat("Luz fría", (0.96, 0.98, 1.0), 0.3))

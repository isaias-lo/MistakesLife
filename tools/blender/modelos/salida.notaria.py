"""La notaría (salida.notaria, D7b-2): donde se firma la promesa de compraventa y después la
escritura de la casa. Medidas reales de una sala de firmas de una notaría de Santiago: piso de
parquet gastado, muros crema con guardapolvo de madera, el escritorio del notario de 1,6 x 0,8 m
en madera oscura con su sillón de cuero, dos sillas tapizadas para quienes firman, el estante con
los tomos del protocolo (los libros empastados de las escrituras de cada año), el timbre y la
almohadilla, la carpeta de la promesa abierta con su lápiz, una lámpara de escritorio verde, el
título del notario enmarcado, la bandera chica, el reloj de pared y la ventana a la calle.

Tú y el corredor quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0; -1,2): ahí no
va nada. El escritorio queda detrás, como si se hubieran parado a saludar al notario.
"""

import barrio as b

PISO = (0.46, 0.32, 0.20)
MURO = (0.90, 0.86, 0.76)
MADERA_OSCURA = (0.28, 0.17, 0.10)
CUERO = (0.20, 0.11, 0.08)
TAPIZ = (0.36, 0.20, 0.18)
PAPEL = (0.96, 0.95, 0.91)
LOMOS = ((0.38, 0.12, 0.10), (0.16, 0.20, 0.32), (0.20, 0.28, 0.18), (0.42, 0.30, 0.14))


def silla_tapizada(pos, giro=0):
    """Silla de madera con asiento y respaldo tapizados; giro 0 = mira a la cámara (-z)."""
    x, y, z = pos
    partes = [
        b.caja("Asiento tapizado", (x, y + 0.46, z), (0.46, 0.08, 0.44), TAPIZ, bisel=0.02),
        b.caja("Respaldo tapizado", (x, y + 0.82, z + 0.2), (0.44, 0.5, 0.06), TAPIZ, bisel=0.02),
    ]
    for dx in (-0.2, 0.2):
        for dz in (-0.18, 0.18):
            partes.append(b.caja("Pata de la silla", (x + dx, y + 0.21, z + dz), (0.04, 0.42, 0.04), MADERA_OSCURA))
    b._girar_grupo(partes, (x, z), giro)
    return partes


def armar():
    b.sala(PISO, MURO, zocalo=(0.32, 0.20, 0.12))
    # Las tablas del parquet.
    for i in range(-14, 15):
        b.caja("Junta del parquet", (i * 0.22, 0.002, 0.0), (0.006, 0.004, 5.5), (0.38, 0.26, 0.16))
    # El guardapolvo alto de madera, como en las notarías antiguas.
    b.caja("Guardapolvo", (0.0, 0.5, 2.69), (6.4, 1.0, 0.03), MADERA_OSCURA)

    # El escritorio del notario, al fondo.
    mesa_z = 1.35
    b.caja("Cubierta del escritorio", (0.0, 0.76, mesa_z), (1.6, 0.04, 0.8), MADERA_OSCURA, bisel=0.01)
    b.caja("Paño del escritorio", (0.0, 0.783, mesa_z), (0.9, 0.004, 0.5), (0.16, 0.30, 0.20))
    for dx in (-0.6, 0.6):
        b.caja("Cajonera", (dx, 0.37, mesa_z), (0.4, 0.74, 0.74), MADERA_OSCURA)
        for i in range(3):
            b.caja("Tirador", (dx, 0.15 + i * 0.22, mesa_z - 0.375), (0.1, 0.015, 0.01), (0.72, 0.60, 0.30))
    b.caja("Frente del escritorio", (0.0, 0.5, mesa_z - 0.36), (0.8, 0.5, 0.02), MADERA_OSCURA)

    # El sillón del notario (detrás del escritorio) y las dos sillas para quienes firman.
    b.caja("Asiento del sillón", (0.0, 0.5, mesa_z + 0.65), (0.6, 0.1, 0.55), CUERO, bisel=0.03)
    b.caja("Respaldo del sillón", (0.0, 1.0, mesa_z + 0.9), (0.6, 0.9, 0.12), CUERO, bisel=0.04)
    for dx in (-0.32, 0.32):
        b.caja("Brazo del sillón", (dx, 0.68, mesa_z + 0.65), (0.08, 0.1, 0.5), CUERO, bisel=0.02)
        b.caja("Pata del sillón", (dx, 0.22, mesa_z + 0.65), (0.06, 0.44, 0.45), MADERA_OSCURA)
    for x in (-0.45, 0.45):
        silla_tapizada((x, 0, mesa_z - 0.75), giro=180)

    # Sobre el escritorio: la promesa abierta para firmar, el lápiz, el timbre, la almohadilla y la lámpara.
    b.caja("Promesa de compraventa", (-0.12, 0.79, mesa_z - 0.12), (0.43, 0.006, 0.31), PAPEL)
    b.caja("Lomo de la carpeta", (-0.12, 0.792, mesa_z - 0.12), (0.01, 0.004, 0.31), (0.70, 0.66, 0.58))
    for i in range(6):
        b.caja("Línea de la promesa", (-0.23, 0.794, mesa_z - 0.23 + i * 0.04), (0.16, 0.001, 0.006), (0.30, 0.30, 0.32))
        b.caja("Línea de la promesa", (0.0, 0.794, mesa_z - 0.23 + i * 0.04), (0.16, 0.001, 0.006), (0.30, 0.30, 0.32))
    b.cilindro("Lápiz de firmar", (0.16, 0.795, mesa_z - 0.18), 0.006, 0.14, (0.08, 0.10, 0.20), eje="z", lados=8)
    b.cilindro("Mango del timbre", (0.42, 0.86, mesa_z - 0.05), 0.025, 0.1, MADERA_OSCURA, lados=12)
    b.caja("Base del timbre", (0.42, 0.8, mesa_z - 0.05), (0.07, 0.03, 0.05), (0.12, 0.12, 0.13))
    b.caja("Almohadilla", (0.42, 0.79, mesa_z + 0.08), (0.12, 0.015, 0.08), (0.10, 0.10, 0.30))
    b.cilindro("Pie de la lámpara", (-0.6, 0.8, mesa_z + 0.2), 0.07, 0.03, (0.72, 0.60, 0.30), lados=16)
    b.cilindro("Brazo de la lámpara", (-0.6, 0.95, mesa_z + 0.2), 0.01, 0.3, (0.72, 0.60, 0.30), lados=8)
    b.caja("Pantalla verde", (-0.6, 1.1, mesa_z + 0.14), (0.3, 0.07, 0.12), (0.10, 0.36, 0.22), bisel=0.02)
    for i in range(3):
        b.caja("Carpeta archivada", (0.65, 0.8 + i * 0.03, mesa_z + 0.22), (0.25, 0.025, 0.33), ((0.82, 0.74, 0.52), (0.62, 0.70, 0.78), (0.80, 0.80, 0.78))[i])

    # El estante con los tomos del protocolo, a la izquierda, contra el muro del fondo.
    b.caja("Estante", (-2.35, 1.1, 2.5), (1.5, 2.2, 0.38), MADERA_OSCURA)
    for repisa in range(5):
        y = 0.15 + repisa * 0.43
        b.caja("Repisa", (-2.35, y, 2.42), (1.44, 0.03, 0.34), (0.34, 0.21, 0.13))
        for i in range(11):
            color = LOMOS[(i + repisa) % len(LOMOS)]
            b.caja("Tomo del protocolo", (-2.98 + i * 0.125, y + 0.19, 2.4), (0.1, 0.34, 0.27), color)
            b.caja("Etiqueta del año", (-2.98 + i * 0.125, y + 0.24, 2.262), (0.06, 0.04, 0.004), (0.86, 0.80, 0.62))

    # El título del notario enmarcado, el reloj y la bandera chica.
    b.caja("Marco del título", (0.0, 1.9, 2.69), (0.6, 0.45, 0.03), (0.60, 0.48, 0.22))
    b.caja("Título del notario", (0.0, 1.9, 2.672), (0.52, 0.37, 0.005), PAPEL)
    for i in range(3):
        b.caja("Letras del título", (0.0, 1.98 - i * 0.07, 2.668), (0.36 - i * 0.08, 0.02, 0.003), (0.25, 0.22, 0.18))
    b.cilindro("Reloj de pared", (0.95, 2.15, 2.68), 0.15, 0.03, (0.95, 0.94, 0.90), eje="z", lados=24)
    b.cilindro("Marco del reloj", (0.95, 2.15, 2.69), 0.165, 0.02, MADERA_OSCURA, eje="z", lados=24)
    b.caja("Aguja larga", (0.95, 2.2, 2.66), (0.008, 0.11, 0.004), (0.10, 0.10, 0.10))
    b.caja("Aguja corta", (0.99, 2.15, 2.66), (0.08, 0.008, 0.004), (0.10, 0.10, 0.10))
    b.cilindro("Asta de la bandera", (0.95, 0.95, mesa_z + 0.3), 0.008, 0.35, (0.72, 0.60, 0.30), lados=6)
    b.caja("Bandera azul", (0.99, 1.08, mesa_z + 0.3), (0.05, 0.05, 0.003), (0.05, 0.20, 0.55))
    b.caja("Bandera blanca", (1.04, 1.08, mesa_z + 0.3), (0.05, 0.05, 0.003), (0.96, 0.96, 0.96))
    b.caja("Bandera roja", (1.015, 1.03, mesa_z + 0.3), (0.1, 0.05, 0.003), (0.80, 0.10, 0.12))
    b.cilindro("Base de la bandera", (0.95, 0.785, mesa_z + 0.3), 0.03, 0.02, MADERA_OSCURA, lados=10)

    # La ventana a la calle, a la derecha, con su cortina.
    b.caja("Marco de la ventana", (2.2, 1.6, 2.69), (1.4, 1.5, 0.03), (0.86, 0.84, 0.80))
    b.caja("Ventana", (2.2, 1.6, 2.675), (1.3, 1.4, 0.01), b.mat("Vidrio", b.VIDRIO, 0.12))
    b.caja("Cortina", (1.55, 1.6, 2.64), (0.25, 1.5, 0.04), (0.70, 0.62, 0.48))
    b.caja("Cielo de la calle", (2.2, 1.7, 3.3), (1.6, 1.8, 0.05), (0.74, 0.82, 0.90))
    b.caja("Edificio del frente", (2.4, 1.3, 3.1), (0.9, 1.6, 0.3), (0.76, 0.72, 0.66))

    # Una planta y una lámpara de techo.
    b.maceta((2.95, 0, 1.9), escala=1.2)
    b.lampara_colgante((0.0, 2.8, mesa_z), color_luz=(0.98, 0.90, 0.72), largo=0.5)

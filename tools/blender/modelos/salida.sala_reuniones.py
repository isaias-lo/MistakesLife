"""La sala de reuniones de una empresa (salida.sala_reuniones, D15-3f): donde te entrevista quien
sería tu jefa o jefe. Medidas reales de una sala para 6 personas en una oficina de Santiago o
Buenos Aires: alfombra de palmetas gris, la mesa de 2,4 x 1,1 m a 75 cm del suelo con sus 6 sillas
de oficina, la tele de 55" apagada en la pared, la ventana grande con los edificios de la ciudad,
el letrero de la empresa en la pared (una placa con su logo y su franja de color), un aparador con el termo y las tazas,
una planta, y en la mesa tu CV impreso, una libreta, el lápiz y un vaso de agua para cada uno.

Tú y quien te entrevista quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0; -1,2):
ahí no va nada. La mesa queda detrás, como si se hubieran parado a saludarse.
"""

import math

import barrio as b

PISO = (0.42, 0.43, 0.45)
MURO = (0.90, 0.89, 0.86)
CUBIERTA = (0.86, 0.84, 0.80)
PATA = (0.20, 0.21, 0.23)
SILLA = (0.16, 0.17, 0.19)
MALLA = (0.24, 0.26, 0.29)
PAPEL = (0.96, 0.96, 0.94)
MADERA = (0.48, 0.34, 0.22)
FRANJA = (0.06, 0.30, 0.36)


def silla_oficina(pos, giro=0):
    """Silla de oficina con respaldo de malla, brazos y base de cinco patas; giro 0 = mira a la cámara (-z)."""
    x, y, z = pos
    partes = [
        b.caja("Asiento de la silla", (x, y + 0.47, z), (0.48, 0.07, 0.46), SILLA, bisel=0.02),
        b.caja("Respaldo de malla", (x, y + 0.82, z + 0.22), (0.46, 0.56, 0.04), MALLA, bisel=0.015),
        b.cilindro("Columna de la silla", (x, y + 0.27, z), 0.025, 0.36, (0.55, 0.56, 0.58), lados=8),
    ]
    for dx in (-0.25, 0.25):
        partes.append(b.caja("Brazo de la silla", (x + dx, y + 0.64, z + 0.02), (0.05, 0.03, 0.3), SILLA))
        partes.append(b.caja("Soporte del brazo", (x + dx, y + 0.56, z + 0.1), (0.04, 0.16, 0.04), SILLA))
    for i in range(5):
        a = i * 2 * math.pi / 5
        partes.append(b.caja("Pata de la silla", (x + 0.15 * math.sin(a), y + 0.06, z + 0.15 * math.cos(a)), (0.05, 0.04, 0.05), PATA))
        partes.append(b.esfera("Rueda", (x + 0.3 * math.sin(a), y + 0.03, z + 0.3 * math.cos(a)), 0.03, b.mat("Rueda", PATA, 0.5), detalle=1))
    b._girar_grupo(partes, (x, z), giro)
    return partes


def armar():
    b.sala(PISO, MURO, zocalo=(0.30, 0.31, 0.33))
    # Las palmetas de la alfombra: una grilla apenas más clara, como en las oficinas.
    for i in range(-3, 4):
        b.caja("Junta de palmetas", (i * 1.0, 0.002, 0.0), (0.012, 0.004, 5.5), (0.47, 0.48, 0.50))

    # La mesa para 6, al fondo de la sala.
    mesa_z = 1.05
    b.caja("Cubierta de la mesa", (0.0, 0.735, mesa_z), (2.4, 0.03, 1.1), CUBIERTA, bisel=0.01)
    b.caja("Canto de la mesa", (0.0, 0.715, mesa_z), (2.36, 0.02, 1.06), (0.62, 0.60, 0.57))
    for dx in (-0.95, 0.95):
        b.caja("Pie de la mesa", (dx, 0.36, mesa_z), (0.06, 0.72, 0.9), PATA)
        b.caja("Base del pie", (dx, 0.015, mesa_z), (0.08, 0.03, 0.95), PATA)
    b.caja("Caja de enchufes", (0.0, 0.755, mesa_z), (0.28, 0.01, 0.1), (0.25, 0.26, 0.28))

    # Las 6 sillas: tres del lado de la ventana (miran a la cámara) y tres del lado de la puerta.
    for x in (-0.8, 0.0, 0.8):
        silla_oficina((x, 0, mesa_z + 0.8))
        silla_oficina((x, 0, mesa_z - 0.78), giro=180)

    # En la mesa: tu CV impreso, la libreta y el lápiz de quien te entrevista, y dos vasos de agua.
    b.caja("CV impreso", (-0.35, 0.752, mesa_z - 0.25), (0.21, 0.003, 0.297), PAPEL)
    for i in range(5):
        b.caja("Línea del CV", (-0.35, 0.754, mesa_z - 0.36 + i * 0.045), (0.15, 0.001, 0.008), (0.35, 0.36, 0.38))
    b.caja("Foto del CV", (-0.42, 0.754, mesa_z - 0.15), (0.04, 0.001, 0.05), (0.62, 0.55, 0.48))
    b.caja("Libreta", (0.4, 0.755, mesa_z - 0.2), (0.15, 0.012, 0.21), (0.12, 0.14, 0.18))
    b.cilindro("Lápiz", (0.52, 0.756, mesa_z - 0.2), 0.005, 0.14, (0.10, 0.20, 0.42), eje="z", lados=6)
    vidrio = b.mat("Vaso", b.VIDRIO, 0.1)
    agua = b.mat("Agua", (0.70, 0.82, 0.88), 0.1)
    for x in (-0.05, 0.62):
        b.cilindro("Vaso de agua", (x, 0.81, mesa_z - 0.32), 0.035, 0.12, vidrio, lados=14)
        b.cilindro("Agua del vaso", (x, 0.79, mesa_z - 0.32), 0.032, 0.07, agua, lados=14)
    b.cilindro("Jarro de agua", (0.15, 0.86, mesa_z + 0.1), 0.06, 0.22, vidrio, lados=16)

    # La tele de 55" apagada en el muro del fondo, a la izquierda, con su cable.
    b.caja("Tele", (-2.3, 1.45, 2.7), (1.23, 0.71, 0.04), (0.08, 0.08, 0.09))
    b.caja("Pantalla de la tele", (-2.3, 1.45, 2.679), (1.19, 0.67, 0.003), b.mat("Pantalla apagada", (0.10, 0.11, 0.13), 0.2))
    b.caja("Canaleta del cable", (-2.3, 0.55, 2.715), (0.05, 1.1, 0.02), MURO)

    # La ventana grande con la ciudad detrás.
    b.caja("Marco de la ventana", (1.6, 1.55, 2.69), (2.6, 1.7, 0.03), (0.30, 0.31, 0.33))
    b.caja("Ventana", (1.6, 1.55, 2.675), (2.5, 1.6, 0.01), b.mat("Vidrio", b.VIDRIO, 0.12))
    b.caja("Parteluz", (1.6, 1.55, 2.67), (0.04, 1.6, 0.02), (0.30, 0.31, 0.33))
    edificios = ((0.6, 1.2, (0.62, 0.66, 0.72)), (1.1, 1.6, (0.70, 0.70, 0.68)), (1.7, 1.0, (0.55, 0.60, 0.66)),
                 (2.2, 1.9, (0.66, 0.70, 0.74)), (2.7, 1.3, (0.60, 0.62, 0.64)))
    for x, alto, color in edificios:
        b.caja("Edificio de la ciudad", (x, 0.7 + alto / 2, 3.4), (0.42, alto, 0.3), color)
        for piso in range(int(alto / 0.22)):
            b.caja("Ventanas del edificio", (x, 0.85 + piso * 0.22, 3.24), (0.34, 0.06, 0.01), (0.82, 0.86, 0.90))
    b.caja("Cielo", (1.6, 1.6, 3.7), (3.2, 2.4, 0.05), (0.72, 0.82, 0.92))

    # El letrero de la empresa en el muro del fondo, entre la tele y la ventana: una placa clara
    # con el logo y la franja de color (el nombre de cada empresa va en la hoja de la entrevista).
    b.caja("Letrero de la empresa", (-0.55, 1.75, 2.69), (1.05, 0.42, 0.03), (0.97, 0.97, 0.96))
    b.caja("Logo del letrero", (-0.92, 1.78, 2.672), (0.22, 0.22, 0.01), FRANJA)
    for i in range(2):
        b.caja("Letras del letrero", (-0.42, 1.84 - i * 0.08, 2.672), (0.62 - i * 0.2, 0.045, 0.01), (0.20, 0.21, 0.23))
    b.caja("Franja del letrero", (-0.55, 1.58, 2.672), (0.95, 0.04, 0.01), FRANJA)

    # El aparador con el termo y las tazas, y una planta en la esquina.
    b.caja("Aparador", (-2.75, 0.4, 1.9), (1.2, 0.8, 0.45), MADERA, bisel=0.01)
    b.caja("Cubierta del aparador", (-2.75, 0.81, 1.9), (1.24, 0.03, 0.48), (0.55, 0.40, 0.27))
    b.cilindro("Termo", (-3.1, 0.97, 1.9), 0.07, 0.3, (0.75, 0.76, 0.78), lados=16)
    for dx in (-0.6, -0.4, -0.2):
        b.taza((-2.5 + dx + 0.4, 0.83, 1.85))
    b.cilindro("Macetero", (3.05, 0.25, 2.25), 0.22, 0.5, (0.85, 0.83, 0.78), lados=16)
    for dx, dy, dz in ((0.0, 0.8, 0.0), (0.12, 1.05, 0.05), (-0.1, 1.2, -0.05), (0.05, 1.4, 0.02)):
        b.esfera("Planta", (3.05 + dx, dy, 2.25 + dz), 0.27, b.mat("Planta", b.HOJAS[1], 0.9), detalle=1)

    # Las luces del cielo de la oficina, colgando sobre la mesa.
    for x in (-0.6, 0.6):
        b.caja("Luminaria", (x, 2.45, mesa_z), (1.0, 0.04, 0.2), b.mat("Luz fría", (0.97, 0.97, 0.95), 0.3))
        b.cilindro("Colgador", (x, 2.62, mesa_z), 0.005, 0.3, PATA, lados=4)

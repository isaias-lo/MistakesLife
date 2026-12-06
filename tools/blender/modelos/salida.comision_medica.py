"""La sala de la Comisión Médica Regional (salida.comision_medica, D8-3b parte 2): donde el jugador
cuenta su caso para la pensión de invalidez. Una oficina pública sencilla de Santiago, con medidas
reales: piso de vinílico gris, muros blancos con guardapolvo, la mesa larga de los tres médicos
(2,4 x 0,8 m) con sus tres sillas, tres placas de nombre y un computador donde se escribe el acta;
frente a la mesa, la silla sola del que viene a contar su caso con su carpeta (idea 3 del tablero) y,
al lado del computador, el acta impresa (idea 4). A un costado, la camilla de examen con su rollo de
papel, el biombo, la balanza, el negatoscopio en el muro y el letrero de la comisión. Ventana con
persianas y un tubo fluorescente.

Tú y quien preside la comisión quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0;
-1,2): ahí no va nada. La silla sola queda justo detrás, como si te hubieras parado a saludar.
"""

import barrio as b

PISO = (0.62, 0.63, 0.62)
MURO = (0.93, 0.93, 0.90)
MESA = (0.80, 0.74, 0.62)
METAL = (0.30, 0.31, 0.33)
TAPIZ = (0.20, 0.26, 0.36)
PAPEL = (0.96, 0.95, 0.91)
CARPETA = (0.86, 0.76, 0.52)
TINTA = (0.22, 0.22, 0.24)


def silla_oficina(pos, giro=0, tapiz=TAPIZ):
    """Silla de oficina de cuatro patas metálicas; giro 0 = mira a la cámara (-z), 180 = mira a la mesa."""
    x, y, z = pos
    partes = [
        b.caja("Asiento", (x, y + 0.46, z), (0.46, 0.07, 0.44), tapiz, bisel=0.02),
        b.caja("Respaldo", (x, y + 0.8, z + 0.2), (0.44, 0.42, 0.05), tapiz, bisel=0.02),
        b.caja("Soporte del respaldo", (x, y + 0.56, z + 0.21), (0.05, 0.16, 0.03), METAL),
    ]
    for dx in (-0.19, 0.19):
        for dz in (-0.18, 0.18):
            partes.append(b.caja("Pata metálica", (x + dx, y + 0.21, z + dz), (0.025, 0.42, 0.025), METAL))
    b._girar_grupo(partes, (x, z), giro)
    return partes


def placa(x, z, y):
    """La placa de nombre sobre la mesa, mirando a quien se sienta al frente."""
    b.caja("Placa de nombre", (x, y + 0.04, z), (0.24, 0.07, 0.015), (0.18, 0.20, 0.24))
    b.caja("Nombre en la placa", (x, y + 0.045, z - 0.009), (0.17, 0.018, 0.002), (0.88, 0.86, 0.80))


def armar():
    b.sala(PISO, MURO, zocalo=(0.40, 0.42, 0.44))
    # Las palmetas del vinílico.
    for i in range(-7, 8):
        b.caja("Junta del piso", (i * 0.5, 0.002, 0.0), (0.004, 0.004, 5.5), (0.55, 0.56, 0.55))

    # La mesa larga de los tres médicos, al fondo.
    mesa_z = 1.5
    b.caja("Cubierta de la mesa", (0.0, 0.74, mesa_z), (2.4, 0.04, 0.8), MESA, bisel=0.01)
    b.caja("Faldón de la mesa", (0.0, 0.45, mesa_z - 0.38), (2.36, 0.5, 0.02), MESA)
    for dx in (-1.15, 1.15):
        b.caja("Pata de la mesa", (dx, 0.36, mesa_z), (0.05, 0.72, 0.74), METAL)
    for x in (-0.8, 0.0, 0.8):
        silla_oficina((x, 0, mesa_z + 0.6), giro=0)
        placa(x, mesa_z - 0.32, 0.76)
        # Una carpeta de antecedentes y un lápiz frente a cada médico.
        b.caja("Hoja de evaluación", (x + 0.1, 0.765, mesa_z - 0.05), (0.21, 0.004, 0.3), PAPEL)
        b.cilindro("Lápiz", (x + 0.28, 0.77, mesa_z - 0.05), 0.005, 0.14, (0.10, 0.18, 0.42), eje="z", lados=6)

    # El computador donde se escribe el acta, en la punta derecha de la mesa.
    b.caja("Pantalla del computador", (0.95, 1.0, mesa_z + 0.15), (0.5, 0.32, 0.03), (0.08, 0.08, 0.09), bisel=0.01)
    b.caja("Texto del acta en la pantalla", (0.95, 1.0, mesa_z + 0.133), (0.44, 0.26, 0.002), (0.90, 0.92, 0.94))
    for i in range(6):
        b.caja("Línea escrita", (0.9, 1.1 - i * 0.04, mesa_z + 0.131), (0.32 - (i % 3) * 0.06, 0.008, 0.001), TINTA)
    b.caja("Pie del computador", (0.95, 0.8, mesa_z + 0.17), (0.08, 0.1, 0.08), (0.12, 0.12, 0.13))
    b.caja("Teclado", (0.85, 0.77, mesa_z - 0.12), (0.4, 0.02, 0.14), (0.16, 0.16, 0.17))

    # El acta impresa (idea 4), al lado del computador, con su timbre.
    b.caja("Acta impresa", (0.55, 0.765, mesa_z - 0.2), (0.21, 0.004, 0.3), PAPEL)
    b.caja("Encabezado del acta", (0.55, 0.768, mesa_z - 0.07), (0.17, 0.002, 0.02), TINTA)
    for i in range(7):
        b.caja("Línea del acta", (0.55, 0.768, mesa_z - 0.11 - i * 0.03), (0.16, 0.001, 0.005), TINTA)
    b.cilindro("Timbre de la comisión", (0.6, 0.768, mesa_z - 0.32), 0.025, 0.002, (0.20, 0.28, 0.60), lados=16)

    # La silla sola del que viene a contar su caso, frente a la mesa, y su carpeta (idea 3).
    silla_oficina((0.0, 0, 0.45), giro=180, tapiz=(0.36, 0.38, 0.40))
    b.caja("Tu carpeta", (-0.38, 0.775, mesa_z - 0.3), (0.24, 0.025, 0.32), CARPETA, bisel=0.004)
    b.caja("Elástico de la carpeta", (-0.38, 0.79, mesa_z - 0.3), (0.24, 0.006, 0.01), (0.15, 0.15, 0.16))
    b.caja("Carnet", (-0.6, 0.765, mesa_z - 0.3), (0.085, 0.003, 0.054), (0.70, 0.78, 0.86))
    b.caja("Informe de tu médica", (-0.44, 0.792, mesa_z - 0.32), (0.2, 0.002, 0.28), PAPEL)

    # La camilla de examen, a la izquierda, con su rollo de papel, el biombo y la escalerilla.
    cx, cz = -2.4, 0.4
    b.caja("Colchoneta de la camilla", (cx, 0.72, cz), (0.6, 0.1, 1.8), (0.28, 0.34, 0.40), bisel=0.03)
    b.caja("Papel de la camilla", (cx, 0.776, cz + 0.1), (0.5, 0.004, 1.5), PAPEL)
    b.cilindro("Rollo de papel", (cx, 0.8, cz + 0.88), 0.05, 0.52, PAPEL, eje="x", lados=12)
    b.caja("Base de la camilla", (cx, 0.35, cz), (0.5, 0.6, 1.6), (0.86, 0.86, 0.84))
    b.caja("Peldaño de la escalerilla", (cx + 0.5, 0.2, cz - 0.2), (0.4, 0.04, 0.3), METAL)
    b.caja("Peldaño de la escalerilla", (cx + 0.5, 0.1, cz - 0.38), (0.4, 0.04, 0.3), METAL)
    for i in range(3):
        b.caja("Paño del biombo", (-2.95 + i * 0.5, 0.95, -0.85), (0.48, 1.5, 0.02), (0.78, 0.86, 0.84))
        b.caja("Marco del biombo", (-2.95 + i * 0.5, 0.95, -0.85), (0.5, 1.55, 0.012), METAL)

    # La balanza con su tallímetro, junto al muro del fondo.
    b.caja("Base de la balanza", (-1.75, 0.05, 2.35), (0.35, 0.08, 0.4), (0.88, 0.88, 0.86))
    b.caja("Columna de la balanza", (-1.75, 0.8, 2.52), (0.05, 1.5, 0.05), (0.88, 0.88, 0.86))
    b.caja("Brazo de la balanza", (-1.75, 1.35, 2.45), (0.3, 0.03, 0.04), METAL)

    # El negatoscopio (la caja de luz para las radiografías) con una radiografía, en el muro del fondo.
    b.caja("Negatoscopio", (-0.9, 1.6, 2.67), (0.8, 0.5, 0.08), (0.86, 0.86, 0.84))
    b.caja("Luz del negatoscopio", (-0.9, 1.6, 2.625), (0.72, 0.42, 0.005), (0.94, 0.96, 0.98))
    b.caja("Radiografía", (-0.95, 1.6, 2.62), (0.32, 0.4, 0.003), (0.16, 0.18, 0.22))
    b.caja("Hueso en la radiografía", (-0.95, 1.6, 2.617), (0.05, 0.3, 0.002), (0.70, 0.72, 0.76))

    # El letrero de la comisión, sobre la mesa, y el reloj.
    b.caja("Letrero de la comisión", (0.0, 2.15, 2.68), (1.6, 0.32, 0.03), (0.12, 0.24, 0.42))
    for i in range(2):
        b.caja("Letras del letrero", (0.0, 2.2 - i * 0.1, 2.664), (1.3 - i * 0.4, 0.04, 0.003), (0.94, 0.94, 0.92))
    b.cilindro("Reloj de pared", (1.4, 2.15, 2.68), 0.15, 0.03, (0.96, 0.96, 0.94), eje="z", lados=24)
    b.cilindro("Marco del reloj", (1.4, 2.15, 2.69), 0.165, 0.02, METAL, eje="z", lados=24)
    b.caja("Aguja larga", (1.4, 2.2, 2.66), (0.008, 0.11, 0.004), (0.10, 0.10, 0.10))
    b.caja("Aguja corta", (1.44, 2.15, 2.66), (0.08, 0.008, 0.004), (0.10, 0.10, 0.10))

    # La ventana con persianas, a la derecha del muro del fondo.
    b.caja("Marco de la ventana", (2.4, 1.55, 2.69), (1.3, 1.3, 0.03), (0.86, 0.86, 0.84))
    b.caja("Ventana", (2.4, 1.55, 2.675), (1.2, 1.2, 0.01), b.mat("Vidrio", b.VIDRIO, 0.12))
    for i in range(14):
        b.caja("Lama de la persiana", (2.4, 2.12 - i * 0.085, 2.64), (1.22, 0.05, 0.01), (0.90, 0.90, 0.88))
    b.caja("Cielo de la calle", (2.4, 1.7, 3.3), (1.4, 1.6, 0.05), (0.74, 0.82, 0.90))

    # El dispensador de agua y un basurero, en el rincón derecho.
    b.caja("Dispensador de agua", (2.9, 0.5, 2.3), (0.32, 1.0, 0.32), (0.90, 0.90, 0.88))
    b.cilindro("Bidón de agua", (2.9, 1.2, 2.3), 0.14, 0.4, b.mat("Bidón", (0.55, 0.72, 0.88), 0.15), lados=16)
    b.cilindro("Basurero", (1.5, 0.17, 2.3), 0.13, 0.34, METAL, lados=14)

    # El tubo fluorescente del cielo.
    b.caja("Tubo fluorescente", (0.0, 2.75, 1.0), (1.2, 0.06, 0.2), b.mat("Luz fría", (0.96, 0.98, 1.0), 0.3))

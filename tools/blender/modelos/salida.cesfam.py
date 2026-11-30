"""La consulta en el Cesfam (salida.cesfam, D8-1d): el box de atención por dentro, con medidas
reales. Piso de vinílico gris, muros claros con la franja de color, el escritorio metálico con el
computador y la impresora de recetas, la camilla con su rollo de papel y la escalerilla, la
cortina en riel, el lavamanos con el dispensador de alcohol gel, el esfigmomanómetro de pared,
la pesa con tallímetro, los afiches de vacunas y la puerta con la ventanita hacia la sala de
espera, donde se ven las sillas en fila y la pantalla que llama los números.
"""

import barrio as b

PISO = (0.62, 0.63, 0.62)
MURO = (0.91, 0.91, 0.88)
FRANJA = (0.16, 0.42, 0.55)
METAL = (0.70, 0.71, 0.72)
CAMILLA = (0.24, 0.38, 0.48)
PAPEL = (0.95, 0.95, 0.93)


def armar():
    b.sala(PISO, MURO, zocalo=(0.45, 0.46, 0.46))
    b.caja("Franja", (0, 1.0, 2.73), (7.0, 0.12, 0.02), FRANJA)
    b.caja("Franja", (-3.48, 1.0, 0), (0.02, 0.12, 5.5), FRANJA)
    # Escritorio metálico con el computador, el teclado y la impresora de recetas.
    b.caja("Cubierta del escritorio", (-1.3, 0.74, 2.15), (1.4, 0.04, 0.7), (0.80, 0.78, 0.74))
    for dx in (-0.65, 0.65):
        b.caja("Pata del escritorio", (-1.3 + dx, 0.36, 2.15), (0.04, 0.72, 0.65), METAL)
    b.caja("Monitor", (-1.5, 1.0, 2.35), (0.52, 0.32, 0.03), (0.12, 0.12, 0.13))
    b.caja("Pantalla del monitor", (-1.5, 1.0, 2.335), (0.48, 0.28, 0.005), b.mat("Pantalla", (0.55, 0.68, 0.78), 0.3))
    b.caja("Pie del monitor", (-1.5, 0.8, 2.38), (0.12, 0.1, 0.08), (0.12, 0.12, 0.13))
    b.caja("Teclado", (-1.5, 0.77, 2.05), (0.44, 0.02, 0.14), (0.15, 0.15, 0.16))
    b.caja("Impresora", (-0.85, 0.83, 2.25), (0.36, 0.14, 0.3), (0.88, 0.88, 0.86), bisel=0.01)
    b.caja("Recetas", (-0.85, 0.91, 2.15), (0.21, 0.005, 0.15), PAPEL)
    b.silla((-1.4, 0, 2.6), giro=180, color=(0.20, 0.21, 0.23))
    b.silla((-1.2, 0, 1.55), color=(0.20, 0.21, 0.23))
    # La camilla con su papel, la escalerilla y la cortina en riel.
    b.caja("Camilla", (1.6, 0.68, 2.2), (1.85, 0.12, 0.65), CAMILLA, bisel=0.03)
    b.caja("Respaldo de la camilla", (2.35, 0.82, 2.2), (0.5, 0.2, 0.65), CAMILLA, bisel=0.03)
    b.caja("Papel de la camilla", (1.45, 0.745, 2.2), (1.5, 0.005, 0.5), PAPEL)
    b.cilindro("Rollo de papel", (0.62, 0.72, 2.2), 0.06, 0.52, PAPEL, eje="z", lados=12)
    for dx in (-0.8, 0.8):
        for dz in (-0.27, 0.27):
            b.cilindro("Pata de la camilla", (1.6 + dx, 0.31, 2.2 + dz), 0.025, 0.62, METAL, lados=8)
    b.caja("Escalerilla", (1.3, 0.12, 1.75), (0.45, 0.04, 0.28), METAL)
    b.caja("Peldaño", (1.3, 0.25, 1.85), (0.45, 0.03, 0.18), (0.18, 0.19, 0.2))
    b.cilindro("Riel de la cortina", (1.6, 2.2, 1.65), 0.012, 2.3, METAL, eje="x", lados=6)
    for i in range(7):
        b.caja("Cortina", (2.45 - i * 0.12, 1.3, 1.65 + (0.02 if i % 2 else -0.02)), (0.12, 1.75, 0.01), b.mat("Cortina", (0.78, 0.86, 0.86), 0.9))
    # El lavamanos con el alcohol gel y el esfigmomanómetro en la pared.
    b.caja("Lavamanos", (-3.2, 0.82, 0.6), (0.4, 0.15, 0.5), (0.95, 0.95, 0.94), bisel=0.03)
    b.cilindro("Llave", (-3.38, 0.98, 0.6), 0.015, 0.18, METAL, eje="x", lados=8)
    b.caja("Alcohol gel", (-3.42, 1.25, 1.05), (0.06, 0.22, 0.12), (0.92, 0.92, 0.90))
    b.caja("Esfigmomanómetro", (-3.42, 1.45, 1.5), (0.04, 0.3, 0.18), (0.88, 0.88, 0.86))
    b.cilindro("Esfera del manómetro", (-3.40, 1.5, 1.5), 0.06, 0.02, (0.95, 0.95, 0.93), eje="x", lados=16)
    # La pesa con tallímetro, como en todo control.
    b.caja("Pesa", (-2.7, 0.04, 2.35), (0.35, 0.08, 0.35), (0.85, 0.85, 0.84))
    b.cilindro("Tallímetro", (-2.7, 1.05, 2.5), 0.02, 2.0, METAL, lados=8)
    # Afiches de vacunas y de alimentación en el muro del fondo.
    b.caja("Afiche de vacunas", (0.1, 1.55, 2.73), (0.5, 0.7, 0.01), (0.85, 0.90, 0.95))
    b.caja("Franja del afiche", (0.1, 1.75, 2.72), (0.5, 0.14, 0.005), FRANJA)
    b.caja("Afiche de alimentación", (0.75, 1.5, 2.73), (0.45, 0.62, 0.01), (0.95, 0.92, 0.82))
    b.caja("Basurero de pedal", (-0.3, 0.2, 2.5), (0.28, 0.4, 0.28), (0.82, 0.25, 0.20), bisel=0.02)
    # La puerta del box con su ventanita hacia la sala de espera.
    b.caja("Puerta del box", (-3.45, 1.0, -0.9), (0.06, 2.0, 0.9), (0.80, 0.78, 0.72))
    b.caja("Ventanita de la puerta", (-3.42, 1.45, -0.9), (0.02, 0.35, 0.3), b.mat("Vidrio", b.VIDRIO, 0.12))
    b.cilindro("Manilla", (-3.40, 1.0, -0.55), 0.015, 0.12, METAL, eje="z", lados=6)
    b.lampara_colgante((0.2, 2.6, 1.2), color_luz=(0.96, 0.97, 0.98), largo=0.2)

"""La consulta particular por dentro (salida.consulta, D8-1d): una consulta de centro médico
privado, con medidas reales. Piso flotante claro, el escritorio de madera con el computador,
dos sillas para el paciente, el título enmarcado y el certificado de la Superintendencia de
Salud en la pared, la camilla de cuero sintético con su papel, el biombo, un estante con libros
y el estetoscopio, una planta y la ventana con persiana.
"""

import barrio as b

PISO = (0.70, 0.62, 0.52)
MURO = (0.93, 0.91, 0.87)
MADERA = (0.45, 0.31, 0.20)
METAL = (0.70, 0.71, 0.72)
PAPEL = (0.95, 0.95, 0.93)
CUERO = (0.20, 0.22, 0.25)


def armar():
    b.sala(PISO, MURO, zocalo=(0.85, 0.83, 0.79))
    b.caja("Alfombra", (-1.1, 0.005, 1.6), (2.0, 0.01, 1.4), (0.52, 0.50, 0.46))
    # Escritorio de madera con el computador.
    b.caja("Escritorio", (-1.2, 0.38, 2.15), (1.6, 0.74, 0.75), MADERA, bisel=0.01)
    b.caja("Cubierta del escritorio", (-1.2, 0.76, 2.15), (1.65, 0.03, 0.8), (0.52, 0.37, 0.25))
    b.caja("Monitor", (-1.45, 1.0, 2.35), (0.55, 0.33, 0.03), (0.12, 0.12, 0.13))
    b.caja("Pantalla del monitor", (-1.45, 1.0, 2.335), (0.51, 0.29, 0.005), b.mat("Pantalla", (0.55, 0.68, 0.78), 0.3))
    b.caja("Pie del monitor", (-1.45, 0.82, 2.38), (0.12, 0.1, 0.08), (0.12, 0.12, 0.13))
    b.caja("Teclado", (-1.45, 0.785, 2.05), (0.44, 0.02, 0.14), (0.15, 0.15, 0.16))
    b.caja("Talonario de órdenes", (-0.75, 0.785, 2.05), (0.15, 0.015, 0.21), PAPEL)
    b.cilindro("Lápiz", (-0.6, 0.785, 2.05), 0.006, 0.14, (0.12, 0.22, 0.45), eje="z", lados=6)
    b.silla((-1.3, 0, 2.7), giro=180, color=CUERO)
    for x in (-1.6, -0.85):
        b.silla((x, 0, 1.45), color=CUERO)
    # El título y el certificado en la pared, sobre el escritorio.
    for x, ancho in ((-1.7, 0.5), (-1.0, 0.4)):
        b.caja("Marco", (x, 1.75, 2.73), (ancho, ancho * 0.75, 0.02), (0.20, 0.16, 0.12))
        b.caja("Diploma", (x, 1.75, 2.72), (ancho - 0.06, ancho * 0.75 - 0.06, 0.005), PAPEL)
    # La camilla, el papel y el biombo.
    b.caja("Camilla", (1.7, 0.68, 2.2), (1.85, 0.12, 0.62), CUERO, bisel=0.03)
    b.caja("Respaldo de la camilla", (2.45, 0.82, 2.2), (0.45, 0.2, 0.62), CUERO, bisel=0.03)
    b.caja("Papel de la camilla", (1.55, 0.745, 2.2), (1.5, 0.005, 0.5), PAPEL)
    for dx in (-0.8, 0.8):
        b.caja("Pata de la camilla", (1.7 + dx, 0.31, 2.2), (0.06, 0.62, 0.55), METAL)
    for i in range(3):
        b.caja("Panel del biombo", (0.55 + i * 0.5, 0.9, 1.5 + (i % 2) * 0.08), (0.48, 1.6, 0.02), b.mat("Biombo", (0.88, 0.90, 0.88), 0.9))
        b.caja("Marco del biombo", (0.55 + i * 0.5, 1.72, 1.5 + (i % 2) * 0.08), (0.5, 0.03, 0.03), METAL)
    # Estante con libros y el estetoscopio colgado.
    b.caja("Estante", (-3.2, 1.0, 1.0), (0.4, 2.0, 1.0), MADERA)
    colores = ((0.55, 0.20, 0.18), (0.18, 0.30, 0.45), (0.30, 0.42, 0.30), (0.62, 0.55, 0.40))
    for fila, y in enumerate((0.55, 1.05, 1.55)):
        for i in range(6):
            b.caja("Libro", (-3.05, y + 0.14, 0.62 + i * 0.13), (0.22, 0.3, 0.1), colores[(i + fila) % 4])
    b.cilindro("Estetoscopio", (-3.0, 1.95, 1.45), 0.08, 0.015, (0.12, 0.12, 0.13), eje="x", lados=14)
    # La ventana con persiana y una planta.
    b.caja("Ventana", (2.2, 1.6, 2.74), (1.2, 1.0, 0.02), b.mat("Vidrio", b.VIDRIO, 0.12))
    for i in range(9):
        b.caja("Lama de la persiana", (2.2, 2.05 - i * 0.11, 2.71), (1.2, 0.03, 0.01), (0.92, 0.92, 0.90))
    b.cilindro("Macetero", (3.0, 0.25, 2.3), 0.2, 0.5, (0.85, 0.83, 0.78), lados=16)
    for dx, dy in ((0, 0.75), (0.1, 0.95), (-0.08, 1.05)):
        b.esfera("Planta", (3.0 + dx, dy, 2.3), 0.26, b.mat("Planta", b.HOJAS[1], 0.9), detalle=1)
    b.lampara_colgante((-1.2, 2.2, 2.0), color_luz=(0.98, 0.94, 0.86), largo=0.5)

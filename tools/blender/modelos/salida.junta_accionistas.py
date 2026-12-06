"""El salón del hotel el día de la junta ordinaria de accionistas (salida.junta_accionistas, Mercado
parte 4b): donde vas en persona si decides ir. Un salón de eventos de un hotel de Santiago, con medidas
reales: alfombra de hotel con dibujo, muros claros con paneles de madera, la tarima (20 cm) con la mesa
del directorio (mantel hasta el suelo, placas de nombre, micrófonos, vasos y la memoria anual de cada
director), el atril con el logo de la empresa, la pantalla con los resultados de los últimos cuatro años y
el dividendo, un pendón, filas de sillas de banquete con la memoria anual y la papeleta de voto en cada
asiento, la mesa de registro con las credenciales y la urna de acrílico, y lámparas de cristal.

Tú y quien preside el directorio quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0;
-1,2): ahí no va nada. Las sillas dejan libre el pasillo del medio, como en un salón de verdad.
"""

import math

import barrio as b
import comun as c

ALFOMBRA = (0.44, 0.16, 0.17)
DIBUJO = (0.62, 0.30, 0.18)
MURO = (0.86, 0.82, 0.74)
PANEL = (0.42, 0.29, 0.19)
MANTEL = (0.08, 0.17, 0.22)
FUNDA = (0.16, 0.17, 0.20)
PAPEL = (0.95, 0.95, 0.93)
MEMORIA = (0.06, 0.42, 0.31)
PAPELETA = (0.98, 0.90, 0.55)
DORADO = (0.78, 0.62, 0.30)
NEGRO = (0.10, 0.10, 0.10)


def armar():
    b.sala(ALFOMBRA, MURO, alto=3.0, zocalo=PANEL)

    # El dibujo de la alfombra: rombos dorados apagados.
    for i in range(-6, 7):
        for j in range(-5, 5):
            if (i + j) % 2 == 0:
                b.caja("Dibujo de la alfombra", (i * 0.55, 0.001, j * 0.55 + 0.2), (0.12, 0.002, 0.12), DIBUJO)

    # Paneles de madera en el muro lateral.
    for z in (-1.8, -0.6, 0.6, 1.8):
        b.caja("Panel de madera", (-3.44, 1.2, z), (0.03, 2.2, 1.0), PANEL, bisel=0.01)

    # La tarima con la mesa del directorio.
    b.caja("Tarima", (0.0, 0.1, 2.15), (5.0, 0.2, 1.2), (0.20, 0.12, 0.10), bisel=0.01)
    b.caja("Falda de la tarima", (0.0, 0.1, 1.545), (5.0, 0.2, 0.01), MANTEL)
    b.caja("Mesa del directorio", (0.0, 0.95, 2.15), (3.4, 0.04, 0.7), MANTEL)
    b.caja("Mantel hasta el suelo", (0.0, 0.58, 1.81), (3.4, 0.74, 0.02), MANTEL)
    for x in (-1.3, -0.65, 0.0, 0.65, 1.3):
        b.silla((x, 0.2, 2.6), giro=0, color=(0.12, 0.12, 0.14))
        b.caja("Placa de nombre", (x, 1.01, 1.93), (0.28, 0.07, 0.02), PAPEL)
        b.caja("Nombre en la placa", (x, 1.012, 1.918), (0.2, 0.018, 0.002), (0.20, 0.20, 0.22))
        b.cilindro("Micrófono", (x + 0.12, 1.08, 2.0), 0.008, 0.22, NEGRO, lados=6)
        b.cilindro("Vaso de agua", (x - 0.15, 1.02, 2.05), 0.03, 0.1, b.mat("Vidrio del vaso", (0.80, 0.88, 0.92), 0.15), lados=10)
        b.caja("Memoria del director", (x, 0.975, 2.15), (0.24, 0.01, 0.32), MEMORIA)
    for x in (-0.95, 0.95):
        b.botella((x, 0.97, 2.3), (0.55, 0.75, 0.85), alto=0.26)

    # El atril, donde habla el gerente general.
    b.caja("Atril", (2.05, 0.75, 1.95), (0.55, 1.1, 0.45), PANEL, bisel=0.02)
    b.caja("Logo del atril", (2.05, 0.85, 1.72), (0.36, 0.2, 0.01), MEMORIA)
    b.cilindro("Micrófono del atril", (2.05, 1.4, 1.9), 0.008, 0.3, NEGRO, lados=6)

    # La pantalla con los resultados de los últimos cuatro años y el dividendo propuesto.
    b.caja("Pantalla", (0.0, 2.05, 2.69), (2.8, 1.45, 0.03), (0.96, 0.97, 0.96))
    b.caja("Franja del título", (0.0, 2.62, 2.67), (2.8, 0.22, 0.01), MEMORIA)
    for k, alto in enumerate((0.35, 0.48, 0.42, 0.62)):
        color = (0.37, 0.83, 0.65) if k == 3 else (0.55, 0.62, 0.60)
        b.caja("Barra de resultados", (-0.9 + k * 0.42, 1.5 + alto / 2, 2.67), (0.26, alto, 0.01), color)
    b.caja("Dividendo propuesto", (0.95, 1.85, 2.67), (0.7, 0.5, 0.01), (0.88, 0.93, 0.90))

    # El pendón de la junta, a un lado de la tarima.
    b.caja("Pendón", (-2.7, 1.1, 2.4), (0.8, 2.0, 0.03), (0.93, 0.93, 0.90))
    b.caja("Franja del pendón", (-2.7, 1.75, 2.38), (0.8, 0.35, 0.01), MEMORIA)

    # Filas de sillas de banquete con la memoria anual y la papeleta; el pasillo del medio queda libre.
    for fila, z in enumerate((1.05, 0.45, -0.15)):
        for x in (-2.75, -2.2, -1.65, -1.1, 1.1, 1.65, 2.2, 2.75):
            b.silla((x, 0, z), giro=180, color=FUNDA)
            if (int(x * 20) + fila) % 3 != 0:
                b.caja("Memoria anual", (x, 0.48, z + 0.02), (0.21, 0.012, 0.29), MEMORIA)
                b.caja("Papeleta de voto", (x + 0.05, 0.495, z - 0.04), (0.15, 0.003, 0.1), PAPELETA)

    # La mesa de registro con las credenciales y la urna de acrílico.
    b.caja("Mesa de registro", (-2.9, 0.74, -1.05), (0.6, 0.04, 1.4), (0.93, 0.93, 0.92))
    b.caja("Falda de la mesa de registro", (-2.6, 0.37, -1.05), (0.02, 0.72, 1.4), MANTEL)
    acrilico = b.mat("Acrílico", (0.85, 0.92, 0.96), 0.1)
    b.caja("Urna", (-2.95, 0.95, -0.7), (0.32, 0.38, 0.32), acrilico)
    b.caja("Ranura de la urna", (-2.95, 1.145, -0.7), (0.16, 0.01, 0.03), NEGRO)
    for k in range(6):
        b.caja("Credencial", (-2.85, 0.765, -1.55 + k * 0.12), (0.08, 0.01, 0.11), PAPEL)
        b.caja("Cinta de la credencial", (-2.95, 0.762, -1.55 + k * 0.12), (0.12, 0.004, 0.02), MEMORIA)

    # Lámparas de cristal.
    dorado = b.mat("Dorado", DORADO, 0.35)
    cristal = b.mat("Cristal", (1.0, 0.93, 0.78), 0.2)
    for x in (-1.6, 1.6):
        for z in (0.2, 1.3):
            b.cilindro("Cadena de la lámpara", (x, 2.75, z), 0.01, 0.5, DORADO, lados=6)
            c.aro("Aro de la lámpara", (x, 2.45, z), 0.32, 0.025, dorado, eje="y")
            for k in range(10):
                a = k * 2 * math.pi / 10
                b.esfera("Cristal", (x + 0.32 * math.cos(a), 2.38, z + 0.32 * math.sin(a)), 0.035, cristal, detalle=1)

    b.maceta((3.1, 0, 2.4), escala=1.8)

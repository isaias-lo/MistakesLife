"""El Cesfam de la comuna (mapa.cesfam, D8-1d): un consultorio de un piso, largo y bajo, de muros
claros con la franja de color de los centros de salud públicos, el alero de la entrada sobre la
puerta de vidrio, la rampa con pasamanos para sillas de ruedas, el letrero, ventanas en fila
con cortinas, una banca de espera afuera y el estacionamiento para la ambulancia.
"""

import barrio as b

MURO = (0.90, 0.89, 0.85)
FRANJA = (0.16, 0.42, 0.55)
TECHO = (0.48, 0.47, 0.45)
CORTINA = (0.80, 0.86, 0.88)


def armar():
    b.vereda()
    fondo, ancho, alto = 1.6, 3.0, 0.95
    z = 0.6
    frente = z - fondo / 2
    b.caja("Cesfam", (0, alto / 2, z), (ancho, alto, fondo), MURO, bisel=0.01)
    b.caja("Techo", (0, alto + 0.03, z), (ancho + 0.08, 0.06, fondo + 0.08), TECHO)
    b.caja("Franja", (0, alto - 0.12, frente - 0.005), (ancho, 0.12, 0.02), FRANJA)
    b.caja("Letrero", (0.55, alto + 0.17, frente + 0.05), (0.9, 0.22, 0.04), FRANJA)
    b.caja("Letras del letrero", (0.55, alto + 0.17, frente + 0.025), (0.7, 0.07, 0.01), (0.95, 0.95, 0.93))
    # Ventanas en fila, con su cortina a media altura.
    for x in (-1.15, -0.75, 1.05):
        b.ventana((x, 0.5, frente), 0.3, 0.32)
        b.caja("Cortina", (x, 0.6, frente + 0.015), (0.27, 0.12, 0.01), CORTINA)
    # La entrada: puerta de vidrio doble bajo un alero.
    px = 0.2
    b.caja("Puerta", (px, 0.36, frente - 0.01), (0.5, 0.62, 0.03), b.mat("Vidrio", b.VIDRIO, 0.15))
    b.caja("Marco de la puerta", (px, 0.36, frente), (0.56, 0.66, 0.02), (0.75, 0.76, 0.76))
    b.caja("Junta de la puerta", (px, 0.36, frente - 0.03), (0.015, 0.6, 0.01), (0.75, 0.76, 0.76))
    b.caja("Alero de la entrada", (px, 0.74, frente - 0.3), (0.95, 0.04, 0.6), FRANJA)
    for dx in (-0.42, 0.42):
        b.cilindro("Pilar del alero", (px + dx, 0.37, frente - 0.56), 0.02, 0.74, (0.75, 0.76, 0.76), lados=8)
    # La rampa con pasamanos (accesibilidad), al lado de los escalones.
    b.caja("Escalón", (px, 0.03, frente - 0.12), (0.5, 0.06, 0.24), (0.70, 0.69, 0.66))
    b.malla("Rampa", [(px + 0.27, 0.06, frente - 0.02), (px + 0.62, 0.06, frente - 0.02), (px + 0.62, 0.0, frente - 0.6),
                      (px + 0.27, 0.0, frente - 0.6)], [(0, 1, 2, 3)], b.mat("Rampa", (0.68, 0.67, 0.64), 0.9))
    b.reja((px + 0.63, 0.06, frente - 0.02), (px + 0.63, 0.0, frente - 0.6), alto=0.16, paso=0.2)
    # Afuera: una banca para esperar, un basurero y el estacionamiento de la ambulancia.
    b.banca((-0.6, 0.06, frente - 0.35), largo=0.55)
    b.cilindro("Basurero", (-0.15, 0.13, frente - 0.3), 0.05, 0.14, (0.25, 0.40, 0.30), lados=10)
    b.caja("Línea del estacionamiento", (-1.2, 0.065, -1.0), (0.02, 0.005, 0.6), (0.95, 0.95, 0.93))
    b.caja("Línea del estacionamiento", (-0.7, 0.065, -1.0), (0.02, 0.005, 0.6), (0.95, 0.95, 0.93))
    b.caja("Ambulancia", (-0.95, 0.2, -1.0), (0.36, 0.26, 0.6), (0.94, 0.94, 0.92), bisel=0.02)
    b.caja("Franja de la ambulancia", (-0.95, 0.2, -1.0), (0.37, 0.04, 0.61), (0.80, 0.18, 0.15))
    b.caja("Vidrio de la ambulancia", (-0.95, 0.27, -1.29), (0.3, 0.08, 0.02), b.mat("Vidrio", b.VIDRIO, 0.15))
    b.arbol((1.3, 0.06, -1.0), alto=0.9, semilla=61)
    b.maceta((0.9, 0.06, frente - 0.2))

"""La consulta particular (mapa.consulta, D8-1d): un centro médico privado de dos pisos con la
fachada de vidrio, el letrero blanco sobre la entrada, el pórtico de la recepción, la rampa,
macetas en la vereda y dos estacionamientos para los pacientes.
"""

import barrio as b

MURO = (0.82, 0.83, 0.84)
OSCURO = (0.24, 0.27, 0.30)
LETRERO = (0.95, 0.95, 0.94)
AZUL = (0.18, 0.33, 0.52)


def armar():
    b.vereda()
    ancho, fondo, alto = 2.2, 1.4, 1.6
    z = 0.7
    frente = z - fondo / 2
    b.caja("Centro médico", (0, alto / 2, z), (ancho, alto, fondo), MURO, bisel=0.01)
    b.caja("Techo", (0, alto + 0.03, z), (ancho + 0.06, 0.06, fondo + 0.06), OSCURO)
    # Fachada de vidrio en los dos pisos, con montantes.
    vidrio = b.mat("Vidrio", b.VIDRIO, 0.12)
    b.caja("Vidrio del segundo piso", (0, 1.18, frente - 0.01), (1.9, 0.5, 0.02), vidrio)
    b.caja("Losa entre pisos", (0, 0.86, frente - 0.02), (ancho, 0.06, 0.04), OSCURO)
    for x in (-0.95, -0.48, 0, 0.48, 0.95):
        b.caja("Montante", (x, 1.18, frente - 0.025), (0.025, 0.52, 0.02), OSCURO)
    b.caja("Vidrio de la recepción", (-0.45, 0.42, frente - 0.01), (1.0, 0.7, 0.02), vidrio)
    b.caja("Puerta", (0.55, 0.38, frente - 0.015), (0.42, 0.66, 0.02), vidrio)
    b.caja("Marco de la puerta", (0.55, 0.38, frente - 0.005), (0.48, 0.7, 0.02), OSCURO)
    # Letrero sobre la entrada y el pórtico.
    b.caja("Letrero", (0, alto - 0.08, frente - 0.04), (1.4, 0.16, 0.04), LETRERO)
    b.caja("Letras del letrero", (0, alto - 0.08, frente - 0.065), (1.0, 0.06, 0.01), AZUL)
    b.caja("Pórtico", (0.55, 0.76, frente - 0.25), (0.7, 0.04, 0.5), OSCURO)
    # Rampa corta y macetas.
    b.malla("Rampa", [(0.3, 0.06, frente - 0.02), (0.8, 0.06, frente - 0.02), (0.8, 0.0, frente - 0.45), (0.3, 0.0, frente - 0.45)],
            [(0, 1, 2, 3)], b.mat("Rampa", (0.68, 0.67, 0.64), 0.9))
    for x in (-0.95, 1.0):
        b.maceta((x, 0.06, frente - 0.2), escala=1.2)
    # Estacionamientos.
    for x in (-1.0, -0.4, 0.2):
        b.caja("Línea del estacionamiento", (x, 0.065, -1.05), (0.02, 0.005, 0.55), (0.95, 0.95, 0.93))
    b.auto((-0.7, 0.06, -1.05), (0.30, 0.32, 0.36), giro=90)
    b.arbol((1.25, 0.06, -1.1), alto=0.95, semilla=72)

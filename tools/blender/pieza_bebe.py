"""La pieza que preparan durante el embarazo (salida.pieza_bebe_1, _2 y _3; D8-5c, boceto E).

Es la misma pieza chica de 3,0 x 2,8 m en tres momentos: vacía con las primeras cajas y las muestras de
pintura (meses 1 a 3), con la cuna a medio armar y las herramientas en el piso (4 a 6) y lista (7 a 9), con la
cuna de 1,30 x 0,70 m armada y su móvil, el mudador, el sillón para dar papa, la lámpara y la ropa doblada.
Los muros van al fondo y a la izquierda, como en las salidas: el juego la mira desde adelante y la derecha.
Colores neutros: todavía nadie sabe cómo será. Van un poco más oscuros de lo que se quiere ver: la foto del
juego (HousingPhotos) ilumina de frente el muro del fondo, y con los colores claros de verdad sale quemado.
"""

import math

import barrio as b
import comun as c

W, D, H = 3.0, 2.8, 2.4
PISO = (0.66, 0.50, 0.35)
MURO = (0.68, 0.63, 0.54)
SALVIA = (0.42, 0.52, 0.42)
CARTON = (0.72, 0.56, 0.38)
BLANCO = (0.80, 0.78, 0.73)
MADERA = (0.72, 0.55, 0.37)
OSCURA = (0.45, 0.32, 0.21)
LINO = (0.74, 0.66, 0.53)
METAL = (0.55, 0.56, 0.58)


def pieza(pintada):
    b.caja("Piso", (0, -0.05, 0), (W, 0.1, D), PISO)
    for i in range(-7, 8):
        b.caja("Junta del piso", (i * 0.2, 0.002, 0), (0.004, 0.004, D), (0.57, 0.43, 0.30))
    fondo = SALVIA if pintada else MURO
    b.caja("Muro del fondo", (0, H / 2, D / 2 + 0.04), (W + 0.16, H, 0.08), MURO)
    b.caja("Muro lateral", (-W / 2 - 0.04, H / 2, 0), (0.08, H, D), tuple(x * 0.94 for x in MURO))
    if pintada:
        # La mitad de abajo pintada, con su guardapolvo de madera arriba.
        b.caja("Pintura", (0, 0.6, D / 2 - 0.004), (W, 1.2, 0.008), fondo)
        b.caja("Pintura", (-W / 2 + 0.004, 0.6, 0), (0.008, 1.2, D), tuple(x * 0.95 for x in fondo))
        b.caja("Moldura", (0, 1.21, D / 2 - 0.012), (W, 0.035, 0.024), BLANCO)
        b.caja("Moldura", (-W / 2 + 0.012, 1.21, 0), (0.024, 0.035, D), BLANCO)
    b.caja("Guardapolvo", (0, 0.045, D / 2 - 0.012), (W, 0.09, 0.02), BLANCO)
    b.caja("Guardapolvo", (-W / 2 + 0.012, 0.045, 0), (0.02, 0.09, D), BLANCO)
    # La ventana al fondo, con su cortina.
    b.caja("Cielo", (0.75, 1.65, D / 2 - 0.006), (0.9, 0.74, 0.012), (0.48, 0.64, 0.78))
    for x in (0.28, 0.75, 1.22):
        b.caja("Marco", (x, 1.65, D / 2 - 0.02), (0.045, 0.72, 0.04), BLANCO)
    for y in (1.27, 2.03):
        b.caja("Marco", (0.75, y, D / 2 - 0.022), (0.98, 0.045, 0.044), BLANCO)


def cortina():
    b.cilindro("Barra de la cortina", (0.75, 2.14, D / 2 - 0.07), 0.012, 1.3, OSCURA, eje="x", lados=8)
    for lado in (-1, 1):
        for i in range(4):
            b.cilindro("Cortina", (0.75 + lado * (0.44 + i * 0.055), 1.59, D / 2 - 0.07), 0.034, 1.06, LINO, lados=8)


def caja_carton(pos, tam, giro=0, abierta=False):
    x, y, z = pos
    a, h, p = tam
    partes = [b.caja("Caja de carton", (x, y + h / 2, z), (a, h, p), CARTON, bisel=0.006)]
    if not abierta:
        partes.append(b.caja("Cinta", (x, y + h + 0.001, z), (0.05, 0.003, p), (0.85, 0.76, 0.56)))
    else:
        for lado in (-1, 1):
            tapa = b.caja("Tapa", (x + lado * (a / 2 + 0.05), y + h + 0.05, z), (0.13, 0.006, p), tuple(v * 1.08 for v in CARTON))
            c.girar_z(tapa, lado * -35)
            partes.append(tapa)
        partes.append(b.caja("Adentro", (x, y + h - 0.004, z), (a - 0.03, 0.012, p - 0.03), LINO))
    b.girar_grupo(partes, (x, z), giro)


def oso(pos, giro=0, e=1.0):
    x, y, z = pos
    pelo = b.mat("Peluche", (0.70, 0.54, 0.36), 0.95)
    claro = b.mat("Peluche claro", (0.86, 0.75, 0.58), 0.95)
    negro = b.mat("Ojos", (0.08, 0.07, 0.07), 0.3)
    partes = [
        b.esfera("Guata del oso", (x, y + 0.10 * e, z), 0.09 * e, pelo, escala=(1, 1.1, 0.9)),
        b.esfera("Cabeza del oso", (x, y + 0.25 * e, z), 0.075 * e, pelo),
        b.esfera("Hocico", (x, y + 0.235 * e, z - 0.065 * e), 0.034 * e, claro),
        b.esfera("Nariz", (x, y + 0.245 * e, z - 0.096 * e), 0.010 * e, negro),
    ]
    for l in (-1, 1):
        partes += [
            b.esfera("Oreja", (x + l * 0.058 * e, y + 0.315 * e, z), 0.028 * e, pelo),
            b.esfera("Ojo", (x + l * 0.028 * e, y + 0.268 * e, z - 0.066 * e), 0.008 * e, negro),
            b.esfera("Brazo", (x + l * 0.10 * e, y + 0.13 * e, z - 0.02 * e), 0.036 * e, pelo, escala=(1, 1.5, 1)),
            b.esfera("Pata", (x + l * 0.065 * e, y + 0.035 * e, z - 0.09 * e), 0.042 * e, pelo, escala=(1, 1, 1.4)),
        ]
    b.girar_grupo(partes, (x, z), giro)


CUNA = (-0.72, 0.98)          # centro de la cuna, pegada al fondo
LARGO, ANCHO, ALTO = 1.30, 0.70, 0.92


def baranda(z, barrotes=True):
    x = CUNA[0]
    for y in (0.30, ALTO - 0.03):
        b.caja("Baranda", (x, y, z), (LARGO, 0.045, 0.03), BLANCO, bisel=0.005)
    if barrotes:
        for i in range(1, 16):
            b.cilindro("Barrote", (x - LARGO / 2 + i * LARGO / 16, 0.6, z), 0.009, 0.58, BLANCO, lados=8)


def cabecera(x):
    z = CUNA[1]
    for dz in (-ANCHO / 2, ANCHO / 2):
        b.caja("Pilar", (x, ALTO / 2, z + dz), (0.05, ALTO, 0.05), MADERA, bisel=0.006)
    b.caja("Cabecera", (x, 0.62, z), (0.025, 0.56, ANCHO - 0.04), BLANCO, bisel=0.006)


def cuna_armada():
    x, z = CUNA
    cabecera(x - LARGO / 2)
    cabecera(x + LARGO / 2)
    baranda(z - ANCHO / 2)
    baranda(z + ANCHO / 2)
    b.caja("Base", (x, 0.40, z), (LARGO - 0.05, 0.03, ANCHO - 0.04), MADERA)
    b.caja("Colchon", (x, 0.47, z), (LARGO - 0.07, 0.11, ANCHO - 0.06), BLANCO, bisel=0.03)
    b.caja("Manta", (x + 0.22, 0.535, z), (0.66, 0.03, ANCHO - 0.08), (0.88, 0.74, 0.46), bisel=0.012)
    b.caja("Doblez de la manta", (x - 0.08, 0.545, z), (0.12, 0.034, ANCHO - 0.08), LINO, bisel=0.012)
    oso((x - 0.42, 0.53, z + 0.12), giro=-20, e=0.8)


def movil():
    x, z = CUNA
    x -= 0.1
    b.cilindro("Hilo del movil", (x, 1.98, z), 0.004, 0.84, METAL, lados=6)
    for g in (0, 90):
        palo = b.cilindro("Palo del movil", (x, 1.56, z), 0.007, 0.42, MADERA, eje="x", lados=6)
        c.girar_y(palo, g)
    colores = ((0.90, 0.72, 0.36), (0.55, 0.68, 0.72), (0.80, 0.52, 0.42), (0.66, 0.74, 0.60))
    for i, color in enumerate(colores):
        a = math.radians(90 * i)
        px, pz = x + 0.2 * math.cos(a), z + 0.2 * math.sin(a)
        b.cilindro("Hilo", (px, 1.48, pz), 0.003, 0.16, METAL, lados=5)
        b.esfera("Figura del movil", (px, 1.38, pz), 0.045, b.mat("Fieltro %d" % i, color, 0.95), escala=(1.2, 0.85, 1))


def mudador():
    # La cómoda con el mudador encima: 0,80 x 0,45 x 0,85 m, contra el muro de la izquierda.
    x, z = -W / 2 + 0.25, -0.35
    b.caja("Comoda", (x, 0.42, z), (0.45, 0.80, 0.85), BLANCO, bisel=0.01)
    b.caja("Cubierta", (x, 0.835, z), (0.48, 0.03, 0.89), MADERA, bisel=0.006)
    for i in range(3):
        y = 0.18 + i * 0.25
        b.caja("Cajon", (x + 0.228, y, z), (0.012, 0.21, 0.78), (0.74, 0.72, 0.67), bisel=0.004)
        b.esfera("Tirador", (x + 0.245, y, z), 0.016, b.mat("Tirador", MADERA, 0.5))
    b.caja("Colchoneta", (x, 0.88, z - 0.06), (0.42, 0.06, 0.66), (0.52, 0.64, 0.56), bisel=0.025)
    for i, color in enumerate((LINO, (0.80, 0.62, 0.42), (0.62, 0.72, 0.76))):
        b.caja("Ropa doblada", (x, 0.868 + i * 0.032, z + 0.35), (0.22, 0.03, 0.16), color, bisel=0.01)
    b.caja("Repisa", (-W / 2 + 0.1, 1.5, z), (0.2, 0.025, 0.7), MADERA)
    for i, color in enumerate(((0.75, 0.40, 0.32), (0.34, 0.50, 0.58), (0.90, 0.74, 0.40), (0.46, 0.58, 0.44))):
        b.caja("Cuento", (-W / 2 + 0.1, 1.61, z - 0.28 + i * 0.045), (0.16, 0.2, 0.03), color)
    b.maceta((-W / 2 + 0.1, 1.512, z + 0.22), escala=1.1)


def sillon():
    x, z = 0.98, 0.72
    tela = (0.64, 0.52, 0.38)
    partes = [b.caja("Asiento", (x, 0.34, z), (0.62, 0.20, 0.62), tela, bisel=0.05),
              b.caja("Respaldo", (x, 0.70, z + 0.28), (0.62, 0.72, 0.16), tela, bisel=0.06),
              b.caja("Cojin", (x, 0.55, z + 0.14), (0.36, 0.26, 0.10), (0.62, 0.72, 0.62), bisel=0.04)]
    for l in (-1, 1):
        partes.append(b.caja("Brazo", (x + l * 0.35, 0.44, z), (0.10, 0.34, 0.62), tela, bisel=0.04))
        for dz in (-0.24, 0.24):
            partes.append(b.cilindro("Pata", (x + l * 0.28, 0.12, z + dz), 0.02, 0.24, MADERA, lados=8))
    b.girar_grupo(partes, (x, z), 24)


def lampara():
    x, z = 0.30, 1.18
    b.cilindro("Base de la lampara", (x, 0.015, z), 0.13, 0.03, OSCURA, lados=18)
    b.cilindro("Pie de la lampara", (x, 0.70, z), 0.012, 1.38, OSCURA, lados=8)
    b.cilindro("Pantalla", (x, 1.46, z), 0.15, 0.22, b.mat("Pantalla encendida", (0.99, 0.91, 0.72), 0.5), lados=22)


def vacia():
    pieza(pintada=False)
    # Las tres muestras de pintura en el muro: todavía no deciden el color.
    for i, color in enumerate((SALVIA, (0.90, 0.80, 0.58), (0.70, 0.78, 0.84))):
        b.caja("Muestra de pintura", (-1.05 + i * 0.36, 1.25, D / 2 - 0.004), (0.28, 0.34, 0.008), color)
    caja_carton((-0.85, 0, 0.85), (0.62, 0.42, 0.46), giro=8)
    caja_carton((-0.80, 0.42, 0.88), (0.44, 0.30, 0.36), giro=-10)
    caja_carton((0.05, 0, 0.55), (0.50, 0.34, 0.42), giro=20, abierta=True)
    oso((0.05, 0.33, 0.55), giro=20, e=0.75)
    # El tarro de pintura y el rodillo.
    b.cilindro("Tarro de pintura", (0.80, 0.10, 0.10), 0.09, 0.20, METAL, lados=20)
    b.cilindro("Pintura del tarro", (0.80, 0.202, 0.10), 0.08, 0.006, SALVIA, lados=20)
    b.cilindro("Rodillo", (0.55, 0.03, -0.12), 0.03, 0.22, BLANCO, eje="x", lados=14)
    b.cilindro("Mango del rodillo", (0.68, 0.02, -0.26), 0.012, 0.26, (0.75, 0.35, 0.25), eje="z", lados=8)


def a_medias():
    pieza(pintada=True)
    cortina()
    x, z = CUNA
    # La cuna sin terminar: las dos cabeceras, la baranda de atrás y la base; la de adelante espera en el piso.
    cabecera(x - LARGO / 2)
    cabecera(x + LARGO / 2)
    baranda(z + ANCHO / 2)
    b.caja("Base", (x, 0.40, z), (LARGO - 0.05, 0.03, ANCHO - 0.04), MADERA)
    for dz in (0.0, 0.62):
        b.caja("Baranda en el piso", (-0.35, 0.02, -0.75 + dz), (LARGO, 0.03, 0.045), BLANCO, bisel=0.005)
    for i in range(1, 16):
        b.cilindro("Barrote en el piso", (-0.35 - LARGO / 2 + i * LARGO / 16, 0.02, -0.44), 0.009, 0.58, BLANCO, eje="z", lados=8)
    # El colchón todavía en su plástico, contra el muro, y las cajas.
    colchon = b.caja("Colchon con plastico", (0.62, 0.36, 1.22), (0.64, 0.70, 0.11), b.mat("Plastico", (0.88, 0.92, 0.94), 0.25), bisel=0.025)
    c.girar_x(colchon, 8)
    caja_carton((1.08, 0, 0.35), (0.52, 0.36, 0.44), giro=-14, abierta=True)
    # Las instrucciones, el destornillador y los tornillos.
    papel = b.caja("Instrucciones", (0.62, 0.004, -0.55), (0.30, 0.004, 0.42), BLANCO)
    c.girar_y(papel, 18)
    b.cilindro("Destornillador", (0.62, 0.022, -0.10), 0.017, 0.11, (0.85, 0.55, 0.15), eje="x", lados=10)
    b.cilindro("Punta", (0.74, 0.022, -0.10), 0.005, 0.13, METAL, eje="x", lados=6)
    for i in range(6):
        b.cilindro("Tornillo", (0.50 + (i % 3) * 0.05, 0.008, -0.90 + (i // 3) * 0.05), 0.007, 0.012, METAL, lados=8)


def lista():
    pieza(pintada=True)
    cortina()
    b.cilindro("Alfombra", (0.15, 0.008, -0.25), 0.70, 0.016, (0.72, 0.64, 0.50), lados=40)
    b.cilindro("Borde de la alfombra", (0.15, 0.006, -0.25), 0.74, 0.012, (0.74, 0.62, 0.46), lados=40)
    cuna_armada()
    movil()
    mudador()
    sillon()
    lampara()
    b.cilindro("Canasto", (0.20, 0.15, -0.98), 0.17, 0.30, (0.76, 0.60, 0.40), lados=20)
    oso((0.20, 0.26, -0.98), giro=10, e=0.85)

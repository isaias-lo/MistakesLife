"""La sala del directorio de una empresa de la bolsa (salida.sala_directorio, Mercado parte 4c):
donde te entrevistan por la gerencia general. En el último piso, con medidas reales de una sala de
directorio para 7 directores: la mesa larga de nogal (4,2 x 1,3 m a 75 cm del suelo) con sus sillas
de cuero, una carpeta verde con la memoria y una hoja para cada director, micrófonos de mesa y
botellas de agua; en la cabecera del fondo la silla de quien preside y, en la otra punta, tu silla
gris con tu carpeta amarilla. El ventanal con los edificios y la cordillera, los retratos de los
presidentes anteriores, el logo de la empresa, la pantalla apagada y el aparador con el café.

Tú y quien preside el directorio quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0;
-1,2): ahí no va nada. La mesa queda detrás, como si se hubieran parado a saludarse.
"""

import barrio as b

PISO = (0.36, 0.33, 0.30)
MURO = (0.86, 0.84, 0.80)
NOGAL = (0.30, 0.19, 0.11)
CUERO = (0.14, 0.11, 0.10)
PAPEL = (0.95, 0.95, 0.93)
MEMORIA = (0.06, 0.42, 0.31)
TU_CARPETA = (0.92, 0.80, 0.30)
NEGRO = (0.10, 0.10, 0.11)


def armar():
    b.sala(PISO, MURO, alto=3.0, zocalo=NOGAL)
    b.caja("Alfombra de la sala", (0.6, 0.004, 0.9), (5.4, 0.008, 2.6), (0.42, 0.38, 0.33))

    # El ventanal del muro lateral, con los edificios y la cordillera.
    b.caja("Vidrio del ventanal", (-3.44, 1.55, 0.2), (0.02, 2.2, 4.2), (0.70, 0.80, 0.90))
    for z in (-1.8, -0.4, 1.0, 2.2):
        b.caja("Marco del ventanal", (-3.42, 1.55, z), (0.05, 2.2, 0.06), (0.20, 0.20, 0.22))
    for z, alto in ((-1.4, 0.9), (-0.9, 1.4), (-0.2, 0.7), (0.5, 1.2), (1.3, 0.8), (1.8, 1.6)):
        b.caja("Edificio", (-3.47, 0.45 + alto / 2, z), (0.01, alto, 0.45), (0.55, 0.60, 0.66))
    b.caja("Cordillera", (-3.48, 1.7, 0.2), (0.01, 0.5, 4.0), (0.80, 0.84, 0.90))

    # La mesa larga del directorio.
    b.caja("Mesa del directorio", (0.6, 0.75, 0.9), (4.2, 0.06, 1.3), NOGAL, bisel=0.02)
    for x in (-1.2, 2.4):
        b.caja("Pie de la mesa", (x, 0.37, 0.9), (0.12, 0.72, 0.9), NOGAL)

    # Siete directores: cuatro sillas al fondo y tres adelante (la de adelante a la derecha queda libre
    # para la cámara), cada una con su carpeta, su hoja y su micrófono.
    for i, x in enumerate((-0.9, 0.0, 0.9, 1.8)):
        for z, giro in ((1.85, 0), (-0.05, 180)):
            if z < 0 and i == 3:
                continue
            b.silla((x, 0, z), giro=giro, color=CUERO)
            carpeta = z - 0.6 if giro == 0 else z + 0.6
            b.caja("Carpeta del director", (x, 0.79, carpeta), (0.24, 0.012, 0.32), MEMORIA)
            b.caja("Hoja", (x + 0.17, 0.785, carpeta), (0.21, 0.004, 0.29), PAPEL)
            b.cilindro("Micrófono de mesa", (x - 0.16, 0.86, carpeta), 0.008, 0.18, NEGRO, lados=6)

    # La presidencia en la cabecera del fondo y tu silla en la otra punta, con tu carpeta.
    b.silla((2.95, 0, 0.9), giro=90, color=CUERO)
    b.silla((-1.75, 0, 0.9), giro=-90, color=(0.35, 0.36, 0.38))
    b.caja("Tu carpeta", (-1.3, 0.79, 0.9), (0.32, 0.012, 0.24), TU_CARPETA)
    for x in (-0.5, 1.3):
        b.botella((x, 0.78, 0.9), (0.55, 0.75, 0.85), alto=0.26)

    # Los retratos de los presidentes anteriores y el logo de la empresa.
    piel = b.mat("Piel del retrato", (0.72, 0.56, 0.45), 0.6)
    for k, x in enumerate((-1.6, -0.4, 0.8, 2.0)):
        b.caja("Marco del retrato", (x, 1.85, 2.73), (0.62, 0.8, 0.04), (0.55, 0.42, 0.22))
        b.caja("Retrato", (x, 1.85, 2.71), (0.5, 0.68, 0.01), (0.30 + 0.05 * k, 0.28, 0.26))
        b.esfera("Cara del retrato", (x, 1.95, 2.70), 0.11, piel, escala=(1, 1.2, 0.3), detalle=1)
    b.caja("Logo de la empresa", (3.0, 2.2, 2.73), (0.7, 0.25, 0.02), MEMORIA)

    # La pantalla apagada y el aparador con el café.
    b.caja("Pantalla de la sala", (3.0, 1.45, 2.7), (1.2, 0.7, 0.04), NEGRO)
    b.caja("Aparador", (-2.6, 0.45, 2.45), (1.4, 0.9, 0.45), NOGAL, bisel=0.01)
    b.cilindro("Termo del café", (-2.9, 1.02, 2.45), 0.07, 0.24, (0.55, 0.56, 0.58), lados=12)
    for x in (-2.55, -2.35, -2.15):
        b.taza((x, 0.9, 2.4))

    b.lampara_colgante((0.6, 2.3, 0.9), largo=0.7)
    b.maceta((3.1, 0, 2.3), escala=1.6)

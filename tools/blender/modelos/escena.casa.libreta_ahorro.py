"""Tu cuenta de ahorro (escena.casa.libreta_ahorro): la libreta del banco, cerrada sobre la mesa,
con tapa de cuero sintético azul, el nombre del banco en dorado y las hojas que asoman por el
canto. Mide como una de verdad (9 x 14 cm, 6 mm de grueso) y aparece cuando tienes plata en
una cuenta de ahorro.
"""

import comun as c
import papeles as p

AZUL_TAPA = (0.10, 0.17, 0.33)
DORADO = (0.80, 0.66, 0.34)


def tapa():
    pix = p.hoja(280, 180, AZUL_TAPA, 961, grano=0.05)
    # El escudo del banco y el título en dorado, como estampados.
    p.borde(pix, 0.05, 0.95, 0.07, 0.93, DORADO, grueso=2)
    p.rect(pix, 0.22, 0.34, 0.38, 0.62, DORADO)
    p.rect(pix, 0.25, 0.31, 0.42, 0.58, AZUL_TAPA)
    p.rect(pix, 0.42, 0.46, 0.2, 0.8, DORADO)
    p.rect(pix, 0.5, 0.53, 0.3, 0.7, DORADO)
    p.rect(pix, 0.8, 0.83, 0.25, 0.75, DORADO)
    return pix


def armar():
    x, z, giro = -0.14, 0.33, -14
    hojas = c.material("hojas_libreta", (0.95, 0.94, 0.89), aspereza=0.9)
    cuero = c.material("cuero_libreta", AZUL_TAPA, aspereza=0.6)
    # Las hojas, un poco más chicas que la tapa, y la tapa de abajo.
    abajo = c.caja("Tapa de atrás", (x, p.MESA + 0.0006, z), (0.09, 0.0012, 0.14), cuero, bisel=0.002)
    c.girar_y(abajo, giro)
    cuerpo = c.caja("Hojas", (x + 0.001, p.MESA + 0.003, z), (0.086, 0.0036, 0.136), hojas)
    c.girar_y(cuerpo, giro)
    p.en_mesa("Tapa", p.mat_hoja("tapa_libreta", tapa(), aspereza=0.6), x, z, 0.09, 0.14, abajo=p.MESA + 0.0048, grueso=0.0012, giro=giro)

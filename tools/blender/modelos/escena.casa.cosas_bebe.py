"""Las cosas de la guagua que viene (escena.casa.cosas_bebe, D8-5c): la caja larga de la cuna por armar, en el
piso junto a los pies de la cama, con la ropa chica doblada encima y el oso. Sale desde el quinto mes.

Desde ancla.mochila (la mochila escolar solo está hasta los 17, así que no se topan). La caja mide 0,72 x 0,20 x 0,34 m.
"""

import comun as c
import pieza_bebe


def armar():
    carton = c.material("carton_cuna", (0.72, 0.56, 0.38), aspereza=0.9)
    cinta = c.material("cinta_cuna", (0.86, 0.77, 0.57), aspereza=0.6)
    dibujo = c.material("dibujo_cuna", (0.34, 0.25, 0.17), aspereza=0.9)
    caja = c.caja("Caja de la cuna", (0, 0.10, 0), (0.72, 0.20, 0.34), carton, bisel=0.006)
    assert caja is not None
    c.caja("Cinta", (0, 0.2015, 0), (0.72, 0.003, 0.05), cinta)
    # El dibujo de la cuna impreso al frente de la caja.
    for y in (0.07, 0.14):
        c.caja("Dibujo", (0, y, -0.1715), (0.24, 0.006, 0.002), dibujo)
    for i in range(7):
        c.caja("Dibujo", (-0.117 + i * 0.039, 0.105, -0.1715), (0.005, 0.07, 0.002), dibujo)
    for i, color in enumerate(((0.93, 0.89, 0.80), (0.66, 0.74, 0.64), (0.90, 0.76, 0.48))):
        tela = c.material("ropa_%d" % i, (1, 1, 1), aspereza=0.95, textura=c.textura_tela("tela_ropa_%d" % i, color, semilla=80 + i))
        c.uv_cubo(c.caja("Ropa doblada", (-0.18, 0.222 + i * 0.034, 0), (0.24, 0.032, 0.19), tela, bisel=0.010), escala=0.3)
    pieza_bebe.oso((0.17, 0.20, 0.02), giro=12, e=0.85)

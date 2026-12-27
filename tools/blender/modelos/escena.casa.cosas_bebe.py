"""Las cosas de la guagua que viene (escena.casa.cosas_bebe, D8-5c): la caja larga de la cuna por armar, en el
piso y a lo largo del muro, con la ropa chica doblada encima y el oso. Sale desde el quinto mes.

Va bajo la ecografía, contra el muro del costado (ancla.muro_lateral: x crece hacia la pieza, z a lo largo del
muro), lejos de la máquina de coser heredada. En ancla.mochila se topaba con el bolso de los hijos y la planta.
Mide 0,34 x 0,20 x 0,72 m.
"""

import comun as c
import pieza_bebe

X = 0.20      # centro de la caja, medido desde el muro
Z = 0.20      # a lo largo del muro


def armar():
    carton = c.material("carton_cuna", (0.72, 0.56, 0.38), aspereza=0.9)
    cinta = c.material("cinta_cuna", (0.86, 0.77, 0.57), aspereza=0.6)
    dibujo = c.material("dibujo_cuna", (0.34, 0.25, 0.17), aspereza=0.9)
    c.caja("Caja de la cuna", (X, 0.10, Z), (0.34, 0.20, 0.72), carton, bisel=0.006)
    c.caja("Cinta", (X, 0.2015, Z), (0.05, 0.003, 0.72), cinta)
    # El dibujo de la cuna impreso en el lado que mira a la pieza.
    for y in (0.07, 0.14):
        c.caja("Dibujo", (X + 0.1715, y, Z), (0.002, 0.006, 0.24), dibujo)
    for i in range(7):
        c.caja("Dibujo", (X + 0.1715, 0.105, Z - 0.117 + i * 0.039), (0.002, 0.07, 0.005), dibujo)
    for i, color in enumerate(((0.93, 0.89, 0.80), (0.66, 0.74, 0.64), (0.90, 0.76, 0.48))):
        tela = c.material("ropa_%d" % i, (1, 1, 1), aspereza=0.95, textura=c.textura_tela("tela_ropa_%d" % i, color, semilla=80 + i))
        c.uv_cubo(c.caja("Ropa doblada", (X, 0.222 + i * 0.034, Z + 0.18), (0.19, 0.032, 0.24), tela, bisel=0.010), escala=0.3)
    pieza_bebe.oso((X, 0.20, Z - 0.17), giro=-78, e=0.85)

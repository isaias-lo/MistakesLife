"""El crédito de consumo que pediste (escena.casa.hoja_credito): la hoja resumen que el banco
entrega por ley, con la franja del banco, la tabla de la cuota y el recuadro del CAE, encima del
pagaré firmado. Tamaño carta (21,6 x 27,9 cm), corcheteadas, al lado derecho de la mesa.
"""

import comun as c
import papeles as p

VERDE_BANCO = (0.11, 0.42, 0.31)


def hoja_resumen():
    pix = p.hoja(300, 230, (0.97, 0.97, 0.95), 71)
    p.rect(pix, 0.0, 0.09, 0.0, 1.0, VERDE_BANCO)
    p.renglones(pix, 0.03, 0.06, 0.06, 0.45, (0.92, 0.96, 0.94), 71, paso=0.02, grueso=0.5)
    # Título y datos del crédito.
    p.rect(pix, 0.13, 0.16, 0.08, 0.6, (0.15, 0.15, 0.18))
    p.renglones(pix, 0.2, 0.32, 0.08, 0.92, p.TINTA, 72, paso=0.035, grueso=0.35)
    # La tabla: monto, cuotas, valor cuota, costo total.
    for f in range(5):
        y = 0.38 + f * 0.065
        p.rect(pix, y, y + 0.003, 0.08, 0.92, (0.7, 0.72, 0.7))
        p.renglones(pix, y + 0.02, y + 0.045, 0.1, 0.45, p.TINTA, 80 + f, paso=0.03, grueso=0.4)
        p.renglones(pix, y + 0.02, y + 0.045, 0.66, 0.9, p.TINTA, 90 + f, paso=0.03, grueso=0.5)
    # El recuadro del CAE, que la ley pide destacar.
    p.borde(pix, 0.74, 0.86, 0.08, 0.92, VERDE_BANCO, grueso=3)
    p.rect(pix, 0.77, 0.83, 0.12, 0.3, VERDE_BANCO)
    p.renglones(pix, 0.78, 0.82, 0.6, 0.88, p.TINTA, 99, paso=0.03, grueso=0.6)
    p.renglones(pix, 0.9, 0.96, 0.08, 0.92, p.TINTA, 100, paso=0.025, grueso=0.25)
    return pix


def pagare():
    pix = p.hoja(300, 230, (0.96, 0.95, 0.91), 73)
    p.rect(pix, 0.05, 0.08, 0.35, 0.65, (0.15, 0.15, 0.18))
    p.renglones(pix, 0.14, 0.72, 0.08, 0.92, p.TINTA, 74, paso=0.03, grueso=0.35)
    p.rect(pix, 0.86, 0.864, 0.55, 0.9, p.TINTA)
    p.firma(pix, 0.82, 0.72, 0.28, p.AZUL_LAPIZ, 75)
    return pix


def armar():
    x, z, giro = 0.55, 0.26, -12
    pagare_pos = p.girar_punto((x + 0.012, 0, z + 0.01), (x, z), giro)
    p.en_mesa("Pagaré", p.mat_hoja("pagare_credito", pagare()), pagare_pos[0], pagare_pos[2], 0.216, 0.279, abajo=p.MESA, grueso=0.0012, giro=giro + 3)
    p.en_mesa("Hoja resumen del crédito", p.mat_hoja("hoja_resumen_credito", hoja_resumen()), x, z, 0.216, 0.279, abajo=p.MESA + 0.0012, grueso=0.0012, giro=giro)
    metal = c.material("corchete", (0.7, 0.7, 0.73), aspereza=0.3)
    cx, _, cz = p.girar_punto((x - 0.085, 0, z - 0.12), (x, z), giro)
    o = c.caja("Corchete", (cx, p.MESA + 0.003, cz), (0.012, 0.001, 0.0015), metal)
    c.girar_y(o, giro - 45)

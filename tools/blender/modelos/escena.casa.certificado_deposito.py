"""Tu depósito a plazo (escena.casa.certificado_deposito): el certificado que entrega el banco al
tomarlo, con la franja del banco, el monto, la tasa y la fecha en que vence en una tabla, y el
timbre y la firma del ejecutivo. Mide como uno de verdad (21,6 x 14 cm, media carta) y queda en
la mesa mientras el depósito corre.
"""

import comun as c
import papeles as p

VERDE_BANCO = (0.11, 0.42, 0.31)
TINTA_SELLO = (0.20, 0.30, 0.62)


def certificado():
    pix = p.hoja(240, 370, (0.97, 0.96, 0.92), 931)
    # Guarda de seguridad de los documentos del banco: un borde fino con rayas.
    p.borde(pix, 0.03, 0.97, 0.02, 0.98, VERDE_BANCO, grueso=2)
    p.renglones(pix, 0.05, 0.95, 0.04, 0.96, (0.93, 0.95, 0.92), 932, paso=0.012, grueso=0.4)
    # La franja del banco y el título.
    p.rect(pix, 0.06, 0.2, 0.04, 0.96, VERDE_BANCO)
    p.rect(pix, 0.1, 0.16, 0.08, 0.5, (0.94, 0.96, 0.94))
    # La tabla: monto, plazo, tasa, vence.
    for f in range(4):
        y = 0.28 + f * 0.11
        p.rect(pix, y + 0.08, y + 0.083, 0.06, 0.62, (0.68, 0.7, 0.68))
        p.renglones(pix, y + 0.02, y + 0.06, 0.07, 0.3, p.TINTA, 940 + f, paso=0.03, grueso=0.4)
        p.renglones(pix, y + 0.02, y + 0.06, 0.36, 0.6, p.TINTA, 950 + f, paso=0.03, grueso=0.55)
    # El monto destacado, en un recuadro.
    p.borde(pix, 0.3, 0.42, 0.66, 0.94, VERDE_BANCO, grueso=2)
    p.numero(pix, "2.100.000", 0.33, 0.68, 0.06, p.TINTA)
    # Timbre y firma.
    p.sello(pix, 0.76, 0.8, 0.07, TINTA_SELLO, 933, opaco=0.7)
    p.rect(pix, 0.86, 0.863, 0.55, 0.92, p.TINTA)
    p.firma(pix, 0.82, 0.68, 0.22, p.AZUL_LAPIZ, 934)
    return pix


def armar():
    p.en_mesa("Certificado de depósito a plazo", p.mat_hoja("certificado_deposito", certificado(), aspereza=0.85), 0.42, 0.05, 0.216, 0.14, grueso=0.0012, giro=8)

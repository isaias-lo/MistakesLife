"""Te demandó el banco por el dividendo (escena.casa.aviso_remate): sobre la mesa, el diario abierto en
"Avisos judiciales" con el aviso de remate de tu casa encerrado con plumón rojo, y encima la notificación
del receptor con su timbre (Ley General de Bancos, art. 103 y 104).
"""

import papeles as p


def diario():
    pix = p.hoja(300, 420, (0.90, 0.88, 0.82), 31, grano=0.03)
    # Título de la sección y cuatro columnas de avisos chicos.
    p.rect(pix, 0.04, 0.1, 0.06, 0.94, p.TINTA)
    for i, izq in enumerate((0.06, 0.29, 0.52, 0.75)):
        p.renglones(pix, 0.15, 0.95, izq, izq + 0.19, p.TINTA, 31 + i, paso=0.022, grueso=0.35)
    # El aviso de tu casa: un recuadro más grande, marcado a mano.
    p.rect(pix, 0.42, 0.7, 0.28, 0.52, (0.90, 0.88, 0.82))
    p.borde(pix, 0.42, 0.7, 0.28, 0.52, p.TINTA, grueso=2)
    p.rect(pix, 0.45, 0.49, 0.31, 0.49, p.TINTA)
    p.renglones(pix, 0.52, 0.68, 0.31, 0.49, p.TINTA, 37, paso=0.03, grueso=0.4)
    p.circulo_a_mano(pix, 0.56, 0.4, 0.2, 0.17, p.ROJO, grueso=0.07)
    return pix


def notificacion():
    pix = p.hoja(200, 150, p.PAPEL, 33)
    p.rect(pix, 0.06, 0.11, 0.1, 0.6, p.TINTA)
    p.renglones(pix, 0.18, 0.78, 0.1, 0.9, p.TINTA, 33, paso=0.045, grueso=0.4)
    p.sello(pix, 0.82, 0.72, 0.13, (0.20, 0.30, 0.60), semilla=33, opaco=0.75)
    p.firma(pix, 0.87, 0.32, 0.35, semilla=33)
    return pix


def armar():
    p.en_mesa("Diario con el aviso de remate", p.mat_hoja("aviso_remate_diario", diario()), -0.05, 0.05, 0.42, 0.3, giro=-6)
    p.en_mesa("Notificacion del receptor", p.mat_hoja("aviso_remate_notificacion", notificacion()), 0.2, -0.12, 0.15, 0.2,
              abajo=p.MESA + 0.002, giro=14)
    p.lapiz(0.02, -0.16, 30, color=p.ROJO, abajo=p.MESA + 0.002, nombre="Plumon")

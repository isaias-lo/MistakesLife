"""Con lumbago (escena.casa.guatero, enfermedades comunes parte 1).

El guatero de goma con su funda tejida sobre la cama, donde se apoya la espalda, y al lado la caja
del antiinflamatorio que te dio la médica. Sale las semanas después de que te dicen que es lumbago.
Desde el ancla de la cama (ancla.cama): la cama va centrada en x = 0,3 y su colchón queda a 0,5 m;
la cabecera está hacia +z.
"""

import comun as c
import papeles as p

ALTO_COLCHON = 0.52


def caja_remedio():
    pix = p.hoja(64, 128, (0.97, 0.97, 0.97), 81, grano=0.0)
    p.rect(pix, 0.0, 0.3, 0.0, 1.0, (0.55, 0.20, 0.50))
    p.renglones(pix, 0.45, 0.85, 0.08, 0.7, (0.2, 0.2, 0.25), 81, paso=0.16, grueso=0.4)
    return pix


def armar():
    goma = c.material("goma_guatero", (0.78, 0.18, 0.20), aspereza=0.35)
    funda = c.material("funda_guatero", (1, 1, 1), aspereza=0.95,
                       textura=c.textura_tela("tejido_guatero", (0.86, 0.80, 0.70), semilla=33, rayas=((0.70, 0.52, 0.42), 24)))
    x, z = 0.42, 0.25

    # El guatero: la bolsa aplanada dentro de su funda, con el cuello de goma y el tapón afuera.
    bolsa = c.caja("Guatero", (x, ALTO_COLCHON + 0.03, z), (0.2, 0.05, 0.3), funda, bisel=0.022, segmentos=4)
    c.girar_y(bolsa, -20)
    cuello = c.caja("Cuello del guatero", (x + 0.06, ALTO_COLCHON + 0.03, z + 0.16), (0.07, 0.03, 0.06), goma, bisel=0.01)
    c.girar_y(cuello, -20)
    c.cilindro("Tapon", (x + 0.08, ALTO_COLCHON + 0.03, z + 0.2), 0.02, 0.03, goma, eje="z", lados=12)

    # La caja del antiinflamatorio junto al guatero.
    blanco = c.material("caja_lumbago", (0.97, 0.97, 0.97), aspereza=0.5)
    caja = c.caja("Caja de remedio", (x - 0.2, ALTO_COLCHON + 0.0225, z - 0.05), (0.1, 0.045, 0.06), blanco, bisel=0.0015)
    c.girar_y(caja, 25)
    cara = p.en_mesa("Cara de la caja", p.mat_hoja("tapa_lumbago", caja_remedio(), aspereza=0.5), x - 0.2, z - 0.05, 0.098, 0.058,
                     abajo=ALTO_COLCHON + 0.045, grueso=0.0006)
    c.girar_y(cara, 25)

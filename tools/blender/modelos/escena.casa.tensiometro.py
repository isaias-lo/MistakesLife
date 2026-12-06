"""Con corazón delicado y tensiómetro (escena.casa.tensiometro, D8-3b parte 3).

El tensiómetro digital de brazo sobre la mesa, con su manguito enrollado, y al lado el pastillero
semanal y la libreta donde anotas la presión para llevársela a tu médica. Desde el ancla de la
mesa (ancla.mesa): la cara de arriba de la mesa queda a 0,44 m.
"""

import comun as c
import papeles as p

MESA = p.MESA


def armar():
    blanco = c.material("plastico_tensiometro", (0.93, 0.93, 0.92), aspereza=0.45)
    pantalla = c.material("pantalla_tensiometro", (0.55, 0.65, 0.58), aspereza=0.2)
    manguito = c.material("manguito_tensiometro", (0.18, 0.22, 0.32), aspereza=0.85)
    azul = c.material("pastillero", (0.3, 0.55, 0.75), aspereza=0.4)
    x, z = 0.3, -0.2
    c.caja("Tensiometro", (x, MESA + 0.03, z), (0.11, 0.06, 0.14), blanco, bisel=0.012, segmentos=3)
    c.caja("Pantalla", (x, MESA + 0.061, z + 0.02), (0.07, 0.004, 0.06), pantalla)
    c.aro("Manguito", (x + 0.15, MESA + 0.03, z), 0.05, 0.03, manguito, eje="y", lados=20)
    c.cilindro("Manguera", (x + 0.08, MESA + 0.02, z), 0.004, 0.06, blanco, eje="x", lados=6)
    for i in range(7):
        c.caja("Casilla", (x - 0.2 + i * 0.03, MESA + 0.015, z + 0.18), (0.028, 0.03, 0.05), azul, bisel=0.004)
    pix = p.hoja(140, 200, p.PAPEL, 71)
    p.renglones(pix, 0.1, 0.9, 0.1, 0.85, p.AZUL_LAPIZ, 71, paso=0.08, grueso=0.4, mano=True)
    p.en_mesa("Libreta presion", p.mat_hoja("libreta_presion", pix), x - 0.16, z - 0.02, 0.12, 0.17, giro=-10)

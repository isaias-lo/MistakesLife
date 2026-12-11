"""La radio antigua que heredaste (escena.casa.radio_antigua, herencia idea 13).

Una radio de sobremesa de madera, de esas de válvulas, con la tela del parlante al frente, el dial de
vidrio ámbar con su aguja, dos perillas y las bandas escritas; va sobre una mesita de arrimo de madera,
junto al muro del costado (ancla.muro_lateral: x crece hacia la pieza, z a lo largo del muro), en el mismo
lugar donde iría la máquina de coser (te queda uno de los dos).
"""

import comun as c
import papeles as p

X = 0.27
Z = -0.95
MESITA = 0.6  # alto de la cubierta de la mesita


def dial():
    pix = p.hoja(40, 160, (0.93, 0.78, 0.45), 17, grano=0.0)
    for i in range(9):
        p.rect(pix, 0.35, 0.75, 0.08 + i * 0.105, 0.09 + i * 0.105, (0.25, 0.15, 0.05))
    p.rect(pix, 0.05, 0.95, 0.82, 0.86, (0.25, 0.15, 0.05))
    return pix


def armar():
    veta = c.textura_madera("veta_mesita", claro=(0.46, 0.30, 0.18), oscuro=(0.32, 0.20, 0.11), semilla=211)
    mesita = c.material("madera_mesita", (1, 1, 1), aspereza=0.45, textura=veta)
    veta_radio = c.textura_madera("veta_radio", claro=(0.58, 0.36, 0.18), oscuro=(0.38, 0.22, 0.10), semilla=212, vertical=True)
    caja = c.material("madera_radio", (1, 1, 1), aspereza=0.25, textura=veta_radio)
    tela = c.material("tela_parlante", (1, 1, 1), aspereza=0.95,
                      textura=c.textura_tela("tela_radio", (0.72, 0.62, 0.45), semilla=19, rayas=((0.55, 0.45, 0.30), 40)))
    bronce = c.material("bronce_radio", (0.78, 0.60, 0.28), aspereza=0.3)
    perilla = c.material("perilla_radio", (0.16, 0.10, 0.06), aspereza=0.35)

    # La mesita de arrimo: cubierta, faldón y cuatro patas que se afinan.
    c.uv_cubo(c.caja("Cubierta de la mesita", (X, MESITA - 0.015, Z), (0.4, 0.03, 0.46), mesita, bisel=0.006), escala=1.0)
    c.uv_cubo(c.caja("Falda de la mesita", (X, MESITA - 0.06, Z), (0.36, 0.06, 0.42), mesita), escala=1.0)
    for dx in (-0.16, 0.16):
        for dz in (-0.19, 0.19):
            c.caja("Pata de la mesita", (X + dx, (MESITA - 0.03) / 2, Z + dz), (0.035, MESITA - 0.03, 0.035), mesita, ahusado=0.6)

    # La radio: la caja con las esquinas muy redondeadas, la tela del parlante, el dial y las perillas.
    y = MESITA + 0.15
    c.uv_cubo(c.caja("Caja de la radio", (X, y, Z), (0.2, 0.3, 0.42), caja, bisel=0.06, segmentos=8), escala=1.0)
    frente = X + 0.101
    c.caja("Marco del parlante", (frente, y + 0.04, Z), (0.006, 0.17, 0.32), bronce, bisel=0.004)
    lona = c.caja("Tela del parlante", (frente + 0.002, y + 0.04, Z), (0.004, 0.15, 0.3), tela)
    p.uv_plano_lado(lona)
    for i in range(3):
        c.caja(f"Varilla {i}", (frente + 0.005, y + 0.04, Z - 0.08 + i * 0.08), (0.004, 0.15, 0.008), caja)
    vidrio = c.caja("Dial", (frente + 0.001, y - 0.085, Z), (0.004, 0.045, 0.26), p.mat_hoja("dial_radio", dial(), aspereza=0.2))
    p.uv_plano_lado(vidrio)
    c.caja("Aguja del dial", (frente + 0.004, y - 0.085, Z + 0.04), (0.002, 0.04, 0.003), c.material("aguja_dial", (0.7, 0.1, 0.08), aspereza=0.4))
    for dz in (-0.16, 0.16):
        c.cilindro("Perilla", (frente + 0.015, y - 0.085, Z + dz), 0.022, 0.03, perilla, eje="x", lados=20)
        c.cilindro("Tapa de la perilla", (frente + 0.031, y - 0.085, Z + dz), 0.012, 0.003, bronce, eje="x", lados=16)

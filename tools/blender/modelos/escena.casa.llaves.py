"""Las llaves de tu casa propia sobre la mesa (escena.casa.llaves, D7b-2a-3): aparece cuando vives en la
casa que compraste. Un llavero con tres llaves de bronce y acero (la de la puerta, la de la reja y la
del medidor, como te las entregó el corredor) en una argolla, con la carpeta azul de la escritura debajo.
Medidas reales: una llave mide unos 6 cm; la carpeta, tamaño oficio (21,6 x 33 cm).
"""

import math

import comun as c
import papeles as p


def _corrido(cx, cz, dx, dz, grados):
    """El punto (dx, dz) del objeto girado como Quaternion.Euler(0, grados, 0) de Unity, desde su centro."""
    r = math.radians(grados)
    return cx + dx * math.cos(r) + dz * math.sin(r), cz - dx * math.sin(r) + dz * math.cos(r)


def _llave(nombre, x, z, giro, metal, abajo, largo=0.06):
    """Una llave acostada: la cabeza redonda con su agujero y la caña con dientes."""
    cabeza = c.cilindro(nombre + " cabeza", (x, abajo + 0.0012, z), 0.012, 0.0024, metal, eje="y", lados=20)
    cx, cz = _corrido(x, z, 0, -(largo / 2 + 0.006), giro)
    cana = c.caja(nombre + " caña", (cx, abajo + 0.0011, cz), (0.007, 0.0022, largo - 0.012), metal, bisel=0.0006)
    c.girar_y(cana, giro)
    for i in range(4):
        dx, dz = _corrido(x, z, 0.0045, -(0.018 + i * 0.008), giro)
        diente = c.caja(nombre + " diente", (dx, abajo + 0.0011, dz), (0.003, 0.0022, 0.004), metal)
        c.girar_y(diente, giro)
    return cabeza


def armar():
    # La carpeta de la escritura, azul, con la hoja de la inscripción asomándose.
    x, z, giro = -0.36, 0.08, -12
    tapa = c.material("carpeta_escritura", (0.16, 0.26, 0.48), aspereza=0.6)
    hoja = p.hoja(330, 216, (0.97, 0.97, 0.95), 91)
    p.renglones(hoja, 0.12, 0.8, 0.1, 0.9, p.TINTA, 91, paso=0.035, grueso=0.35)
    p.sello(hoja, 0.88, 0.75, 0.06, (0.55, 0.12, 0.12), 91)
    p.firma(hoja, 0.9, 0.3, 0.25, p.AZUL_LAPIZ, 91)
    carpeta = c.caja("Carpeta de la escritura", (x, p.MESA + 0.002, z), (0.23, 0.004, 0.34), tapa, bisel=0.002)
    c.girar_y(carpeta, giro)
    hx, hz = _corrido(x, z, 0.012, -0.01, giro)
    p.en_mesa("Hoja de la inscripción", p.mat_hoja("hoja_inscripcion", hoja), hx, hz, 0.216, 0.33, abajo=p.MESA + 0.0042, grueso=0.0008, giro=giro + 3)

    # El llavero encima de la carpeta: la argolla y las tres llaves abiertas en abanico.
    bronce = c.material("llave_bronce", (0.78, 0.62, 0.32), aspereza=0.35)
    acero = c.material("llave_acero", (0.72, 0.73, 0.75), aspereza=0.3)
    argolla = c.material("argolla", (0.62, 0.63, 0.66), aspereza=0.3)
    encima = p.MESA + 0.005
    ax, az = x + 0.03, z - 0.04
    p.cinta_cerrada("Argolla del llavero", (ax, az), 0.014, 0.014, 0.003, argolla, abajo=encima, grueso=0.002)
    for i, (giro_llave, metal, largo) in enumerate(((150, bronce, 0.062), (185, acero, 0.058), (215, bronce, 0.05))):
        lx, lz = _corrido(ax, az, 0, -0.026, giro_llave)
        _llave("Llave %d" % (i + 1), lx, lz, giro_llave, metal, encima, largo)

    # Un llaverito de cuero con la etiqueta amarilla: lo tuyo.
    cuero = c.material("llaverito_cuero", (0.40, 0.24, 0.14), aspereza=0.75)
    etiqueta = c.material("llaverito_etiqueta", (0.95, 0.83, 0.25), aspereza=0.6)
    tx, tz = _corrido(ax, az, 0, 0.03, 20)
    tira = c.caja("Llaverito", (tx, encima + 0.0015, tz), (0.018, 0.003, 0.04), cuero, bisel=0.001)
    c.girar_y(tira, 20)
    marca = c.caja("Etiqueta del llavero", (tx, encima + 0.0032, tz), (0.012, 0.0006, 0.016), etiqueta)
    c.girar_y(marca, 20)

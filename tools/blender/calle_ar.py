"""Lo que hace distinta la calle de cada lugar de Buenos Aires (D7a-6b, NeighborhoodBuilder.cs).

- El kiosco de barrio (barrio.kiosco): La Matanza y Caballito.
- La entrada del subte (barrio.subte_a en Caballito, línea A celeste; barrio.subte_d en Palermo,
  línea D verde): según la guía de Emova, cada entrada muestra el color y la letra de su línea.
- La estación del tren Roca (barrio.estacion_roca): Florencio Varela, en el ramal a Bosques por
  Temperley, que es eléctrico (catenaria arriba de las vías).

Van en la vereda del frente, al sur de la calle: miran hacia +z, como el colegio y el almacén.
La cámara del barrio los ve desde atrás y desde arriba: la espalda lleva detalle (en la estación,
las vías quedan atrás, como de verdad: la estación está entre la calle y las vías). Medidas reales
en metros. Los letreros no llevan marcas reales. Sin amarillo: ese color es solo del jugador.
"""

import bpy
from mathutils import Vector

import barrio as br
import calle
import comun as c
import papeles as p
import viviendas_ar as ar


def _m(nombre, color, aspereza=0.8):
    return br.mat(nombre, color, aspereza)


# ------------------------------------------------------------------ kiosco

_GOLOSINAS = [(0.78, 0.20, 0.18), (0.20, 0.40, 0.66), (0.92, 0.92, 0.88), (0.30, 0.56, 0.32), (0.86, 0.46, 0.20), (0.50, 0.26, 0.52)]


def kiosco():
    """Kiosco de barrio en la planta baja de una casa de 4 m de frente: la ventanita con reja por
    donde se atiende, las golosinas a la vista, la heladera de bebidas en la puerta, el toldo y la
    losa con el tanque de agua. Atrás, el patio de la casa del kiosquero."""
    muro = _m("muro_kiosco", (0.86, 0.82, 0.74), 0.85)
    c.caja("Kiosco", (0, 1.4, -0.5), (4.0, 2.8, 5.0), muro, bisel=0.02)
    c.caja("Zocalo del kiosco", (0, 0.2, -0.5), (4.02, 0.4, 5.02), _m("zocalo_kiosco", (0.36, 0.38, 0.40), 0.8))
    c.caja("Losa", (0, 2.86, -0.5), (4.1, 0.14, 5.1), _m("losa", (0.62, 0.61, 0.58), 0.9))
    c.caja("Carga", (0, 3.05, -0.5), (4.1, 0.3, 5.1), muro)
    # Letrero de chapa sobre la vereda, con franjas en vez de letras.
    cartel = p.hoja(64, 384, (0.16, 0.30, 0.58), grano=0)
    p.renglones(cartel, 0.3, 0.7, 0.1, 0.9, (0.97, 0.96, 0.93), 11, paso=0.4, grueso=0.7)
    o = c.caja("Letrero del kiosco", (0, 2.5, 2.02), (3.6, 0.45, 0.06), c.material("letrero_kiosco", (1, 1, 1), 0.5, textura=p.imagen("letrero_kiosco", cartel)))
    c.uv_plano_frente(o)
    # Toldo a rayas sobre la ventanita.
    for k in range(8):
        col = (0.80, 0.24, 0.20) if k % 2 == 0 else (0.94, 0.93, 0.88)
        t = c.caja("Toldo", (-1.6 + 0.4 * k + 0.2 - 0.6, 2.1, 2.35), (0.4, 0.04, 0.8), _m("toldo_%d" % (k % 2), col, 0.8))
        c.girar_x(t, 18)
    # La ventanita: vidrio, reja y el mostrador con frascos y golosinas a la vista.
    c.caja("Interior del kiosco", (-0.6, 1.35, 2.0), (2.2, 1.2, 0.02), _m("interior_kiosco", (0.20, 0.18, 0.16), 0.9))
    for fila, y in enumerate((0.95, 1.3, 1.65)):
        c.caja("Estante", (-0.6, y - 0.1, 2.02), (2.1, 0.03, 0.05), _m("estante_kiosco", (0.60, 0.56, 0.48), 0.7))
        for k in range(12):
            col = _GOLOSINAS[(k + fila * 3) % len(_GOLOSINAS)]
            c.caja("Golosina", (-1.58 + k * 0.18, y, 2.03), (0.13, 0.15, 0.02), _m("golosina_%d" % ((k + fila * 3) % 6), col, 0.5))
    fierro = _m("fierro_negro", (0.13, 0.13, 0.14), 0.5)
    for k in range(15):
        c.cilindro("Reja del kiosco", (-1.7 + k * 0.157, 1.35, 2.1), 0.008, 1.25, fierro, lados=6)
    c.caja("Reja del kiosco", (-0.6, 1.97, 2.1), (2.26, 0.03, 0.02), fierro)
    c.caja("Mostrador", (-0.6, 0.72, 2.12), (2.3, 0.06, 0.3), _m("mostrador", (0.74, 0.72, 0.68), 0.6))
    for k in range(5):
        c.cilindro("Frasco", (-1.4 + k * 0.4, 0.86, 2.15), 0.07, 0.2, _m("frasco", (0.70, 0.78, 0.80), 0.1), lados=10)
    # La puerta de la casa y, al lado, la heladera de bebidas mirando a la calle.
    calle._puerta(0.95, 2.0, ancho=0.75, frente=1, color=(0.30, 0.30, 0.33))
    c.caja("Heladera", (1.66, 0.95, 2.32), (0.56, 1.9, 0.6), _m("heladera", (0.80, 0.16, 0.16), 0.5), bisel=0.02)
    c.caja("Vidrio de la heladera", (1.66, 1.05, 2.63), (0.44, 1.5, 0.02), _m("vidrio_heladera", (0.55, 0.68, 0.74), 0.1))
    for fila in range(4):
        for k in range(4):
            c.cilindro("Botella", (1.51 + k * 0.1, 0.48 + fila * 0.36, 2.57), 0.03, 0.24, _m("bebida_%d" % (k % 3), [(0.25, 0.12, 0.08), (0.20, 0.50, 0.30), (0.85, 0.45, 0.15)][k % 3], 0.2), lados=8)
    # Arriba: el tanque de agua y una antena. Atrás: el patio con la soga de la ropa.
    ar._tanque(1.0, 3.2, -2.0)
    c.cilindro("Antena", (-1.4, 3.9, -2.2), 0.015, 1.5, fierro, lados=6)
    calle._ventana(-0.9, 1.4, -3.0, 1.0, 0.9, frente=-1, rejas=True)
    calle._puerta(1.0, -3.0, color=(0.40, 0.42, 0.45))
    c.caja("Medidor de luz", (1.7, 1.6, -3.08), (0.3, 0.4, 0.14), _m("medidor", (0.75, 0.76, 0.74), 0.5), bisel=0.01)
    o = c.caja("Vereda del kiosco", (0, 0.02, 2.5), (4.0, 0.04, 1.0), calle._con_textura("vereda_baldosa", lambda: calle.textura_cemento("vereda_baldosa", color=(0.66, 0.65, 0.63), juntas=40), 0.95))
    c.uv_plano_arriba(o)


# ------------------------------------------------------------------ subte

def _subte(linea, color):
    """La boca de una estación de subte en la vereda: la escalera que baja entre barandas de fierro
    pintado, sin techo, y el poste con el cartel del color de la línea. Ocupa 3 m de ancho y 6 de
    fondo; se entra desde la calle (+z)."""
    baldosa = calle._con_textura("vereda_baldosa", lambda: calle.textura_cemento("vereda_baldosa", color=(0.66, 0.65, 0.63), juntas=40), 0.95)
    o = c.caja("Vereda del subte", (0, 0.02, 0), (3.6, 0.04, 6.0), baldosa)
    c.uv_plano_arriba(o)
    granito = _m("granito_subte", (0.52, 0.50, 0.48), 0.6)
    # El murete que rodea la boca y la escalera que baja hacia el fondo.
    for x in (-1.15, 1.15):
        c.caja("Murete del subte", (x, 0.25, -0.2), (0.25, 0.5, 4.6), granito, bisel=0.01)
    c.caja("Murete del subte", (0, 0.25, -2.4), (2.55, 0.5, 0.25), granito, bisel=0.01)
    # La escalera que baja: el suelo del juego tapa todo lo que está bajo la vereda, así que los
    # peldaños van pintados, cada uno más oscuro, hasta la oscuridad del fondo.
    pix = p.hoja(256, 64, (0.1, 0.1, 0.1), grano=0)
    for k in range(10):
        tono = 0.50 * (1 - k / 10) + 0.06
        p.rect(pix, k / 10, k / 10 + 0.085, 0.0, 1.0, (tono, tono, tono + 0.01))
        p.rect(pix, k / 10 + 0.085, (k + 1) / 10, 0.0, 1.0, (tono * 0.6, tono * 0.6, tono * 0.6))
    o = c.caja("Escalera del subte", (0, 0.05, -0.2), (2.05, 0.02, 4.4), c.material("escalera_subte", (1, 1, 1), 0.9, textura=p.imagen("escalera_subte", pix)))
    c.uv_plano_arriba(o)
    # Barandas de fierro sobre el murete, con su pasamanos.
    fierro = _m("baranda_subte", (0.16, 0.18, 0.17), 0.45)
    for x in (-1.15, 1.15):
        for k in range(12):
            c.cilindro("Barrote", (x, 0.9, 1.9 - k * 0.39), 0.012, 0.8, fierro, lados=6)
        c.cilindro("Pasamanos", (x, 1.3, -0.2), 0.03, 4.6, fierro, eje="z", lados=8)
    for k in range(6):
        c.cilindro("Barrote", (-0.95 + k * 0.38, 0.9, -2.4), 0.012, 0.8, fierro, lados=6)
    c.cilindro("Pasamanos", (0, 1.3, -2.4), 0.03, 2.3, fierro, eje="x", lados=8)
    # El poste con el cartel: el círculo del color de la línea en una caja blanca iluminada.
    c.cilindro("Poste del subte", (1.45, 1.4, 2.3), 0.05, 2.8, _m("poste_subte", (0.22, 0.23, 0.25), 0.5), lados=10)
    c.caja("Cartel del subte", (1.45, 3.05, 2.3), (0.95, 0.6, 0.18), _m("cartel_subte", (0.94, 0.94, 0.92), 0.4), bisel=0.02)
    for z in (2.40, 2.20):
        c.cilindro("Linea " + linea, (1.18, 3.05, z), 0.2, 0.01, _m("linea_" + linea, color, 0.4), eje="z", lados=24)
    c.caja("Franja del cartel", (1.6, 3.05, 2.395), (0.5, 0.08, 0.01), _m("franja_cartel_subte", (0.24, 0.26, 0.30), 0.5))
    c.caja("Franja del cartel", (1.6, 3.05, 2.205), (0.5, 0.08, 0.01), _m("franja_cartel_subte", (0.24, 0.26, 0.30), 0.5))
    # Un cesto de basura de la Ciudad junto a la boca.
    c.cilindro("Cesto", (-1.5, 0.45, 2.3), 0.2, 0.9, _m("cesto", (0.30, 0.34, 0.32), 0.5), lados=12)


def subte_a():
    """Línea A, celeste (Caballito: estaciones Acoyte y Primera Junta)."""
    _subte("a", (0.30, 0.68, 0.86))


def subte_d():
    """Línea D, verde (Palermo: estaciones Plaza Italia, Palermo, Scalabrini Ortiz)."""
    _subte("d", (0.10, 0.52, 0.38))


# ------------------------------------------------------------------ estación del Roca

def estacion_roca():
    """Estación del tren Roca en el conurbano sur: la boletería de ladrillo con techo de chapa junto
    a la vereda, la rampa y el andén elevado (los del Roca se elevaron para los trenes eléctricos)
    con su refugio, el alambrado, las dos vías sobre balasto y la catenaria. Ocupa 14 m de frente y
    11 de fondo; la boletería da a la vereda de la calle (+z) y las vías quedan atrás."""
    ladrillo = ar._ladrillo("ladrillo_estacion", (0.58, 0.32, 0.24))
    cemento = calle._con_textura("cemento_anden", lambda: calle.textura_cemento("cemento_anden", color=(0.68, 0.67, 0.64), juntas=32), 0.9)
    # La boletería: casilla de ladrillo con dos ventanillas, el techo de chapa y el reloj.
    ar._caja_ladrillo("Boleteria", (-3.5, 1.5, 2.2), (5.0, 3.0, 2.8), ladrillo)
    o = c.caja("Techo de la boleteria", (-3.5, 3.1, 2.3), (5.6, 0.1, 3.6), c.material("zinc", (1, 1, 1), 0.45, textura=calle.textura_zinc()))
    c.uv_plano_arriba(o)
    for x in (-4.6, -2.4):
        calle._ventana(x, 1.4, 3.6, 1.0, 0.8, frente=1, rejas=True)
    c.cilindro("Reloj", (-3.5, 2.6, 3.62), 0.22, 0.04, _m("reloj", (0.94, 0.94, 0.90), 0.4), eje="z", lados=20)
    c.caja("Cartel de la estacion", (-3.5, 3.35, 4.0), (3.0, 0.4, 0.06), _m("cartel_estacion", (0.16, 0.30, 0.55), 0.5))
    # La rampa y la escalera que suben al andén.
    rampa = c.caja("Rampa", (2.8, 0.55, 1.8), (1.6, 0.1, 3.6), cemento)
    c.girar_x(rampa, -17)
    fierro = _m("baranda_anden", (0.30, 0.42, 0.36), 0.5)
    for x in (2.0, 3.6):
        c.cilindro("Baranda de la rampa", (x, 1.4, 1.8), 0.03, 3.7, fierro, eje="z", lados=8)
        for k in range(5):
            c.cilindro("Poste de la baranda", (x, 0.5 + (4 - k) * 0.25, 0.2 + k * 0.8), 0.025, 1.0 + (4 - k) * 0.25, fierro, lados=6)
    # El andén elevado de 1,1 m con su borde de seguridad (de verdad es amarillo; aquí va gris
    # claro, porque el amarillo es solo del jugador) y el refugio de chapa sobre columnas.
    o = c.caja("Anden", (0, 0.55, -1.6), (14.0, 1.1, 3.6), cemento)
    c.uv_cubo(o, 1.0)
    c.caja("Borde del anden", (0, 1.11, -3.25), (14.0, 0.02, 0.3), _m("borde_anden", (0.90, 0.90, 0.86), 0.6))
    acero = _m("columna_refugio", (0.32, 0.44, 0.38), 0.5)
    for x in (-5.0, -1.5, 2.0, 5.5):
        c.cilindro("Columna del refugio", (x, 2.4, -1.2), 0.07, 2.6, acero, lados=10)
    o = c.caja("Refugio", (0.25, 3.75, -1.4), (12.0, 0.08, 3.2), c.material("zinc", (1, 1, 1), 0.45, textura=calle.textura_zinc()))
    c.girar_x(o, 4)
    for x in (-3.5, 3.5):
        c.caja("Banco del anden", (x, 1.55, -0.6), (1.8, 0.08, 0.4), _m("banco_anden", (0.40, 0.30, 0.22), 0.7))
        for dx in (-0.7, 0.7):
            c.caja("Pata del banco", (x + dx, 1.32, -0.6), (0.06, 0.42, 0.36), acero)
    # El alambrado entre la estación y la vereda, a los costados de la boletería.
    for x0, x1 in ((-7.0, -6.2), (4.0, 7.0)):
        ancho = x1 - x0
        c.caja("Alambrado", ((x0 + x1) / 2, 1.0, 3.6), (ancho, 2.0, 0.02), _m("alambrado", (0.55, 0.57, 0.58), 0.5))
        for k in range(int(ancho / 1.5) + 2):
            c.cilindro("Poste del alambrado", (min(x1, x0 + k * 1.5), 1.05, 3.6), 0.03, 2.1, fierro, lados=6)
    # Las dos vías sobre balasto, atrás del andén.
    balasto = _m("balasto", (0.46, 0.44, 0.42), 0.95)
    c.caja("Balasto", (0, 0.12, -5.6), (14.0, 0.24, 4.4), balasto)
    durmiente = _m("durmiente", (0.50, 0.48, 0.45), 0.9)
    riel = _m("riel", (0.42, 0.40, 0.38), 0.3)
    for z in (-4.6, -6.8):
        for k in range(24):
            c.caja("Durmiente", (-6.75 + k * 0.6, 0.27, z), (0.22, 0.08, 2.5), durmiente)
        for dz in (-0.72, 0.72):
            c.caja("Riel", (0, 0.36, z + dz), (14.0, 0.12, 0.07), riel)
    # La catenaria: postes entre las vías con sus ménsulas y el hilo de contacto.
    poste = _m("poste_catenaria", (0.50, 0.52, 0.52), 0.5)
    for x in (-5.5, 5.5):
        c.caja("Poste de la catenaria", (x, 3.4, -5.7), (0.3, 6.8, 0.3), poste)
        c.caja("Mensula", (x, 6.0, -5.7), (0.08, 0.08, 3.2), poste)
    for z in (-4.6, -6.8):
        c.cilindro("Hilo de contacto", (0, 5.6, z), 0.015, 14.0, riel, eje="x", lados=6)
        c.cilindro("Hilo sustentador", (0, 6.0, z), 0.012, 14.0, riel, eje="x", lados=6)
    # Todo 0,8 m hacia atrás: lo de adelante no pasa de +3 m, como las demás piezas del frente.
    for obj in bpy.context.scene.objects:
        obj.location = Vector(obj.location) + Vector(c.unity(0, 0, -0.8))

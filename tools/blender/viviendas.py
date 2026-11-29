"""Las 9 viviendas de los avisos de Chile (D7a-4) y la maqueta de Santiago para el mapa de Dónde vives.

Cada vivienda es la foto de su aviso (HousingPhotos.cs): se ve desde la calle, de frente y un poco
desde la izquierda. Medidas reales en metros, en coordenadas de Unity desde el ancla (el centro del
frente de la vivienda en el suelo), mirando hacia -z (la calle).

- Clase baja (Puente Alto, La Pintana): pieza en una casa con ampliación, block de vivienda social de
  4 pisos con escalera afuera, casa pareada de villa de un piso.
- Clase media (Maipú): torre de 15 pisos con balcones, casa pareada de 2 pisos, casa de un piso con
  patio grande.
- Clase alta (Las Condes): torre de 20 pisos con conserjería, casa en condominio con portón y
  barrera, casa de dos pisos con jardín y piscina.

Los colores son los de las fachadas reales de cada tipo: tonos cálidos y gastados en las villas,
crema y gris en los edificios, blanco y madera en las casas nuevas. Sin amarillo (es del jugador).
"""

import math

import numpy as np

import barrio as br
import comun as c
import calle


def _m(nombre, color, aspereza=0.8):
    """Un material por nombre: lo que se repite (ventanas, muros) comparte el mismo y pesa menos en el celular."""
    return br.mat(nombre, color, aspereza)


# ------------------------------------------------------------------ piezas comunes

def _vereda(ancho, z=-1.0, fondo=2.0):
    """La vereda de cemento frente a la vivienda y la solera."""
    cem = calle._con_textura("vereda", lambda: calle.textura_cemento("vereda", juntas=48), 0.95)
    o = c.caja("Vereda", (0, 0.02, z - fondo / 2), (ancho, 0.04, fondo), cem)
    c.uv_plano_arriba(o)
    c.caja("Solera", (0, 0.06, z - fondo - 0.08), (ancho, 0.12, 0.16), _m("solera", (0.62, 0.61, 0.58), 0.9))


def _pasto(centro, tamano, nombre="pasto_vivienda"):
    verde = calle._con_textura(nombre, lambda: calle.textura_pasto(nombre), 0.95)
    o = c.caja("Pasto", centro, tamano, verde)
    c.uv_plano_arriba(o)
    return o


def _arbol(x, z, alto=1.0, semilla=1):
    calle.arbol(x, z, semilla=semilla, alto=alto, mostrar_raiz=False)


def _fila_ventanas(y, z, xs, ancho, alto, rejas=False):
    for x in xs:
        calle._ventana(x, y, z, ancho, alto, rejas=rejas)


def _balcon(x, y, z, ancho, fondo=1.1, vidrio=True):
    """Losa de balcón con baranda (de vidrio en edificios nuevos, de fierro en los otros)."""
    losa = _m("losa_balcon", (0.80, 0.79, 0.76), 0.85)
    c.caja("Balcon", (x, y, z - fondo / 2), (ancho, 0.15, fondo), losa)
    if vidrio:
        c.caja("Baranda de vidrio", (x, y + 0.55, z - fondo + 0.02), (ancho, 1.0, 0.02), _m("vidrio_baranda", (0.55, 0.66, 0.70), 0.1))
    else:
        fierro = _m("fierro_baranda", (0.18, 0.18, 0.19), 0.5)
        # Tres barras a lo largo y los dos parantes: se lee como baranda de fierro sin pesar en el celular.
        for dy in (0.35, 0.68, 1.0):
            c.caja("Baranda", (x, y + dy, z - fondo + 0.02), (ancho, 0.04, 0.04), fierro)
        for dx in (-ancho / 2, ancho / 2):
            c.caja("Parante", (x + dx, y + 0.55, z - fondo + 0.02), (0.04, 1.0, 0.04), fierro)


def _losas(ancho, fondo, pisos, alto_piso, color):
    """Las franjas de las losas en la fachada de un edificio, una por piso."""
    franja = _m("franja_losa", color, 0.85)
    for p in range(1, pisos):
        c.caja("Losa", (0, p * alto_piso, -fondo / 2 - 0.03), (ancho + 0.06, 0.2, 0.08), franja)


# ------------------------------------------------------------------ clase baja

def pieza_en_casa():
    """Casa de un piso de Puente Alto con una ampliación de madera al lado: la pieza que se arrienda.

    La casa original (3,6 m de frente, zinc) y la pieza de 3 × 4 m (12 m²) con su propia puerta
    hacia el pasaje lateral, como se arriendan de verdad en las poblaciones.
    """
    ancho, fondo, alto = 3.6, 4.0, 2.5
    muro = _m("muro_casa_pieza", (0.82, 0.70, 0.58), 0.9)
    c.caja("Casa", (0, alto / 2, 0), (ancho, alto, fondo), muro, bisel=0.02)
    c.caja("Zocalo", (0, 0.15, 0), (ancho + 0.02, 0.3, fondo + 0.02), _m("zocalo", (0.50, 0.49, 0.47), 0.9))
    calle._puerta(-0.8, -fondo / 2, color=(0.40, 0.42, 0.45))
    calle._ventana(0.8, 1.4, -fondo / 2, 1.1, 0.8)
    calle._techo_zinc(ancho, fondo, alto)

    # La pieza: tablas de pino pintadas, techo de zinc más bajo y una ventana chica.
    madera = c.material("tablas_pieza", (1, 1, 1), aspereza=0.85, textura=c.textura_madera("tablas_pieza", (0.62, 0.50, 0.38), (0.48, 0.38, 0.28), semilla=17, vertical=True))
    px = ancho / 2 + 1.5
    pieza = c.caja("Pieza", (px, 1.15, 0.3), (3.0, 2.3, 4.0), madera)
    c.uv_cubo(pieza, 0.5)
    t = c.caja("Techo de la pieza", (px, 2.4, 0.3), (3.3, 0.04, 4.4), calle._con_textura("zinc", calle.textura_zinc, 0.45))
    c.uv_plano_arriba(t)
    c.girar_x(t, 4)
    calle._puerta(px + 0.6, -1.7, ancho=0.75, alto=1.95, color=(0.55, 0.46, 0.34))
    calle._ventana(px - 0.7, 1.45, -1.7, 0.7, 0.6, rejas=True)

    calle._patio(ancho + 4.2, -fondo / 2 - 1.55, -fondo / 2)
    calle.reja(-fondo / 2 - 1.6, ancho + 1.2, porton=-0.8)
    # El pasaje lateral hasta la pieza, con su propio portón.
    c.caja("Pasaje", (px, 0.03, -2.6), (1.2, 0.04, 1.8), _m("tierra_pasaje", (0.56, 0.47, 0.38), 0.95))
    _vereda(ancho + 6.0, z=-fondo / 2 - 1.75)


def depto_block():
    """Block de vivienda social de 4 pisos (como los de Bajos de Mena): 2 deptos de 45 m² por piso,
    escalera de hormigón afuera al centro, protecciones en las ventanas del primer piso y ropa tendida.
    """
    pisos, alto_piso = 4, 2.5
    ancho, fondo = 14.0, 8.0
    alto = pisos * alto_piso
    muro = _m("muro_block", (0.80, 0.62, 0.50), 0.92)
    c.caja("Block", (0, alto / 2, 0), (ancho, alto, fondo), muro)
    c.caja("Cornisa", (0, alto + 0.15, 0), (ancho + 0.3, 0.3, fondo + 0.3), _m("cornisa_block", (0.68, 0.66, 0.63), 0.9))
    _losas(ancho, fondo, pisos, alto_piso, (0.70, 0.55, 0.45))

    # La caja de escalera abierta al centro, con sus descansos.
    hormigon = _m("hormigon", (0.66, 0.65, 0.62), 0.95)
    c.caja("Caja de escalera", (0, alto / 2 + 0.3, -fondo / 2 - 1.2), (2.6, alto + 0.6, 2.4), hormigon)
    for p in range(pisos):
        c.caja("Descanso", (0, p * alto_piso + 1.2, -fondo / 2 - 2.45), (2.4, 1.0, 0.1), _m("hueco_escalera", (0.30, 0.29, 0.28), 0.95))

    for p in range(pisos):
        y = p * alto_piso + 1.45
        _fila_ventanas(y, -fondo / 2, (-5.2, -3.0, 3.0, 5.2), 1.2, 1.0, rejas=(p == 0))
        # Un tendedero de ropa en algunas ventanas.
        if p in (1, 2):
            cordel = _m("cordel", (0.85, 0.85, 0.82), 0.8)
            x = -4.1 if p == 1 else 4.1
            c.caja("Tendedero", (x, y - 0.55, -fondo / 2 - 0.35), (1.6, 0.02, 0.6), cordel)
            for k, color in enumerate(((0.30, 0.42, 0.62), (0.70, 0.30, 0.28), (0.90, 0.90, 0.86))):
                c.caja("Ropa", (x - 0.5 + k * 0.5, y - 0.85, -fondo / 2 - 0.55), (0.35, 0.55, 0.02), _m("ropa_%d" % k, color, 0.9))

    # El suelo pelado frente al block, un poste y una reja baja.
    c.caja("Tierra", (0, 0.015, -fondo / 2 - 3.5), (ancho + 4, 0.03, 7.0), _m("tierra_block", (0.58, 0.50, 0.40), 0.95))
    calle.reja(-fondo / 2 - 6.0, ancho, alto=1.4, porton=0.0)
    c.cilindro("Poste", (ancho / 2 + 1.0, 4.0, -fondo / 2 - 6.6), 0.12, 8.0, _m("poste", (0.55, 0.54, 0.52), 0.9), lados=8)
    _vereda(ancho + 6, z=-fondo / 2 - 6.4)


def casa_villa():
    """Casa pareada de villa de un piso (55 m², 2 dormitorios): dos casas iguales con muro medianero,
    cada una con su reja y su radier, como en las villas de los años 90 de Puente Alto.
    """
    ancho, fondo = 5.0, 9.0
    for lado, color, x in ((-1, (0.78, 0.82, 0.74), -ancho / 2), (1, (0.86, 0.72, 0.60), ancho / 2)):
        muro = _m("muro_villa_%d" % (lado + 1), color, 0.88)
        c.caja("Casa", (x, 1.25, 0), (ancho, 2.5, fondo), muro, bisel=0.02)
        c.caja("Zocalo", (x, 0.15, 0), (ancho + 0.02, 0.3, fondo + 0.02), _m("zocalo", (0.50, 0.49, 0.47), 0.9))
        calle._puerta(x - lado * 1.4, -fondo / 2, color=(0.42, 0.30, 0.22))
        calle._ventana(x + lado * 0.6, 1.4, -fondo / 2, 1.4, 1.0)
    calle._techo_dos_aguas(ancho * 2, fondo, 2.5)
    c.caja("Muro medianero", (0, 0.55, -fondo / 2 - 1.5), (0.15, 1.1, 3.0), _m("medianero", (0.62, 0.61, 0.58), 0.9))
    for x in (-ancho / 2, ancho / 2):
        c.caja("Radier", (x, 0.015, -fondo / 2 - 1.5), (ancho, 0.03, 3.0), calle._con_textura("radier", lambda: calle.textura_cemento("radier", juntas=64), 0.95))
    calle.reja(-fondo / 2 - 3.0, ancho * 2 + 0.4, porton=-ancho / 2 - 1.4)
    _vereda(ancho * 2 + 4, z=-fondo / 2 - 3.15)


# ------------------------------------------------------------------ clase media

def _torre(pisos, alto_piso, ancho, fondo, muro_color, vidrio, balcones_vidrio, columnas):
    alto = pisos * alto_piso
    muro = _m("muro_torre_%d" % pisos, muro_color, 0.75)
    c.caja("Torre", (0, alto / 2, 0), (ancho, alto, fondo), muro)
    c.caja("Coronamiento", (0, alto + 0.6, 0.5), (ancho * 0.5, 1.2, fondo * 0.5), muro)
    ventanal = _m("ventanal_%d" % pisos, vidrio, 0.12)
    for p in range(1, pisos):
        y = p * alto_piso
        for x in columnas:
            c.caja("Ventanal", (x, y + 1.25, -fondo / 2 - 0.02), (2.2, 1.9, 0.04), ventanal)
            _balcon(x, y, -fondo / 2, 2.6, fondo=1.2, vidrio=balcones_vidrio)
    return alto


def depto_dos_dormitorios():
    """Torre de 15 pisos de Maipú con deptos de 55 m² (2 dormitorios, 1 baño), balcones con baranda
    de fierro, primer piso con hall vidriado y reja perimetral con acceso.
    """
    ancho, fondo = 16.0, 14.0
    _torre(15, 2.6, ancho, fondo, (0.86, 0.84, 0.78), (0.40, 0.52, 0.58), False, (-5.4, -1.8, 1.8, 5.4))
    c.caja("Hall", (0, 1.4, -fondo / 2 - 0.05), (4.0, 2.4, 0.1), _m("vidrio_hall", (0.35, 0.45, 0.50), 0.1))
    c.caja("Alero del hall", (0, 2.75, -fondo / 2 - 1.0), (5.0, 0.2, 2.0), _m("alero", (0.40, 0.40, 0.42), 0.6))
    _pasto((0, 0.02, -fondo / 2 - 3.0), (ancho + 4, 0.04, 6.0))
    c.caja("Camino", (0, 0.05, -fondo / 2 - 3.0), (2.0, 0.03, 6.0), _m("baldosa", (0.72, 0.70, 0.66), 0.85))
    calle.reja(-fondo / 2 - 6.0, ancho + 4, alto=1.8, porton=0.0, color=(0.26, 0.27, 0.29))
    for x in (-6.5, 6.5):
        _arbol(x, -fondo / 2 - 3.2, alto=2.2, semilla=3 if x < 0 else 5)
    _vereda(ancho + 8, z=-fondo / 2 - 6.15)


def casa_pareada():
    """Casa pareada de dos pisos de Maipú (75 m², 3 dormitorios, 2 baños): tejas, ventanas de
    aluminio sin protecciones arriba, antejardín chico con pasto y reja.
    """
    ancho, fondo, alto = 5.5, 8.0, 5.0
    for lado, color in ((-1, (0.90, 0.86, 0.78)), (1, (0.82, 0.74, 0.66))):
        x = lado * ancho / 2
        muro = _m("muro_pareada_%d" % (lado + 1), color, 0.88)
        c.caja("Casa", (x, alto / 2, 0), (ancho, alto, fondo), muro, bisel=0.02)
        c.caja("Cornisa entre pisos", (x, 2.5, -fondo / 2 - 0.03), (ancho, 0.12, 0.08), _m("cornisa", (0.92, 0.91, 0.88), 0.7))
        calle._puerta(x - lado * 1.6, -fondo / 2, ancho=0.9, color=(0.36, 0.24, 0.16))
        calle._ventana(x + lado * 0.7, 1.35, -fondo / 2, 1.6, 1.1, rejas=True)
        _fila_ventanas(3.8, -fondo / 2, (x - 1.2, x + 1.2), 1.1, 1.0)
    calle._techo_dos_aguas(ancho * 2, fondo, alto)
    for x in (-ancho / 2, ancho / 2):
        _pasto((x, 0.02, -fondo / 2 - 1.5), (ancho - 0.4, 0.04, 3.0), "pasto_pareada")
    c.caja("Muro medianero", (0, 0.6, -fondo / 2 - 1.5), (0.15, 1.2, 3.0), _m("medianero", (0.70, 0.69, 0.66), 0.9))
    calle.reja(-fondo / 2 - 3.0, ancho * 2 + 0.4, porton=-ancho / 2 - 1.6)
    _vereda(ancho * 2 + 4, z=-fondo / 2 - 3.15)


def casa_patio():
    """Casa de un piso aislada de Maipú (100 m², 3 dormitorios) con patio grande adelante, un árbol,
    estacionamiento para un auto y reja de fierro.
    """
    ancho, fondo = 11.0, 9.0
    muro = _m("muro_casa_patio", (0.94, 0.90, 0.82), 0.88)
    c.caja("Casa", (0, 1.3, 0), (ancho, 2.6, fondo), muro, bisel=0.02)
    calle._techo_dos_aguas(ancho, fondo, 2.6)
    calle._puerta(-1.0, -fondo / 2, ancho=0.95, color=(0.32, 0.22, 0.15))
    _fila_ventanas(1.45, -fondo / 2, (-3.6, 1.4, 3.8), 1.6, 1.1, rejas=True)
    c.caja("Corredor", (0, 2.45, -fondo / 2 - 0.9), (ancho - 1.0, 0.1, 1.8), _m("corredor", (0.52, 0.40, 0.30), 0.7))
    for x in (-4.8, 4.8):
        c.caja("Pilar corredor", (x, 1.2, -fondo / 2 - 1.7), (0.14, 2.4, 0.14), _m("pilar_madera", (0.48, 0.36, 0.26), 0.7))
    _pasto((1.5, 0.02, -fondo / 2 - 4.5), (ancho - 3.0, 0.04, 9.0), "pasto_patio")
    c.caja("Estacionamiento", (-ancho / 2 + 1.5, 0.03, -fondo / 2 - 4.5), (3.0, 0.04, 9.0), calle._con_textura("radier", lambda: calle.textura_cemento("radier", juntas=64), 0.95))
    _arbol(4.6, -fondo / 2 - 7.6, alto=1.7, semilla=7)
    calle.reja(-fondo / 2 - 9.0, ancho + 1.0, porton=-ancho / 2 + 1.5)
    _vereda(ancho + 5, z=-fondo / 2 - 9.15)


# ------------------------------------------------------------------ clase alta

def depto_conserje():
    """Torre de 20 pisos de Las Condes (deptos de 100 m², 3 dormitorios): fachada de vidrio con
    franjas blancas, balcones con baranda de vidrio, conserjería en un hall alto con marquesina,
    jardín con pasto y la entrada al estacionamiento subterráneo.
    """
    ancho, fondo = 20.0, 16.0
    _torre(20, 2.7, ancho, fondo, (0.56, 0.58, 0.60), (0.24, 0.34, 0.42), True, (-7.0, -2.4, 2.4, 7.0))
    c.caja("Hall de conserjería", (0, 2.0, -fondo / 2 - 0.05), (8.0, 3.6, 0.1), _m("vidrio_conserjeria", (0.28, 0.36, 0.40), 0.08))
    c.caja("Marquesina", (0, 3.9, -fondo / 2 - 1.6), (8.0, 0.25, 3.2), _m("marquesina_acero", (0.30, 0.31, 0.33), 0.4))
    c.caja("Mesón del conserje", (2.2, 0.55, -fondo / 2 + 0.6), (2.2, 1.1, 0.7), _m("meson", (0.40, 0.30, 0.22), 0.5))
    _pasto((5.0, 0.02, -fondo / 2 - 4.0), (ancho - 8.0, 0.04, 8.0), "pasto_torre")
    c.caja("Rampa", (-ancho / 2 + 2.5, -0.2, -fondo / 2 - 4.0), (4.0, 0.4, 8.0), _m("rampa", (0.36, 0.36, 0.37), 0.9))
    c.caja("Portón estacionamiento", (-ancho / 2 + 2.5, 1.1, -fondo / 2 - 0.05), (4.0, 2.2, 0.1), _m("porton_garage", (0.22, 0.22, 0.24), 0.5))
    for x in (2.0, 9.0):
        _arbol(x, -fondo / 2 - 5.0, alto=2.4, semilla=11 if x < 5 else 13)
    calle.reja(-fondo / 2 - 8.0, ancho + 2, alto=1.6, porton=0.0, color=(0.15, 0.15, 0.16))
    _vereda(ancho + 8, z=-fondo / 2 - 8.15)


def casa_condominio():
    """Casa de dos pisos en condominio de Las Condes (180 m², 4 dormitorios): volúmenes blancos de
    techo plano con madera, ventanales, garaje para dos autos y la barrera con caseta del condominio.
    """
    blanco = _m("muro_blanco", (0.95, 0.94, 0.91), 0.8)
    madera = c.material("revestimiento_madera", (1, 1, 1), aspereza=0.7, textura=c.textura_madera("revestimiento_madera", (0.62, 0.44, 0.30), (0.46, 0.32, 0.22), semilla=23))
    c.caja("Primer piso", (0, 1.5, 0), (12.0, 3.0, 10.0), blanco, bisel=0.02)
    segundo = c.caja("Segundo piso", (1.5, 4.4, 0.5), (9.0, 2.8, 9.0), madera)
    c.uv_cubo(segundo, 0.4)
    c.caja("Losa", (1.5, 5.9, 0.5), (9.6, 0.25, 9.6), blanco)
    c.caja("Ventanal", (1.0, 1.45, -5.03), (4.5, 2.3, 0.04), _m("ventanal_casa", (0.30, 0.40, 0.46), 0.1))
    c.caja("Ventanal arriba", (2.0, 4.4, -4.03), (5.0, 1.6, 0.04), _m("ventanal_casa", (0.30, 0.40, 0.46), 0.1))
    c.caja("Garaje", (-4.3, 1.2, -5.03), (3.2, 2.4, 0.06), _m("porton_garage", (0.28, 0.28, 0.30), 0.5))
    calle._puerta(-1.9, -5.0, ancho=1.0, alto=2.3, color=(0.30, 0.20, 0.13))
    _pasto((2.5, 0.02, -8.0), (7.0, 0.04, 6.0), "pasto_condominio")
    c.caja("Entrada de autos", (-4.3, 0.03, -8.0), (3.6, 0.04, 6.0), _m("adoquin", (0.52, 0.50, 0.47), 0.9))
    # La calle interior del condominio con su barrera y la caseta del guardia.
    c.caja("Calle interior", (0, 0.01, -13.0), (24.0, 0.02, 4.0), _m("asfalto", (0.30, 0.30, 0.31), 0.95))
    c.caja("Caseta", (8.5, 1.3, -16.5), (2.2, 2.6, 2.2), blanco, bisel=0.02)
    c.caja("Vidrio caseta", (8.5, 1.6, -17.63), (1.6, 1.0, 0.04), _m("vidrio_caseta", (0.35, 0.45, 0.50), 0.1))
    c.caja("Barrera", (5.4, 1.0, -16.5), (4.4, 0.1, 0.1), _m("barrera", (0.85, 0.20, 0.18), 0.5))
    c.caja("Franjas barrera", (5.4, 1.0, -16.56), (0.4, 0.11, 0.02), blanco)
    for x in (-8.0, 7.0):
        _arbol(x, -7.5, alto=2.4, semilla=17 if x < 0 else 19)


def casa_piscina():
    """Casa grande de dos pisos de Las Condes (300 m², 5 dormitorios, 4 baños): techo de tejas,
    terraza, jardín amplio con árboles, piscina de 8 × 4 m y muro alto con portón.
    """
    ancho, fondo, alto = 16.0, 11.0, 5.4
    muro = _m("muro_casa_grande", (0.94, 0.92, 0.86), 0.85)
    c.caja("Casa", (0, alto / 2, 0), (ancho, alto, fondo), muro, bisel=0.03)
    calle._techo_dos_aguas(ancho, fondo, alto)
    c.caja("Cornisa entre pisos", (0, 2.75, -fondo / 2 - 0.04), (ancho + 0.06, 0.14, 0.1), _m("cornisa", (0.92, 0.91, 0.88), 0.7))
    calle._puerta(0.0, -fondo / 2, ancho=1.4, alto=2.4, color=(0.28, 0.18, 0.12))
    _fila_ventanas(1.4, -fondo / 2, (-5.5, -2.8, 2.8, 5.5), 1.8, 1.6)
    _fila_ventanas(4.1, -fondo / 2, (-5.5, -2.0, 2.0, 5.5), 1.5, 1.3)
    c.caja("Terraza", (0, 0.1, -fondo / 2 - 2.0), (ancho - 2, 0.2, 4.0), _m("piso_terraza", (0.80, 0.74, 0.66), 0.8))
    _pasto((0, 0.02, -fondo / 2 - 9.0), (ancho + 8, 0.04, 14.0), "pasto_jardin")
    # La piscina: borde de piedra y agua.
    c.caja("Borde piscina", (4.0, 0.08, -fondo / 2 - 8.5), (9.0, 0.16, 5.0), _m("piedra_piscina", (0.84, 0.82, 0.78), 0.8))
    c.caja("Agua", (4.0, 0.12, -fondo / 2 - 8.5), (8.0, 0.1, 4.0), _m("agua_piscina", (0.32, 0.62, 0.72), 0.05))
    for x, z, s in ((-10.5, -2.0, 23), (10.5, -3.0, 29), (-9.5, -13.0, 31)):
        _arbol(x, -fondo / 2 + z, alto=2.4, semilla=s)
    c.caja("Muro de la calle", (0, 1.1, -fondo / 2 - 16.0), (ancho + 8, 2.2, 0.25), muro)
    c.caja("Portón", (-6.0, 1.0, -fondo / 2 - 16.15), (3.5, 2.0, 0.08), _m("porton_madera", (0.40, 0.28, 0.18), 0.6))
    _vereda(ancho + 12, z=-fondo / 2 - 16.15)


# ------------------------------------------------------------------ Santiago

def _cordillera(x0, x1, z0, z1, alto, semilla=61):
    """La cordillera como un relieve de verdad: una malla con cumbres y quebradas, y nieve arriba."""
    nx, nz = 72, 20
    rng = np.random.default_rng(semilla)
    cumbres = [(rng.uniform(0.05, 0.95), rng.uniform(0.45, 0.8), rng.uniform(0.6, 1.0), rng.uniform(0.05, 0.11)) for _ in range(16)]
    ruido = c._ruido(nz + 1, nx + 1, 3, semilla + 1)
    alturas = np.zeros((nz + 1, nx + 1))
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, v = i / nx, j / nz
            h = 0.0
            for cu, cv, ch, cr in cumbres:
                d = math.hypot((u - cu) / cr, (v - cv) / (cr * 3.2))
                h = max(h, ch * max(0.0, 1.0 - d * 0.55))
            # Sube desde el valle y baja hacia el borde de atrás.
            borde = min(1.0, v * 3.0) * min(1.0, (1.0 - v) * 5.0 + 0.25)
            alturas[j, i] = (h * 0.85 + ruido[j, i] * 0.15) * borde * alto
    vertices, caras_roca, caras_nieve = [], [], []
    for j in range(nz + 1):
        for i in range(nx + 1):
            vertices.append((x0 + (x1 - x0) * i / nx, float(alturas[j, i]), z0 + (z1 - z0) * j / nz))
    for j in range(nz):
        for i in range(nx):
            a, b = j * (nx + 1) + i, j * (nx + 1) + i + 1
            d, e = (j + 1) * (nx + 1) + i, (j + 1) * (nx + 1) + i + 1
            media = (alturas[j, i] + alturas[j, i + 1] + alturas[j + 1, i] + alturas[j + 1, i + 1]) / 4
            (caras_nieve if media > alto * 0.62 else caras_roca).append((a, b, e, d))
    br.malla("Cordillera", vertices, caras_roca, _m("cordillera", (0.47, 0.44, 0.42), 0.95), suave=True)
    br.malla("Nieve", vertices, caras_nieve, _m("nieve", (0.93, 0.94, 0.96), 0.6), suave=True)


def ciudad_santiago():
    """Maqueta de Santiago para el mapa de Dónde vives, vista desde el poniente: la cordillera de
    los Andes nevada al fondo, las torres de vidrio del oriente (Las Condes) a sus pies, los
    edificios de Maipú a la izquierda y las villas y blocks del sur (Puente Alto y La Pintana)
    adelante, con el Mapocho y las avenidas. Escala de maqueta: 1 unidad = 100 m.
    """
    rng = np.random.default_rng(73)
    c.caja("Valle", (0, -0.05, 0), (64, 0.1, 44), _m("valle", (0.60, 0.60, 0.55), 0.95))
    _cordillera(-32, 32, 10, 22, 11.0)

    # Las manzanas: una grilla de cuadras con calles entre medio.
    techos = [_m("techo_villa_%d" % k, col, 0.85) for k, col in enumerate(((0.62, 0.32, 0.24), (0.56, 0.36, 0.28), (0.58, 0.56, 0.54), (0.66, 0.60, 0.50)))]
    crema = [_m("edificio_%d" % k, col, 0.85) for k, col in enumerate(((0.86, 0.82, 0.74), (0.80, 0.78, 0.72), (0.74, 0.70, 0.64)))]
    vidrio = [_m("torre_%d" % k, col, 0.2) for k, col in enumerate(((0.40, 0.50, 0.56), (0.48, 0.56, 0.60), (0.34, 0.42, 0.48)))]
    block = _m("blocks", (0.78, 0.62, 0.50), 0.9)
    verde = _m("plazas", (0.34, 0.48, 0.30), 0.9)
    for ix in range(-14, 15):
        for iz in range(-10, 5):
            x, z = ix * 2.1, iz * 2.0
            oriente = x > 10 and z > -6          # Las Condes
            poniente = x < -8 and z > -8         # Maipú
            if rng.random() < 0.06:
                c.caja("Plaza", (x, 0.03, z), (1.7, 0.06, 1.6), verde)
                continue
            if oriente:
                for k in range(2):
                    if rng.random() < 0.75:
                        alto = rng.uniform(2.0, 7.5) if z > -2 else rng.uniform(1.2, 3.5)
                        c.caja("Torre", (x - 0.45 + k * 0.9, alto / 2, z + rng.uniform(-0.3, 0.3)), (0.6, alto, 0.6), vidrio[int(rng.integers(3))])
            elif poniente:
                for k in range(2):
                    alto = rng.uniform(0.5, 2.2) if rng.random() < 0.4 else 0.3
                    c.caja("Edificio", (x - 0.42 + k * 0.85, alto / 2, z), (0.7, alto, 1.5 if alto < 0.4 else 0.8), crema[int(rng.integers(3))])
            elif z < -9 and rng.random() < 0.5:
                c.caja("Block", (x, 0.45, z), (1.6, 0.9, 0.5), block)
            else:
                # Villas: hileras de casas bajas con techos de distintos tonos.
                for k in range(3):
                    c.caja("Casas", (x, 0.14, z - 0.55 + k * 0.55), (1.7, 0.28, 0.4), techos[int(rng.integers(4))])

    # El Mapocho baja de la cordillera hacia el poniente, y dos avenidas.
    rio = _m("rio", (0.50, 0.44, 0.36), 0.6)
    for k in range(16):
        r = c.caja("Mapocho", (28 - k * 3.8, 0.02, 7.0 - k * 0.5), (4.2, 0.04, 0.5), rio)
        c.girar_y(r, -7.5)
    asfalto = _m("avenida", (0.34, 0.34, 0.35), 0.95)
    c.caja("Alameda", (0, 0.015, 1.0), (62, 0.03, 0.35), asfalto)
    c.caja("Vicuña Mackenna", (4.2, 0.015, -6), (0.35, 0.03, 30), asfalto)
    hojas = _m("arboles_ciudad", (0.28, 0.42, 0.27), 0.9)
    for k in range(40):
        c.esfera("Arbol", (-29 + k * 1.5, 0.3, 1.5), 0.3, hojas, lados=6)

"""Las 9 viviendas de Buenos Aires por dentro (D7a-6d): lo que se ve en "Tu casa" cuando alquilás una.

Mismas reglas que interiores.py (las de Chile): maquetas cortadas con las medidas del aviso
(m² de country.json), el living a la izquierda con la puerta de entrada y los dormitorios a la
derecha, los tabiques cortados a 1,1 m y todas las anclas para los muebles de tu vida.

Lo que las hace porteñas o del conurbano, de verdad y no de adorno:
- Los pisos: mosaico granítico en el monoblock, cerámica en la casa de barrio, parquet de roble en
  los departamentos de los 70, pinotea en los PH (las tablas de pino de tea de las casas viejas),
  porcelanato en los edificios nuevos.
- Los techos altos de los PH y de la casona (3 a 3,2 m) y las puertas con banderola.
- La estufa de tiro balanceado en el muro, el portero eléctrico junto a la puerta, la pava y el
  mate en la mesada, la parrilla de ladrillo en el patio y el ventilador de pie.
Sin amarillo (es del jugador).
"""

import barrio as br
import comun as c
import interiores as i
from interiores import GROSOR, piso, muro, tabique, ventana, puerta, guardapolvo, enchufe, interruptor
from interiores import refrigerador, mueble_lavaplatos, alacena, bano, escalera, comedor, cortina, pasto, baranda, ventanal
import viviendas_ar as ar


def _m(nombre, color, aspereza=0.8):
    return br.mat(nombre, color, aspereza)


# ---------------------------------------------------------------- pisos de Buenos Aires

def _granitico():
    """Mosaico granítico de 30 × 30: gris con piedritas, el piso de los monoblocks y las cocinas viejas."""
    return i._ceramica("mosaico_granitico", (0.58, 0.58, 0.57), (0.40, 0.40, 0.40), baldosas=4, semilla=41)


def _pinotea():
    """Pinotea: tablas angostas de pino de tea, rojizas y pulidas, de las casas de principios del siglo XX."""
    return i._tablas("pinotea", (0.66, 0.42, 0.26), (0.50, 0.30, 0.18), tablas=10, semilla=43)


def _parquet():
    """Parquet de roble en tablitas, el piso de los departamentos porteños de los 60 y 70."""
    return i._tablas("parquet_roble_ar", (0.70, 0.54, 0.36), (0.56, 0.42, 0.27), tablas=12, semilla=45)


# ---------------------------------------------------------------- lo de todos los días

def mate(x, y, z):
    """El mate con la bombilla y el termo al lado, sobre la mesa o la mesada."""
    c.cilindro("Mate", (x, y + 0.05, z), 0.035, 0.1, _m("mate_calabaza", (0.36, 0.26, 0.16), 0.6), lados=12)
    c.cilindro("Yerba", (x, y + 0.101, z), 0.03, 0.004, _m("yerba", (0.42, 0.48, 0.24), 0.95), lados=12)
    bombilla = c.cilindro("Bombilla", (x + 0.012, y + 0.14, z), 0.004, 0.16, _m("bombilla", (0.78, 0.76, 0.70), 0.25), lados=6)
    c.girar_z(bombilla, -12)
    c.cilindro("Termo", (x + 0.12, y + 0.16, z), 0.045, 0.32, _m("termo", (0.70, 0.71, 0.72), 0.3), lados=14)
    c.cilindro("Tapa del termo", (x + 0.12, y + 0.34, z), 0.038, 0.05, _m("tapa_termo", (0.18, 0.18, 0.19), 0.5), lados=12)


def pava(x, y, z):
    """La pava eléctrica (o de chapa, en la hornalla), para el mate."""
    c.cilindro("Pava", (x, y + 0.1, z), 0.08, 0.2, _m("pava", (0.82, 0.82, 0.83), 0.3), lados=14)
    c.caja("Manija de la pava", (x, y + 0.23, z), (0.12, 0.02, 0.02), _m("manija_pava", (0.15, 0.15, 0.16), 0.5))


def tiro_balanceado(eje, fijo, u, adentro):
    """Estufa de tiro balanceado a gas, colgada del muro que da afuera: la calefacción de casi
    todas las casas y departamentos de Buenos Aires."""
    blanco = _m("estufa_tb", (0.90, 0.89, 0.86), 0.5)
    rejilla = _m("rejilla_tb", (0.30, 0.30, 0.31), 0.6)
    if eje == "x":
        c.caja("Estufa", (u, 0.42, fijo + adentro * 0.13), (0.62, 0.62, 0.2), blanco, bisel=0.02)
        for k in range(5):
            c.caja("Rejilla de la estufa", (u, 0.3 + k * 0.06, fijo + adentro * 0.235), (0.5, 0.015, 0.01), rejilla)
    else:
        c.caja("Estufa", (fijo + adentro * 0.13, 0.42, u), (0.2, 0.62, 0.62), blanco, bisel=0.02)
        for k in range(5):
            c.caja("Rejilla de la estufa", (fijo + adentro * 0.235, 0.3 + k * 0.06, u), (0.01, 0.015, 0.5), rejilla)


def portero_electrico(x, z):
    """El teléfono del portero eléctrico junto a la puerta de entrada (muro izquierdo)."""
    c.caja("Portero electrico", (x + 0.04, 1.45, z), (0.06, 0.22, 0.1), _m("portero_electrico", (0.90, 0.89, 0.86), 0.5), bisel=0.01)
    c.caja("Tubo del portero", (x + 0.08, 1.47, z), (0.03, 0.18, 0.05), _m("tubo_portero", (0.86, 0.85, 0.82), 0.5))


def ventilador(x, z):
    """Ventilador de pie, para el verano porteño."""
    gris = _m("ventilador", (0.86, 0.86, 0.85), 0.4)
    c.cilindro("Base del ventilador", (x, 0.02, z), 0.18, 0.04, gris, lados=16)
    c.cilindro("Pie del ventilador", (x, 0.6, z), 0.015, 1.2, gris, lados=8)
    c.cilindro("Rejilla del ventilador", (x, 1.25, z + 0.06), 0.22, 0.12, _m("rejilla_ventilador", (0.70, 0.72, 0.74), 0.3), eje="z", lados=20)


def parrilla_ladrillo(x, z, ancho=1.4):
    """La parrilla de ladrillo del patio: base, el fogón con la parrilla de fierro y la campana con
    su chimenea, contra el muro del fondo del patio (que queda hacia -z)."""
    ladrillo = ar._ladrillo("ladrillo_parrilla", (0.60, 0.33, 0.24))
    ar._caja_ladrillo("Base de la parrilla", (x, 0.45, z), (ancho, 0.9, 0.7), ladrillo)
    c.caja("Fogon", (x, 0.92, z), (ancho - 0.2, 0.04, 0.55), _m("brasas", (0.22, 0.16, 0.14), 0.95))
    fierro = _m("fierro_parrilla", (0.12, 0.12, 0.13), 0.6)
    for k in range(9):
        c.caja("Parrilla", (x - (ancho - 0.3) / 2 + k * (ancho - 0.3) / 8, 1.02, z), (0.015, 0.015, 0.5), fierro)
    ar._caja_ladrillo("Costado de la parrilla", (x - ancho / 2 + 0.1, 1.3, z - 0.1), (0.2, 0.8, 0.5), ladrillo)
    ar._caja_ladrillo("Costado de la parrilla", (x + ancho / 2 - 0.1, 1.3, z - 0.1), (0.2, 0.8, 0.5), ladrillo)
    ar._caja_ladrillo("Campana de la parrilla", (x, 1.95, z - 0.15), (ancho, 0.5, 0.4), ladrillo)
    ar._caja_ladrillo("Chimenea de la parrilla", (x, 2.6, z - 0.2), (0.4, 0.8, 0.3), ladrillo)


def banderola(eje, fijo, centro, ancho, alto_puerta):
    """La banderola: el vidrio que va arriba de las puertas en las casas viejas."""
    if eje == "z":
        c.caja("Banderola", (fijo, alto_puerta + 0.3, centro), (0.03, 0.45, ancho), _m("vidrio_interior", i.VIDRIO, 0.08))
    else:
        c.caja("Banderola", (centro, alto_puerta + 0.3, fijo), (ancho, 0.45, 0.03), _m("vidrio_interior", i.VIDRIO, 0.08))


def _muro_mat(color):
    return _m("muro_%.2f_%.2f_%.2f" % color, color, 0.9)


# ---------------------------------------------------------------- plano de un dormitorio

def _un_dormitorio(ancho, fondo, alto, living_hasta, muro_color, piso_living, piso_dorm, ceramica_bano,
                   dormitorio_desde=0.0, frente=True, cocina_color=(0.92, 0.91, 0.88), cubierta=(0.35, 0.34, 0.33),
                   puerta_entrada=(0.40, 0.30, 0.22)):
    """Living-comedor con cocina integrada a la izquierda; a la derecha el dormitorio al fondo y
    el baño adelante (un "2 ambientes")."""
    mat = _muro_mat(muro_color)
    lx1 = living_hasta
    x0, x1, z0, z1 = -ancho / 2, ancho / 2, -fondo / 2, fondo / 2
    huecos_fondo = [(x0 + 1.25, 0.9, 1.15, 2.0), (lx1 + (x1 - lx1) * 0.55, 1.2, 1.0, 2.0)]
    i.cascara(ancho, fondo, alto, mat, huecos_fondo=huecos_fondo, huecos_izq=[(z0 + 1.1, 0.9, 0.0, 2.05)], frente=frente)
    piso("Piso", x0, lx1, z0, z1, piso_living, escala=1.8)
    piso("Piso del dormitorio", lx1, x1, dormitorio_desde, z1, piso_dorm, escala=1.8)
    bano(lx1, x1, z0, dormitorio_desde, ceramica_bano, tina=False)
    for centro, w, y0, y1 in huecos_fondo:
        ventana("x", z1 + GROSOR / 2, centro, w, y0, y1, -1)
    puerta("z", x0 - GROSOR / 2, z0 + 1.1, 0.9, puerta_entrada, alto=2.05)
    tabla = _m("tabique_%.2f" % muro_color[0], tuple(v * 0.97 for v in muro_color), 0.9)
    tabique(z0, z1, lx1, "z", tabla, puertas=[(dormitorio_desde + 0.6, 0.8), (z0 + 0.5, 0.7)])
    tabique(lx1, x1, dormitorio_desde, "x", tabla)
    guardapolvo(x0, x1, z1, x0, z0, z1)
    refrigerador(x0 + 0.35, z1)
    mueble_lavaplatos(x0 + 0.7, x0 + 1.75, z1, cubierta=cubierta, puertas=cocina_color)
    alacena(x0 + 0.7, x0 + 2.6, z1, color=cocina_color)
    enchufe("x", z1, lx1 - 0.5)
    interruptor("z", x0, z0 + 1.75)
    return dict(x0=x0, x1=x1, z0=z0, z1=z1, lx1=lx1, zd=dormitorio_desde, zb0=z0, alto=alto)


def _balcon(p, alto, profundo=1.3, hasta=None):
    """Balcón al frente del living, con ventanal y baranda (de fierro en los edificios viejos)."""
    x0, x1, z0, lx1 = p["x0"], p["x1"], p["z0"], p["lx1"]
    hasta = lx1 if hasta is None else hasta
    mat = _muro_mat(p["muro"])
    muro("Muro del frente", hasta, x1 + GROSOR, z0 - GROSOR / 2, "x", alto, mat)
    muro("Muro del frente", x0 - GROSOR, x0 + 0.3, z0 - GROSOR / 2, "x", alto, mat)
    ventanal(x0 + 0.3, hasta, z0 - GROSOR / 2, alto - 0.1)
    losa = i._ceramica("baldosa_balcon_ar", (0.60, 0.46, 0.38), (0.45, 0.40, 0.36), baldosas=5, semilla=47)
    piso("Piso del balcón", x0, hasta, z0 - profundo, z0 - GROSOR, losa, escala=1.6)
    baranda(x0, hasta, z0 - profundo)


# ---------------------------------------------------------------- clase baja

def habitacion_en_casa():
    """La habitación de 3 × 4 m (12 m²) arriba de la losa de una casa de familia de La Matanza o
    Florencio Varela. Ladrillo hueco revocado y pintado, piso de cerámica, una ventana con reja,
    la puerta que da a la escalera de afuera, el ventilador de pie y, en una repisa, la pava y el
    mate (el baño y la cocina son de la casa, compartidos)."""
    ancho, fondo, alto = 3.0, 4.0, 2.5
    mat = _muro_mat((0.78, 0.84, 0.86))
    x0, x1, z0, z1 = i.cascara(ancho, fondo, alto, mat, huecos_fondo=[(0.15, 1.0, 1.1, 2.0)], huecos_izq=[(-1.2, 0.8, 0.0, 2.0)])
    piso("Piso", x0, x1, z0, z1, i._ceramica("ceramica_roja_ar", (0.62, 0.36, 0.28), (0.46, 0.36, 0.32), baldosas=4, semilla=49), escala=1.2)
    ventana("x", z1 + GROSOR / 2, 0.15, 1.0, 1.1, 2.0, -1, rejas=True)
    cortina("x", z1, 0.15, 1.0, 2.1, -1, (0.40, 0.48, 0.62))
    puerta("z", x0 - GROSOR / 2, -1.2, 0.8, (0.50, 0.52, 0.54), alto=2.0)
    guardapolvo(x0, x1, z1, x0, z0, z1, color=(0.55, 0.40, 0.32))
    repisa = _m("repisa_melamina", (0.86, 0.84, 0.80), 0.6)
    c.caja("Repisa", (1.25, 0.75, 0.55), (0.42, 0.04, 0.7), repisa)
    for dz in (-0.3, 0.3):
        c.caja("Pata de la repisa", (1.25, 0.37, 0.55 + dz), (0.38, 0.74, 0.03), repisa)
    pava(1.25, 0.77, 0.35)
    mate(1.2, 0.77, 0.7)
    ventilador(-1.15, -1.75)
    enchufe("x", z1, -0.5)
    c.caja("Zapatilla", (1.2, 0.02, 1.2), (0.3, 0.03, 0.06), _m("cable_blanco", (0.92, 0.92, 0.90), 0.6))
    interruptor("z", x0, -0.6)
    i.anclas({
        "ancla.cama": (-0.55, 0.0, 1.0),
        "ancla.escritorio": (0.95, 0.0, 1.7),
        "ancla.mesa": (0.6, 0.0, -1.35),
        "ancla.sillon": (1.15, 0.0, -0.1),
        "ancla.tele": (0.95, 1.95, 1.88),
        "ancla.planta": (1.15, 0.0, -0.4),
        "ancla.alfombra": (0.3, 0.0, -0.6),
        "ancla.cuadro_izquierda": (-1.1, 1.7, 1.94),
        "ancla.cuadro_derecha": (-0.45, 1.85, 1.94),
        "ancla.ventana": (0.15, 0.0, 2.0),
        "ancla.muro_lateral": (-1.5, 0.0, 0.55),
        "ancla.puerta": (-1.5, 0.0, -1.2),
        "ancla.mochila": (-1.15, 0.0, -0.3),
        "ancla.piso": (0.1, 0.0, -0.5),
        "ancla.mecedora": (1.0, 0.0, -0.4),
        "ancla.cocina": (0.95, 0.0, 1.7),
        "ancla.ropero": (0.95, 0.0, 1.7),
        "ancla.gente": (-0.3, 0.0, -0.4),
    })


def depto_monoblock():
    """Departamento de 55 m² en un monoblock de 4 pisos de un complejo de vivienda social (7,4 × 6,8 m):
    living-comedor con cocina, dos dormitorios y un baño con bañadera. Mosaico granítico, muros de
    látex con la mancha de humedad del rincón, la estufa de tiro balanceado y la mesa de fórmica."""
    color = (0.86, 0.84, 0.76)
    p = i._depto_o_casa(7.4, 6.8, 2.5, 0.8, color, _granitico(), _granitico(),
                        i._ceramica("azulejo_bano_ar", (0.84, 0.88, 0.86), (0.62, 0.62, 0.62), baldosas=6, semilla=51),
                        cocina_color=(0.78, 0.70, 0.56), cubierta=(0.36, 0.34, 0.32), puerta_entrada=(0.48, 0.42, 0.34))
    humedad = _m("mancha_humedad", (0.62, 0.62, 0.56), 0.95)
    c.caja("Mancha de humedad", (p["x1"] - 0.5, 2.1, p["z1"] - 0.005), (0.8, 0.5, 0.01), humedad)
    c.caja("Mancha de humedad", (p["x1"] - 0.25, 1.7, p["z1"] - 0.005), (0.3, 0.4, 0.01), humedad)
    tiro_balanceado("z", p["x0"], p["z0"] + 2.6, 1)
    formica = _m("formica_celeste", (0.62, 0.74, 0.76), 0.4)
    c.caja("Mesa de formica", (-2.2, 0.74, -1.3), (1.1, 0.03, 0.75), formica)
    for dx in (-0.5, 0.5):
        for dz in (-0.32, 0.32):
            c.cilindro("Pata de la mesa", (-2.2 + dx, 0.37, -1.3 + dz), 0.015, 0.74, _m("cromo_mesa", i.CROMO, 0.3), lados=8)
    mate(-2.4, 0.755, -1.3)
    pava(p["x0"] + 1.3, 0.9, p["z1"] - 0.3)
    i._anclas_plano(p, tele_x=-0.2, mesa=(-0.9, 0.0, 0.6), sillon=(0.35, 0.0, 0.6), gente=(-1.3, 0.0, -0.3))


def casa_de_barrio():
    """Casa de ladrillo de una planta de 70 m² (La Matanza, Florencio Varela): 7,6 × 7,0 m más el
    patio chico de adelante con la parrilla de ladrillo. Cerámica, muros revocados color durazno,
    estufa de tiro balanceado, rejas por dentro de la ventana de la cocina."""
    color = (0.90, 0.80, 0.66)
    ceramica = i._ceramica("ceramica_beige_ar", (0.76, 0.68, 0.56), (0.55, 0.50, 0.45), baldosas=4, semilla=53)
    p = i._depto_o_casa(7.6, 7.0, 2.6, 0.9, color, ceramica, ceramica,
                        i._ceramica("azulejo_bano_ar", (0.84, 0.88, 0.86), (0.62, 0.62, 0.62), baldosas=6, semilla=51),
                        frente=False, dormitorio_desde=0.6, cocina_color=(0.62, 0.46, 0.32), cubierta=(0.30, 0.28, 0.26),
                        puerta_entrada=(0.36, 0.38, 0.40))
    p["muro"] = color
    x0, x1, z0, lx1 = p["x0"], p["x1"], p["z0"], p["lx1"]
    mat = _muro_mat(color)
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.6, mat)
    muro("Muro del frente", x0 - GROSOR, lx1, z0 - GROSOR / 2, "x", 2.6, mat, [((x0 + lx1) / 2 + 0.4, 0.9, 0.0, 2.1)])
    # El patio de adelante: baldosas de cemento, la parrilla y la soga de la ropa.
    patio = i._con_textura("baldosa_patio_ar", lambda: i._textura_baldosa("baldosa_patio_ar", (0.64, 0.62, 0.58), (0.48, 0.47, 0.45), baldosas=5, semilla=55), 0.9)
    piso("Piso del patio", x0, x1, z0 - 2.4, z0 - GROSOR, patio, escala=1.6)
    parrilla_ladrillo(x1 - 1.0, z0 - 2.0)
    cordel = _m("cordel", (0.85, 0.85, 0.82), 0.8)
    c.cilindro("Poste del tendedero", (x0 + 0.3, 0.9, z0 - 1.9), 0.025, 1.8, _m("fierro_tendedero", (0.55, 0.55, 0.56), 0.5), lados=8)
    c.caja("Cordel", (x0 + 1.4, 1.75, z0 - 1.9), (2.2, 0.01, 0.01), cordel)
    for k, col in enumerate(((0.30, 0.42, 0.62), (0.80, 0.78, 0.72), (0.62, 0.28, 0.26))):
        c.caja("Ropa tendida", (x0 + 0.8 + k * 0.6, 1.48, z0 - 1.9), (0.4, 0.5, 0.02), _m("ropa_tendida_%d" % k, col, 0.9))
    tiro_balanceado("z", x0, 0.6, 1)
    comedor(x0 + 1.4, z0 + 1.4, sillas=4, largo=1.2, color=(0.40, 0.28, 0.18))
    mate(x0 + 1.6, 0.76, z0 + 1.4)
    pava(x0 + 1.4, 0.9, p["z1"] - 0.3)
    i._anclas_plano(p, tele_x=-0.2, mesa=(-0.9, 0.0, 1.0), sillon=(0.4, 0.0, 1.0), gente=(-0.3, 0.0, -0.5),
                    planta=(x0 + 0.4, 0.0, p["z1"] - 1.4), mecedora=(x1 - 2.4, 0.0, z0 - 1.4))


# ---------------------------------------------------------------- clase media

def dos_ambientes():
    """Departamento de 2 ambientes, 50 m², en un edificio de 10 pisos de Caballito: 7,0 × 6,0 m más
    el balcón. Living-comedor con cocina integrada, el dormitorio, el baño con ducha. Parquet de
    roble, muros blancos, portero eléctrico junto a la puerta y aire acondicionado en el dormitorio."""
    color = (0.93, 0.92, 0.89)
    p = _un_dormitorio(7.0, 6.0, 2.6, 3.6, color, _parquet(), _parquet(),
                       i._ceramica("ceramica_bano_gris", (0.78, 0.78, 0.77), (0.6, 0.6, 0.6), baldosas=5, semilla=12),
                       dormitorio_desde=-0.6, frente=False, cocina_color=(0.95, 0.95, 0.94), cubierta=(0.22, 0.22, 0.23))
    p["muro"] = color
    _balcon(p, 2.6)
    portero_electrico(p["x0"], p["z0"] + 1.8)
    c.caja("Aire acondicionado", (p["x1"] - 1.2, 2.2, p["z1"] - 0.12), (0.8, 0.28, 0.2), _m("split", (0.95, 0.95, 0.94), 0.4), bisel=0.02)
    c.cilindro("Maceta del balcon", (p["lx1"] - 0.4, 0.2, p["z0"] - 0.9), 0.18, 0.4, _m("maceta_terracota", (0.62, 0.38, 0.26), 0.85), lados=14)
    c.esfera("Arbusto", (p["lx1"] - 0.4, 0.6, p["z0"] - 0.9), 0.26, _m("follaje_terraza", (0.30, 0.46, 0.28), 0.9))
    mate(p["x0"] + 1.9, 0.9, p["z1"] - 0.3)
    comedor(p["x0"] + 1.2, p["z0"] + 1.0, sillas=2, largo=0.9, color=(0.30, 0.22, 0.16))
    i._anclas_plano(p, cama_x=p["lx1"] + 1.4, tele_x=p["lx1"] - 0.9, mesa=(-1.6, 0.0, 0.4), sillon=(p["lx1"] - 0.45, 0.0, 0.4),
                    gente=(-0.8, 0.0, -0.7), planta=(p["x0"] + 0.4, 0.0, p["z0"] + 2.3), mecedora=(p["lx1"] - 0.6, 0.0, p["z0"] + 0.5))


def ph():
    """PH de 70 m² al fondo del pasillo (Caballito): casa de principios del siglo XX dividida en
    unidades. 7,6 × 7,0 m, techos de 3,2 m, piso de pinotea, puertas de madera con banderola, la
    estufa de tiro balanceado y, adelante, el patio chico con baldosas calcáreas y plantas."""
    color = (0.92, 0.89, 0.82)
    p = i._depto_o_casa(7.6, 7.0, 3.2, 0.9, color, _pinotea(), _pinotea(),
                        i._ceramica("calcareo_bano", (0.86, 0.84, 0.80), (0.40, 0.42, 0.44), baldosas=6, semilla=57),
                        frente=False, dormitorio_desde=0.6, cocina_color=(0.78, 0.82, 0.80), cubierta=(0.86, 0.85, 0.82),
                        puerta_entrada=(0.40, 0.30, 0.20))
    x0, x1, z0, lx1 = p["x0"], p["x1"], p["z0"], p["lx1"]
    mat = _muro_mat(color)
    # El frente da al patio: dos puertas-ventana de madera con banderola.
    muro("Muro del frente", x0 - GROSOR, x1 + GROSOR, z0 - GROSOR / 2, "x", 3.2, mat,
         [(x0 + 1.6, 1.2, 0.0, 2.6), (lx1 + 1.6, 1.1, 0.0, 2.6)])
    # Las puertas-ventana se llaman "Muro ..." para esconderse con el muro del frente.
    for xc, w in ((x0 + 1.6, 1.2), (lx1 + 1.6, 1.1)):
        c.caja("Muro ventanal", (xc, 1.3, z0 - GROSOR / 2), (w, 2.6, 0.03), _m("vidrio_interior", i.VIDRIO, 0.08))
    banderola("z", x0 - GROSOR / 2, z0 + 1.1, 0.9, 2.05)
    calcareo = i._con_textura("calcareo_patio", lambda: i._textura_baldosa("calcareo_patio", (0.78, 0.70, 0.60), (0.36, 0.38, 0.40), baldosas=6, semilla=59, variacion=0.12), 0.8)
    piso("Piso del patio", x0, x1, z0 - 2.2, z0 - GROSOR, calcareo, escala=1.4)
    for k, (dx, r) in enumerate(((0.5, 0.2), (1.2, 0.16), (x1 - x0 - 0.6, 0.24))):
        c.cilindro("Maceta del patio", (x0 + dx, 0.2, z0 - 1.8), r, 0.4, _m("maceta_terracota", (0.62, 0.38, 0.26), 0.85), lados=14)
        c.esfera("Planta del patio", (x0 + dx, 0.55 + r, z0 - 1.8), r + 0.1, _m("follaje_terraza", (0.30, 0.46, 0.28), 0.9))
    tiro_balanceado("z", x0, 0.8, 1)
    comedor(x0 + 1.5, z0 + 1.5, sillas=4, largo=1.3, color=(0.34, 0.24, 0.16))
    mate(x0 + 1.7, 0.76, z0 + 1.5)
    i._anclas_plano(p, tele_x=-0.2, mesa=(-0.9, 0.0, 1.0), sillon=(0.4, 0.0, 1.0), gente=(-0.3, 0.0, -0.5),
                    planta=(x0 + 0.4, 0.0, p["z1"] - 1.4), mecedora=(x1 - 1.2, 0.0, z0 - 1.2))


def tres_ambientes_portero():
    """Departamento de 3 ambientes, 70 m², en un edificio de los 70 con portero (Caballito): 8,0 × 7,4 m
    más el balcón con baranda de fierro. Living-comedor, cocina, dos dormitorios y baño con
    bañadera. Parquet de roble, portero eléctrico, estufa de tiro balanceado."""
    color = (0.92, 0.90, 0.84)
    p = i._depto_o_casa(8.0, 7.4, 2.6, 1.4, color, _parquet(), _parquet(),
                        i._ceramica("azulejo_bano_70", (0.80, 0.86, 0.84), (0.6, 0.62, 0.62), baldosas=6, semilla=61),
                        frente=False, dormitorio_desde=0.6, cocina_color=(0.86, 0.82, 0.72), cubierta=(0.30, 0.29, 0.28),
                        puerta_entrada=(0.32, 0.24, 0.17))
    p["muro"] = color
    _balcon(p, 2.6, profundo=1.2)
    portero_electrico(p["x0"], p["z0"] + 1.8)
    tiro_balanceado("z", p["x0"], 0.8, 1)
    comedor(p["x0"] + 1.4, p["z0"] + 1.3, sillas=4, largo=1.3, color=(0.32, 0.22, 0.15))
    mate(p["x0"] + 1.6, 0.76, p["z0"] + 1.3)
    i._anclas_plano(p, tele_x=p["lx1"] - 0.9, mesa=(-1.5, 0.0, 0.5), sillon=(p["lx1"] - 0.45, 0.0, 0.5), gente=(-0.6, 0.0, -0.6),
                    planta=(p["x0"] + 0.45, 0.0, p["z0"] + 2.4), mecedora=(p["lx1"] - 0.6, 0.0, p["z0"] + 0.6))


# ---------------------------------------------------------------- clase alta

def depto_amenities():
    """Departamento de 75 m² en una torre nueva de Palermo con amenities: 8,6 × 6,6 m más el balcón
    aterrazado con la parrilla eléctrica. Living-comedor con cocina abierta e isla, dos dormitorios
    y dos baños. Porcelanato, muros blancos, ventanales de piso a techo, aire acondicionado."""
    color = (0.95, 0.94, 0.92)
    porcelanato = i._ceramica("porcelanato_ar", (0.84, 0.82, 0.78), (0.76, 0.74, 0.70), baldosas=2, semilla=63)
    p = i._depto_o_casa(8.6, 6.6, 2.6, 1.9, color, porcelanato,
                        i._tablas("flotante_claro_ar", (0.78, 0.66, 0.52), (0.64, 0.52, 0.40), tablas=7, semilla=65),
                        i._ceramica("porcelanato_bano", (0.86, 0.85, 0.82), (0.74, 0.73, 0.70), baldosas=3, semilla=24),
                        frente=False, dormitorio_desde=0.3, cocina_color=(0.20, 0.20, 0.21), cubierta=(0.92, 0.92, 0.90),
                        puerta_entrada=(0.26, 0.20, 0.15), ventana_dorm=1.6, tina=False)
    p["muro"] = color
    x0, x1, z0, z1, lx1 = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"]
    muro("Muro del frente", lx1 + 1.2, x1 + GROSOR, z0 - GROSOR / 2, "x", 2.6, _muro_mat(color))
    ventanal(x0 - GROSOR, lx1 + 1.2, z0 - GROSOR / 2, 2.5)
    deck = i._tablas("deck", (0.55, 0.42, 0.30), (0.42, 0.31, 0.22), tablas=6, semilla=25)
    piso("Piso del balcón", x0, lx1 + 1.2, z0 - 1.8, z0 - GROSOR, deck, escala=1.6)
    c.caja("Baranda de vidrio", ((x0 + lx1 + 1.2) / 2, 0.55, z0 - 1.8), (lx1 + 1.2 - x0, 1.1, 0.03), _m("vidrio_interior", i.VIDRIO, 0.08))
    c.caja("Pasamanos", ((x0 + lx1 + 1.2) / 2, 1.11, z0 - 1.8), (lx1 + 1.2 - x0, 0.04, 0.06), _m("aluminio_baranda", (0.62, 0.63, 0.64), 0.4))
    acero = _m("acero_parrilla", (0.72, 0.73, 0.74), 0.3)
    c.caja("Parrilla electrica", (lx1 + 0.6, 0.45, z0 - 1.4), (0.9, 0.9, 0.55), acero, bisel=0.02)
    c.caja("Mesada de la parrilla", (lx1 + 0.6, 0.92, z0 - 1.4), (0.95, 0.04, 0.6), _m("cuarzo", (0.90, 0.90, 0.88), 0.25))
    c.caja("Isla", (x0 + 2.0, 0.46, z1 - 1.5), (1.6, 0.92, 0.75), _m("puertas_cocina_0.20", (0.20, 0.20, 0.21), 0.5))
    c.caja("Cubierta de la isla", (x0 + 2.0, 0.94, z1 - 1.5), (1.7, 0.04, 0.85), _m("cuarzo", (0.90, 0.90, 0.88), 0.25))
    mate(x0 + 2.3, 0.96, z1 - 1.5)
    c.caja("Aire acondicionado", (x1 - 1.2, 2.2, z1 - 0.12), (0.8, 0.28, 0.2), _m("split", (0.95, 0.95, 0.94), 0.4), bisel=0.02)
    comedor(x0 + 1.4, z0 + 1.4, sillas=4, largo=1.4, color=(0.24, 0.18, 0.14))
    i._anclas_plano(p, tele_x=lx1 - 0.9, mesa=(-1.4, 0.0, 0.2), sillon=(lx1 - 0.45, 0.0, 0.2), gente=(-0.6, 0.0, -0.8),
                    planta=(x0 + 0.45, 0.0, z0 + 2.6), mecedora=(x0 + 1.0, 0.0, z0 - 1.0))


def ph_reciclado():
    """PH reciclado de 110 m² en Palermo: la casa vieja abierta en un solo ambiente grande, con el
    muro de ladrillo a la vista, la pinotea pulida, techos de 3,2 m y, adelante, la terraza de deck
    con la pérgola, las plantas y la parrilla. Se ve el living-comedor con la cocina abierta e isla y
    el dormitorio principal en suite. 9,2 × 7,2 m."""
    color = (0.96, 0.95, 0.92)
    p = i._depto_o_casa(9.2, 7.2, 3.2, 2.4, color, _pinotea(), _pinotea(),
                        i._ceramica("porcelanato_bano", (0.86, 0.85, 0.82), (0.74, 0.73, 0.70), baldosas=3, semilla=24),
                        frente=False, dormitorio_desde=0.6, cocina_color=(0.30, 0.36, 0.34), cubierta=(0.88, 0.87, 0.84),
                        puerta_entrada=(0.30, 0.22, 0.16), ventana_dorm=1.4, tina=False)
    x0, x1, z0, z1, lx1 = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"]
    # El muro izquierdo del living se pica hasta el ladrillo (sobre el muro, sin tapar la puerta).
    ladrillo = ar._ladrillo("ladrillo_reciclado", (0.64, 0.38, 0.28))
    ar._caja_ladrillo("Ladrillo a la vista", (x0 + 0.01, 1.6, 0.9), (0.02, 3.2, 4.6), ladrillo)
    muro("Muro del frente", lx1, x1 + GROSOR, z0 - GROSOR / 2, "x", 3.2, _muro_mat(color))
    ventanal(x0 - GROSOR, lx1, z0 - GROSOR / 2, 2.8)
    deck = i._tablas("deck", (0.55, 0.42, 0.30), (0.42, 0.31, 0.22), tablas=6, semilla=25)
    piso("Piso de la terraza", x0, x1, z0 - 2.6, z0 - GROSOR, deck, escala=1.6)
    madera = _m("pergola", (0.40, 0.30, 0.22), 0.7)
    for xx in (x0 + 0.2, lx1 - 0.2):
        for zz in (z0 - 0.4, z0 - 2.4):
            c.caja("Poste de la pergola", (xx, 1.3, zz), (0.1, 2.6, 0.1), madera)
    for k in range(9):
        c.caja("Tirante de la pergola", (x0 + 0.2 + k * (lx1 - x0 - 0.4) / 8, 2.62, z0 - 1.4), (0.06, 0.12, 2.3), madera)
    for k, dx in enumerate((x1 - 0.5, x1 - 1.2, x1 - 1.9)):
        c.cilindro("Macetero", (dx, 0.3, z0 - 2.2), 0.22, 0.6, _m("macetero_gris", (0.45, 0.45, 0.44), 0.9), lados=14)
        c.esfera("Arbusto", (dx, 0.85, z0 - 2.2), 0.32, _m("follaje_terraza", (0.30, 0.46, 0.28), 0.9))
    parrilla_ladrillo(x1 - 1.4, z0 - 1.0, ancho=1.2)
    c.caja("Isla", (x0 + 2.2, 0.46, z1 - 1.5), (1.8, 0.92, 0.8), _m("puertas_cocina_0.30", (0.30, 0.36, 0.34), 0.5))
    c.caja("Cubierta de la isla", (x0 + 2.2, 0.94, z1 - 1.5), (1.9, 0.04, 0.9), _m("cuarzo", (0.90, 0.90, 0.88), 0.25))
    mate(x0 + 2.6, 0.96, z1 - 1.5)
    comedor(x0 + 1.7, z0 + 1.5, sillas=6, largo=1.8, color=(0.26, 0.19, 0.14))
    i._anclas_plano(p, tele_x=lx1 - 1.0, mesa=(-1.0, 0.0, 0.5), sillon=(lx1 - 0.45, 0.0, 0.5), gente=(-0.8, 0.0, -0.8),
                    planta=(x0 + 0.45, 0.0, z0 + 2.9), mecedora=(x0 + 1.0, 0.0, z0 - 1.4))


def casona():
    """Casona de estilo francés de 350 m² en Palermo Chico. Se ve el ala del living: el salón con la
    chimenea de mármol y la boiserie, el comedor, la cocina, el dormitorio principal en suite y,
    adelante, el jardín con pasto, los canteros y el camino de lajas. 10,4 × 7,4 m, techos de 3 m,
    piso de roble en tablitas."""
    color = (0.94, 0.92, 0.86)
    roble = i._tablas("roble_casona", (0.62, 0.46, 0.30), (0.48, 0.34, 0.21), tablas=14, semilla=67)
    p = i._depto_o_casa(10.4, 7.4, 3.0, 3.2, color, roble, roble,
                        i._ceramica("marmol_bano", (0.90, 0.89, 0.86), (0.80, 0.79, 0.76), baldosas=2, semilla=69),
                        frente=False, dormitorio_desde=0.6, cocina_color=(0.88, 0.86, 0.80), cubierta=(0.30, 0.30, 0.31),
                        puerta_entrada=(0.24, 0.17, 0.12), ventana_dorm=1.6)
    x0, x1, z0, z1, lx1 = p["x0"], p["x1"], p["z0"], p["z1"], p["lx1"]
    mat = _muro_mat(color)
    muro("Muro del frente", x0 - GROSOR, x1 + GROSOR, z0 - GROSOR / 2, "x", 3.0, mat,
         [(x0 + 1.4, 1.3, 0.0, 2.6), (x0 + 3.0, 1.3, 0.0, 2.6), (lx1 + 1.8, 1.3, 0.6, 2.6)])
    for xc in (x0 + 1.4, x0 + 3.0):
        c.caja("Muro ventanal", (xc, 1.3, z0 - GROSOR / 2), (1.3, 2.6, 0.03), _m("vidrio_interior", i.VIDRIO, 0.08))
    c.caja("Muro ventanal", (lx1 + 1.8, 1.6, z0 - GROSOR / 2), (1.3, 2.0, 0.03), _m("vidrio_interior", i.VIDRIO, 0.08))
    # Chimenea de mármol y la boiserie (molduras) del salón.
    marmol = _m("marmol_chimenea", (0.88, 0.86, 0.82), 0.3)
    c.caja("Chimenea", (lx1 - 1.1, 0.6, z1 - 0.2), (1.6, 1.2, 0.4), marmol)
    c.caja("Hogar", (lx1 - 1.1, 0.45, z1 - 0.41), (0.8, 0.6, 0.04), _m("hollin", (0.08, 0.08, 0.08), 0.95))
    c.caja("Repisa de la chimenea", (lx1 - 1.1, 1.22, z1 - 0.22), (1.8, 0.06, 0.46), marmol)
    c.caja("Espejo de la chimenea", (lx1 - 1.1, 2.0, z1 - 0.04), (1.2, 1.3, 0.03), _m("espejo", (0.70, 0.76, 0.80), 0.05))
    moldura = _m("moldura", (0.97, 0.96, 0.92), 0.6)
    for k in range(3):
        c.caja("Moldura", (x0 + 0.01, 1.0, z0 + 2.0 + k * 1.3), (0.02, 0.9, 1.0), moldura)
        c.caja("Moldura", (x0 + 0.01, 2.2, z0 + 2.0 + k * 1.3), (0.02, 0.9, 1.0), moldura)
    banderola("z", x0 - GROSOR / 2, z0 + 1.1, 0.9, 2.05)
    # El jardín de adelante: pasto, canteros con flores y el camino de lajas hasta la puerta.
    pasto(x0 - 0.6, x1 + 0.8, z0 - 3.4, z0 - GROSOR)
    laja = _m("laja", (0.70, 0.68, 0.64), 0.9)
    for k in range(5):
        c.caja("Laja", (lx1 + 1.8, 0.02, z0 - 0.5 - k * 0.6), (0.7, 0.04, 0.45), laja)
    for k, xx in enumerate((x0 + 0.6, x0 + 2.4, x1 - 0.6)):
        c.caja("Cantero", (xx, 0.15, z0 - 2.9), (1.4, 0.3, 0.6), _m("borde_cantero", (0.78, 0.76, 0.72), 0.8))
        for f in range(4):
            col = [(0.86, 0.86, 0.90), (0.72, 0.30, 0.40), (0.86, 0.86, 0.90), (0.52, 0.36, 0.62)][f]
            c.esfera("Flor", (xx - 0.5 + f * 0.33, 0.4, z0 - 2.9), 0.15, _m("flor_%d" % f, col, 0.8))
    comedor(x0 + 2.0, z0 + 1.7, sillas=8, largo=2.2, color=(0.22, 0.16, 0.12))
    c.caja("Isla", (x0 + 2.6, 0.46, z1 - 1.5), (1.8, 0.92, 0.8), _m("puertas_cocina_0.88", (0.88, 0.86, 0.80), 0.5))
    c.caja("Cubierta de la isla", (x0 + 2.6, 0.94, z1 - 1.5), (1.9, 0.04, 0.9), _m("marmol_isla", (0.30, 0.30, 0.31), 0.25))
    mate(x0 + 3.0, 0.96, z1 - 1.5)
    i._anclas_plano(p, tele_x=x0 + 4.2, mesa=(lx1 - 1.1, 0.0, 0.4), sillon=(lx1 - 0.45, 0.0, -0.6), gente=(-1.0, 0.0, -1.0),
                    planta=(lx1 - 0.45, 0.0, z1 - 0.6), mecedora=(x0 + 1.4, 0.0, z0 - 1.6))

"""Las 9 viviendas de los avisos de Buenos Aires (D7a-6b) y la maqueta de la ciudad para el mapa.

Las eligió Isaias el 29-11-2026. Cada vivienda es la foto de su aviso (HousingPhotos.cs): se ve
desde la calle, de frente y un poco desde la izquierda. Medidas reales en metros, en coordenadas
de Unity desde el ancla (el centro del frente de la vivienda en el suelo), mirando hacia -z (la
calle). El lote típico de Buenos Aires tiene 8,66 m de frente (10 varas), y casi todo se
construye entre medianeras, pegado a los vecinos: por eso se ven los muros de los costados.

- Clase baja (La Matanza, Florencio Varela): casa de familia con la habitación que se alquila
  arriba de la losa, con escalera de fierro por afuera; monoblock de ladrillo visto de 4 pisos
  de un complejo de vivienda social; casa de ladrillo a la vista con losa, tanque de agua y
  portón de chapa.
- Clase media (Caballito): edificio entre medianeras de 10 pisos con balcones (2 ambientes); PH
  al fondo del pasillo detrás de una fachada antigua; edificio de los 70 de 12 pisos con hall de
  vidrio y bronce donde está el portero (3 ambientes).
- Clase alta (Palermo): torre nueva de 16 pisos con balcones aterrazados y la pileta en la
  terraza (amenities); PH reciclado blanco con terraza y pérgola; casona de estilo francés de
  Palermo Chico, de piedra París con mansarda de pizarra y jardín adelante.

Sin amarillo (es del jugador).
"""

import numpy as np

import barrio as br
import calle
import comun as c


def _m(nombre, color, aspereza=0.8):
    return br.mat(nombre, color, aspereza)


# ------------------------------------------------------------------ texturas y piezas comunes

def textura_ladrillo(nombre="ladrillo_visto", color=(0.62, 0.34, 0.24), junta=(0.72, 0.68, 0.62), tamano=256, semilla=5):
    """Ladrillo común a la vista: hiladas trabadas de ladrillos de 25 × 5,5 cm con su junta de mezcla."""
    rng = np.random.default_rng(semilla)
    pix = np.ones((tamano, tamano, 4))
    hiladas, por_hilada = 16, 4
    alto_h = tamano // hiladas
    ancho_l = tamano // por_hilada
    for h in range(hiladas):
        corrido = (ancho_l // 2) if h % 2 else 0
        for k in range(por_hilada + 1):
            tono = np.array(color) * rng.uniform(0.82, 1.12)
            x0 = k * ancho_l - corrido
            for y in range(h * alto_h, (h + 1) * alto_h):
                for x in range(max(0, x0), min(tamano, x0 + ancho_l)):
                    pix[y, x, :3] = tono
        pix[h * alto_h:h * alto_h + 2, :, :3] = junta
    for h in range(hiladas):
        corrido = (ancho_l // 2) if h % 2 else 0
        for k in range(por_hilada + 1):
            x = k * ancho_l - corrido
            if 0 <= x < tamano:
                pix[h * alto_h:(h + 1) * alto_h, max(0, x - 1):x + 1, :3] = junta
    ruido = rng.normal(0, 0.03, (tamano, tamano, 1))
    pix[:, :, :3] = np.clip(pix[:, :, :3] + ruido, 0, 1)
    return c.imagen(nombre, pix)


def _ladrillo(nombre="ladrillo_visto", color=(0.62, 0.34, 0.24)):
    return calle._con_textura(nombre, lambda: textura_ladrillo(nombre, color), 0.9)


def _caja_ladrillo(nombre, centro, tamano, mat):
    o = c.caja(nombre, centro, tamano, mat)
    # Un ladrillo de verdad: la textura tiene 16 hiladas en ~1 m de alto y 4 ladrillos en 1 m.
    c.uv_cubo(o, 1.0)
    return o


def _vereda(ancho, z, fondo=2.6, arbol=None):
    """La vereda porteña de baldosas grises (las de vainillas) con su cordón y, si se pide, un árbol en su cantero."""
    cem = calle._con_textura("vereda_baldosa", lambda: calle.textura_cemento("vereda_baldosa", color=(0.66, 0.65, 0.63), juntas=40), 0.95)
    o = c.caja("Vereda", (0, 0.02, z - fondo / 2), (ancho, 0.04, fondo), cem)
    c.uv_plano_arriba(o)
    c.caja("Cordon", (0, 0.08, z - fondo - 0.08), (ancho, 0.16, 0.16), _m("cordon", (0.60, 0.59, 0.56), 0.9))
    if arbol is not None:
        x, semilla = arbol
        c.caja("Cantero", (x, 0.03, z - fondo + 0.6), (0.9, 0.05, 0.9), _m("tierra_cantero", (0.40, 0.32, 0.24), 0.95))
        calle.arbol(x, z - fondo + 0.6, semilla=semilla, alto=1.6, mostrar_raiz=False)


def _medianeras(ancho, alto, fondo, color=(0.70, 0.66, 0.60)):
    """Los muros ciegos de los costados (las medianeras): el edificio de al lado es más bajo o no está."""
    revoque = _m("medianera", color, 0.95)
    for lado in (-1, 1):
        c.caja("Medianera", (lado * (ancho / 2 + 0.1), alto / 2, fondo / 2), (0.2, alto, fondo), revoque)


def _tanque(x, y, z, color=(0.20, 0.22, 0.24)):
    """Tanque de agua de 1.000 litros arriba de la losa, como en casi toda casa del conurbano."""
    c.cilindro("Tanque de agua", (x, y + 0.6, z), 0.55, 1.2, _m("tanque_agua", color, 0.6), lados=16)
    c.cilindro("Tapa del tanque", (x, y + 1.24, z), 0.3, 0.08, _m("tanque_agua", color, 0.6), lados=12)
    for dx in (-0.4, 0.4):
        c.caja("Base del tanque", (x + dx, y + 0.0, z), (0.12, 0.12, 1.0), _m("hormigon", (0.66, 0.65, 0.62), 0.95))


def _balcon_fierro(x, y, z, ancho, fondo=0.9):
    losa = _m("losa_balcon", (0.80, 0.79, 0.76), 0.85)
    c.caja("Balcon", (x, y, z - fondo / 2), (ancho, 0.14, fondo), losa)
    fierro = _m("fierro_baranda", (0.14, 0.14, 0.15), 0.5)
    for dy in (0.95,):
        c.caja("Baranda", (x, y + dy, z - fondo + 0.02), (ancho, 0.05, 0.05), fierro)
    n = int(ancho / 0.14)
    for i in range(n + 1):
        c.caja("Barrote", (x - ancho / 2 + i * ancho / n, y + 0.5, z - fondo + 0.02), (0.02, 0.9, 0.02), fierro)


def _pinos_de_luz(x, z):
    c.cilindro("Poste de luz", (x, 4.0, z), 0.09, 8.0, _m("poste", (0.40, 0.40, 0.40), 0.6), lados=8)
    c.caja("Brazo", (x, 7.9, z + 0.6), (0.08, 0.08, 1.3), _m("poste", (0.40, 0.40, 0.40), 0.6))


# ------------------------------------------------------------------ clase baja

def habitacion_en_casa():
    """Casa de familia de La Matanza en un lote de 8,66 m: planta baja revocada y pintada, y arriba
    de la losa la habitación de 3 × 4 m (12 m²) que se alquila, con su propia escalera de fierro
    por afuera, como se agranda la casa de a poco en el conurbano.
    """
    ancho, fondo, alto = 8.66, 9.0, 2.7
    revoque = _m("revoque_casa_flia", (0.86, 0.78, 0.66), 0.9)
    c.caja("Casa", (0, alto / 2, fondo / 2), (ancho, alto, fondo), revoque, bisel=0.02)
    c.caja("Zocalo", (0, 0.2, fondo / 2), (ancho + 0.02, 0.4, fondo + 0.02), _m("zocalo_piedra", (0.46, 0.44, 0.42), 0.95))
    c.caja("Losa", (0, alto + 0.1, fondo / 2), (ancho + 0.1, 0.2, fondo + 0.1), _m("losa", (0.70, 0.69, 0.66), 0.95))
    calle._puerta(-1.6, 0, ancho=0.9, color=(0.30, 0.32, 0.36))
    calle._ventana(1.4, 1.45, 0, 1.6, 1.1, rejas=True)
    # La habitación de arriba: ladrillo sin revocar todavía, techo de chapa y una ventana chica.
    lad = _ladrillo()
    _caja_ladrillo("Habitacion", (2.2, alto + 0.2 + 1.25, 2.5), (3.0, 2.5, 4.0), lad)
    chapa = calle._con_textura("zinc", calle.textura_zinc, 0.45)
    t = c.caja("Techo de chapa", (2.2, alto + 2.85, 2.5), (3.3, 0.04, 4.4), chapa)
    c.uv_plano_arriba(t)
    c.girar_x(t, 4)
    calle._ventana(2.6, alto + 1.65, 0.5, 0.9, 0.8, rejas=True)
    calle._puerta(1.3, 0.5, ancho=0.75, alto=1.95, color=(0.42, 0.34, 0.26))
    # Escalera de fierro por afuera, del pasillo de la entrada a la losa.
    fierro = _m("fierro_escalera", (0.16, 0.16, 0.17), 0.5)
    for k in range(13):
        c.caja("Escalon", (-3.6, 0.2 + k * 0.2, -0.45 + k * 0.0), (0.8, 0.04, 0.26), fierro)
    for dx in (-0.42, 0.42):
        lado = c.caja("Zanca", (-3.6 + dx, alto / 2 + 0.1, -0.45), (0.05, alto + 0.3, 0.06), fierro)
    c.caja("Baranda de la losa", (0, alto + 1.1, -0.02), (ancho - 1.0, 0.04, 0.04), fierro)
    _tanque(-1.5, alto + 0.2, 5.5)
    calle.reja(-1.5, ancho, alto=1.2, porton=-3.6)
    c.caja("Patio de adelante", (0, 0.015, -0.75), (ancho, 0.03, 1.5), calle._con_textura("radier", lambda: calle.textura_cemento("radier", juntas=64), 0.95))
    _medianeras(ancho, 3.2, fondo)
    _vereda(ancho + 6.0, z=-1.6, arbol=(ancho / 2 + 1.6, 41))


def depto_monoblock():
    """Monoblock de ladrillo visto de 4 pisos de un complejo de vivienda social del conurbano
    (como los de los planes FONAVI): deptos de 55 m², hormigón en las losas, ventanas con rejas
    abajo, balcones cerrados con lo que cada uno pudo, ropa colgada y los tanques en la terraza.
    """
    pisos, alto_piso = 4, 2.7
    ancho, fondo = 18.0, 10.0
    alto = pisos * alto_piso
    lad = _ladrillo("ladrillo_monoblock", (0.58, 0.33, 0.25))
    _caja_ladrillo("Monoblock", (0, alto / 2, fondo / 2), (ancho, alto, fondo), lad)
    c.caja("Terraza", (0, alto + 0.06, fondo / 2), (ancho + 0.1, 0.12, fondo + 0.1), _m("losa", (0.70, 0.69, 0.66), 0.95))
    hormigon = _m("hormigon_monoblock", (0.68, 0.67, 0.64), 0.95)
    for p in range(1, pisos + 1):
        c.caja("Losa", (0, p * alto_piso, -0.06), (ancho + 0.1, 0.22, 0.14), hormigon)
    # La entrada al palier, al centro, con su puerta de reja.
    c.caja("Palier", (0, 1.2, -0.06), (2.0, 2.4, 0.14), _m("hueco_palier", (0.26, 0.25, 0.24), 0.95))
    calle.reja(-0.2, 2.2, alto=2.2, porton=0.0)
    for p in range(pisos):
        y = p * alto_piso + 1.45
        for x in (-6.8, -3.6, 3.6, 6.8):
            calle._ventana(x, y, 0, 1.3, 1.1, rejas=(p == 0))
        if p >= 1:
            for x, cerrado in ((-5.2, p == 2), (5.2, p == 1)):
                c.caja("Balcon", (x, p * alto_piso + 0.05, -0.55), (1.6, 0.12, 1.1), hormigon)
                if cerrado:
                    c.caja("Balcon cerrado", (x, p * alto_piso + 1.25, -1.05), (1.6, 2.3, 0.05), _m("vidrio_balcon_cerrado", (0.42, 0.48, 0.50), 0.2))
                else:
                    _balcon_fierro(x, p * alto_piso + 0.05, -0.05, 1.6, fondo=1.05)
                    for k, color in enumerate(((0.30, 0.42, 0.62), (0.80, 0.80, 0.76), (0.62, 0.22, 0.24))):
                        c.caja("Ropa", (x - 0.5 + k * 0.5, p * alto_piso + 1.5, -1.0), (0.35, 0.5, 0.02), _m("ropa_%d" % k, color, 0.9))
    for x in (-6.0, -2.0, 2.0, 6.0):
        _tanque(x, alto, 6.0, color=(0.82, 0.82, 0.80))
    # El espacio común: pasto gastado, tierra y un caminito de cemento.
    c.caja("Tierra", (0, 0.015, -3.0), (ancho + 4, 0.03, 6.0), _m("tierra_monoblock", (0.56, 0.50, 0.40), 0.95))
    c.caja("Camino", (0, 0.04, -3.0), (1.4, 0.03, 6.0), calle._con_textura("radier", lambda: calle.textura_cemento("radier", juntas=64), 0.95))
    _pinos_de_luz(ancho / 2 + 1.0, -5.6)
    _vereda(ancho + 6, z=-6.0, arbol=(-6.0, 43))


def casa_de_barrio():
    """Casa de ladrillo a la vista de La Matanza o Florencio Varela en su lote de 8,66 m: losa plana
    con el tanque de agua, portón de chapa para el auto, ventana con rejas y la vereda con un árbol.
    """
    ancho, fondo, alto = 8.66, 10.0, 2.8
    lad = _ladrillo()
    _caja_ladrillo("Casa", (1.0, alto / 2, fondo / 2), (ancho - 2.0, alto, fondo), lad)
    c.caja("Losa", (1.0, alto + 0.12, fondo / 2), (ancho - 1.9, 0.24, fondo + 0.1), _m("losa", (0.70, 0.69, 0.66), 0.95))
    c.caja("Dintel", (1.0, alto - 0.15, -0.02), (ancho - 2.0, 0.3, 0.06), _m("hormigon", (0.66, 0.65, 0.62), 0.95))
    calle._puerta(-0.9, 0, ancho=0.9, color=(0.40, 0.26, 0.18))
    calle._ventana(2.3, 1.45, 0, 1.8, 1.2, rejas=True)
    # El garaje al costado: portón de chapa gris y el pasillo hasta el fondo.
    chapa = _m("porton_chapa", (0.48, 0.50, 0.52), 0.55)
    c.caja("Porton del garaje", (-ancho / 2 + 1.0, 1.1, -0.05), (2.0, 2.2, 0.05), chapa)
    for k in range(9):
        c.caja("Pliegue del porton", (-ancho / 2 + 0.15 + k * 0.22, 1.1, -0.09), (0.03, 2.2, 0.02), _m("porton_chapa_sombra", (0.38, 0.40, 0.42), 0.55))
    c.caja("Techito del garaje", (-ancho / 2 + 1.0, 2.35, 1.5), (2.2, 0.06, 3.0), calle._con_textura("zinc", calle.textura_zinc, 0.45))
    _tanque(2.5, alto + 0.24, 6.0)
    c.caja("Antena", (-0.5, alto + 1.2, 7.0), (0.04, 2.0, 0.04), _m("fierro_escalera", (0.16, 0.16, 0.17), 0.5))
    _medianeras(ancho, 3.3, fondo)
    _vereda(ancho + 6.0, z=-0.1, arbol=(ancho / 2 + 1.6, 47))


# ------------------------------------------------------------------ clase media

def _edificio_entre_medianeras(pisos, alto_piso, ancho, fondo, fachada, vidrio, balcones, nombre):
    alto = pisos * alto_piso
    muro = _m("fachada_" + nombre, fachada, 0.8)
    c.caja("Edificio", (0, alto / 2, fondo / 2), (ancho, alto, fondo), muro)
    ventanal = _m("ventanal_" + nombre, vidrio, 0.12)
    for p in range(1, pisos):
        y = p * alto_piso
        c.caja("Ventanal", (0, y + 1.25, -0.02), (ancho - 1.4, 1.9, 0.04), ventanal)
        balcones(y)
    c.caja("Terraza", (0, alto + 0.55, fondo / 2 + 2.0), (ancho - 1.0, 1.1, fondo - 6.0), muro)
    _medianeras(ancho, alto, fondo)
    return alto


def dos_ambientes():
    """Edificio entre medianeras de Caballito, 10 pisos en un lote de 8,66 m: un 2 ambientes de
    50 m² al frente por piso, balcón corrido con baranda de fierro, planta baja con la puerta de
    vidrio y un local, y las casas bajas de al lado (el barrio se fue construyendo de a una).
    """
    ancho, fondo = 8.66, 22.0
    alto = _edificio_entre_medianeras(10, 2.7, ancho, fondo, (0.84, 0.82, 0.78), (0.32, 0.42, 0.48),
                                      lambda y: _balcon_fierro(0, y, 0, ancho - 0.6, fondo=1.1), "dos_ambientes")
    c.caja("Puerta de vidrio", (-1.8, 1.25, -0.05), (1.4, 2.5, 0.06), _m("vidrio_hall", (0.30, 0.38, 0.42), 0.1))
    c.caja("Local", (1.6, 1.4, -0.05), (4.0, 2.6, 0.06), _m("vidriera_local", (0.38, 0.44, 0.46), 0.15))
    c.caja("Persiana del local", (1.6, 2.6, -0.1), (4.0, 0.4, 0.06), _m("persiana", (0.60, 0.60, 0.58), 0.6))
    for lado in (-1, 1):
        c.caja("Casa vecina", (lado * (ancho / 2 + 4.53), 4.0, 8.0), (8.66, 8.0, 16.0), _m("casa_vecina_%d" % (lado + 1), (0.80, 0.74, 0.66) if lado < 0 else (0.72, 0.70, 0.66), 0.9))
        calle._ventana(lado * (ancho / 2 + 4.53), 5.6, 0, 1.2, 1.6, rejas=False)
    _vereda(ancho + 18.0, z=-0.1, arbol=(-2.6, 53))


def ph():
    """PH de Caballito: detrás de una fachada de casa chorizo de los años 30 (revoque, molduras y
    balcón de fierro arriba) sale el pasillo largo al aire libre, con plantas, hasta las unidades
    del fondo. La puerta de reja del pasillo queda abierta. Sin expensas.
    """
    ancho, fondo, alto = 8.66, 14.0, 7.0
    revoque = _m("revoque_ph", (0.82, 0.76, 0.66), 0.9)
    moldura = _m("moldura_ph", (0.90, 0.86, 0.78), 0.85)
    # La fachada: el frente con la casa de adelante a la derecha y el pasillo a la izquierda.
    c.caja("Casa de adelante", (1.0, alto / 2, fondo / 2), (ancho - 2.0, alto, fondo), revoque, bisel=0.02)
    c.caja("Muro del pasillo", (-ancho / 2 + 1.0, alto / 2, 0.15), (2.0, alto, 0.3), revoque)
    c.caja("Cornisa", (0, alto - 0.2, -0.1), (ancho + 0.2, 0.3, 0.3), moldura)
    c.caja("Cornisa media", (0, 3.4, -0.06), (ancho, 0.18, 0.16), moldura)
    for x in (1.0, 3.2):
        calle._ventana(x, 1.6, 0, 1.1, 1.9, rejas=True)
        c.caja("Moldura ventana", (x, 2.7, -0.08), (1.4, 0.2, 0.1), moldura)
        calle._ventana(x, 5.0, 0, 1.0, 2.0, rejas=False)
        _balcon_fierro(x, 3.95, 0, 1.4, fondo=0.5)
    # La puerta alta del pasillo (de hierro y vidrio) abierta: se ve el pasillo hasta el fondo.
    c.caja("Hueco del pasillo", (-ancho / 2 + 1.0, 1.4, 0.0), (1.3, 2.8, 0.32), _m("sombra_pasillo", (0.20, 0.19, 0.18), 0.95))
    puerta = c.caja("Puerta del pasillo", (-ancho / 2 + 0.25, 1.4, -0.55), (0.06, 2.8, 1.2), _m("hierro_puerta", (0.12, 0.13, 0.12), 0.5))
    pasillo = calle._con_textura("baldosa_pasillo", lambda: calle.textura_cemento("baldosa_pasillo", color=(0.64, 0.56, 0.48), juntas=24), 0.9)
    o = c.caja("Pasillo", (-ancho / 2 + 1.0, 0.03, fondo / 2), (1.3, 0.04, fondo), pasillo)
    c.uv_plano_arriba(o)
    hoja = _m("helecho", (0.26, 0.44, 0.26), 0.8)
    for k in range(4):
        z = 2.5 + k * 3.0
        c.cilindro("Maceta", (-ancho / 2 + 0.55, 0.2, z), 0.18, 0.4, _m("maceta_barro", (0.62, 0.36, 0.26), 0.9), lados=10)
        c.esfera("Planta", (-ancho / 2 + 0.55, 0.6, z), 0.3, hoja, escala=(1.0, 0.8, 1.0), lados=10)
    _medianeras(ancho, alto, fondo)
    _vereda(ancho + 18.0, z=-0.1, arbol=(2.2, 59))


def tres_ambientes_portero():
    """Edificio de los años 70 de Caballito, 12 pisos: fachada de revestimiento claro, balcones
    corridos con baranda de mampostería, y el hall alto de vidrio y bronce donde atiende el portero
    (su escritorio se ve desde la vereda).
    """
    ancho, fondo = 12.0, 24.0

    def balcones(y):
        losa = _m("losa_balcon", (0.80, 0.79, 0.76), 0.85)
        c.caja("Balcon corrido", (0, y, -0.6), (ancho - 0.4, 0.14, 1.2), losa)
        c.caja("Baranda de material", (0, y + 0.5, -1.18), (ancho - 0.4, 0.9, 0.1), _m("baranda_material", (0.88, 0.86, 0.80), 0.85))

    _edificio_entre_medianeras(12, 2.7, ancho, fondo, (0.78, 0.74, 0.66), (0.30, 0.36, 0.40), balcones, "tres_ambientes")
    bronce = _m("bronce", (0.62, 0.48, 0.26), 0.3)
    c.caja("Hall vidriado", (-1.5, 1.5, -0.05), (5.0, 3.0, 0.06), _m("vidrio_hall", (0.30, 0.38, 0.42), 0.1))
    for x in (-4.0, -1.5, 1.0):
        c.caja("Marco de bronce", (x, 1.5, -0.1), (0.08, 3.0, 0.06), bronce)
    c.caja("Escritorio del portero", (-2.5, 0.5, 1.2), (1.4, 1.0, 0.6), _m("madera_portero", (0.38, 0.26, 0.18), 0.6))
    c.caja("Garaje", (3.8, 1.2, -0.05), (3.0, 2.4, 0.06), _m("porton_garage", (0.28, 0.28, 0.30), 0.5))
    _vereda(ancho + 14.0, z=-0.1, arbol=(-4.4, 61))


# ------------------------------------------------------------------ clase alta

def depto_amenities():
    """Torre nueva de Palermo, 16 pisos: fachada blanca con balcones aterrazados de vidrio,
    jardineras, planta baja alta con seguridad las 24 horas, y en la terraza la pileta, el
    solárium y el gimnasio vidriado (los amenities que se ven desde la calle).
    """
    pisos, alto_piso = 16, 2.8
    ancho, fondo = 17.32, 26.0
    alto = pisos * alto_piso
    blanco = _m("torre_blanca", (0.94, 0.94, 0.92), 0.7)
    c.caja("Torre", (0, alto / 2, fondo / 2), (ancho, alto, fondo), blanco)
    vidrio = _m("vidrio_torre", (0.26, 0.34, 0.40), 0.08)
    for p in range(1, pisos):
        y = p * alto_piso
        c.caja("Ventanal", (0, y + 1.3, -0.02), (ancho - 1.0, 2.2, 0.04), vidrio)
        c.caja("Balcon aterrazado", (0, y, -0.9), (ancho - 0.6, 0.18, 1.8), blanco)
        c.caja("Baranda de vidrio", (0, y + 0.55, -1.78), (ancho - 0.6, 1.0, 0.03), _m("vidrio_baranda", (0.55, 0.66, 0.70), 0.1))
        if p % 2 == 0:
            c.caja("Jardinera", (-ancho / 2 + 1.2, y + 0.4, -1.4), (1.6, 0.5, 0.5), _m("jardinera", (0.30, 0.30, 0.31), 0.7))
            c.esfera("Plantas", (-ancho / 2 + 1.2, y + 0.8, -1.4), 0.4, _m("follaje_balcon", (0.28, 0.46, 0.28), 0.8), escala=(2.0, 0.6, 0.6), lados=10)
    # La terraza con los amenities.
    c.caja("Gimnasio vidriado", (-4.0, alto + 1.5, 6.0), (8.0, 3.0, 6.0), _m("vidrio_gimnasio", (0.36, 0.46, 0.50), 0.1))
    c.caja("Borde de la pileta", (3.5, alto + 0.25, 3.5), (6.5, 0.5, 3.5), _m("piedra_pileta", (0.86, 0.84, 0.80), 0.8))
    c.caja("Agua de la pileta", (3.5, alto + 0.45, 3.5), (6.0, 0.12, 3.0), _m("agua_pileta", (0.32, 0.64, 0.74), 0.05))
    c.caja("Deck", (3.5, alto + 0.05, 7.0), (6.5, 0.1, 3.0), _m("deck", (0.56, 0.40, 0.28), 0.7))
    c.caja("Baranda de la terraza", (0, alto + 0.6, -0.02), (ancho, 1.1, 0.04), _m("vidrio_baranda", (0.55, 0.66, 0.70), 0.1))
    # Planta baja: hall alto con la garita de seguridad y la rampa a las cocheras.
    c.caja("Hall", (-2.0, 1.8, -0.06), (7.0, 3.6, 0.06), _m("vidrio_hall", (0.30, 0.38, 0.42), 0.1))
    c.caja("Mostrador de seguridad", (-3.5, 0.55, 1.5), (2.2, 1.1, 0.7), _m("madera_clara", (0.70, 0.56, 0.40), 0.6))
    c.caja("Porton de cocheras", (5.5, 1.2, -0.05), (3.5, 2.4, 0.06), _m("porton_garage", (0.22, 0.22, 0.24), 0.5))
    _medianeras(ancho, alto, fondo)
    _vereda(ancho + 12.0, z=-0.1, arbol=(1.8, 67))


def ph_reciclado():
    """PH reciclado de Palermo Soho: la fachada antigua pintada de blanco, puerta de madera nueva,
    ventanales donde antes había persianas, y arriba la terraza con deck, pérgola y plantas.
    """
    ancho, fondo, alto = 8.66, 16.0, 6.6
    blanco = _m("blanco_ph", (0.95, 0.94, 0.91), 0.85)
    c.caja("Casa", (0, alto / 2, fondo / 2), (ancho, alto, fondo), blanco, bisel=0.02)
    c.caja("Cornisa", (0, alto - 0.15, -0.08), (ancho + 0.2, 0.3, 0.2), _m("moldura_ph_blanca", (0.98, 0.97, 0.95), 0.8))
    madera = c.material("puerta_madera_ph", (1, 1, 1), aspereza=0.6, textura=c.textura_madera("puerta_madera_ph", (0.60, 0.42, 0.28), (0.42, 0.28, 0.18), semilla=29, vertical=True))
    p = c.caja("Puerta de madera", (-2.6, 1.4, -0.05), (1.4, 2.8, 0.08), madera)
    c.uv_cubo(p, 0.5)
    vidrio = _m("ventanal_ph", (0.28, 0.36, 0.40), 0.1)
    fierro = _m("fierro_negro", (0.13, 0.13, 0.14), 0.5)
    c.caja("Ventanal de abajo", (1.6, 1.5, -0.03), (3.6, 2.4, 0.04), vidrio)
    c.caja("Ventanal de arriba", (0.0, 4.6, -0.03), (5.0, 2.2, 0.04), vidrio)
    for x in (-0.2, 1.6, 3.4):
        c.caja("Parante negro", (x, 1.5, -0.06), (0.05, 2.4, 0.04), fierro)
    _balcon_fierro(0, 3.5, 0, 5.4, fondo=0.6)
    # La terraza: deck, pérgola de madera con una enredadera y macetas grandes.
    c.caja("Deck", (0, alto + 0.05, 4.0), (ancho - 0.4, 0.1, 7.0), _m("deck", (0.56, 0.40, 0.28), 0.7))
    c.caja("Baranda de la terraza", (0, alto + 0.55, 0.5), (ancho, 1.0, 0.04), _m("vidrio_baranda", (0.55, 0.66, 0.70), 0.1))
    pergola = _m("pergola", (0.46, 0.34, 0.24), 0.7)
    for x in (-3.0, 3.0):
        for z in (2.0, 6.0):
            c.caja("Poste de la pergola", (x, alto + 1.25, z), (0.12, 2.4, 0.12), pergola)
    for k in range(7):
        c.caja("Viga de la pergola", (-3.0 + k * 1.0, alto + 2.5, 4.0), (0.08, 0.14, 4.4), pergola)
    c.esfera("Enredadera", (-2.0, alto + 2.6, 4.0), 0.9, _m("follaje_balcon", (0.28, 0.46, 0.28), 0.8), escala=(1.8, 0.35, 2.0), lados=12)
    for x in (2.8, -3.4):
        c.cilindro("Maceta grande", (x, alto + 0.4, 1.2), 0.3, 0.7, _m("maceta_gris", (0.40, 0.40, 0.40), 0.7), lados=12)
        c.esfera("Planta", (x, alto + 1.1, 1.2), 0.45, _m("follaje_balcon", (0.28, 0.46, 0.28), 0.8), lados=12)
    _medianeras(ancho, alto, fondo)
    _vereda(ancho + 18.0, z=-0.1, arbol=(2.6, 71))


def casona():
    """Casona de estilo francés de Palermo Chico (350 m², 4 dormitorios): tres pisos de piedra París
    con mansarda de pizarra y lucarnas, balcones de fierro forjado, jardín adelante tras una reja
    negra alta, y la entrada de autos.
    """
    ancho, fondo, alto = 14.0, 13.0, 8.4
    piedra = _m("piedra_paris", (0.84, 0.80, 0.70), 0.85)
    c.caja("Casona", (0, alto / 2, fondo / 2 + 6.0), (ancho, alto, fondo), piedra, bisel=0.03)
    for y in (2.9, 5.7):
        c.caja("Cornisa", (0, y, 5.94), (ancho + 0.2, 0.2, 0.16), _m("cornisa_piedra", (0.90, 0.86, 0.78), 0.8))
    # La mansarda de pizarra con sus lucarnas.
    pizarra = _m("pizarra", (0.24, 0.26, 0.30), 0.6)
    m = c.caja("Mansarda", (0, alto + 1.3, fondo / 2 + 6.3), (ancho, 2.6, fondo - 0.6), pizarra, ahusado=0.8)
    for x in (-4.5, 0.0, 4.5):
        c.caja("Lucarna", (x, alto + 1.4, 5.7), (1.4, 1.8, 1.0), piedra)
        c.caja("Vidrio lucarna", (x, alto + 1.3, 5.18), (0.9, 1.2, 0.04), _m("vidrio_ventana", (0.32, 0.42, 0.48), 0.1))
    for fila, y in enumerate((1.6, 4.3, 7.1)):
        for x in (-5.0, -2.5, 2.5, 5.0):
            calle._ventana(x, y, 6.0, 1.2, 2.0 if fila < 2 else 1.6, rejas=False)
            if fila == 1:
                _balcon_fierro(x, 3.3, 6.0, 1.6, fondo=0.5)
    c.caja("Portal", (0, 1.6, 5.9), (2.2, 3.2, 0.2), _m("puerta_casona", (0.20, 0.16, 0.12), 0.5))
    c.caja("Escalinata", (0, 0.15, 5.2), (3.6, 0.3, 1.2), _m("marmol", (0.90, 0.89, 0.86), 0.4))
    # El jardín de adelante con su camino de piedra y la reja alta negra.
    verde = calle._con_textura("pasto_jardin_casona", lambda: calle.textura_pasto("pasto_jardin_casona"), 0.95)
    o = c.caja("Jardin", (2.0, 0.02, 2.6), (ancho - 4.0, 0.04, 5.2), verde)
    c.uv_plano_arriba(o)
    c.caja("Camino de piedra", (0, 0.05, 2.6), (1.6, 0.03, 5.2), _m("marmol", (0.90, 0.89, 0.86), 0.4))
    c.caja("Entrada de autos", (-ancho / 2 + 1.6, 0.04, 2.6), (3.0, 0.04, 5.2), _m("adoquin", (0.52, 0.50, 0.47), 0.9))
    hoja = _m("seto", (0.22, 0.38, 0.22), 0.85)
    c.caja("Seto", (3.5, 0.5, 0.6), (6.0, 1.0, 0.6), hoja)
    calle.arbol(5.5, 3.5, semilla=73, alto=2.2, mostrar_raiz=False)
    calle.reja(0.0, ancho + 0.4, alto=2.2, porton=-ancho / 2 + 1.6, color=(0.08, 0.08, 0.09))
    _vereda(ancho + 10.0, z=-0.2, arbol=(-3.0, 79))


# ------------------------------------------------------------------ Buenos Aires

def ciudad_buenos_aires():
    """Maqueta de Buenos Aires para el mapa de Dónde vives, vista desde el oeste: la Ciudad plana
    hasta el Río de la Plata al fondo, las torres de Palermo junto al río, los edificios medianos
    de Caballito al centro, la avenida General Paz que la rodea y, adelante, el conurbano de casas
    bajas: La Matanza a la izquierda y Florencio Varela al sur, del otro lado del Riachuelo.
    Escala de maqueta: 1 unidad = 100 m.
    """
    rng = np.random.default_rng(83)
    c.caja("Llanura", (0, -0.05, 0), (64, 0.1, 44), _m("llanura", (0.60, 0.60, 0.54), 0.95))
    c.caja("Rio de la Plata", (0, 0.0, 17.0), (64, 0.06, 10.0), _m("rio_de_la_plata", (0.47, 0.40, 0.30), 0.3))
    techos = [_m("techo_conurbano_%d" % k, col, 0.85) for k, col in enumerate(((0.64, 0.38, 0.28), (0.62, 0.34, 0.26), (0.66, 0.64, 0.60), (0.56, 0.54, 0.50)))]
    medianos = [_m("edificio_ba_%d" % k, col, 0.85) for k, col in enumerate(((0.84, 0.80, 0.72), (0.78, 0.76, 0.70), (0.72, 0.68, 0.62)))]
    torres = [_m("torre_ba_%d" % k, col, 0.25) for k, col in enumerate(((0.90, 0.90, 0.88), (0.44, 0.52, 0.58), (0.36, 0.44, 0.50)))]
    verde = _m("parques_ba", (0.34, 0.48, 0.30), 0.9)
    for ix in range(-14, 15):
        for iz in range(-10, 6):
            x, z = ix * 2.1, iz * 2.0
            ciudad = (x - 6.0) ** 2 / 15.0 ** 2 + (z - 6.0) ** 2 / 11.0 ** 2 < 1.0
            palermo = ciudad and x > 6.0 and z > 4.0
            if palermo and rng.random() < 0.12:
                # Los bosques de Palermo, junto al río.
                c.caja("Parque", (x, 0.03, z), (1.9, 0.06, 1.8), verde)
                continue
            if palermo:
                for k in range(2):
                    if rng.random() < 0.8:
                        alto = rng.uniform(1.5, 5.0)
                        c.caja("Torre", (x - 0.45 + k * 0.9, alto / 2, z + rng.uniform(-0.3, 0.3)), (0.6, alto, 0.6), torres[int(rng.integers(3))])
            elif ciudad:
                # La cuadrícula porteña: manzanas cuadradas llenas de edificios entre medianeras.
                for k in range(4):
                    alto = rng.uniform(0.3, 1.6) if rng.random() < 0.6 else 0.25
                    c.caja("Edificio", (x - 0.5 + (k % 2) * 1.0, alto / 2, z - 0.45 + (k // 2) * 0.9), (0.85, alto, 0.75), medianos[int(rng.integers(3))])
            else:
                # El conurbano: casas bajas en lotes angostos, algún monoblock.
                if rng.random() < 0.05:
                    c.caja("Monoblock", (x, 0.6, z), (1.6, 1.2, 0.6), _m("monoblock_maqueta", (0.58, 0.34, 0.26), 0.9))
                    continue
                for k in range(3):
                    c.caja("Casas", (x, 0.12, z - 0.55 + k * 0.55), (1.7, 0.24, 0.4), techos[int(rng.integers(4))])
    # La General Paz y el Riachuelo, el límite de la Ciudad; y la autopista hacia el sur.
    asfalto = _m("avenida", (0.34, 0.34, 0.35), 0.95)
    for k in range(24):
        ang = np.pi + k * np.pi / 23
        r = c.caja("General Paz", (6.0 + 15.6 * np.cos(ang), 0.02, 6.0 + 11.6 * np.sin(ang)), (2.3, 0.03, 0.3), asfalto)
        c.girar_y(r, float(np.degrees(ang)) + 90)
    rio = _m("riachuelo", (0.36, 0.38, 0.32), 0.6)
    for k in range(10):
        c.caja("Riachuelo", (8.0 + k * 1.9, 0.02, -4.5 - k * 0.15), (2.0, 0.04, 0.45), rio)
    c.caja("Autopista al sur", (14.0, 0.015, -12.0), (0.4, 0.03, 16.0), asfalto)

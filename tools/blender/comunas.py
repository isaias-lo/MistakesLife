"""Lo que hace distinta la calle de cada comuna de Santiago (D7a-5d, NeighborhoodBuilder.cs).

- La Pintana: la feria libre (barrio.feria).
- Puente Alto: la entrada del metro (barrio.metro).
- Maipú: el supermercado (barrio.supermercado).
- Las Condes: el mall (barrio.mall).

Van en la vereda del frente, al sur de la calle: miran hacia +z, como el colegio y el almacén.
Medidas reales en metros, en coordenadas de Unity desde el ancla (el centro de lo que ocupan en
el suelo). Los letreros no llevan marcas reales. Sin amarillo: ese color es solo del jugador.

La cámara del barrio los mira desde el sur y desde arriba: un edificio alto pegado a la vereda
taparía la vereda, el paradero y la calle. Por eso el supermercado y el mall van retirados de la
calle, con su estacionamiento o su explanada adelante (como son de verdad), y llevan detalle en
el techo y en la espalda.
"""

import bpy
from mathutils import Vector

import barrio as br
import calle
import comun as c
import papeles as p


def _m(nombre, color, aspereza=0.8):
    return br.mat(nombre, color, aspereza)


def _letrero(nombre, centro, tamano, fondo, renglon=(0.97, 0.96, 0.93), semilla=3):
    """Un letrero de frente con franjas claras en vez de letras (sin marcas reales)."""
    cartel = p.hoja(64, 384, fondo, grano=0)
    p.renglones(cartel, 0.3, 0.7, 0.12, 0.88, renglon, semilla, paso=0.4, grueso=0.7)
    o = c.caja(nombre, centro, tamano, c.material("letrero_" + nombre.lower().replace(" ", "_"), (1, 1, 1), 0.5, textura=p.imagen("letrero_" + nombre.lower().replace(" ", "_"), cartel)))
    c.uv_plano_frente(o)
    return o


def _retirar(metros):
    """Corre hacia atrás (-z) todo lo armado hasta ahora: deja lugar adelante para el estacionamiento o la explanada."""
    for obj in bpy.context.scene.objects:
        obj.location = Vector(obj.location) + Vector(c.unity(0, 0, -metros))


# ------------------------------------------------------------------ feria libre

_TOLDOS = [(0.20, 0.38, 0.62), (0.80, 0.30, 0.24), (0.22, 0.50, 0.36), (0.88, 0.52, 0.22)]
_VERDURAS = [
    ((0.78, 0.18, 0.14), "tomates"), ((0.36, 0.60, 0.28), "lechugas"), ((0.90, 0.50, 0.14), "naranjas"),
    ((0.62, 0.48, 0.30), "papas"), ((0.55, 0.16, 0.30), "betarragas"), ((0.86, 0.80, 0.62), "cebollas"),
]


def _puesto(x, k):
    """Un puesto de feria: cuatro fierros, toldo de lona, mesón de tablas y cajones de fruta y verdura."""
    fierro = _m("fierro_feria", (0.30, 0.31, 0.33), 0.5)
    for dx in (-1.05, 1.05):
        c.cilindro("Fierro del puesto", (x + dx, 1.15, 1.0), 0.025, 2.3, fierro, lados=6)
        c.cilindro("Fierro del puesto", (x + dx, 1.0, -0.9), 0.025, 2.0, fierro, lados=6)
    toldo = c.caja("Toldo", (x, 2.2, 0.1), (2.4, 0.04, 2.3), _m("toldo_feria_%d" % (k % len(_TOLDOS)), _TOLDOS[k % len(_TOLDOS)], 0.85))
    c.girar_x(toldo, -8)
    c.caja("Cenefa del toldo", (x, 2.22, 1.24), (2.4, 0.22, 0.02), _m("toldo_feria_%d" % (k % len(_TOLDOS)), _TOLDOS[k % len(_TOLDOS)], 0.85))
    tabla = calle._con_textura("tabla_feria", lambda: c.textura_madera("tabla_feria", (0.66, 0.52, 0.36), (0.44, 0.32, 0.20), semilla=5), 0.85)
    c.caja("Meson", (x, 0.82, 0.55), (2.1, 0.05, 0.95), tabla)
    for dx in (-0.9, 0.9):
        c.caja("Caballete", (x + dx, 0.4, 0.55), (0.06, 0.8, 0.8), tabla)
    # Cajones sobre el mesón, cada uno con lo suyo, y montones redondeados encima.
    for i in range(3):
        color, nombre = _VERDURAS[(k * 2 + i) % len(_VERDURAS)]
        cx = x - 0.68 + i * 0.68
        c.caja("Cajon", (cx, 0.93, 0.6), (0.6, 0.16, 0.42), _m("cajon_feria", (0.74, 0.62, 0.44), 0.9))
        br.esfera("Monton de " + nombre, (cx, 0.99, 0.6), 0.27, _m("feria_" + nombre, color, 0.7), escala=(1.0, 0.42, 0.72), detalle=1)
    # Cajones y un saco en el suelo, atrás del puesto.
    c.caja("Cajon apilado", (x - 0.5, 0.14, -0.5), (0.6, 0.28, 0.42), _m("cajon_feria", (0.74, 0.62, 0.44), 0.9))
    c.caja("Cajon apilado", (x - 0.5, 0.42, -0.5), (0.6, 0.28, 0.42), _m("cajon_feria", (0.74, 0.62, 0.44), 0.9))
    br.esfera("Saco de papas", (x + 0.55, 0.3, -0.45), 0.32, _m("saco", (0.70, 0.60, 0.44), 0.95), escala=(0.8, 1.0, 0.7), detalle=1)
    # La pesa colgando del fierro.
    c.cilindro("Pesa", (x + 0.8, 1.55, 1.0), 0.13, 0.05, _m("pesa", (0.85, 0.86, 0.84), 0.4), eje="z", lados=12)
    c.cilindro("Plato de la pesa", (x + 0.8, 1.2, 1.0), 0.16, 0.02, fierro, lados=12)


def feria():
    """Feria libre de La Pintana: cuatro puestos con toldos de lona, cajones de fruta y verdura, y un carrito.
    Ocupa 10,6 m de ancho; los puestos atienden hacia la calle (+z)."""
    asfalto = c.caja("Suelo de la feria", (0, 0.015, 0), (10.6, 0.03, 5.6), c.material("suelo_feria", (1, 1, 1), 0.95, textura=calle.textura_cemento("suelo_feria", color=(0.48, 0.48, 0.49))))
    c.uv_plano_arriba(asfalto)
    for k in range(4):
        _puesto(-3.9 + k * 2.6, k)
    # Carrito de feria (el de dos ruedas) esperando frente a un puesto.
    tela = c.material("tela_carrito", (1, 1, 1), 0.9, textura=c.textura_tela("tela_carrito", (0.22, 0.30, 0.52), rayas=None))
    c.caja("Bolso del carrito", (1.6, 0.52, 2.1), (0.34, 0.6, 0.26), tela, bisel=0.03)
    for dx in (-0.16, 0.16):
        c.cilindro("Rueda del carrito", (1.6 + dx, 0.1, 2.02), 0.1, 0.04, _m("goma", (0.12, 0.12, 0.13), 0.9), eje="x", lados=10)
    c.cilindro("Mango del carrito", (1.6, 0.75, 1.96), 0.012, 0.75, _m("fierro_feria", (0.30, 0.31, 0.33), 0.5), lados=6)
    # Cajas vacías apiladas al final de la feria.
    for i in range(3):
        c.caja("Caja vacia", (4.9, 0.14 + i * 0.28, -1.6), (0.6, 0.28, 0.42), _m("cajon_feria", (0.74, 0.62, 0.44), 0.9))


# ------------------------------------------------------------------ metro

def metro():
    """Entrada de una estación de metro (Puente Alto): la escalera que baja entre muros, techo de
    vidrio y el tótem rojo con el rombo. Ocupa 4 m de ancho y 6 de fondo; se entra desde la calle (+z)."""
    hormigon = c.material("hormigon_metro", (1, 1, 1), 0.9, textura=calle.textura_cemento("hormigon_metro", color=(0.66, 0.66, 0.65)))
    radier = c.caja("Radier del metro", (0, 0.02, 0), (4.0, 0.04, 6.0), c.material("radier", (1, 1, 1), 0.95, textura=calle.textura_cemento("radier", juntas=64)))
    c.uv_plano_arriba(radier)
    for x in (-1.3, 1.3):
        c.caja("Muro de la escalera", (x, 0.55, -0.4), (0.2, 1.1, 4.4), hormigon, bisel=0.01)
        c.cilindro("Pasamanos", (x * 0.86, 1.0, -0.4), 0.025, 4.2, _m("acero_metro", (0.72, 0.73, 0.74), 0.3), eje="z", lados=8)
    c.caja("Muro del fondo", (0, 0.55, -2.6), (2.8, 1.1, 0.2), hormigon, bisel=0.01)
    # La boca de la escalera: peldaños que bajan hacia el fondo y la oscuridad del túnel.
    for k in range(7):
        c.caja("Peldano", (0, -0.02 - k * 0.04, 1.5 - k * 0.5), (2.4, 0.04, 0.5), _m("peldano_metro", (0.40 - k * 0.04, 0.40 - k * 0.04, 0.41 - k * 0.04), 0.9))
    c.caja("Fondo oscuro", (0, 0.03, -0.4), (2.38, 0.02, 4.2), _m("boca_metro", (0.10, 0.10, 0.11), 0.95))
    # Techo de vidrio sobre fierros.
    acero = _m("acero_metro", (0.72, 0.73, 0.74), 0.3)
    for x in (-1.3, 1.3):
        for z in (-2.4, 1.6):
            c.cilindro("Pilar del techo", (x, 1.85, z), 0.05, 1.5, acero, lados=8)
    c.caja("Techo de vidrio", (0, 2.65, -0.4), (3.1, 0.05, 4.6), _m("vidrio_metro", (0.62, 0.74, 0.78), 0.05))
    c.caja("Borde del techo", (0, 2.65, 1.92), (3.1, 0.14, 0.05), _m("rojo_metro", (0.80, 0.14, 0.14), 0.5))
    # Tótem: poste con el letrero rojo y un rombo blanco.
    c.caja("Totem", (1.75, 1.9, 2.4), (0.22, 3.8, 0.22), _m("totem_metro", (0.24, 0.25, 0.27), 0.5), bisel=0.01)
    c.caja("Letrero del metro", (1.75, 4.1, 2.4), (0.9, 0.9, 0.16), _m("rojo_metro", (0.80, 0.14, 0.14), 0.5), bisel=0.02)
    for z in (2.49, 2.31):
        rombo = c.caja("Rombo", (1.75, 4.1, z), (0.42, 0.42, 0.01), _m("blanco_metro", (0.96, 0.96, 0.95), 0.5))
        c.girar_z(rombo, 45)
    # El plano de la red junto a la entrada.
    plano = p.hoja(128, 128, (0.95, 0.95, 0.93), grano=0)
    for k, col in enumerate(((0.80, 0.14, 0.14), (0.22, 0.45, 0.70), (0.25, 0.55, 0.35), (0.50, 0.30, 0.60))):
        p.rect(plano, 0.2 + k * 0.17, 0.23 + k * 0.17, 0.1, 0.9, col)
    o = c.caja("Plano de la red", (-1.3, 1.7, 2.0), (0.9, 1.0, 0.05), c.material("plano_metro", (1, 1, 1), 0.5, textura=p.imagen("plano_metro", plano)))
    c.uv_plano_frente(o)
    c.caja("Pie del plano", (-1.3, 0.6, 2.0), (0.08, 1.2, 0.05), acero)


# ------------------------------------------------------------------ supermercado

def _carros(x, z, cuantos):
    """Carros de supermercado metidos uno dentro de otro."""
    fierro = _m("carro_super", (0.74, 0.75, 0.76), 0.3)
    for k in range(cuantos):
        c.caja("Carro", (x + k * 0.28, 0.62, z), (0.5, 0.42, 0.5), fierro, bisel=0.01)
        c.caja("Manilla del carro", (x + k * 0.28 - 0.27, 0.95, z), (0.03, 0.03, 0.5), _m("manilla_carro", (0.75, 0.20, 0.18), 0.5))
        for dz in (-0.2, 0.2):
            c.cilindro("Rueda del carro", (x + k * 0.28, 0.06, z + dz), 0.06, 0.03, _m("goma", (0.12, 0.12, 0.13), 0.9), eje="z", lados=8)


def supermercado():
    """Supermercado de barrio de Maipú: galpón de 12 x 6,4 m, frente de vidrio, alero, letrero largo,
    carros afuera y un bicicletero. La entrada da a la calle (+z)."""
    muro = _m("muro_super", (0.90, 0.89, 0.85), 0.85)
    c.caja("Supermercado", (0, 2.6, -0.3), (12.0, 5.2, 5.8), muro, bisel=0.02)
    c.caja("Zocalo del super", (0, 0.3, -0.3), (12.04, 0.6, 5.84), _m("zocalo_super", (0.42, 0.44, 0.46), 0.8))
    techo = c.caja("Techo del super", (0, 5.26, -0.3), (12.3, 0.12, 6.1), c.material("zinc", (1, 1, 1), 0.45, textura=calle.textura_zinc()))
    c.uv_plano_arriba(techo)
    # Frente de vidrio con las puertas al medio y el interior iluminado.
    c.caja("Interior del super", (0, 1.6, 2.6), (9.0, 2.6, 0.02), _m("interior_super", (0.86, 0.86, 0.80), 0.6))
    for k in range(6):
        col = [(0.75, 0.25, 0.22), (0.22, 0.45, 0.30), (0.85, 0.85, 0.82), (0.25, 0.35, 0.60), (0.80, 0.50, 0.25)][k % 5]
        c.caja("Gondola", (-3.75 + k * 1.5, 1.0, 2.62), (1.1, 1.4, 0.02), _m("producto_%d" % (k % 5), col, 0.6))
    c.caja("Vidrio del super", (0, 1.6, 2.66), (9.0, 2.6, 0.03), _m("vidrio_super", (0.62, 0.76, 0.82), 0.05))
    marco = _m("marco_super", (0.30, 0.31, 0.33), 0.5)
    for x in (-4.5, -3.0, -1.0, 1.0, 3.0, 4.5):
        c.caja("Marco del vidrio", (x, 1.6, 2.68), (0.08, 2.6, 0.06), marco)
    c.caja("Dintel", (0, 2.94, 2.68), (9.1, 0.1, 0.06), marco)
    c.caja("Alero", (0, 3.2, 3.0), (10.0, 0.14, 0.9), _m("alero_super", (0.20, 0.42, 0.34), 0.6), bisel=0.02)
    _letrero("Letrero del super", (0, 4.2, 2.63), (8.0, 1.0, 0.08), (0.20, 0.42, 0.34), semilla=5)
    # Afiches de ofertas en el muro, a los lados del vidrio.
    for i, x in enumerate((-5.3, 5.3)):
        aviso = p.hoja(96, 64, (0.97, 0.96, 0.90), semilla=i, grano=0)
        p.rect(aviso, 0.0, 0.3, 0.0, 1.0, (0.78, 0.16, 0.14))
        p.renglones(aviso, 0.42, 0.9, 0.12, 0.88, (0.25, 0.25, 0.3), 4 + i, paso=0.16, grueso=0.5)
        o = c.caja("Afiche de oferta", (x, 1.7, 2.62), (0.9, 1.3, 0.02), c.material("afiche_super_%d" % i, (1, 1, 1), 0.9, textura=p.imagen("afiche_super_%d" % i, aviso)))
        c.uv_plano_frente(o)
    # Atrás (lo que se ve desde la cámara del barrio): el andén de carga, la cortina y los equipos del techo.
    cortina = _m("cortina_metalica", (0.62, 0.63, 0.64), 0.4)
    c.caja("Cortina de carga", (-3.0, 1.7, -3.22), (3.0, 2.8, 0.04), cortina)
    for k in range(9):
        c.caja("Lama de la cortina", (-3.0, 0.5 + k * 0.3, -3.25), (3.0, 0.03, 0.02), _m("lama_cortina", (0.48, 0.49, 0.50), 0.4))
    c.caja("Anden de carga", (-3.0, 0.45, -3.9), (3.6, 0.9, 1.3), _m("zocalo_super", (0.42, 0.44, 0.46), 0.8), bisel=0.02)
    calle._puerta(2.2, -3.2, color=(0.40, 0.42, 0.45))
    for x in (0.0, 4.2):
        calle._ventana(x, 3.6, -3.2, 1.6, 0.7, frente=-1, rejas=True)
    c.caja("Franja del super", (0, 4.75, -3.21), (12.0, 0.5, 0.03), _m("alero_super", (0.20, 0.42, 0.34), 0.6))
    for x in (-3.5, 0.5, 4.0):
        c.caja("Equipo de frio", (x, 5.62, -1.0), (1.5, 0.6, 1.0), _m("equipo_techo", (0.80, 0.81, 0.80), 0.5), bisel=0.03)
        c.cilindro("Ventilador del equipo", (x, 5.93, -1.0), 0.36, 0.03, _m("ventilador_techo", (0.28, 0.29, 0.31), 0.5), lados=14)
    for k in range(4):
        c.caja("Tragaluz", (-4.2 + k * 2.8, 5.34, 1.2), (1.6, 0.05, 0.9), _m("vidrio_super", (0.62, 0.76, 0.82), 0.05))
    radier = c.caja("Vereda del super", (0, 0.02, 2.95), (12.0, 0.04, 0.6), c.material("radier", (1, 1, 1), 0.95, textura=calle.textura_cemento("radier", juntas=64)))
    c.uv_plano_arriba(radier)
    _carros(-5.6, 2.95, 5)
    # Bicicletero con dos bicicletas apoyadas (solo los marcos y las ruedas).
    for k in range(3):
        c.cilindro("Arco del bicicletero", (4.3 + k * 0.5, 0.4, 2.95), 0.02, 0.8, marco, lados=6)
    for k, col in enumerate(((0.22, 0.45, 0.70), (0.78, 0.20, 0.20))):
        x = 4.45 + k * 0.5
        for dz in (-0.2, 0.2):
            c.cilindro("Rueda de bicicleta", (x, 0.33, 2.95 + dz * 2.2), 0.3, 0.03, _m("goma", (0.12, 0.12, 0.13), 0.9), eje="x", lados=14)
        c.caja("Marco de bicicleta", (x, 0.6, 2.95), (0.03, 0.05, 0.9), _m("bici_%d" % k, col, 0.4))
        c.caja("Asiento de bicicleta", (x, 0.85, 2.75), (0.08, 0.04, 0.22), _m("goma", (0.12, 0.12, 0.13), 0.9))


    # Retirado de la calle: adelante queda el estacionamiento, con sus líneas.
    _retirar(3.0)
    losa = c.caja("Estacionamiento", (0, 0.015, 1.7), (12.0, 0.03, 3.0), c.material("suelo_feria", (1, 1, 1), 0.95, textura=calle.textura_cemento("suelo_feria", color=(0.48, 0.48, 0.49))))
    c.uv_plano_arriba(losa)
    for k in range(5):
        c.caja("Linea del estacionamiento", (-5.0 + k * 2.5, 0.035, 1.9), (0.1, 0.006, 2.4), _m("linea_estacionamiento", (0.93, 0.93, 0.90), 0.8))


# ------------------------------------------------------------------ mall

def mall():
    """Mall de Las Condes: dos pisos, 16 m de frente a la calle (+z), fachada de vidrio con piedra
    clara, entrada con marquesina, vitrinas y letrero. Va retirado de la calle, con una explanada de
    baldosas, maceteros y bancas adelante."""
    piedra = c.material("piedra_mall", (1, 1, 1), 0.8, textura=calle.textura_cemento("piedra_mall", color=(0.86, 0.84, 0.79)))
    cuerpo = c.caja("Mall", (0, 3.6, -0.3), (16.0, 7.2, 5.8), piedra, bisel=0.02)
    c.uv_cubo(cuerpo, 0.25)
    c.caja("Techo del mall", (0, 7.28, -0.3), (16.2, 0.16, 6.0), _m("techo_mall", (0.36, 0.37, 0.39), 0.7))
    vidrio = _m("vidrio_mall", (0.42, 0.58, 0.68), 0.05)
    marco = _m("marco_mall", (0.20, 0.21, 0.23), 0.5)
    # Segundo piso de vidrio continuo, con sus montantes.
    c.caja("Muro cortina", (0, 4.9, 2.62), (14.4, 2.2, 0.04), vidrio)
    for k in range(13):
        c.caja("Montante", (-7.2 + k * 1.2, 4.9, 2.65), (0.06, 2.2, 0.04), marco)
    # Primer piso: vitrinas a los lados y la entrada al medio.
    for x in (-5.0, 5.0):
        c.caja("Fondo de la vitrina", (x, 1.7, 2.6), (4.4, 2.6, 0.02), _m("fondo_vitrina", (0.92, 0.90, 0.84), 0.6))
        for k in range(3):
            col = [(0.22, 0.30, 0.52), (0.62, 0.22, 0.24), (0.30, 0.34, 0.36)][k]
            c.caja("Maniqui", (x - 1.3 + k * 1.3, 1.45, 2.63), (0.42, 1.5, 0.02), _m("maniqui_%d" % k, col, 0.7))
        c.caja("Vidrio de la vitrina", (x, 1.7, 2.67), (4.4, 2.6, 0.03), _m("vidrio_vitrina", (0.66, 0.78, 0.84), 0.05))
        c.caja("Marco de la vitrina", (x, 3.05, 2.68), (4.5, 0.1, 0.06), marco)
    c.caja("Entrada", (0, 1.5, 2.62), (3.6, 3.0, 0.02), _m("entrada_mall", (0.16, 0.17, 0.19), 0.6))
    for x in (-0.9, 0.9):
        c.caja("Puerta de vidrio", (x, 1.4, 2.66), (1.6, 2.8, 0.03), _m("vidrio_vitrina", (0.66, 0.78, 0.84), 0.05))
        c.caja("Tirador", (x * 0.12, 1.3, 2.7), (0.04, 0.9, 0.04), _m("acero_mall", (0.78, 0.79, 0.80), 0.3))
    c.caja("Marquesina", (0, 3.35, 3.1), (5.0, 0.16, 1.1), marco, bisel=0.02)
    _letrero("Letrero del mall", (0, 6.5, 2.63), (9.0, 0.8, 0.08), (0.16, 0.17, 0.19), semilla=9)
    # Atrás y arriba (lo que más se ve desde la cámara del barrio): ventanas de oficinas, el acceso de
    # servicio, el letrero y, en el techo, el tragaluz largo de la galería y los equipos de aire.
    c.caja("Ventanas de atras", (0, 4.6, -3.22), (13.0, 1.2, 0.04), vidrio)
    for k in range(11):
        c.caja("Montante", (-6.5 + k * 1.3, 4.6, -3.25), (0.06, 1.2, 0.04), marco)
    c.caja("Porton de servicio", (4.5, 1.6, -3.22), (3.2, 3.2, 0.04), _m("cortina_metalica", (0.62, 0.63, 0.64), 0.4))
    calle._puerta(-4.5, -3.2, color=(0.30, 0.31, 0.33))
    _letrero("Letrero de atras", (0, 6.4, -3.23), (7.0, 0.8, 0.08), (0.16, 0.17, 0.19), semilla=9)
    c.caja("Tragaluz de la galeria", (0, 7.5, -0.3), (11.0, 0.3, 2.0), _m("vidrio_vitrina", (0.66, 0.78, 0.84), 0.05), bisel=0.05)
    for k in range(10):
        c.caja("Nervio del tragaluz", (-4.95 + k * 1.1, 7.67, -0.3), (0.06, 0.04, 2.0), marco)
    for x in (-6.6, 6.6):
        for z in (-2.0, 1.4):
            c.caja("Equipo de aire", (x, 7.8, z), (1.6, 0.9, 1.2), _m("equipo_techo", (0.80, 0.81, 0.80), 0.5), bisel=0.03)
            c.cilindro("Ventilador del equipo", (x, 8.27, z), 0.42, 0.03, _m("ventilador_techo", (0.28, 0.29, 0.31), 0.5), lados=14)
    c.caja("Baranda del techo", (0, 7.56, -3.15), (16.0, 0.4, 0.1), piedra)
    c.caja("Baranda del techo", (0, 7.56, 2.55), (16.0, 0.4, 0.1), piedra)
    # Retirado de la calle: adelante queda la explanada, con maceteros, bancas y faroles.
    _retirar(4.0)
    baldosa = c.caja("Explanada del mall", (0, 0.02, 1.2), (16.0, 0.04, 4.0), c.material("explanada_mall", (1, 1, 1), 0.9, textura=calle.textura_cemento("explanada_mall", color=(0.80, 0.78, 0.73), juntas=24)))
    c.uv_plano_arriba(baldosa)
    for x in (-6.0, -2.4, 2.4, 6.0):
        c.caja("Macetero", (x, 0.3, 2.4), (1.4, 0.6, 0.7), _m("macetero_mall", (0.70, 0.69, 0.66), 0.85), bisel=0.02)
        br.esfera("Arbusto", (x, 0.86, 2.4), 0.48, calle._con_textura("follaje", calle.textura_follaje, 0.9), escala=(1.25, 0.7, 0.6), detalle=1)
    for x in (-4.2, 4.2):
        c.caja("Banca de piedra", (x, 0.24, 0.9), (1.8, 0.48, 0.5), _m("macetero_mall", (0.70, 0.69, 0.66), 0.85), bisel=0.02)
    for x in (-7.4, 0.0, 7.4):
        c.cilindro("Poste del farol", (x, 1.7, 1.0), 0.04, 3.4, marco, lados=8)
        br.esfera("Luz del farol", (x, 3.5, 1.0), 0.16, _m("luz_farol", (0.96, 0.95, 0.90), 0.3), detalle=1)

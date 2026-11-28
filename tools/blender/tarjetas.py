"""La tarjeta de crédito sobre la mesa (D6-2c): una por cada nivel (clásica, gold, platinum,
black), del mismo porte que una de verdad (85,6 x 54 mm), con su chip, el logo del pago sin
contacto y los números en relieve. Va al lado de la billetera, un poco girada.
"""

import math

import comun as c

# Donde queda sobre la mesa (medidas de Unity desde el ancla de la mesa) y cuánto se gira.
X, Y, Z = 0.30, 0.4408, 0.33
GIRO = 22


def _corrido(dx, dz):
    """El punto (dx, dz) de la tarjeta girada como Quaternion.Euler(0, GIRO, 0) de Unity, desde su centro."""
    r = math.radians(GIRO)
    return X + dx * math.cos(r) + dz * math.sin(r), Z - dx * math.sin(r) + dz * math.cos(r)


def _pieza(nombre, dx, dz, alto, tamano, mat):
    px, pz = _corrido(dx, dz)
    obj = c.caja(nombre, (px, alto, pz), tamano, mat)
    c.girar_y(obj, GIRO)
    return obj


def armar(nivel, color, letras, aspereza=0.3):
    """Arma la tarjeta de ese nivel: el cuerpo del color dado y las letras (números) de otro."""
    cuerpo = c.material("tarjeta_" + nivel, color, aspereza=aspereza)
    chip = c.material("chip_tarjeta_credito", (0.85, 0.70, 0.35), aspereza=0.25)
    relieve = c.material("relieve_tarjeta_" + nivel, letras, aspereza=0.35)

    tarjeta = c.caja("Tarjeta " + nivel, (X, Y, Z), (0.0856, 0.0016, 0.054), cuerpo, bisel=0.0015)
    c.girar_y(tarjeta, GIRO)
    alto = Y + 0.0011
    _pieza("Chip", -0.026, -0.006, alto, (0.012, 0.0006, 0.01), chip)
    # Los dieciséis números en relieve, en cuatro grupos.
    for grupo in range(4):
        _pieza(f"Números {grupo + 1}", -0.027 + grupo * 0.017, 0.010, alto, (0.013, 0.0005, 0.004), relieve)
    # El nombre, más chico, abajo.
    _pieza("Nombre", -0.018, 0.019, alto, (0.03, 0.0005, 0.0025), relieve)
    # Las ondas del pago sin contacto, al lado del chip.
    for onda in range(3):
        _pieza(f"Onda {onda + 1}", -0.012 + onda * 0.003, -0.006, alto, (0.0012, 0.0005, 0.006 + onda * 0.002), relieve)
    # El logo de la marca de la tarjeta, abajo a la derecha: dos círculos que se cruzan.
    for i, tono in enumerate([(0.80, 0.25, 0.20), (0.92, 0.62, 0.20)]):
        marca = c.material(f"marca_tarjeta_{i}", tono, aspereza=0.4)
        px, pz = _corrido(0.028 + i * 0.006, 0.017)
        c.cilindro(f"Marca {i + 1}", (px, alto, pz), 0.0045, 0.0005, marca, eje="y", lados=20)

"""La cubierta de "Tu mesa" en Tu dinero (dinero.mesa): cuatro tablas de madera con su veta, vistas
desde arriba. La superficie queda en y = 0; encima, el juego pone el sobre, las cuentas, el chanchito
y la tarjeta, que son los mismos modelos de la casa (MoneyTablePhoto.cs).
"""

import comun as c

ANCHO = 1.7
FONDO = 1.5
TABLAS = 4


def armar():
    alto = FONDO / TABLAS
    for i in range(TABLAS):
        claro = [(0.72, 0.53, 0.35), (0.69, 0.50, 0.32), (0.74, 0.55, 0.37), (0.70, 0.51, 0.34)][i]
        oscuro = tuple(v * 0.80 for v in claro)
        madera = c.material("tabla_mesa_%d" % i, (1, 1, 1), aspereza=0.5, textura=c.textura_madera("veta_tabla_%d" % i, claro, oscuro, semilla=21 + i, tamano=512))
        z = -FONDO / 2 + alto * (i + 0.5)
        tabla = c.caja("Tabla", (0.0, -0.02, z), (ANCHO, 0.04, alto - 0.004), madera, bisel=0.003)
        c.uv_plano_arriba(tabla)
    c.caja("Fondo entre tablas", (0.0, -0.03, 0.0), (ANCHO, 0.03, FONDO), c.material("sombra_tablas", (0.24, 0.16, 0.10), aspereza=0.9))

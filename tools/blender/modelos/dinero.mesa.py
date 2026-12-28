"""La cubierta de "Tu mesa" en Tu dinero (dinero.mesa): una tabla de madera con su veta, vista desde
arriba y del color del boceto aprobado. La superficie queda en y = 0; encima, el juego pone el sobre, las
cuentas, el chanchito y la tarjeta, que son los mismos modelos de la casa (MoneyTablePhoto.cs).
"""

import comun as c

ANCHO = 1.7
FONDO = 1.5


def armar():
    veta = c.textura_madera("veta_tabla", (0.72, 0.53, 0.35), (0.58, 0.40, 0.25), tamano=1024)
    tabla = c.caja("Tabla", (0.0, -0.02, 0.0), (ANCHO, 0.04, FONDO), c.material("tabla_mesa", (1, 1, 1), aspereza=0.5, textura=veta), bisel=0.003)
    c.uv_plano_arriba(tabla)

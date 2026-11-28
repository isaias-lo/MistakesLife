"""La tarjeta de crédito Black sobre la mesa, al lado de la billetera (escena.casa.tarjeta_black):
aparece cuando el banco te da esa tarjeta (jugador.tarjeta_nivel). Ver tools/blender/tarjetas.py.
"""

import tarjetas


def armar():
    tarjetas.armar("black", (0.06, 0.06, 0.07), (0.62, 0.62, 0.64))

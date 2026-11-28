"""La tarjeta de crédito Gold sobre la mesa, al lado de la billetera (escena.casa.tarjeta_gold):
aparece cuando el banco te da esa tarjeta (jugador.tarjeta_nivel). Ver tools/blender/tarjetas.py.
"""

import tarjetas


def armar():
    tarjetas.armar("gold", (0.74, 0.60, 0.32), (0.96, 0.90, 0.72))

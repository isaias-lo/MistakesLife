"""La tarjeta de crédito Platinum sobre la mesa, al lado de la billetera (escena.casa.tarjeta_platinum):
aparece cuando el banco te da esa tarjeta (jugador.tarjeta_nivel). Ver tools/blender/tarjetas.py.
"""

import tarjetas


def armar():
    tarjetas.armar("platinum", (0.46, 0.48, 0.52), (0.86, 0.87, 0.89))

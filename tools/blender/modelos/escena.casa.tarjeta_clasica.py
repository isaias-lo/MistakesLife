"""La tarjeta de crédito Clásica sobre la mesa, al lado de la billetera (escena.casa.tarjeta_clasica):
aparece cuando el banco te da esa tarjeta (jugador.tarjeta_nivel). Ver tools/blender/tarjetas.py.
"""

import tarjetas


def armar():
    tarjetas.armar("clasica", (0.62, 0.66, 0.70), (0.88, 0.89, 0.90))

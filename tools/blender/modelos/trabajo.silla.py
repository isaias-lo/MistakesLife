"""trabajo.silla: la silla de oficina con ruedas, suelta (los cubículos no traen). Quien se sienta mira hacia -z."""

import oficinas


def armar():
    oficinas.silla(0, 0, mirando=-1)

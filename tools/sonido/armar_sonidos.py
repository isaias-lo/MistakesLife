"""Arma la música y los ambientes del juego y los deja en Unity como .ogg.

Uso (necesita `pip install numpy scipy` y el programa ffmpeg):
    python tools/sonido/armar_sonidos.py                      # todo
    python tools/sonido/armar_sonidos.py musica.menu          # solo uno
    python tools/sonido/armar_sonidos.py --muestras CARPETA   # además, .mp3 para escuchar en el teléfono

Cada sonido queda en unity/Assets/MistakesLife/Resources/Sonido/<id>.ogg. Para cambiar uno por una
grabación real basta poner otro archivo con el mismo nombre (y anotar su licencia en el README).
"""

import argparse
import os
from concurrent.futures import ProcessPoolExecutor

import ambiente
import musica
import sintesis as s

AQUI = os.path.dirname(os.path.abspath(__file__))
DESTINO = os.path.normpath(os.path.join(AQUI, "..", "..", "unity", "Assets", "MistakesLife", "Resources", "Sonido"))
TODOS = {**musica.TEMAS, **ambiente.FONDOS, **ambiente.DETALLES}


def armar(id_sonido, muestras):
    x = TODOS[id_sonido]()
    ruta = os.path.join(DESTINO, id_sonido + ".ogg")
    s.guardar_ogg(x, ruta, 4 if id_sonido.startswith("musica.") else 2)
    if muestras:
        s.guardar_mp3(x, os.path.join(muestras, id_sonido + ".mp3"))
    return "%-22s %6.1f s  %5d KB" % (id_sonido, len(x) / s.TASA, os.path.getsize(ruta) // 1024)


def main():
    leer = argparse.ArgumentParser()
    leer.add_argument("ids", nargs="*")
    leer.add_argument("--muestras")
    opciones = leer.parse_args()
    ids = opciones.ids or list(TODOS)
    for id_sonido in ids:
        if id_sonido not in TODOS:
            raise SystemExit("No existe el sonido " + id_sonido + ". Hay: " + ", ".join(TODOS))
    with ProcessPoolExecutor() as grupo:
        for linea in grupo.map(armar, ids, [opciones.muestras] * len(ids)):
            print(linea)


if __name__ == "__main__":
    main()

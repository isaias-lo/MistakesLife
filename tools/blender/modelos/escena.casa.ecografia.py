"""La ecografía pegada en el muro (escena.casa.ecografia, D8-5c): el papel brillante de la impresora del
ultrasonido, de 10 x 8 cm, con su borde blanco y dos cintas. Sale desde el tercer mes del embarazo.

La imagen es la del mes 3 (tools/blender/ecografias.py). Va en el muro del costado, sobre la postal y las
tarjetas (ancla.muro_lateral: x crece hacia la pieza, z a lo largo del muro).
"""

import os

import numpy as np
from PIL import Image

import comun as c
import papeles as p

FOTO = os.path.join(os.path.dirname(os.path.abspath(p.__file__)), "..", "..", "unity", "Assets", "MistakesLife", "Resources", "Ecografias", "mes_3.jpg")


def papel():
    foto = Image.open(FOTO).convert("RGB").resize((240, 180), Image.LANCZOS)
    pix = np.ones((204, 264, 4), np.float32)
    pix[..., :3] = 0.96
    pix[12:192, 12:252, :3] = np.asarray(foto, np.float32) / 255
    return pix


def armar():
    y, z = 1.56, 0.32
    p.en_muro("Ecografia", p.mat_hoja("ecografia", papel(), aspereza=0.3), y, z, 0.17, 0.22, x=0.025, grueso=0.0015, inclinado=3)
    cinta = c.material("cinta_ecografia", (0.90, 0.80, 0.50), aspereza=0.7)
    c.girar_x(c.caja("Cinta", (0.028, y + 0.085, z), (0.001, 0.03, 0.07), cinta), -4)

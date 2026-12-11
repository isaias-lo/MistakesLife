"""Los letreros de "se arrienda" que el dueño pone frente a su casa (D7b-3b-2, idea 14 de la sección
Casa): una tabla de terciado pintada en el color de la app donde publicaste el aviso, clavada a un
poste de madera que se entierra en el jardín o el macetero. Medidas reales: tabla de 60 x 40 cm,
poste de 5 x 5 cm a 1,2 m de alto. Sin letras (como todos los letreros del juego): franjas que se
leen como texto y el dibujo del logo de la app, para que sirva en Chile y en Argentina igual.

- letrero.mitecho: terracota de Mi Techo, con el techo y la chimenea.
- letrero.mudate: celeste de Mudate, con la puerta y la flecha.
"""

import comun as c
import papeles as p


def _tabla(nombre, fondo, tinta, dibujo):
    """La tabla con borde, el dibujo del logo arriba a la izquierda y tres franjas de "texto"."""
    pix = p.hoja(160, 240, fondo, semilla=3, grano=0.02)
    p.borde(pix, 0.03, 0.97, 0.02, 0.98, tinta, grueso=4)
    dibujo(pix, tinta)
    p.rect(pix, 0.18, 0.30, 0.44, 0.92, tinta)
    p.rect(pix, 0.42, 0.52, 0.44, 0.86, tinta)
    p.rect(pix, 0.70, 0.78, 0.10, 0.90, tinta)
    return c.material(nombre, (1, 1, 1), 0.75, textura=p.imagen(nombre, pix))


def _techo(pix, tinta):
    # Techo a dos aguas con chimenea y el piso (logo C de Mi Techo).
    alto, ancho = pix.shape[0], pix.shape[1]
    for k in range(40):
        y = int(alto * (0.42 - k * 0.0065))
        for x in (int(ancho * (0.08 + k * 0.004)), int(ancho * (0.40 - k * 0.004))):
            pix[max(0, y - 3):y + 3, max(0, x - 3):x + 3, :3] = tinta[:3] if len(tinta) > 3 else tinta
    p.rect(pix, 0.12, 0.30, 0.31, 0.34, tinta)
    p.rect(pix, 0.52, 0.57, 0.10, 0.38, tinta)


def _puerta(pix, tinta):
    # Puerta con la flecha que entra (logo A de Mudate).
    p.borde(pix, 0.14, 0.58, 0.24, 0.38, tinta, grueso=4)
    p.rect(pix, 0.34, 0.39, 0.06, 0.20, tinta)
    p.rect(pix, 0.29, 0.44, 0.17, 0.20, tinta)


def letrero(nombre, fondo, tinta, dibujo):
    madera = c.material("poste_" + nombre, (1, 1, 1), 0.85, textura=c.textura_madera("poste_" + nombre, (0.56, 0.42, 0.28), (0.40, 0.29, 0.19), vertical=True))
    poste = c.caja("Poste", (0, 0.6, 0.03), (0.05, 1.2, 0.05), madera, bisel=0.004)
    c.uv_cubo(poste)
    o = c.caja("Tabla", (0, 1.0, 0), (0.6, 0.4, 0.012), _tabla("tabla_" + nombre, fondo, tinta, dibujo), bisel=0.002)
    c.uv_plano_frente(o)
    # El clavo que la sujeta al poste, un poco oxidado.
    c.cilindro("Clavo", (0, 1.0, 0.03), 0.006, 0.02, c.material("clavo", (0.42, 0.33, 0.27), 0.6), eje="z", lados=8)


def mitecho():
    letrero("mitecho", (0.878, 0.478, 0.373), (0.102, 0.090, 0.078), _techo)


def mudate():
    letrero("mudate", (0.122, 0.431, 0.588), (1.0, 1.0, 1.0), _puerta)

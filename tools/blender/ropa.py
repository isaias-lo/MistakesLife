"""Los pliegues, las costuras y el cuello de la ropa de la gente (D16b-4, texturas).

La polera y el pantalón son prendas de MakeHuman (dominio público, ver humano.py). El pantalón ya trae sus pliegues
de verdad; la polera venía lisa y con un dibujo impreso: aquí se le quita el dibujo y se le hacen los pliegues que
deja un cuerpo (de la axila hacia la guata, la tela que cae y lo que se junta en la cintura).

Sale una imagen de relieve por prenda en Resources/Superficies (rojo y verde: hacia dónde mira la tela), que
Ropa.shader pone encima del color. El color claro lo guarda gente.py en Modelos/Texturas.
"""
import numpy as np


def _ruido(n, fx, fy, semilla):
    """Ruido suave de -1 a 1: cuántas ondas caben a lo ancho y a lo alto."""
    f = np.fft.fft2(np.random.default_rng(semilla).standard_normal((n, n)))
    x = np.fft.fftfreq(n) * n / fx
    y = np.fft.fftfreq(n)[:, None] * n / fy
    r = np.real(np.fft.ifft2(f * np.exp(-(x ** 2 + y ** 2))))
    return np.clip(r / r.std() / 2.5, -1, 1)


# Dónde está cada pedazo de la polera en la imagen (de 0 a 1, con el 0 arriba): izquierda, derecha, arriba, abajo; si
# va acostado (el cuello hacia la derecha); y el dibujo impreso (centro y radio) que se borra.
PIEZAS = {
    "hombre": dict(torso=[(.008, .345, .012, .385, False), (.415, .705, .025, .390, False)], impreso=(.558, .167, .066)),
    "mujer": dict(torso=[(.022, .500, .035, .425, True), (.520, .972, .040, .412, True)], impreso=(.790, .234, .088)),
}


def _pliegues(n, quien):
    """La altura de la tela de la polera, con la fila 0 arriba."""
    y, x = (np.mgrid[0:n, 0:n] + .5) / n
    alto = _ruido(n, 26, 26, 5) * .10  # las mangas y los bordes: apenas arrugados
    for k, (x0, x1, y0, y1, acostada) in enumerate(PIEZAS[quien]["torso"]):
        a = (x - x0) / (x1 - x0)
        b = (y - y0) / (y1 - y0)
        lado, sube = (b, a) if acostada else (a, 1 - b)  # sube: 0 en la basta, 1 en el cuello
        dentro = (a > -.03) & (a < 1.03) & (b > -.03) & (b < 1.03)
        tuerce = _ruido(n, 7, 7, 11 + k) * .5
        h = np.zeros((n, n))
        for signo in (-1, 1):
            dx = (lado - .5) * signo * -1 + .44  # distancia hacia adentro desde la axila de ese lado
            dy = .66 - sube
            lejos = np.hypot(dx, dy)
            angulo = np.arctan2(dy, dx) + tuerce * .45
            # Solo hacia adentro y hacia abajo, y cada lado distinto: arriba la tela va estirada en los hombros.
            abre = np.exp(-((angulo - .55 - signo * .12) / .55) ** 2)
            h += np.sin(angulo * (12 + signo) + k + signo) * abre * np.exp(-((lejos - .20) / .17) ** 2) * .8
        cae = _ruido(n, *((3, 11) if acostada else (11, 3)), 21 + k)
        junta = _ruido(n, *((15, 4) if acostada else (4, 15)), 31 + k)
        h += cae * np.exp(-((sube - .38) / .30) ** 2) * .75
        h += junta * np.exp(-((sube - .17) / .15) ** 2) * 1.0
        alto = np.where(dentro, h + alto * .5, alto)
    return alto


def _borrar_impreso(pix, quien):
    """Saca el dibujo del pecho: ahí va la misma tela de al lado."""
    n = len(pix)
    cx, cy, r = PIEZAS[quien]["impreso"]
    y, x = (np.mgrid[0:n, 0:n] + .5) / n
    borde = np.clip((np.hypot(x - cx, y - cy) - r) / .012, 0, 1)
    tela = np.median(pix[int((cy + r) * n) + 4:int((cy + r) * n) + 24, int(cx * n) - 20:int(cx * n) + 20])
    return pix * borde + tela * (1 - borde)


def vestir(dye, normal, es_pantalon, quien):
    """(color claro, relieve) de la prenda entera, con la fila 0 arriba. dye y normal: las imágenes de MakeHuman."""
    n = len(dye)
    alto = _pliegues(n, quien)
    dx = (np.roll(alto, -1, 1) - np.roll(alto, 1, 1)) * n / 2
    dy = (np.roll(alto, 1, 0) - np.roll(alto, -1, 0)) * n / 2
    fuerza = .016
    rg = np.stack([-dx * fuerza, -dy * fuerza], 2) * .5
    rg = np.where(es_pantalon[..., None], (normal[..., :2] - .5) * 1.25, rg)

    tela = _borrar_impreso(dye, quien)
    base = np.median(tela[~es_pantalon & (tela > .6) & (tela < .9)])
    polera = np.clip(tela / base, .80, 1.05) * .90 * (1 + alto * .07)
    luz = 1 + .35 * (normal[..., 1] - .5) - .35 * (1 - np.clip(normal[..., 2], 0, 1))
    pantalon = np.clip(dye / np.percentile(dye[es_pantalon], 80), .35, 1.12) * luz * .86
    relieve = np.clip(np.dstack([.5 + rg, np.full((n, n), .5)]), 0, 1)
    return np.where(es_pantalon, pantalon, polera), relieve

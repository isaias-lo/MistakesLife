"""El dibujo fino de cada superficie (veta, trama, estuco, poros) para que nada se vea de plástico.

Arma una imagen chica que se repite sin costuras por cada superficie de `Resources/Superficies/nombres.txt`.
Rojo y verde guardan el relieve; azul, las manchas claras y oscuras (0,5 = no cambia el color). El juego la
pone encima del color de cada material (Surfaces.cs y Superficie.shader): un solo dibujo sirve para todos los modelos.

Uso: python tools/blender/superficies.py            # todas
     python tools/blender/superficies.py pasto      # solo una
"""
import os
import sys
import numpy as np

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DESTINO = os.path.join(RAIZ, "unity", "Assets", "MistakesLife", "Resources", "Superficies")
LADO = 512


def ruido(fx, fy, semilla, caida=1.0):
    """Ruido que se repite sin costura, de 0 a 1. fx y fy: cuántas manchas caben a lo ancho y a lo alto."""
    rng = np.random.default_rng(semilla)
    f = np.fft.fft2(rng.standard_normal((LADO, LADO)))
    x = np.fft.fftfreq(LADO) * LADO / fx
    y = np.fft.fftfreq(LADO)[:, None] * LADO / fy
    n = np.real(np.fft.ifft2(f * np.exp(-((x ** 2 + y ** 2) ** caida))))
    return np.clip((n - n.mean()) / n.std() / 5 + .5, 0, 1)


def onda(v):
    return np.sin(v * 2 * np.pi)


Y, X = np.mgrid[0:LADO, 0:LADO] / LADO


def madera():
    dobla = (ruido(2, 3, 1) - .5) * 1.4 + (ruido(6, 14, 2) - .5) * .25
    anillo = (onda(Y * 11 + dobla * 2.2) * .5 + .5) ** 2.5
    fibra = ruido(10, 150, 3)
    poro = np.clip(ruido(28, 220, 4) - .66, 0, 1) * 4
    alto = .5 * anillo + .5 * fibra - .7 * poro
    return alto, .5 + (.5 - anillo) * .34 + (fibra - .5) * .5 - poro * .22 + (ruido(2, 5, 5) - .5) * .25


def tela():
    n = 32
    u, v = X * n, Y * n
    par = (np.floor(u) + np.floor(v)) % 2
    hilo = np.where(par == 0, np.sin((v % 1) * np.pi), np.sin((u % 1) * np.pi)) ** .7
    gordo = ruido(40, 6, 11) * (par == 0) + ruido(6, 40, 12) * (par == 1)
    return hilo * .9 + gordo * .3, .5 + (hilo - .62) * .3 + (gordo - .5) * .3 + (ruido(4, 4, 13) - .5) * .35


def cuero():
    rng = np.random.default_rng(21)
    p = rng.random((420, 2))
    d1 = np.full((LADO, LADO), 9.0); d2 = d1.copy()
    for a, b in p:
        dx = np.abs(X - a); dy = np.abs(Y - b)
        d = np.hypot(np.minimum(dx, 1 - dx), np.minimum(dy, 1 - dy))
        d2 = np.where(d < d1, d1, np.minimum(d2, d)); d1 = np.minimum(d1, d)
    borde = np.clip((d2 - d1) * 45, 0, 1) ** .6
    return borde, .5 + (borde - .75) * .35 + (ruido(5, 5, 22) - .5) * .4


def muro():
    rodillo = ruido(70, 70, 31)
    mancha = ruido(3, 3, 32)
    roce = ruido(9, 5, 33)
    return rodillo * .55 + roce * .5, .5 + (mancha - .5) * .55 + (roce - .5) * .3 + (rodillo - .5) * .22


def hormigon():
    grano = ruido(130, 130, 41)
    poro = np.clip(ruido(45, 45, 42) - .74, 0, 1) * 6
    mancha = ruido(4, 4, 43)
    return grano * .5 - poro + ruido(14, 14, 44) * .4, .5 + (mancha - .5) * .6 + (grano - .5) * .45 - poro * .3


def metal():
    raya = ruido(4, 190, 51)
    mano = ruido(5, 5, 52)
    return raya * .6, .5 + (raya - .5) * .4 + (mano - .5) * .5


def tierra():
    grano = ruido(90, 90, 61)
    terron = ruido(22, 22, 62)
    return grano * .6 + terron, .5 + (grano - .5) * .7 + (terron - .5) * .6 + (ruido(4, 4, 63) - .5) * .5


def planta():
    nervio = ruido(26, 26, 71)
    return nervio, .5 + (nervio - .5) * .8 + (ruido(6, 6, 72) - .5) * .7


def pasto():
    """Hojitas de pasto encimadas, cada una con su inclinación: claras las de arriba y oscuro lo que tapan."""
    rng = np.random.default_rng(65)
    alto = np.zeros((LADO, LADO)); tono = np.full((LADO, LADO), .18)
    paso = np.linspace(0, 1, 40)
    for k in range(9000):
        x, y, a = rng.random(3) * (LADO, LADO, 2 * np.pi)
        largo = 14 + rng.random() * 20; curva = (rng.random() - .5) * 1.4
        nivel = .2 + .8 * k / 9000; claro = nivel * (.55 + rng.random() * .45)
        ang = a + curva * paso
        px = x + np.cumsum(np.cos(ang)) * largo / 40; py = y + np.cumsum(np.sin(ang)) * largo / 40
        for d in (-.8, 0, .8):
            i = (py + d * np.cos(ang)).astype(int) % LADO; j = (px - d * np.sin(ang)).astype(int) % LADO
            alto[i, j] = nivel * (1 - .4 * abs(d)); tono[i, j] = claro * (.6 + .4 * paso)
    return alto, .5 + (tono - tono.mean()) * .9 + (ruido(5, 5, 66) - .5) * .22


def ladrillo():
    """Muro de ladrillo pintado o a la vista: hiladas de 8 cm, trabadas, con el mortero hundido. 1,28 m de lado."""
    filas, largo = 16, 4
    v = Y * filas; fila = np.floor(v)
    u = X * largo + (fila % 2) * .5
    ondea = (ruido(30, 30, 91) - .5) * .05
    canto = np.minimum(np.minimum(v % 1, 1 - v % 1) * .08, np.minimum(u % 1, 1 - u % 1) * .32) + ondea * .02
    cara = np.clip((canto - .004) / .006, 0, 1)
    rng = np.random.default_rng(92)
    cada = rng.random((filas, largo))[fila.astype(int), np.floor(u).astype(int) % largo]
    grano = ruido(110, 110, 93)
    return cara * 1.2 + grano * .3 * cara, .5 + (cara - .8) * .62 + (cada - .5) * .34 * cara + (grano - .5) * .3


def estuco():
    """Estuco de fachada a grano: más áspero que el muro de adentro y con el agua que lo fue manchando."""
    grano = ruido(120, 120, 95)
    llana = ruido(12, 16, 96)
    return grano + llana * .5, .5 + (grano - .5) * .5 + (llana - .5) * .45 + (ruido(5, 3, 97) - .5) * .5


def ramas():
    """La ramita de las copas (arboles.py): hojas ovaladas con su nervio, sobre transparente. Color y recorte."""
    n = 2 * LADO
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n * 2 - 1
    rng = np.random.default_rng(98)
    rgb = np.full((n, n, 3), (.80, .84, .62), np.float32); cubre = np.zeros((n, n), np.float32)
    puntas = []
    for k in range(9):  # tallos que salen del centro
        a = k * 2 * np.pi / 9 + rng.random() * .4; hasta = .66 + rng.random() * .1
        for t in np.linspace(.08, 1, 7):
            for lado in (-1, 1):
                puntas.append((t + rng.random() * .1, t * hasta * np.cos(a), t * hasta * np.sin(a), a + lado * (.55 + rng.random() * .5)))
        puntas.append((1.2, hasta * np.cos(a), hasta * np.sin(a), a))
        t = np.clip(x * np.cos(a) + y * np.sin(a), 0, hasta)
        tallo = np.hypot(x - t * np.cos(a), y - t * np.sin(a)) < .007
        cubre[tallo] = 1; rgb[tallo] = (.62, .55, .40)
    for _, px, py, a in sorted(puntas, key=lambda p: -p[0]):  # las de afuera quedan debajo
        largo = .23 + rng.random() * .07; ancho = largo * (.26 + rng.random() * .06)
        u = ((x - px) * np.cos(a) + (y - py) * np.sin(a)) / largo; w = (-(x - px) * np.sin(a) + (y - py) * np.cos(a)) / ancho
        forma = np.sin(np.pi * np.clip(u, 0, 1) ** .75)
        dentro = (u > 0) & (u < 1) & (np.abs(w) < forma)
        tono = .74 + rng.random() * .26
        nervio = np.exp(-(w * 9) ** 2) * .16 + np.exp(-((np.abs(w) * .55 + 1 - u) * 6 % 1 - .5) ** 2 * 60) * .05
        luz = tono * (.80 + .20 * u) * np.where(w > 0, 1.0, .88) + nervio
        amarillo = rng.random() * .12
        hoja = np.stack([luz * (.90 + amarillo), luz, luz * (.80 - amarillo)], 2)
        rgb[dentro] = hoja[dentro]; cubre[dentro] = 1
        orilla = dentro & (np.abs(w) > forma - .10)
        rgb[orilla] *= .86
    todo = np.concatenate([np.clip(rgb, 0, 1), cubre[..., None]], 2)
    return (todo.reshape(LADO, 2, LADO, 2, 4).mean((1, 3)) * 255 + .5).astype(np.uint8)


def pintado():
    return ruido(60, 60, 81) * .4 + ruido(8, 8, 82) * .3, .5 + (ruido(4, 4, 83) - .5) * .5 + (ruido(40, 40, 84) - .5) * .25


TODAS = dict(madera=madera, tela=tela, cuero=cuero, muro=muro, hormigon=hormigon, metal=metal, tierra=tierra, pasto=pasto, ladrillo=ladrillo, estuco=estuco, planta=planta, pintado=pintado)


def imagen(alto, mancha):
    dx = (np.roll(alto, -1, 1) - np.roll(alto, 1, 1)); dy = (np.roll(alto, -1, 0) - np.roll(alto, 1, 0))
    escala = 1 / (3.2 * max(dx.std(), dy.std()))
    mancha = mancha - mancha.mean() + .5
    rgb = np.stack([.5 - dx * escala * .5, .5 + dy * escala * .5, mancha], 2)  # y hacia arriba, como la lee Unity
    return (np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8)


def nombres():
    """superficie -> (tamaño, manchas, relieve, comienzos de nombre)"""
    r = {}
    for linea in open(os.path.join(DESTINO, "nombres.txt"), encoding="utf-8"):
        if "=" in linea and not linea.startswith("#"):
            quien, resto = linea.split("=", 1); datos, lista = resto.split(":", 1)
            r[quien.strip()] = (*[float(v) for v in datos.split(",")][:3], lista.split())
    return r


def superficie_de(material):
    """De qué es un material según sus primeras palabras ("madera_clara.001" es madera; "muro_block", ladrillo)."""
    palabras = material.lower().replace(".", "_").replace(" ", "_").split("_")
    for comienzo in ("_".join(palabras[:2]), palabras[0]):
        for quien, datos in nombres().items():
            if comienzo in datos[3]:
                return quien
    return "pintado"


if __name__ == "__main__":
    from PIL import Image
    pedidas = sys.argv[1:]
    if not pedidas or "ramas" in pedidas:
        Image.fromarray(ramas()).save(os.path.join(DESTINO, "ramas.png"))
    for quien, hacer in TODAS.items():
        if pedidas and quien not in pedidas:
            continue
        Image.fromarray(imagen(*hacer())).save(os.path.join(DESTINO, quien + ".png"))
        print(quien)

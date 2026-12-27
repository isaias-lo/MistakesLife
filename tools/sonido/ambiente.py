"""El sonido de cada lugar (idea 4 aprobada por Isaias: "Tu casa suena: tele, loza, calle").

Cada lugar tiene dos partes:
- un fondo ("ambiente.casa") que se repite sin costura;
- detalles sueltos ("detalle.loza_1") que el juego toca de vez en cuando, en otro orden cada vez,
  para que no se note la repetición (lo hace SoundScape.cs).

Las voces son un murmullo sin palabras: no dicen nada en ningún idioma, así que sirve para todos
los países.
"""

import numpy as np

import sintesis as s

LARGO_FONDO = 30.0
CRUCE = 2.0

# Resonancias de la boca para cinco vocales: es lo que hace que un zumbido parezca voz.
VOCALES = [(730, 1250, 2500), (530, 1840, 2480), (300, 2250, 3000), (570, 900, 2400), (320, 870, 2240)]


def voz(largo, azar, tono=130.0, pausa=0.9):
    """Alguien que habla lejos: sílabas con entonación y pausas, sin palabras."""
    n = s.segundos(largo)
    salida = np.zeros(n)
    t = azar.uniform(0, 1.0)
    while t < largo - 0.4:
        frase = azar.integers(5, 14)
        base = tono * azar.uniform(0.92, 1.1)
        for k in range(frase):
            dur = azar.uniform(0.11, 0.24)
            if t + dur >= largo:
                break
            m = s.segundos(dur)
            # La frase baja de tono hacia el final, como al hablar.
            altura = base * (1.12 - 0.22 * k / frase) * np.linspace(azar.uniform(0.96, 1.05), azar.uniform(0.94, 1.03), m)
            fase = np.cumsum(altura) / s.TASA
            fuente = 2 * (fase % 1.0) - 1 + 0.08 * azar.standard_normal(m)
            f1, f2, f3 = VOCALES[azar.integers(0, len(VOCALES))]
            boca = s.resonante(fuente, f1, 6) + 0.55 * s.resonante(fuente, f2, 9) + 0.25 * s.resonante(fuente, f3, 11)
            silaba = s.bordes(boca, 0.03, 0.05) * azar.uniform(0.6, 1.0)
            i = s.segundos(t)
            salida[i:i + m] += silaba[: len(salida) - i]
            t += dur * azar.uniform(0.9, 1.15)
        t += azar.uniform(0.35, 1.0) * pausa * 1.6
    return salida / (np.std(salida) + 1e-9)


def murmullo(largo, azar, voces, tonos, corte):
    """Varias personas hablando a la vez, repartidas a los lados y apagadas por la distancia."""
    n = s.segundos(largo)
    mezcla = np.zeros((n, 2))
    for _ in range(voces):
        s.poner(mezcla, voz(largo, azar, azar.uniform(*tonos)), 0, pan=azar.uniform(-0.8, 0.8), vol=azar.uniform(0.5, 1.0))
    return s.paso_bajo(mezcla, corte) / np.sqrt(voces)


def dos_lados(hacer):
    """El mismo tipo de ruido, distinto en cada oído: se siente ancho."""
    return np.stack([hacer(), hacer()], axis=1)


def calle_lejos(largo, azar, corte=420):
    """La ciudad detrás de la ventana: un rumor grave que sube y baja."""
    n = s.segundos(largo)
    fondo = dos_lados(lambda: s.paso_bajo(s.ruido_rosa(n, azar), corte))
    fondo /= np.std(fondo)
    return fondo * s.curva_lenta(n, azar, 0.25, 0.6, 1.0)[:, None]


def hojas(largo, azar):
    """Viento suave en los árboles."""
    n = s.segundos(largo)
    x = dos_lados(lambda: s.banda(azar.standard_normal(n), 900, 5200))
    x /= np.std(x)
    return x * (s.curva_lenta(n, azar, 0.5, 0.15, 1.0) ** 1.6)[:, None]


def zumbido(largo, base, azar):
    """Un aparato encendido (refrigerador, aire acondicionado)."""
    t = np.arange(s.segundos(largo)) / s.TASA
    x = sum(a * np.sin(2 * np.pi * base * k * t + azar.uniform(0, 6)) for k, a in ((1, 1.0), (2, 0.6), (3, 0.2), (4, 0.12)))
    return x / np.std(x)


def teclado(largo, azar):
    """Gente escribiendo en el computador: ráfagas de teclas con pausas."""
    mezcla = np.zeros((s.segundos(largo), 2))
    for persona in (-0.6, 0.15, 0.7):
        t = azar.uniform(0, 2)
        while t < largo - 0.2:
            for _ in range(azar.integers(6, 26)):
                if t >= largo - 0.1:
                    break
                m = s.segundos(0.03)
                tecla = s.banda(azar.standard_normal(m), 1300, 5200) * s.caida(m, 190)
                s.poner(mezcla, s.bordes(tecla, 0.001, 0.005), t, pan=persona, vol=azar.uniform(0.35, 1.0))
                t += azar.uniform(0.07, 0.21)
            t += azar.uniform(0.9, 4.0)
    return mezcla


def lapices(largo, azar):
    """Lápices sobre el cuaderno: roces cortos en grupos."""
    mezcla = np.zeros((s.segundos(largo), 2))
    for lado in (-0.5, 0.0, 0.6):
        t = azar.uniform(0, 2)
        while t < largo - 0.4:
            for _ in range(azar.integers(4, 12)):
                if t >= largo - 0.3:
                    break
                m = s.segundos(azar.uniform(0.05, 0.13))
                s.poner(mezcla, s.bordes(s.banda(azar.standard_normal(m), 2200, 6500), 0.015, 0.03), t, pan=lado, vol=azar.uniform(0.3, 0.8))
                t += azar.uniform(0.09, 0.2)
            t += azar.uniform(0.8, 3.0)
    return mezcla


# ------------------------------------------------------------------ fondos

def cerrar(x, volumen_db):
    # Se quitan los graves que el parlante de un teléfono no puede tocar y solo ensucian.
    return s.normalizar(s.fundir_vuelta(s.paso_alto(x, 70), CRUCE), -3.0, rms_db=volumen_db)


def fondo_casa():
    """La tele prendida en la otra pieza, el refrigerador y la calle detrás de la ventana."""
    azar = np.random.default_rng(101)
    largo = LARGO_FONDO + CRUCE
    tele = s.sala(s.paso_bajo(voz(largo, azar, 118, 0.6) + 0.8 * voz(largo, azar, 195, 1.6), 1300), 0.5, 0.8, 0.45, 21)[: s.segundos(largo)]
    refri = zumbido(largo, 100, azar)[:, None]
    return cerrar(0.55 * tele + 0.10 * refri + 0.5 * calle_lejos(largo, azar), -31)


def fondo_casa_vacia():
    """Una casa sin muebles: solo la calle lejos y el eco de la pieza."""
    azar = np.random.default_rng(102)
    largo = LARGO_FONDO + CRUCE
    return cerrar(s.sala(calle_lejos(largo, azar, 600), 1.6, 0.4, 0.4, 22)[: s.segundos(largo)], -35)


def fondo_barrio():
    """La calle de día: autos lejos, algo de viento y vecinos conversando."""
    azar = np.random.default_rng(103)
    largo = LARGO_FONDO + CRUCE
    return cerrar(calle_lejos(largo, azar, 900) + 0.16 * hojas(largo, azar) + 0.22 * murmullo(largo, azar, 3, (110, 230), 1500), -29)


def fondo_parque():
    """Hojas, niños jugando lejos y la ciudad apagada atrás."""
    azar = np.random.default_rng(104)
    largo = LARGO_FONDO + CRUCE
    ninos = s.sala(murmullo(largo, azar, 4, (260, 380), 2200), 1.2, 0.5, 0.5, 23)[: s.segundos(largo)]
    return cerrar(0.5 * hojas(largo, azar) + 0.25 * ninos + 0.45 * calle_lejos(largo, azar), -31)


def fondo_oficina():
    """Aire acondicionado, teclados y colegas que conversan bajo."""
    azar = np.random.default_rng(105)
    largo = LARGO_FONDO + CRUCE
    n = s.segundos(largo)
    aire = dos_lados(lambda: s.paso_bajo(s.ruido_rosa(n, azar), 700))
    aire /= np.std(aire)
    return cerrar(0.6 * aire + 0.05 * zumbido(largo, 100, azar)[:, None] + 1.6 * teclado(largo, azar) + 0.4 * murmullo(largo, azar, 3, (105, 220), 1100), -31)


def fondo_sala():
    """Una sala de clases: curso murmurando, alguien que explica y lápices."""
    azar = np.random.default_rng(106)
    largo = LARGO_FONDO + CRUCE
    curso = murmullo(largo, azar, 7, (190, 300), 1700)
    profe = np.repeat(s.paso_bajo(voz(largo, azar, 150, 1.0), 1800)[:, None], 2, axis=1)
    return cerrar(s.sala(0.7 * curso + 0.4 * profe + 0.9 * lapices(largo, azar), 0.9, 0.5, 0.35, 24)[: s.segundos(largo)], -30)


def fondo_cafe():
    """Un café o un bar: mesas conversando."""
    azar = np.random.default_rng(107)
    largo = LARGO_FONDO + CRUCE
    return cerrar(s.sala(murmullo(largo, azar, 10, (100, 240), 1900), 0.8, 0.6, 0.35, 25)[: s.segundos(largo)], -29)


def fondo_gente():
    """Un lugar grande y techado (mall, gimnasio): mucha gente y eco largo."""
    azar = np.random.default_rng(108)
    largo = LARGO_FONDO + CRUCE
    gente = s.sala(murmullo(largo, azar, 12, (110, 280), 1600), 2.4, 0.4, 0.6, 26)[: s.segundos(largo)]
    return cerrar(gente + 0.3 * calle_lejos(largo, azar, 800), -30)


# ------------------------------------------------------------------ detalles

def terminar(x, pico_db):
    x = s.normalizar(x, pico_db)
    # Se corta la cola que ya no se oye, para que el archivo pese menos.
    fuerte = np.where(np.max(np.abs(x), axis=1) > 0.0008)[0]
    return s.bordes(x[: fuerte[-1] + 1], 0.003, 0.08)


def loza(semilla, golpes):
    """Platos y tazas en la cocina: golpes de loza, cada uno con sus propias notas."""
    azar = np.random.default_rng(semilla)
    x = np.zeros((s.segundos(2.2), 2))
    t = 0.02
    for _ in range(golpes):
        m = s.segundos(0.35)
        tt = np.arange(m) / s.TASA
        base = azar.uniform(1500, 2700)
        plato = sum(a * np.sin(2 * np.pi * base * r * tt + azar.uniform(0, 6)) * np.exp(-tt * v)
                    for r, a, v in ((1, 1.0, 22), (1.53, 0.7, 28), (2.27, 0.45, 38), (2.9, 0.25, 50)))
        plato += 0.6 * s.banda(azar.standard_normal(m), 1800, 7000) * s.caida(m, 160)
        s.poner(x, s.bordes(plato, 0.001, 0.03), t, pan=azar.uniform(-0.2, 0.3), vol=azar.uniform(0.4, 1.0))
        t += azar.uniform(0.09, 0.42)
    return terminar(s.sala(s.paso_bajo(x, 5200), 0.6, 0.6, 0.4, 31), -12)


def auto(semilla, dur, sentido):
    """Un auto que pasa: se acerca, cruza de un lado al otro y se va."""
    azar = np.random.default_rng(semilla)
    n = s.segundos(dur)
    t = np.linspace(-1, 1, n)
    cerca = np.exp(-(t * 2.6) ** 2)
    rueda = s.banda(s.ruido_rosa(n, azar), 180, 1500)
    brillo = s.banda(azar.standard_normal(n), 1200, 3800) * 0.25
    fase = np.cumsum(np.where(t < 0, 78, 72) + 4 * -np.tanh(t * 4)) / s.TASA
    motor = sum(np.sin(2 * np.pi * fase * k) / k for k in (1, 2, 3, 4)) * 0.35
    x = (rueda / np.std(rueda) + brillo * cerca + motor) * cerca
    pan = np.clip(t * 1.4 * sentido, -0.9, 0.9)
    lados = np.stack([x * np.cos((pan + 1) * np.pi / 4), x * np.sin((pan + 1) * np.pi / 4)], axis=1)
    return terminar(s.bordes(lados, 0.3, 0.3), -11)


def pajaro(semilla, notas, desde, hasta):
    """Un pajarito: silbidos cortos que suben o bajan."""
    azar = np.random.default_rng(semilla)
    x = np.zeros((s.segundos(2.5), 2))
    t = 0.02
    for _ in range(notas):
        m = s.segundos(azar.uniform(0.05, 0.13))
        f = np.linspace(azar.uniform(desde, hasta), azar.uniform(desde, hasta), m)
        f = f + 120 * np.sin(np.linspace(0, azar.uniform(6, 16), m))
        silbido = np.sin(2 * np.pi * np.cumsum(f) / s.TASA) * np.sin(np.linspace(0, np.pi, m)) ** 1.3
        s.poner(x, silbido, t, pan=0.3, vol=azar.uniform(0.5, 1.0))
        t += azar.uniform(0.08, 0.22)
    return terminar(s.sala(x, 1.3, 0.4, 0.45, 32), -15)


def silla():
    """Una silla que se corre en la sala."""
    azar = np.random.default_rng(301)
    n = s.segundos(0.5)
    roce = s.banda(azar.standard_normal(n), 260, 1500) * (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * np.cumsum(np.linspace(34, 58, n)) / s.TASA)))
    return terminar(s.sala(s.bordes(s.paso_bajo(roce, 1800), 0.05, 0.12), 0.8, 0.6, 0.4, 33), -14)


def telefono_oficina():
    """Un teléfono que suena dos veces al otro lado de la oficina."""
    x = np.zeros((s.segundos(3.2), 2))
    m = s.segundos(0.75)
    t = np.arange(m) / s.TASA
    timbre = (np.sin(2 * np.pi * 880 * t) + np.sin(2 * np.pi * 1108 * t)) * (0.6 + 0.4 * np.sin(2 * np.pi * 18 * t))
    for inicio in (0.02, 1.6):
        s.poner(x, s.bordes(timbre, 0.01, 0.06), inicio, pan=0.5)
    return terminar(s.sala(s.paso_bajo(x, 1500), 1.0, 0.7, 0.6, 34), -19)


def tazas(semilla):
    """Una taza que vuelve a su platillo."""
    return loza(semilla, 2)


FONDOS = {
    "ambiente.casa": fondo_casa,
    "ambiente.casa_vacia": fondo_casa_vacia,
    "ambiente.barrio": fondo_barrio,
    "ambiente.parque": fondo_parque,
    "ambiente.oficina": fondo_oficina,
    "ambiente.sala": fondo_sala,
    "ambiente.cafe": fondo_cafe,
    "ambiente.gente": fondo_gente,
}

DETALLES = {
    "detalle.loza_1": lambda: loza(201, 4),
    "detalle.loza_2": lambda: loza(202, 6),
    "detalle.loza_3": lambda: loza(203, 3),
    "detalle.taza_1": lambda: tazas(211),
    "detalle.taza_2": lambda: tazas(212),
    "detalle.auto_1": lambda: auto(221, 6.0, 1),
    "detalle.auto_2": lambda: auto(222, 7.5, -1),
    "detalle.pajaro_1": lambda: pajaro(231, 5, 2600, 4200),
    "detalle.pajaro_2": lambda: pajaro(232, 8, 3200, 5000),
    "detalle.pajaro_3": lambda: pajaro(233, 3, 2200, 3200),
    "detalle.silla": silla,
    "detalle.telefono": telefono_oficina,
}

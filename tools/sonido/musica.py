"""La música del juego, compuesta para SoonLater/MistakesLife y escrita aquí nota por nota.

Tres temas:
- musica.menu  "Por delante": piano cálido, cuerdas suaves y bajo. Suena en el menú inicial.
- musica.vida_1 "La semana": guitarra de nylon con piano de adorno. Suena mientras vives.
- musica.vida_2 "Tarde": piano solo y lento. Suena mientras vives.

Las melodías se escriben compás por compás: "F#5:1 E5:.5 D5:.5 A4:2" es fa sostenido de la quinta
octava por un tiempo, mi y re por medio tiempo cada uno y la por dos tiempos. "R" es silencio.
"""

import numpy as np

import sintesis as s


def compases(texto):
    """Convierte las líneas de melodía en notas: [(tiempo de inicio, duración, nota)]."""
    notas = []
    inicio = 0.0
    for compas in texto.strip().split("|"):
        for pieza in compas.split():
            nombre, largo = pieza.split(":")
            largo = float(largo)
            if nombre != "R":
                notas.append((inicio, largo, nombre))
            inicio += largo
    return notas


def humano(azar, cantidad=0.012):
    """Un pequeño adelanto o atraso, como cuando toca una persona."""
    return azar.uniform(-cantidad, cantidad)


# ------------------------------------------------------------------ "Por delante" (menú)

MENU_TEMPO = 76

# Acorde de cada compás: bajo, notas del arpegio y notas del colchón de cuerdas.
MENU_ACORDES = {
    "D": ("D2", ["D3", "A3", "D4", "F#4"], ["F#4", "A4", "D5"]),
    "A/C#": ("C#3", ["C#3", "A3", "C#4", "E4"], ["E4", "A4", "C#5"]),
    "Bm": ("B2", ["B2", "F#3", "B3", "D4"], ["D4", "F#4", "B4"]),
    "G": ("G2", ["G2", "D3", "B3", "D4"], ["D4", "G4", "B4"]),
    "D/F#": ("F#2", ["F#2", "A3", "D4", "F#4"], ["F#4", "A4", "D5"]),
    "Em7": ("E2", ["E3", "B3", "D4", "G4"], ["D4", "G4", "B4"]),
    "Asus": ("A2", ["A2", "E3", "A3", "D4"], ["D4", "E4", "A4"]),
    "A": ("A2", ["A2", "E3", "A3", "C#4"], ["C#4", "E4", "A4"]),
    "F#m": ("F#2", ["F#2", "C#3", "A3", "C#4"], ["C#4", "F#4", "A4"]),
    "A7": ("A2", ["A2", "E3", "G3", "C#4"], ["C#4", "G4", "A4"]),
}

MENU_PARTE_A = ["D", "A/C#", "Bm", "G", "D/F#", "G", "Em7", "Asus"]
MENU_PARTE_B = ["G", "A", "F#m", "Bm", "G", "D/F#", "Em7", "A7"]

MENU_MELODIA_A = """
F#5:1 E5:.5 D5:.5 A4:2 | E5:1 F#5:.5 E5:.5 C#5:2 | D5:1 C#5:.5 B4:.5 F#4:2 | G4:1 A4:1 B4:1 D5:1 |
A5:1.5 F#5:.5 E5:1 D5:1 | B4:1 D5:1 G5:2 | F#5:1 E5:1 D5:1 B4:1 | E5:3 R:1
"""

MENU_MELODIA_B = """
B4:1 D5:1 G5:2 | A5:1 G5:.5 F#5:.5 E5:2 | F#5:1 E5:.5 C#5:.5 A4:2 | B4:1 C#5:1 D5:1 F#5:1 |
G5:3 F#5:1 | E5:1 D5:1 F#5:2 | E5:1 D5:.5 B4:.5 D5:1 E5:1 | C#5:2 A4:2
"""


def tema_menu():
    azar = np.random.default_rng(11)
    tiempo = 60.0 / MENU_TEMPO
    orden = MENU_PARTE_A + MENU_PARTE_A + MENU_PARTE_B + MENU_PARTE_A
    vuelta = len(orden) * 4 * tiempo
    mezcla = np.zeros((s.segundos(vuelta + 6), 2))
    patron = [0, 1, 2, 1, 3, 1, 2, 1]

    for c, nombre in enumerate(orden):
        bajo_n, arpegio, colchon_n = MENU_ACORDES[nombre]
        inicio = c * 4 * tiempo
        parte = c // 8
        # Arpegio de la mano izquierda: corcheas, más suave en la primera vuelta.
        fuerza_arp = 0.32 if parte == 0 else 0.4
        for i, indice in enumerate(patron):
            f = s.nota(arpegio[indice])
            acento = 1.0 if i % 4 == 0 else 0.8
            s.poner(mezcla, s.piano(f, tiempo * 0.9, fuerza_arp * acento, azar), inicio + i * tiempo / 2 + humano(azar), pan=-0.25 + 0.12 * indice)
        # Cuerdas: entran en la segunda vuelta.
        if parte >= 1:
            s.poner(mezcla, s.colchon([s.nota(n) for n in colchon_n], 4 * tiempo, 0.22 if parte != 2 else 0.3, azar), inicio)
        # Bajo: desde la segunda vuelta, en el uno y en el tres.
        if parte >= 1:
            s.poner(mezcla, s.bajo(s.nota(bajo_n), 1.8 * tiempo, 0.15), inicio)
            s.poner(mezcla, s.bajo(s.nota(bajo_n), 1.6 * tiempo, 0.10), inicio + 2 * tiempo)
        # Maraca muy suave en la parte B, para que el tema respire más rápido.
        if parte == 2:
            for i in range(8):
                s.poner(mezcla, s.maraca(0.08, 0.05 if i % 2 else 0.035, azar), inicio + i * tiempo / 2 + humano(azar, 0.006), pan=0.4)

    # La melodía: primera vuelta una octava abajo y suave; tercera vuelta (B); cuarta con campanita arriba.
    secciones = [(0, MENU_MELODIA_A, -12, 0.38), (8, MENU_MELODIA_A, 0, 0.5), (16, MENU_MELODIA_B, 0, 0.55), (24, MENU_MELODIA_A, 0, 0.5)]
    for desde, texto, transporte, fuerza in secciones:
        for inicio_t, largo, nombre in compases(texto):
            f = s.nota(nombre) * 2 ** (transporte / 12)
            momento = desde * 4 * tiempo + inicio_t * tiempo + humano(azar)
            s.poner(mezcla, s.piano(f, largo * tiempo * 0.95, fuerza * azar.uniform(0.92, 1.05), azar), momento, pan=0.1, vol=1.7 if desde else 2.2)
            if desde == 24:
                s.poner(mezcla, s.campana(f * 2, largo * tiempo, 0.12), momento, pan=0.35)

    mezcla = s.sala(mezcla, largo=2.6, humedad=0.55, mezcla=0.3)
    mezcla = s.cerrar_vuelta(mezcla, vuelta)
    return s.normalizar(mezcla, -1.0, rms_db=-19)


# ------------------------------------------------------------------ "La semana" (guitarra)

SEMANA_TEMPO = 72

SEMANA_ACORDES = {
    # Bajo y tres cuerdas de arriba, como se toman en la guitarra.
    "Cmaj7": ("C3", ["G3", "B3", "E4"]),
    "G/B": ("B2", ["G3", "B3", "D4"]),
    "Am7": ("A2", ["G3", "C4", "E4"]),
    "Fmaj7": ("F2", ["A3", "C4", "E4"]),
    "C/E": ("E2", ["G3", "C4", "E4"]),
    "Dm7": ("D3", ["A3", "C4", "F4"]),
    "G7sus": ("G2", ["F3", "C4", "D4"]),
    "G7": ("G2", ["F3", "B3", "D4"]),
    "Am": ("A2", ["A3", "C4", "E4"]),
    "Em": ("E2", ["G3", "B3", "E4"]),
    "C": ("C3", ["G3", "C4", "E4"]),
    "Em7": ("E2", ["G3", "D4", "E4"]),
}

SEMANA_ORDEN = ["Cmaj7", "G/B", "Am7", "Fmaj7", "C/E", "Dm7", "G7sus", "G7",
                "Am", "Em", "Fmaj7", "C", "Dm7", "Em7", "Fmaj7", "G7sus"]

SEMANA_MELODIA = """
E5:2 D5:1 C5:1 | D5:3 R:1 | C5:1 B4:1 A4:1 G4:1 | A4:3 R:1 |
G4:1 C5:1 E5:2 | F5:1.5 E5:.5 D5:2 | C5:1 D5:1 E5:1 F5:1 | D5:3 R:1 |
C5:2 B4:1 A4:1 | B4:2 G4:2 | A4:1 C5:1 F5:2 | E5:3 R:1 |
D5:1 E5:1 F5:1 A5:1 | G5:2 E5:2 | F5:1 E5:1 C5:1 A4:1 | D5:4
"""


def tema_semana():
    azar = np.random.default_rng(22)
    tiempo = 60.0 / SEMANA_TEMPO
    orden = SEMANA_ORDEN + SEMANA_ORDEN
    vuelta = len(orden) * 4 * tiempo
    mezcla = np.zeros((s.segundos(vuelta + 6), 2))
    # Punteo de los dedos: pulgar, índice, medio, anular, medio, índice, medio, anular.
    patron = ["p", 0, 1, 2, 1, 0, 1, 2]
    for c, nombre in enumerate(orden):
        bajo_n, cuerdas = SEMANA_ACORDES[nombre]
        inicio = c * 4 * tiempo
        for i, dedo in enumerate(patron):
            momento = inicio + i * tiempo / 2 + humano(azar, 0.015)
            if dedo == "p":
                s.poner(mezcla, s.guitarra(s.nota(bajo_n), 3.5 * tiempo, 0.55, azar), momento, pan=-0.15)
            else:
                fuerza = 0.36 if i % 2 else 0.42
                s.poner(mezcla, s.guitarra(s.nota(cuerdas[dedo]), 1.4 * tiempo, fuerza, azar), momento, pan=0.05 + 0.1 * dedo)
        # El pulgar vuelve en el tiempo tres, más suave.
        s.poner(mezcla, s.guitarra(s.nota(bajo_n), 1.8 * tiempo, 0.38, azar), inicio + 2 * tiempo + humano(azar), pan=-0.15)
    # El piano canta solo en la segunda vuelta, suave y lejos.
    for inicio_t, largo, nombre in compases(SEMANA_MELODIA):
        momento = 16 * 4 * tiempo + inicio_t * tiempo + humano(azar)
        s.poner(mezcla, s.piano(s.nota(nombre), largo * tiempo * 0.95, 0.34, azar), momento, pan=0.3)
    mezcla = s.sala(mezcla, largo=1.8, humedad=0.6, mezcla=0.22, semilla=12)
    mezcla = s.cerrar_vuelta(mezcla, vuelta)
    return s.normalizar(mezcla, -1.0, rms_db=-21)


# ------------------------------------------------------------------ "Tarde" (piano solo)

TARDE_TEMPO = 63

# Tres por cuatro: bajo en el uno, acorde en el dos y el tres (como un vals lento).
TARDE_ACORDES = {
    "Fmaj7": ("F2", ["A3", "C4", "E4"]),
    "Gm7": ("G2", ["Bb3", "D4", "F4"]),
    "Dm7": ("D2", ["A3", "C4", "F4"]),
    "Bbmaj7": ("Bb1", ["A3", "D4", "F4"]),
    "C7sus": ("C2", ["Bb3", "C4", "F4"]),
    "Am7": ("A1", ["G3", "C4", "E4"]),
    "C": ("C2", ["G3", "C4", "E4"]),
}

TARDE_ORDEN = ["Fmaj7", "Gm7", "Fmaj7", "Gm7", "Dm7", "Bbmaj7", "Am7", "C7sus",
               "Fmaj7", "Gm7", "Dm7", "Am7", "Bbmaj7", "Fmaj7", "Gm7", "C7sus"]

TARDE_MELODIA = """
A5:3 | G5:2 F5:1 | E5:3 | D5:2 R:1 | F5:1.5 E5:.5 D5:1 | D5:3 | C5:2 E5:1 | G5:3 |
A5:2 C6:1 | Bb5:2 A5:1 | F5:3 | E5:2 R:1 | D5:1 F5:1 A5:1 | A5:2 G5:1 | F5:1 D5:1 E5:1 | C5:3
"""


def tema_tarde():
    azar = np.random.default_rng(33)
    tiempo = 60.0 / TARDE_TEMPO
    orden = TARDE_ORDEN + TARDE_ORDEN
    vuelta = len(orden) * 3 * tiempo
    mezcla = np.zeros((s.segundos(vuelta + 6), 2))
    for c, nombre in enumerate(orden):
        bajo_n, acorde = TARDE_ACORDES[nombre]
        inicio = c * 3 * tiempo
        s.poner(mezcla, s.piano(s.nota(bajo_n), 2.8 * tiempo, 0.32, azar), inicio + humano(azar), pan=-0.3)
        for golpe in (1, 2):
            for k, n in enumerate(acorde):
                s.poner(mezcla, s.piano(s.nota(n), 0.9 * tiempo, 0.24, azar), inicio + golpe * tiempo + k * 0.012 + humano(azar, 0.008), pan=-0.05 + 0.08 * k)
    # Melodía en las dos vueltas; la segunda una octava abajo, más íntima.
    for vez, transporte, fuerza in ((0, 0, 0.42), (1, -12, 0.4)):
        for inicio_t, largo, nombre in compases(TARDE_MELODIA):
            momento = vez * 16 * 3 * tiempo + inicio_t * tiempo + humano(azar)
            f = s.nota(nombre) * 2 ** (transporte / 12)
            s.poner(mezcla, s.piano(f, largo * tiempo * 0.97, fuerza, azar), momento, pan=0.15, vol=1.6)
    mezcla = s.sala(mezcla, largo=3.0, humedad=0.5, mezcla=0.32, semilla=13)
    mezcla = s.cerrar_vuelta(mezcla, vuelta)
    return s.normalizar(mezcla, -1.0, rms_db=-22)


TEMAS = {
    "musica.menu": tema_menu,
    "musica.vida_1": tema_semana,
    "musica.vida_2": tema_tarde,
}

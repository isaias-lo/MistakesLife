"""Piezas para fabricar sonido por código: instrumentos, filtros, sala (reverberación) y archivos.

Todo sale de números: no se usa ninguna grabación ni muestra ajena, así que la música y los
ambientes son obra del proyecto y se pueden vender con el juego sin pagar licencia a nadie.
El azar usa siempre una semilla fija: al volver a armar, cada archivo sale idéntico.
"""

import os
import subprocess
import tempfile
import wave

import numpy as np
from scipy import signal

TASA = 44100


def segundos(n):
    return int(round(n * TASA))


def nota(nombre):
    """Frecuencia de una nota escrita como 'A4', 'F#5' o 'Bb3'."""
    letras = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
    paso = letras[nombre[0]]
    resto = nombre[1:]
    if resto.startswith("#"):
        paso += 1
        resto = resto[1:]
    elif resto.startswith("b"):
        paso -= 1
        resto = resto[1:]
    octava = int(resto)
    midi = 12 * (octava + 1) + paso
    return 440.0 * 2 ** ((midi - 69) / 12)


# ---------------------------------------------------------------- filtros

def paso_bajo(x, corte, orden=2):
    sos = signal.butter(orden, min(corte, TASA * 0.45), "low", fs=TASA, output="sos")
    return signal.sosfilt(sos, x, axis=0)


def paso_alto(x, corte, orden=2):
    sos = signal.butter(orden, corte, "high", fs=TASA, output="sos")
    return signal.sosfilt(sos, x, axis=0)


def banda(x, bajo, alto, orden=2):
    sos = signal.butter(orden, [bajo, min(alto, TASA * 0.45)], "band", fs=TASA, output="sos")
    return signal.sosfilt(sos, x, axis=0)


def resonante(x, centro, q):
    """Un filtro de pico (como una formante de la voz)."""
    b, a = signal.iirpeak(centro, q, fs=TASA)
    return signal.lfilter(b, a, x)


# ---------------------------------------------------------------- ruidos

def ruido_blanco(n, azar):
    return azar.standard_normal(n)


def ruido_rosa(n, azar):
    """Ruido con más graves que agudos (como el viento o una ciudad lejos)."""
    blanco = azar.standard_normal(n)
    b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
    a = [1, -2.494956002, 2.017265875, -0.522189400]
    return signal.lfilter(b, a, blanco) * 3.5


def ruido_cafe(n, azar):
    """Ruido muy grave (el rumor de una ciudad entera)."""
    x = np.cumsum(azar.standard_normal(n))
    x = paso_alto(x, 20)
    return x / (np.std(x) + 1e-9)


def curva_lenta(n, azar, cambios_por_segundo, minimo=0.0, maximo=1.0):
    """Una curva suave al azar, para que algo suba y baje solo (viento, tráfico, voces)."""
    puntos = max(4, int(n / TASA * cambios_por_segundo) + 2)
    valores = azar.uniform(minimo, maximo, puntos)
    x = np.linspace(0, puntos - 1, n)
    return np.interp(x, np.arange(puntos), valores)


# ---------------------------------------------------------------- envolventes

def caida(n, velocidad):
    t = np.arange(n) / TASA
    return np.exp(-t * velocidad)


def bordes(x, entrada=0.003, salida=0.02):
    """Entra y sale suave, para que no haga clic."""
    n = len(x)
    e = min(segundos(entrada), n // 2)
    s = min(segundos(salida), n // 2)
    env = np.ones(n)
    if e > 0:
        env[:e] = np.linspace(0, 1, e)
    if s > 0:
        env[n - s:] = np.linspace(1, 0, s)
    if x.ndim == 2:
        env = env[:, None]
    return x * env


# ---------------------------------------------------------------- instrumentos

def piano(freq, dur, fuerza=0.6, azar=None):
    """Piano suave con fieltro: varias cuerdas apenas desafinadas, parciales que se apagan
    distinto y el golpe del martillo. Devuelve una nota mono que dura dur + la resonancia."""
    azar = azar or np.random.default_rng(1)
    cola = 1.4
    n = segundos(dur + cola)
    t = np.arange(n) / TASA
    salida = np.zeros(n)
    inarmonia = 0.00035
    brillo = 0.35 + 0.65 * fuerza
    for k in range(1, 14):
        fk = freq * k * np.sqrt(1 + inarmonia * k * k)
        if fk > 9000:
            break
        amp = (1.0 / k ** 1.25) * np.exp(-(k - 1) * (1.0 - brillo) * 0.5)
        rapida = 2.5 + 0.9 * k + freq / 300
        lenta = 0.35 + 0.12 * k + freq / 900
        env = 0.55 * np.exp(-t * rapida) + 0.45 * np.exp(-t * lenta)
        for desafine in (-0.6, 0.0, 0.7):
            fase = azar.uniform(0, 2 * np.pi)
            salida += amp * env * np.sin(2 * np.pi * (fk + desafine * (fk / 1000)) * t + fase) / 3
    # Al soltar la tecla el apagador baja: se apaga en 0,25 s.
    suelta = segundos(dur)
    apagador = np.ones(n)
    largo = n - suelta
    apagador[suelta:] = np.exp(-np.arange(largo) / TASA * 9)
    salida *= apagador
    # El martillo: un golpecito grave y corto de fieltro.
    golpe = paso_bajo(azar.standard_normal(segundos(0.03)), 900 + 1500 * fuerza) * caida(segundos(0.03), 120)
    salida[: len(golpe)] += golpe * 0.04
    # Más fuerte, más brillante; más suave, más apagado (el fieltro).
    salida = paso_bajo(salida, 3200 + 6000 * fuerza, 1)
    return bordes(salida * fuerza, 0.002, 0.05)


def guitarra(freq, dur, fuerza=0.6, azar=None):
    """Guitarra de nylon pulsada (Karplus-Strong): una cuerda que vibra y se apaga sola."""
    azar = azar or np.random.default_rng(2)
    periodo = TASA / freq - 0.5
    retraso = int(periodo)
    fraccion = periodo - retraso
    n = segundos(dur + 1.0)
    margen = 2
    y = np.zeros(n + margen)
    excitacion = paso_bajo(azar.uniform(-1, 1, retraso), 1200 + 2500 * fuerza)
    y[margen: margen + retraso] = excitacion
    perdida = 0.997 if freq < 200 else 0.994
    i = margen + retraso
    while i < len(y):
        fin = min(i + retraso, len(y))
        m = np.arange(i, fin) - retraso
        promedio_a = 0.5 * (y[m] + y[m - 1])
        promedio_b = 0.5 * (y[m - 1] + y[m - 2])
        y[i:fin] = perdida * ((1 - fraccion) * promedio_a + fraccion * promedio_b)
        i = fin
    salida = y[margen:]
    suelta = segundos(dur)
    salida[suelta:] *= np.exp(-np.arange(n - suelta) / TASA * 6)
    # El cuerpo de madera: dos resonancias graves.
    cuerpo = salida + 0.25 * resonante(salida, 110, 3) + 0.2 * resonante(salida, 220, 4)
    return bordes(cuerpo * fuerza * 0.9, 0.001, 0.05)


def colchon(freqs, dur, fuerza=0.25, azar=None, brillo=1100):
    """Un acorde largo de cuerdas suaves: sierras desafinadas, filtradas, que entran y salen lento."""
    azar = azar or np.random.default_rng(3)
    entrada, salida_t = 1.6, 2.2
    n = segundos(dur + salida_t)
    t = np.arange(n) / TASA
    izquierda = np.zeros(n)
    derecha = np.zeros(n)
    for f in freqs:
        for voz in range(4):
            desafine = 1 + azar.uniform(-0.004, 0.004)
            vibrato = 1 + 0.0015 * np.sin(2 * np.pi * azar.uniform(4.5, 5.5) * t + azar.uniform(0, 6))
            fase = np.cumsum(f * desafine * vibrato) / TASA
            sierra = 2 * (fase - np.floor(fase + 0.5))
            lado = azar.uniform(0.2, 0.8)
            izquierda += sierra * lado
            derecha += sierra * (1 - lado)
    env = np.minimum(1, t / entrada)
    fin = segundos(dur)
    env[fin:] *= np.exp(-(t[fin:] - dur) * 2.2)
    estereo = np.stack([izquierda, derecha], axis=1) * env[:, None]
    estereo = paso_bajo(estereo, brillo, 2)
    estereo = paso_alto(estereo, 220)
    return estereo * fuerza / (len(freqs) * 4) * 1.6


def bajo(freq, dur, fuerza=0.5):
    """Un bajo redondo y suave, casi solo el fundamental."""
    n = segundos(dur + 0.3)
    t = np.arange(n) / TASA
    x = np.sin(2 * np.pi * freq * t) + 0.25 * np.sin(4 * np.pi * freq * t) + 0.08 * np.sin(6 * np.pi * freq * t)
    env = np.minimum(1, t / 0.015) * (0.6 * np.exp(-t * 1.2) + 0.4)
    fin = segundos(dur)
    env[fin:] *= np.exp(-(t[fin:] - dur) * 18)
    return bordes(x * env * fuerza, 0.005, 0.03)


def campana(freq, dur, fuerza=0.3):
    """Una campanita suave (celesta) para adornos."""
    n = segundos(dur + 1.5)
    t = np.arange(n) / TASA
    x = np.zeros(n)
    for razon, amp, vel in ((1, 1, 1.6), (2.0, 0.35, 2.6), (3.01, 0.12, 4.0), (4.2, 0.06, 6.0)):
        x += amp * np.sin(2 * np.pi * freq * razon * t) * np.exp(-t * vel)
    return bordes(x * fuerza * 0.5, 0.002, 0.05)


def maraca(dur, fuerza=0.15, azar=None):
    """Un roce corto de maraca o escobilla."""
    azar = azar or np.random.default_rng(4)
    n = segundos(dur)
    x = banda(azar.standard_normal(n), 4000, 11000) * caida(n, 30)
    return bordes(x * fuerza, 0.004, 0.01)


# ---------------------------------------------------------------- mezcla

def poner(destino, sonido, inicio_s, pan=0.0, vol=1.0):
    """Suma un sonido en el destino (estéreo) a partir de un segundo, con paneo de -1 a 1."""
    i = max(0, segundos(inicio_s))
    if sonido.ndim == 1:
        izq = np.cos((pan + 1) * np.pi / 4)
        der = np.sin((pan + 1) * np.pi / 4)
        sonido = np.stack([sonido * izq, sonido * der], axis=1) * np.sqrt(2)
    fin = min(len(destino), i + len(sonido))
    if fin > i:
        destino[i:fin] += sonido[: fin - i] * vol


def sala(x, largo=2.2, humedad=0.5, mezcla=0.25, semilla=9):
    """Reverberación: la música suena en una pieza de verdad y no pegada a la oreja.
    Respuesta de una sala hecha de ruido que se apaga, distinta en cada oído."""
    azar = np.random.default_rng(semilla)
    n = segundos(largo)
    t = np.arange(n) / TASA
    respuestas = []
    for _ in range(2):
        r = azar.standard_normal(n) * np.exp(-t * 6.9 / largo)
        r = paso_bajo(r, 6500 - 4000 * humedad)
        r[: segundos(0.012)] = 0
        respuestas.append(r / np.sqrt(np.sum(r ** 2)))
    if x.ndim == 1:
        x = np.stack([x, x], axis=1)
    mojado = np.stack([signal.fftconvolve(x[:, 0], respuestas[0]), signal.fftconvolve(x[:, 1], respuestas[1])], axis=1)
    seco = np.zeros_like(mojado)
    seco[: len(x)] = x
    return seco * (1 - mezcla) + mojado * mezcla * 2.2


def cerrar_vuelta(x, largo_vuelta):
    """Para que un tema o un ambiente se repita sin costura: lo que sobra después del final
    (la cola de la sala) se suma al comienzo, y queda exacto del largo de una vuelta."""
    n = segundos(largo_vuelta)
    salida = x[:n].copy()
    sobra = x[n:]
    while len(sobra) > 0:
        m = min(len(sobra), n)
        salida[:m] += sobra[:m]
        sobra = sobra[m:]
    return salida


def fundir_vuelta(x, cruce=2.0):
    """Para ambientes: el final se funde con el comienzo en `cruce` segundos (sin salto)."""
    c = segundos(cruce)
    cuerpo = x[: len(x) - c].copy()
    cola = x[len(x) - c:]
    rampa = np.linspace(0, 1, c)
    if x.ndim == 2:
        rampa = rampa[:, None]
    cuerpo[:c] = cuerpo[:c] * rampa + cola * (1 - rampa)
    return cuerpo


def normalizar(x, pico_db=-1.0, rms_db=None):
    """Deja el volumen parejo: con rms_db fija el volumen medio y las puntas se redondean
    para no pasar el pico; sin rms_db solo sube o baja todo hasta el pico."""
    x = x - np.mean(x, axis=0)
    tope = 10 ** (pico_db / 20)
    if rms_db is None:
        return x * tope / (np.max(np.abs(x)) + 1e-12)
    rms = np.sqrt(np.mean(x ** 2))
    x = x * (10 ** (rms_db / 20) / (rms + 1e-12))
    if np.max(np.abs(x)) > tope * 0.7:
        x = tope * np.tanh(x / tope)
    return x


def guardar_ogg(x, ruta, calidad=4):
    """Escribe el sonido como .ogg (Vorbis), el formato que Unity importa sin ayuda."""
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    canales = 1 if x.ndim == 1 else x.shape[1]
    datos = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "s.wav")
        with wave.open(wav, "wb") as w:
            w.setnchannels(canales)
            w.setsampwidth(2)
            w.setframerate(TASA)
            w.writeframes(datos.tobytes())
        subprocess.run(
            ["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", str(calidad), "-fflags", "+bitexact", "-flags:a", "+bitexact", ruta],
            check=True,
        )


def guardar_mp3(x, ruta):
    """Una muestra en .mp3 para escuchar en el teléfono antes de abrir el juego."""
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    canales = 1 if x.ndim == 1 else x.shape[1]
    datos = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "s.wav")
        with wave.open(wav, "wb") as w:
            w.setnchannels(canales)
            w.setsampwidth(2)
            w.setframerate(TASA)
            w.writeframes(datos.tobytes())
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libmp3lame", "-q:a", "3", ruta], check=True)

"""Con licencia por un accidente (escena.casa.muletas, D8-2c): las muletas y la bota ortopédica.

Va junto con la pieza del reposo (escena.casa.licencia_reposo) cuando la licencia es por un
accidente del trabajo, de trayecto o de tránsito. Dos muletas canadienses de aluminio, apoyadas
en el muro de la cabecera a la derecha del velador; en el piso, la bota ortopédica (el "yeso" de
hoy) con sus velcros; y sobre la frazada, el sobre de la radiografía. Las medidas son desde el
ancla de la cama (ancla.cama), igual que en escena.casa.licencia_reposo: el velador queda en
x = 1,36 y su espalda en z = 0,91, y el muro de la cabecera un poco más atrás.
"""

import math

import comun as c
import papeles as p

ALTO_COLCHON = 0.5
MULETA_X = 1.66
MULETA_PIE_Z = 0.70
MULETA_LARGO = 0.98


def _punto(x, pie_z, giro, arriba, adelante=0.0):
    """Un punto de la muleta inclinada `giro` grados hacia el muro (+z): `arriba` a lo largo del
    tubo desde el pie y `adelante` hacia la pieza (lejos del muro)."""
    a = math.radians(giro)
    y = arriba * math.cos(a) + adelante * math.sin(a)
    z = pie_z + arriba * math.sin(a) - adelante * math.cos(a)
    return (x, y, z)


def muleta(x, giro, aluminio, goma, plastico):
    """Una muleta canadiense: tubo, puño hacia la pieza, abrazadera del antebrazo y la goma del pie."""
    partes = [
        c.cilindro("Tubo muleta", _punto(x, MULETA_PIE_Z, giro, 0.39), 0.011, 0.74, aluminio, lados=14),
        c.cilindro("Tubo alto muleta", _punto(x, MULETA_PIE_Z, giro, 0.86), 0.012, 0.22, plastico, lados=14),
        c.cilindro("Goma muleta", _punto(x, MULETA_PIE_Z, giro, 0.025), 0.017, 0.05, goma, lados=14),
        # Los botones de altura del tubo (se ajusta al largo de quien la usa).
        c.cilindro("Boton altura", _punto(x, MULETA_PIE_Z, giro, 0.55, 0.0), 0.0125, 0.012, plastico, lados=10),
        c.caja("Puno muleta", _punto(x, MULETA_PIE_Z, giro, 0.75, 0.06), (0.03, 0.035, 0.12), goma, bisel=0.008),
        c.caja("Abrazadera", _punto(x, MULETA_PIE_Z, giro, 0.965, 0.035), (0.085, 0.05, 0.03), plastico, bisel=0.012, segmentos=3),
    ]
    for parte in partes:
        c.girar_x(parte, giro)


def muletas():
    aluminio = c.material("aluminio_muleta", (0.74, 0.76, 0.79), aspereza=0.3)
    goma = c.material("goma_muleta", (0.12, 0.12, 0.13), aspereza=0.8)
    plastico = c.material("plastico_muleta", (0.20, 0.22, 0.26), aspereza=0.5)
    muleta(MULETA_X, 12, aluminio, goma, plastico)
    muleta(MULETA_X + 0.12, 10, aluminio, goma, plastico)


def bota():
    """La bota ortopédica en el piso, entre el velador y las muletas, con la punta hacia la pieza."""
    x, z = 1.62, 0.36
    suela = c.material("suela_bota", (0.10, 0.10, 0.11), aspereza=0.85)
    casco = c.material("casco_bota", (0.32, 0.34, 0.37), aspereza=0.5)
    forro = c.material("forro_bota", (1, 1, 1), aspereza=0.95, textura=c.textura_tela("tela_bota", (0.36, 0.38, 0.42), semilla=23))
    velcro = c.material("velcro_bota", (0.15, 0.16, 0.18), aspereza=0.9)

    c.caja("Suela bota", (x, 0.025, z - 0.04), (0.11, 0.05, 0.28), suela, bisel=0.02, segmentos=3)
    c.caja("Empeine bota", (x, 0.09, z - 0.07), (0.1, 0.08, 0.18), forro, bisel=0.035, segmentos=4)
    c.cilindro("Cana bota", (x, 0.27, z + 0.03), 0.055, 0.36, forro, lados=20)
    for lado in (-1, 1):
        c.caja("Varilla bota", (x + lado * 0.058, 0.25, z + 0.03), (0.012, 0.42, 0.045), casco, bisel=0.004)
    for alto in (0.12, 0.24, 0.36):
        c.cilindro("Velcro bota", (x, alto, z + 0.03), 0.06, 0.035, velcro, lados=20)


def radiografia():
    """El sobre de la radiografía, sobre la frazada a los pies de la cama."""
    pix = p.hoja(180, 240, (0.86, 0.80, 0.66), 41)
    p.rect(pix, 0.05, 0.2, 0.06, 0.94, (0.15, 0.42, 0.36))
    p.renglones(pix, 0.3, 0.5, 0.1, 0.6, p.TINTA, 41, paso=0.06, grueso=0.4)
    p.renglones(pix, 0.62, 0.8, 0.1, 0.45, p.AZUL_LAPIZ, 42, paso=0.07, grueso=0.4, mano=True)
    p.en_mesa("Sobre radiografia", p.mat_hoja("sobre_radiografia", pix), 0.55, -0.6, 0.36, 0.27, abajo=ALTO_COLCHON + 0.012, grueso=0.003, giro=14)


def armar():
    muletas()
    bota()
    radiografia()

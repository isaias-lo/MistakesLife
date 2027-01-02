"""Árboles y arbustos con hojas de verdad (D16b, texturas): ramitas recortadas en vez de bolitas.

La copa son láminas cuadradas con una ramita dibujada (Resources/Superficies/ramas.png, la hace
superficies.py); Unity recorta lo que no es hoja con Shaders/Hojas.shader. Las láminas van sobre varias masas,
como crece un árbol de vereda, y cada una mira hacia afuera de la copa para que la luz la redondee. Adentro hay
una masa oscura: tapa los huecos y es la sombra que se ve entre las hojas.
"""
import math

import bpy
import numpy as np

import comun as c

VERDES = [(0.45, 0.60, 0.36), (0.50, 0.64, 0.38), (0.42, 0.58, 0.38)]
SOMBRA = (0.24, 0.32, 0.20)
CORTEZA = (0.38, 0.31, 0.25)


def _mat(nombre, color):
    return bpy.data.materials.get(nombre) or c.material(nombre, color, aspereza=0.9)


def _rama(nombre, puntos, radios, mat, lados=8):
    """Un tubo que se afina siguiendo una línea de puntos (tronco y ramas)."""
    vs, caras = [], []
    puntos = [np.array(p, float) for p in puntos]
    for i, (p, r) in enumerate(zip(puntos, radios)):
        d = puntos[min(i + 1, len(puntos) - 1)] - puntos[max(i - 1, 0)]
        d /= np.linalg.norm(d)
        a = np.cross(d, (0.0, 0.0, 1.0) if abs(d[2]) < 0.9 else (1.0, 0.0, 0.0))
        a /= np.linalg.norm(a)
        b = np.cross(d, a)
        for k in range(lados):
            t = 2 * math.pi * k / lados
            vs.append(c.unity(*(p + r * (math.cos(t) * a + math.sin(t) * b))))
    for i in range(len(puntos) - 1):
        for k in range(lados):
            o, s = i * lados, (k + 1) % lados
            caras.append((o + k, o + lados + k, o + lados + s, o + s))
    malla = bpy.data.meshes.new(nombre)
    malla.from_pydata([tuple(v) for v in vs], [], caras)
    malla.validate()
    malla.shade_smooth()
    return c._objeto(nombre, malla, mat)


def hojas(nombre, masas, cuantas, tamano, semilla, mat):
    """Láminas de ramitas repartidas sobre la unión de `masas` (x, y, z, rx, ry, rz)."""
    rng = np.random.default_rng(semilla)
    m = np.array(masas, float)
    peso = m[:, 3] * m[:, 5] + m[:, 4] * m[:, 3]
    todo = np.average(m[:, :3], axis=0, weights=peso)
    bajo, alto = (m[:, 1] - m[:, 4]).min(), (m[:, 1] + m[:, 4]).max()
    vs, uvs, normales, luces, caras = [], [], [], [], []
    puestas = intentos = 0
    while puestas < cuantas and intentos < cuantas * 40:
        intentos += 1
        k = rng.choice(len(m), p=peso / peso.sum())
        d = rng.standard_normal(3)
        d /= np.linalg.norm(d)
        lugar = m[k, :3] + d * m[k, 3:] * (0.80 + rng.random() * 0.2)
        # Las que quedan dentro de otra masa no se ven: no se ponen.
        if any(j != k and (((lugar - m[j, :3]) / m[j, 3:]) ** 2).sum() < 0.62 for j in range(len(m))):
            continue
        puestas += 1
        n = d / m[k, 3:]
        n = n / np.linalg.norm(n) + rng.standard_normal(3) * 0.34
        n /= np.linalg.norm(n)
        a = np.cross(n, rng.standard_normal(3))
        a /= np.linalg.norm(a)
        b = np.cross(n, a)
        s = tamano * (0.42 + rng.random() * 0.2)
        redondo = lugar - todo
        redondo = redondo / np.linalg.norm(redondo) * 0.55 + d * 0.45
        borde = 0.5 + 0.5 * d[1]
        luz = 0.72 + 0.20 * (lugar[1] - bajo) / (alto - bajo) + 0.12 * borde + (rng.random() - 0.5) * 0.14
        base = len(vs)
        for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            # Las esquinas caen un poco: la ramita se arquea y no parece un cartón.
            q = lugar + (a * u + b * v) * s - n * s * 0.22
            vs.append(tuple(c.unity(*q)))
            uvs.append(((u + 1) / 2, (v + 1) / 2))
            normales.append(tuple(c.unity(*(redondo / np.linalg.norm(redondo)))))
            luces.append(min(1.0, luz))
        caras.append((base, base + 1, base + 2, base + 3))
    malla = bpy.data.meshes.new(nombre)
    malla.from_pydata(vs, [], caras)
    capa = malla.uv_layers.new(name="UVMap")
    color = malla.color_attributes.new("Luz", "BYTE_COLOR", "CORNER")
    for lazo in malla.loops:
        capa.data[lazo.index].uv = uvs[lazo.vertex_index]
        luz = luces[lazo.vertex_index]
        color.data[lazo.index].color_srgb = (luz, luz, luz, 1.0)
    malla.shade_smooth()
    malla.normals_split_custom_set_from_vertices(normales)
    return c._objeto(nombre, malla, mat)


def _unir(partes):
    """Varias partes del mismo material en un solo objeto: al teléfono le cuesta menos dibujarlo."""
    if len(partes) > 1:
        with bpy.context.temp_override(active_object=partes[0], selected_editable_objects=partes):
            bpy.ops.object.join()


def _centro_oscuro(masas, cuanto, mat):
    partes = []
    for x, y, z, rx, ry, rz in masas:
        o = c.esfera("Interior de la copa", (x, y, z), 1.0, mat, escala=(rx * cuanto, ry * cuanto, rz * cuanto), lados=10)
        for v in o.data.vertices:
            v.co *= 1 + 0.10 * math.sin(v.co.x * 9 + x) * math.cos(v.co.y * 8 + z)
        partes.append(o)
    _unir(partes)


def arbol(x=0.0, z=0.0, y=0.0, alto=1.0, semilla=1, detalle=1.0):
    """Árbol de vereda. `alto` 1 mide 3,7 m; `detalle` menor que 1 pone menos hojas (el mapa, visto de lejos)."""
    rng = np.random.default_rng(semilla)
    corteza = _mat("corteza", CORTEZA)
    verde = _mat("ramas_%d" % (semilla % 3), VERDES[semilla % 3])
    sombra = _mat("follaje_sombra", SOMBRA)
    giro = rng.random() * 2 * math.pi
    masas = [(0.0, 2.55, 0.0, 0.92, 0.80, 0.92)]
    for k in range(5):
        a = giro + k * 2 * math.pi / 5 + (rng.random() - 0.5) * 0.5
        r = 0.62 + rng.random() * 0.2
        masas.append((r * math.cos(a), 2.12 + rng.random() * 0.55, r * math.sin(a), 0.62 + rng.random() * 0.14, 0.50 + rng.random() * 0.12, 0.62 + rng.random() * 0.14))
    masas.append((0.18 * math.cos(giro), 3.08, 0.18 * math.sin(giro), 0.60, 0.52, 0.60))
    mundo = [(x + a * alto, y + b * alto, z + d * alto, e * alto, f * alto, g * alto) for a, b, d, e, f, g in masas]

    chueco = np.array([(rng.random() - 0.5) * 0.22, 0, (rng.random() - 0.5) * 0.22])
    pie = np.array([x, y, z], float)
    tramo = [pie + (np.array([0, h, 0]) + chueco * k) * alto for h, k in ((0, 0), (0.12, 0), (0.8, 0.6), (1.5, 1), (2.3, 0.7))]
    madera = [_rama("Tronco", tramo, [r * alto for r in (0.165, 0.115, 0.095, 0.082, 0.05)], corteza, lados=9 if detalle >= 1 else 5)]
    for i, masa in enumerate(mundo[1:6]):
        if detalle < 1 and i % 2:
            continue
        sale = tramo[2] + (tramo[3] - tramo[2]) * (0.35 + 0.13 * i)
        llega = np.array(masa[:3])
        medio = (sale + llega) / 2 - np.array([0, 0.12 * alto, 0])
        madera.append(_rama("Rama", [sale, medio, llega], [0.05 * alto, 0.038 * alto, 0.018 * alto], corteza, lados=5))
    _unir(madera)

    # Un árbol más grande tiene más hojas, no hojas más grandes.
    hoja = 0.70 * alto ** 0.55
    _centro_oscuro(mundo, 0.62, sombra)
    hojas("Hojas", mundo, int(270 * detalle * alto ** 0.9), hoja / max(detalle, 0.45) ** 0.35, semilla, verde)


def arbusto(centro, radio, escala=(1.0, 1.0, 1.0), semilla=1, detalle=1.0):
    """Arbusto o planta de jardín: una masa de ramitas del tamaño de la esfera que reemplaza."""
    x, y, z = centro
    ex, ey, ez = (radio * e for e in escala)
    masa = [(x, y, z, ex, ey, ez)]
    largo = max(ex, ez)
    if largo > 1.6 * min(ex, ez):  # un seto o una jardinera larga: varias matas en fila
        n = max(2, round(largo / min(ex, ez)))
        eje = 0 if ex > ez else 2
        masa = []
        for k in range(n):
            p = [x, y, z]
            p[eje] += -largo + (2 * k + 1) * largo / n
            r = [ex, ey, ez]
            r[eje] = 1.25 * largo / n
            masa.append((*p, *r))
    _centro_oscuro(masa, 0.55, _mat("follaje_sombra", SOMBRA))
    area = sum(a[3] * a[4] + a[4] * a[5] + a[3] * a[5] for a in masa)
    tamano = min(0.42, 1.5 * min(ex, ey, ez))
    hojas("Hojas", masa, int(min(220, max(18, 13.0 * area / tamano ** 2 * detalle))), tamano, semilla, _mat("ramas_%d" % (semilla % 3), VERDES[semilla % 3]))

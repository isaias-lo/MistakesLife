"""La gente del juego: piezas para armar cualquier persona (acuerdo con Isaias del 28-11-2026).

Una persona se arma con piezas compartidas, así pesa poco:
- gente.cabeza: una sola cabeza base. Su forma cambia con "llaves de forma" (blend shapes en Unity):
  ancha, angosta, menton, nariz_grande, nariz_chica, labios_gruesos y pomulos, de 0 a 100.
- gente.ojos: ojos, iris, párpados y pestañas (llaves ojos_grandes y edad, que baja el párpado).
- gente.cejas_finas, gente.cejas_gruesas, gente.lentes.
- gente.pelo_rapado, gente.pelo_corto, gente.pelo_largo, gente.pelo_mono (el moño).
- gente.barba_bigote, gente.barba_corta, gente.barba_completa.
- gente.cuerpo_hombre, gente.cuerpo_mujer, gente.cuerpo_nino.
El pelo y la barba tienen las mismas llaves que la cabeza: Unity les pone los mismos valores y
calzan con cualquier cara.

Colores: los materiales se llaman piel, pelo, iris, polera, pantalon y zapatos, y Unity les pone el
color de cada persona. La textura de la cara es casi blanca (labios, rubor y párpados un poco más
oscuros): multiplicada por el color de piel da la cara de cualquier tono.

Estilo "rasgos marcados" (estilo A de los bocetos) con la cabeza un poco más grande que la real
(opción B). Medidas: la cabeza mide 0,27 m de alto en un adulto de 1,70 m.
Todo mira hacia -z de Unity (hacia la cámara de la maqueta). La cabeza tiene su centro en el origen;
los cuerpos tienen los pies en el origen y el cuello en CUELLO * estatura / 1,70.
"""

import math

import bmesh
import bpy
import numpy as np

import comun as c

R_CABEZA = 0.124          # radio de la cabeza de un adulto de 1,70 m (en metros)
CUELLO = 1.50 + 0.92 * R_CABEZA  # altura del centro de la cabeza en un adulto de 1,70 m
SEGMENTOS, ANILLOS = 88, 60      # unos 10.400 triángulos para la cabeza

# Perfil de la cabeza (en radios): para cada altura, el ancho y cuánto sale adelante y atrás.
ALTURAS = [-1.0, -0.96, -0.88, -0.72, -0.5, -0.3, -0.1, 0.1, 0.3, 0.5, 0.7, 0.85, 0.95, 1.0]
ANCHO = [0.0, 0.18, 0.32, 0.50, 0.63, 0.70, 0.73, 0.75, 0.76, 0.74, 0.65, 0.50, 0.30, 0.0]
ADELANTE = [0.0, 0.50, 0.74, 0.82, 0.86, 0.87, 0.86, 0.86, 0.89, 0.87, 0.78, 0.60, 0.34, 0.0]
ATRAS = [0.0, 0.12, 0.22, 0.36, 0.56, 0.80, 0.94, 1.00, 1.02, 1.00, 0.90, 0.68, 0.38, 0.0]

BASE = dict(ancho=1.0, mandibula=1.0, menton=0.0, nariz=1.0, nariz_ancho=1.0, labios=1.0, pomulos=1.0,
            sonrisa=0.0, enojo=0.0, pena=0.0)

# Cada llave es cuánto cambian los rasgos al ponerla en 100.
LLAVES = {
    "ancha": dict(ancho=1.08, mandibula=1.10),
    "angosta": dict(ancho=0.92, mandibula=0.86),
    "menton": dict(menton=0.7),
    "nariz_grande": dict(nariz=1.35, nariz_ancho=1.3),
    "nariz_chica": dict(nariz=0.65, nariz_ancho=0.9),
    "labios_gruesos": dict(labios=1.4),
    "pomulos": dict(pomulos=1.7),
    # Gestos (D15-5g, idea 14): la cara de tu gente cambia según cómo está contigo. La cabeza, el
    # pelo, la barba y las cejas tienen las mismas tres llaves, así el gesto calza en toda la cara.
    "sonrisa": dict(sonrisa=1.0),
    "enojo": dict(enojo=1.0),
    "pena": dict(pena=1.0),
}

GESTOS = ("sonrisa", "enojo", "pena")

OJO_X, OJO_Z, OJO_R = 0.29, 0.06, 0.135
IRIS_CORTE = 0.83                          # el iris es el casquete de adelante del ojo...
IRIS_R = math.sqrt(1 - IRIS_CORTE ** 2)    # ...de este radio (en radios del ojo)


def _campana(d2, s):
    return np.exp(-d2 / (2 * s * s))


def _suave(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3 - 2 * t)


def _esfera_base():
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=SEGMENTOS, v_segments=ANILLOS, radius=1.0)
    return bm


_ESFERA = None


def _puntos_esfera():
    global _ESFERA
    if _ESFERA is None:
        bm = _esfera_base()
        _ESFERA = np.array([v.co[:] for v in bm.verts])
        bm.free()
    return _ESFERA


def forma_cabeza(rasgos):
    """Posiciones de la cabeza (en radios, cara hacia -y de Blender) para unos rasgos."""
    R = dict(BASE, **rasgos)
    V = _puntos_esfera()
    Z = np.clip(V[:, 2], -1, 1)
    rr = np.sqrt(np.clip(1 - Z * Z, 1e-9, 1))
    cx, cy = V[:, 0] / rr, V[:, 1] / rr
    w = np.interp(Z, ALTURAS, ANCHO) * R["ancho"]
    baja = np.clip((-Z - 0.2) / 0.8, 0, 1)
    w *= 1 - (1 - R["mandibula"]) * baja
    adelante, atras = np.interp(Z, ALTURAS, ADELANTE), np.interp(Z, ALTURAS, ATRAS)
    frente = cy < 0
    plano = np.where((Z > -0.75) & (Z < 0.75), 0.75, 1.0)  # la cara es más plana que el cráneo
    sy = np.sign(cy) * np.abs(cy) ** np.where(frente, plano, 1.0)
    sx = np.sign(cx) * np.abs(cx) ** np.where(frente, plano, 1.0)
    x = w * sx
    y = np.where(frente, adelante * sy, atras * sy)
    # El tercio de abajo (de la nariz al mentón) mide lo mismo que el del medio: se acorta un poco.
    z = np.where(Z > -0.4, Z * 1.08, -0.432 + (Z + 0.4) * 0.88)
    # Bajo la mandíbula la cabeza no es redonda: sube hacia el cuello y marca el borde del mentón.
    bajo = _suave((-Z - 0.60) / 0.40) * _suave((cy + 0.55) / 0.5)
    z += bajo * 0.26
    fr = np.clip(-cy, 0, 1) ** 2

    dy = _relieve(x, z, R) * fr
    gx, gz, gy = _gesto(x, z, R)
    x = x + gx * fr
    z = z + gz * fr
    dy = dy + gy * fr
    return np.stack([x, y - dy, z], 1)


def _gesto(x, z, R):
    """Cuánto se mueve cada punto de la cara (de frente, en radios) con el gesto: (hacia el lado,
    hacia arriba, hacia afuera). Gestos sobrios de adulto, nunca de caricatura:
    - sonrisa: las comisuras suben y se abren y las mejillas suben un poco.
    - enojo: las comisuras bajan, la punta de adentro de las cejas baja y se arruga el entrecejo.
    - pena: las comisuras bajan y la punta de adentro de las cejas sube."""
    def g(px, pz, s, sz=None):
        sz = s if sz is None else sz
        return np.exp(-((x - px) ** 2 / (2 * s * s) + (z - pz) ** 2 / (2 * sz * sz)))

    sonrisa, enojo, pena = R["sonrisa"], R["enojo"], R["pena"]
    gx = np.zeros_like(x)
    gz = np.zeros_like(x)
    gy = np.zeros_like(x)
    for lado in (-1, 1):
        comisura = g(lado * 0.21, -0.515, 0.065, 0.05)
        gz += comisura * (0.095 * sonrisa - 0.055 * enojo - 0.075 * pena)
        gx += lado * comisura * 0.045 * sonrisa
        mejilla = g(lado * 0.40, -0.24, 0.12, 0.10)
        gz += mejilla * 0.045 * sonrisa
        gy += mejilla * 0.035 * sonrisa
        ceja = g(lado * 0.15, 0.21, 0.07, 0.06)
        gz += ceja * (-0.075 * enojo + 0.070 * pena)
    gy += g(0, 0.17, 0.05, 0.05) * (-0.025 * enojo)   # el entrecejo se hunde un poco
    return gx, gz, gy


def _gesto_en(px, pz, R):
    """El gesto en un solo punto de la cara (para las cejas, que van encima de la piel)."""
    gx, gz, gy = _gesto(np.array([px]), np.array([pz]), R)
    return float(gx[0]), float(gz[0]), float(gy[0])


def _relieve(x, z, R):
    """Cuánto sale (o se hunde, si es negativo) la cara en cada punto de frente (x, z), en radios.

    Lo usa la forma de la cabeza y también la textura, que pinta sombra suave en los huecos."""
    def bulto(px, pz, s, alto, sz=None):
        """Un relieve: redondo de radio s, o alargado si se da sz (alto distinto del ancho)."""
        sz = s if sz is None else sz
        return np.exp(-((x - px) ** 2 / (2 * s * s) + (z - pz) ** 2 / (2 * sz * sz))) * alto

    dy = np.zeros_like(x)
    for lado in (-1, 1):
        dy += bulto(lado * OJO_X, OJO_Z, 0.10, -0.11, 0.085)                  # cuenca del ojo
        dy += bulto(lado * (OJO_X - 0.12), OJO_Z + 0.02, 0.05, -0.03)          # rincón junto a la nariz
        dy += bulto(lado * (OJO_X + 0.02), 0.21, 0.13, 0.05, 0.045)            # arco de la ceja
        dy += bulto(lado * 0.62, 0.30, 0.08, -0.03)                           # sien
        dy += bulto(lado * 0.43, -0.13, 0.11, 0.055 * R["pomulos"], 0.08)     # pómulo
        dy += bulto(lado * 0.50, -0.38, 0.10, -0.02 * R["pomulos"])           # bajo el pómulo
        dy += bulto(lado * 0.095 * R["nariz_ancho"], -0.31, 0.04, 0.085 * R["nariz"], 0.05)  # aleta
        dy += bulto(lado * 0.055 * R["nariz_ancho"], -0.365, 0.022, -0.035, 0.012)  # agujero de la nariz
        dy += bulto(lado * 0.17, -0.42, 0.025, -0.012, 0.07)                  # surco de la nariz a la boca
        dy += bulto(lado * 0.205, -0.515, 0.03, -0.03)                        # comisura
        dy += bulto(lado * 0.03, -0.43, 0.012, 0.01, 0.035)                   # filtro (dos bordes)
        dy += bulto(lado * 0.36, -0.78, 0.10, 0.02 * R["mandibula"], 0.06)    # ángulo de la mandíbula
    # Nariz: un filo que crece desde entre los ojos hasta la punta, con la punta redonda.
    t = np.clip((0.12 - z) / 0.42, 0, 1)
    en_nariz = _suave((0.16 - z) / 0.08) * _suave((z + 0.38) / 0.05)
    dy += en_nariz * _campana((x / (0.065 * R["nariz_ancho"])) ** 2, 1.0) * (0.035 + 0.17 * t ** 1.5) * R["nariz"]
    dy += bulto(0, -0.29, 0.045 * R["nariz_ancho"], 0.05 * R["nariz"], 0.045)   # punta
    dy += bulto(0, -0.375, 0.035, -0.02, 0.015)                               # bajo la nariz
    dy += bulto(0, -0.455, 0.13, 0.05 * R["labios"], 0.035)                   # labio de arriba
    dy += bulto(0, -0.575, 0.12, 0.055 * R["labios"], 0.04)                   # labio de abajo
    dy += bulto(0, -0.515, 0.17, -0.03, 0.008)                                # línea de la boca
    dy += bulto(0, -0.665, 0.11, -0.03, 0.03)                                 # hoyo bajo el labio
    dy += bulto(0, -0.79, 0.12, 0.07 + 0.04 * R["menton"], 0.07)              # mentón
    return dy


def _normales(P):
    bm = _esfera_base()
    for v, p in zip(bm.verts, P):
        v.co = p
    bm.normal_update()
    N = np.array([v.normal[:] for v in bm.verts])
    bm.free()
    return N


def _frontal(P):
    return np.clip(-P[:, 1] / np.maximum(1e-6, np.hypot(P[:, 0], P[:, 1])), 0, 1)


# ------------------------------------------------------------------ mallas con llaves de forma

def _a_unity(P, escala):
    """De radios de la cabeza a metros, girada para que la cara mire hacia -z de Unity."""
    Q = P * escala
    Q[:, 0] *= -1
    Q[:, 1] *= -1
    return Q


def _malla(nombre, bm, materiales):
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me)
    obj = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(obj)
    for m in materiales:
        me.materials.append(m)
    me.shade_smooth()
    return obj


def _poner_llaves(obj, posiciones):
    """`posiciones(rasgos)` da las posiciones de los vértices para esos rasgos; una llave por rasgo."""
    obj.shape_key_add(name="Basis")
    for nombre, rasgos in LLAVES.items():
        llave = obj.shape_key_add(name=nombre)
        llave.data.foreach_set("co", posiciones(rasgos).astype(np.float32).ravel())
        llave.value = 0.0  # en reposo: Unity pone el valor de cada persona


def _textura_cara():
    """Casi blanca: Unity la multiplica por el color de piel. Rubor, párpados, labios y nariz,
    una variación muy suave de la piel para que no parezca plástico, y sombra suave en los huecos
    de la cara (ojos, nariz, boca, mentón): en el juego la luz es pareja y sin esa sombra la cara
    se ve plana, como una máscara."""
    n = 512
    v, u = np.indices((n, n)) / n
    x = u * 1.6 - 0.8
    z = (1 - v) * 2.24 - 1.12
    col = np.ones((n, n, 3))

    def mezcla(m, color):
        nonlocal col
        col = col * (1 - m[..., None]) + np.array(color) * m[..., None]

    # Piel con manchas muy suaves (siempre las mismas: semilla fija).
    manchas = c._ruido(n, n, 24, 11) * 0.6 + c._ruido(n, n, 6, 12) * 0.4
    col *= (0.975 + 0.03 * manchas)[..., None]
    for lado in (-1, 1):
        mezcla(0.07 * np.exp(-((x - lado * 0.40) ** 2 + (z + 0.20) ** 2) / 0.025), (0.97, 0.80, 0.78))  # mejillas
        mezcla(0.22 * np.exp(-((x - lado * OJO_X) ** 2 / 0.014 + (z - 0.15) ** 2 / 0.0015)), (0.78, 0.72, 0.72))  # pliegue del párpado
        mezcla(0.14 * np.exp(-((x - lado * OJO_X) ** 2 / 0.010 + (z + 0.03) ** 2 / 0.0015)), (0.82, 0.74, 0.76))  # ojera
        mezcla(0.35 * np.exp(-((x - lado * 0.05) ** 2 / 0.0005 + (z + 0.365) ** 2 / 0.00015)), (0.45, 0.38, 0.38))  # agujeros de la nariz
    mezcla(0.06 * np.exp(-(x ** 2 / 0.004 + (z + 0.29) ** 2 / 0.004)), (0.97, 0.80, 0.78))  # punta de la nariz
    mezcla(0.06 * np.exp(-(x ** 2 / 0.05 + (z + 0.80) ** 2 / 0.01)), (0.95, 0.85, 0.82))    # mentón
    # Labios: el de arriba con su arco, el de abajo más lleno; el color se apaga en el borde.
    lx = x / 0.185
    arriba = (z + 0.515) / 0.05
    abajo = -(z + 0.515) / 0.065
    forma = np.where(z > -0.515, lx ** 2 + (arriba - 0.22 * np.abs(np.sin(lx * 3.1))) ** 2, lx ** 2 + abajo ** 2)
    labio = np.clip((1 - forma) * 3, 0, 1)
    mezcla(labio * 0.75, (0.88, 0.62, 0.62))
    mezcla(labio * np.clip(-(z + 0.515) / 0.05, 0, 1) * 0.2, (1.0, 0.85, 0.85))  # brillo del labio de abajo
    mezcla(np.clip((1 - (lx ** 2 + ((z + 0.515) / 0.007) ** 2)) * 3, 0, 1) * 0.55, (0.50, 0.36, 0.36))  # línea de la boca
    # Huecos y salientes: lo que queda más hundido que sus alrededores se oscurece.
    hondo = _relieve(x, z, BASE)
    local = hondo - _desenfocar(hondo, 22)
    luz = 1 + 2.0 * np.clip(local, -0.10, 0) + 0.6 * np.clip(local, 0, 0.05)
    cara = _suave((1 - (x / 0.72) ** 2 - ((z + 0.2) / 0.9) ** 2) / 0.2)  # solo en la cara
    col *= (1 + (luz - 1) * cara)[..., None]
    pix = np.concatenate([np.clip(col, 0, 1), np.ones((n, n, 1))], 2)
    return c.imagen("cara", pix[::-1].copy())


def _desenfocar(m, r):
    """Promedio de cada pixel con sus vecinos a r pixeles (dos pasadas de caja: casi gaussiano)."""
    for _ in range(2):
        for eje in (0, 1):
            pad = [(0, 0), (0, 0)]
            pad[eje] = (r + 1, r)
            q = np.cumsum(np.pad(m, pad, mode="edge"), axis=eje)
            m = (np.take(q, np.arange(2 * r + 1, q.shape[eje]), axis=eje) - np.take(q, np.arange(0, q.shape[eje] - 2 * r - 1), axis=eje)) / (2 * r + 1)
    return m


def _uv_cara(x, z, y):
    """Proyección de frente. Atrás usa el borde de la textura (piel lisa) a su misma altura: así
    los triángulos que cruzan el lado no estiran toda la textura (salía una raya en la mandíbula)."""
    v = min(1.0, max(0.0, (z + 1.12) / 2.24))
    if y < 0:
        return (min(1.0, max(0.0, (x + 0.8) / 1.6)), v)
    return (1.0 if x > 0 else 0.0, v)


def _orejas(bm, ancho):
    """Dos orejas: un disco con borde y la concha hundida, abiertas hacia atrás; siguen el ancho."""
    for lado in (-1, 1):
        geo = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=1.0)
        for v in geo["verts"]:
            gx, gy, gz = v.co
            r2 = gy * gy + gz * gz
            # Grosor: la cara de afuera se hunde al centro (la concha) y deja el borde.
            hx = 0.055 * gx
            if gx > 0:
                hx -= 0.07 * max(0.0, 1 - r2 / 0.55) * gx
            hy = 0.15 * gy * (0.75 if gz < -0.3 else 1.0)  # el lóbulo es más angosto
            hz = 0.25 * gz
            # Se abre hacia atrás: la parte de atrás sale más de la cabeza.
            a = math.radians(22)
            px = hx * math.cos(a) + hy * math.sin(a)
            py = -hx * math.sin(a) + hy * math.cos(a)
            v.co = (lado * (px + 0.72 * ancho + 0.03), py + 0.10, hz - 0.11)


def cabeza():
    textura = _textura_cara()
    piel = c.material("piel", (1, 1, 1), aspereza=0.8, textura=textura)

    def construir(rasgos):
        R = dict(BASE, **rasgos)
        bm = _esfera_base()
        P = forma_cabeza(rasgos)
        for v, p in zip(bm.verts, P):
            v.co = p
        _orejas(bm, R["ancho"])
        return bm

    bm = construir({})
    capa = bm.loops.layers.uv.new()
    for cara in bm.faces:
        for lazo in cara.loops:
            x, y, z = lazo.vert.co
            lazo[capa].uv = _uv_cara(x, z, y)
    for v in bm.verts:
        v.co = _a_unity(np.array([v.co[:]]), R_CABEZA)[0]
    obj = _malla("Cabeza", bm, [piel])
    bm.free()

    def posiciones(rasgos):
        b = construir(rasgos)
        P = np.array([v.co[:] for v in b.verts])
        b.free()
        return _a_unity(P, R_CABEZA)

    _poner_llaves(obj, posiciones)
    return obj


# ------------------------------------------------------------------ pelo y barba

_VECINOS = None


def _difuminar(m, veces=3):
    """Suaviza una máscara con sus vecinos en la malla, para que su borde cruce varias filas y
    columnas de la esfera: así la línea donde el pelo entra bajo la piel no sale en escalones."""
    global _VECINOS
    if _VECINOS is None:
        bm = _esfera_base()
        n = len(bm.verts)
        a = np.array([[e.verts[0].index, e.verts[1].index] for e in bm.edges])
        bm.free()
        _VECINOS = (a, np.bincount(a.ravel(), minlength=n))
    a, grado = _VECINOS
    for _ in range(veces):
        suma = np.zeros_like(m)
        np.add.at(suma, a[:, 0], m[a[:, 1]])
        np.add.at(suma, a[:, 1], m[a[:, 0]])
        m = 0.5 * m + 0.5 * suma / np.maximum(grado, 1)
    return m


def _cascara(nombre, cuanto, crecer, mat, alargar=None, ralo=False, quitar=None):
    """Copia de la cabeza que sale hacia afuera donde `cuanto` (0 a 1) es alto y queda escondida bajo
    la piel donde es 0: el borde del pelo o de la barba sale suave, sin escalones.
    `ralo`: el grosor crece de a poco desde el borde (como una barba, que en la mejilla es corta y en
    el mentón larga) en vez de salir de golpe. `quitar`: vértices cuyas caras se borran."""
    pasadas = 7 if ralo else 3

    def grosor(m):
        if ralo:
            return crecer * m * m - 0.02 * (1 - m) ** 2
        return crecer * m - 0.03 * (1 - m)

    def posiciones_radios(rasgos):
        P = forma_cabeza(rasgos)
        N = _normales(P)
        base = forma_cabeza({})
        m = _difuminar(cuanto(base), pasadas)  # la máscara sale siempre de la cara base: así no cambia la malla
        Q = P + N * grosor(m)[:, None]
        if alargar is not None:
            Q = alargar(Q, m)
        return Q

    bm = _esfera_base()
    bm.verts.index_update()
    for v, p in zip(bm.verts, posiciones_radios({})):
        v.co = p
    # Se borran las caras que quedan siempre escondidas (pesan sin verse).
    m = _difuminar(cuanto(forma_cabeza({})), pasadas)
    fuera = np.zeros(len(m), bool) if quitar is None else quitar
    escondidas = [f for f in bm.faces if all(m[v.index] < 0.02 for v in f.verts) or any(fuera[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=escondidas, context="FACES_ONLY")
    sueltos = [v for v in bm.verts if not v.link_faces]
    indices_sueltos = {v.index for v in sueltos}
    bmesh.ops.delete(bm, geom=sueltos, context="VERTS")
    # Coordenadas de textura alrededor de la cabeza (los mechones corren hacia abajo); la costura
    # queda atrás y cada cara la cruza sin dar la vuelta entera a la textura.
    capa = bm.loops.layers.uv.new()
    for cara in bm.faces:
        uvs = []
        for lazo in cara.loops:
            x, y, z = lazo.vert.co
            uvs.append([math.atan2(x, -y) / (2 * math.pi) + 0.5, z * 0.5 + 0.5])
        if max(u for u, _ in uvs) - min(u for u, _ in uvs) > 0.5:
            for par in uvs:
                if par[0] < 0.5:
                    par[0] += 1.0
        for lazo, par in zip(cara.loops, uvs):
            lazo[capa].uv = par
    for v in bm.verts:
        v.co = _a_unity(np.array([v.co[:]]), R_CABEZA)[0]
    obj = _malla(nombre, bm, [mat])
    bm.free()
    total = len(_puntos_esfera())
    quedan = np.array([i for i in range(total) if i not in indices_sueltos])

    def posiciones(rasgos):
        return _a_unity(posiciones_radios(rasgos)[quedan], R_CABEZA)

    _poner_llaves(obj, posiciones)
    return obj


def _textura_pelo():
    """Mechones: rayas finas a lo largo, más claras y más oscuras, casi blancas (Unity las tiñe
    con el color de pelo de cada persona). Siempre el mismo dibujo (semilla fija)."""
    n = 256
    finos = c._ruido(n, n, 48, 21, escala_x=2)
    gruesos = c._ruido(n, n, 96, 22, escala_x=7)
    valor = 0.70 + 0.18 * finos + 0.12 * gruesos
    pix = np.ones((n, n, 4))
    pix[..., :3] = valor[..., None]
    return c.imagen("mechones", pix)


def _mat_pelo():
    return c.material("pelo", (1, 1, 1), aspereza=0.55, textura=_textura_pelo())


def _radio_en_anillo(Q, z0, zc):
    """Para cada vértice, cuánto mide la cabeza (con su pelo) hacia su mismo lado a la altura zc."""
    alturas = np.unique(np.round(z0, 6))
    anillo = np.abs(z0 - alturas[np.argmin(np.abs(alturas - zc))]) < 1e-5
    a = np.arctan2(Q[anillo, 0], Q[anillo, 1])
    r = np.hypot(Q[anillo, 0], Q[anillo, 1])
    orden = np.argsort(a)
    a, r = a[orden], r[orden]
    a = np.concatenate([a - 2 * np.pi, a, a + 2 * np.pi])
    r = np.concatenate([r, r, r])
    return np.interp(np.arctan2(Q[:, 0], Q[:, 1]), a, r)


def pelo(peinado):
    P0 = forma_cabeza({})
    f0 = _frontal(P0)
    z0 = P0[:, 2]
    x0 = np.abs(P0[:, 0])
    frente = 0.56 - 0.05 * _suave((x0 - 0.3) / 0.2)
    quitar = None
    if peinado == "rapado":
        linea = np.where(f0 > 0.55, frente + 0.02, 0.10 + (frente - 0.10) * _suave((f0 - 0.4) / 0.15))
        linea = np.where(f0 < 0.4, -0.45 + 0.55 * _suave(f0 / 0.4), linea)
        crecer = 0.015
    elif peinado == "largo":
        # La línea de la frente es un arco que baja hacia las sienes y sigue delante de la oreja.
        arco = 0.58 - 0.30 * _suave(x0 / 0.68) ** 1.5
        linea = np.where(f0 > 0.6, arco, arco - (0.6 - f0) * 4.0)
        crecer = 0.07
        # Las puntas: se borra la última vuelta de abajo, que se juntaría en un punto.
        quitar = _puntos_esfera()[:, 2] < -0.985
    else:  # corto y moño
        lado, atras = 0.10, -0.55
        linea = np.where(f0 > 0.55, frente, np.where(f0 < 0.4, atras + (lado - atras) * _suave(f0 / 0.55), lado + (frente - lado) * _suave((f0 - 0.4) / 0.15)))
        crecer = 0.05 if peinado == "corto" else 0.04
    if peinado != "largo":
        # Sobre la oreja el pelo corto sube y la deja a la vista; atrás baja de nuevo a la nuca.
        oreja = _campana((P0[:, 1] - 0.10) ** 2, 0.17) * _suave((x0 - 0.45) / 0.15)
        linea = linea * (1 - oreja) + 0.20 * oreja
    # El borde del pelo no es una regla: ondula un poco (siempre igual, sin azar).
    linea = linea + 0.018 * np.sin(P0[:, 0] * 23 + 0.7) + 0.010 * np.sin(P0[:, 0] * 51 + P0[:, 1] * 30)
    mascara = _suave((z0 - linea) / 0.05)
    if peinado == "largo":
        # Lo que cuelga (bajo las orejas) no se une con la parte escondida bajo la cara: si no, el
        # borde de adelante del pelo se estira en diagonal hasta debajo del mentón.
        quitar = quitar | ((z0 < -0.05) & (_difuminar(mascara) <= 0.3))

    def cuanto(P):
        return mascara

    def alargar(Q, m):
        Q = Q.copy()
        if peinado == "largo":
            # Raya al medio: el pelo se abre hacia los lados desde una línea sobre la frente.
            raya = _campana(P0[:, 0] ** 2, 0.035) * _suave((z0 - 0.55) / 0.15) * _suave((0.35 - P0[:, 1]) / 0.3)
            Q[:, 2] -= 0.025 * raya
            # El pelo tiene cuerpo a los lados y abajo, no es un casco pegado al cráneo.
            lados = _suave((0.75 - f0) / 0.3) * _suave((z0 + 0.6) / 0.5) * _suave((0.55 - z0) / 0.4)
            r = np.hypot(Q[:, 0], Q[:, 1])
            Q[:, :2] *= (1 + 0.07 * lados * (m > 0.3))[:, None]
            # Bajo las orejas ya no sigue el cráneo: cae derecho desde lo más ancho de la cabeza,
            # se abre apenas y se va hacia atrás para pasar detrás de los hombros.
            zc = -0.05
            cae = (z0 < zc) & (m > 0.3)
            t = np.clip((zc - z0) / (zc + 1), 0, 1)
            ancho = _radio_en_anillo(Q, z0, zc) * (1 + 0.07 * t)
            r = np.maximum(np.hypot(Q[:, 0], Q[:, 1]), 1e-6)
            # Se separa de la cara de a poco, sin escalón a la altura de la oreja.
            nuevo = np.where(cae, r + (np.maximum(r, ancho) - r) * _suave(t / 0.3), r)
            Q[:, 0] *= nuevo / r
            Q[:, 1] *= nuevo / r
            # Largo hasta los hombros; más largo atrás y con las puntas disparejas (siempre igual).
            a = np.arctan2(P0[:, 0], P0[:, 1])
            largo = 2.2 + 0.35 * (1 - f0) + 0.06 * np.sin(a * 7) + 0.04 * np.sin(a * 13 + 1)
            Q[:, 2] = np.where(cae, zc - t * (largo + zc), Q[:, 2])
            Q[:, 1] += np.where(cae, t * 0.35 * (1 - f0), 0)
        elif peinado == "corto":
            arriba = (m > 0.5) & (Q[:, 2] > 0.3)
            Q[:, 2] += np.where(arriba, 0.03 * Q[:, 2], 0)
        return Q

    nombre = {"mono": "Pelo con moño"}.get(peinado, "Pelo " + peinado)
    mat = _mat_pelo()
    obj = _cascara(nombre, cuanto, crecer, mat, alargar, quitar=quitar)
    if peinado == "mono":
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.3)
        for v in bm.verts:
            v.co = _a_unity(np.array([[v.co.x, v.co.y + 0.75, v.co.z + 0.62]]), R_CABEZA)[0]
        _malla("Moño", bm, [mat])
        bm.free()
    return obj


def barba(tipo):
    P0 = forma_cabeza({})
    f0 = _frontal(P0)
    x, y, z = P0[:, 0], P0[:, 1], P0[:, 2]
    boca = 1 - _suave(((x / 0.2) ** 2 + ((z + 0.52) / 0.075) ** 2 - 1) / 0.6)
    # El bigote cubre el labio de arriba y en los lados baja un poco hasta las comisuras.
    caida = 0.08 * _suave((np.abs(x) - 0.12) / 0.14)
    bigote = _suave((f0 - 0.72) / 0.1) * _suave((0.29 - np.abs(x)) / 0.05) * _suave((-0.36 - z) / 0.03) * _suave((z + 0.48 + caida) / 0.03)
    if tipo == "bigote":
        mascara = bigote
    else:
        # La línea de la mejilla no es horizontal: baja en diagonal desde la patilla a la comisura.
        ax = np.abs(x)
        mejilla = -0.42 + 0.55 * _suave((ax - 0.22) / 0.45)
        # Atrás termina delante de la oreja y sigue el ángulo de la mandíbula hacia el cuello.
        atras = 0.0 + 0.4 * _suave((-0.35 - z) / 0.35)
        mandibula = _suave((mejilla - z) / 0.12) * _suave((atras - y) / 0.1)
        # La patilla baja delante de la oreja y se une a la barba sin esquina.
        patilla = _suave((ax - 0.58) / 0.08) * _suave((0.14 - z) / 0.1) * _suave((0.0 - y) / 0.08)
        mascara = np.maximum(np.maximum(mandibula, patilla), bigote) * (1 - boca)
    crecer = {"bigote": 0.03, "corta": 0.028, "completa": 0.06}[tipo]
    # La barba completa crece de a poco desde el borde: corta en la mejilla, larga en el mentón.
    return _cascara("Barba " + tipo, lambda P: mascara, crecer, _mat_pelo(), ralo=tipo == "completa")


# ------------------------------------------------------------------ ojos, cejas y lentes

def _superficie(P, px, pz, rad=0.04):
    m = (np.abs(P[:, 0] - px) < rad) & (np.abs(P[:, 2] - pz) < rad) & (P[:, 1] < 0)
    return P[m, 1].min() if m.any() else -0.9


def _textura_iris():
    """Iris gris claro con fibras y pupila negra: Unity lo tiñe con el color de ojos."""
    n = 128
    yy, xx = np.indices((n, n)) + 0.5
    r = np.hypot(yy - n / 2, xx - n / 2) / (n / 2)
    ang = np.arctan2(yy - n / 2, xx - n / 2)
    pix = np.ones((n, n, 4))
    fibras = 0.85 + 0.08 * np.sin(ang * 41) + 0.07 * np.sin(ang * 17 + 1.3)
    valor = (0.50 + 0.50 * r) * fibras
    valor *= 1 - 0.55 * _suave((r - 0.80) / 0.12)            # anillo oscuro del borde
    valor = valor * _suave((r - 0.36) / 0.04) + 0.03 * (1 - _suave((r - 0.36) / 0.04))  # pupila
    brillo = _suave(1 - np.hypot(yy - n * 0.36, xx - n * 0.36) / 6)
    valor = valor * (1 - brillo) + brillo
    pix[..., :3] = valor[..., None]
    return c.imagen("iris", pix)


def ojos():
    """Ojos con párpados. Llaves: ojos_grandes y edad (el párpado de arriba baja con los años)."""
    P = forma_cabeza({})
    esclera = c.material("esclera", (0.95, 0.94, 0.91), aspereza=0.15)
    iris = c.material("iris", (1, 1, 1), aspereza=0.1, textura=_textura_iris())
    piel = c.material("piel", (0.86, 0.68, 0.56), aspereza=0.8)
    pestanas = c.material("pestanas", (0.06, 0.045, 0.04), aspereza=0.6)

    def construir(tam, edad):
        bm = bmesh.new()
        uv = bm.loops.layers.uv.new()
        ro = OJO_R * tam
        for lado in (-1, 1):
            yf = _superficie(P, lado * OJO_X, OJO_Z)
            centro = np.array([lado * OJO_X, yf + OJO_R * 0.58, OJO_Z])
            # Esclera, con el casquete de adelante como iris (misma esfera, otro material). La esfera
            # tiene su polo mirando hacia adelante: así el iris es un círculo de anillos parejos
            # (con el polo arriba salía con pocas caras y se veía como una cruz de lejos).
            # Todas las piezas se crean de tamaño 1 y después se escalan: creadas de otro tamaño, Blender
            # puede ordenar distinto sus puntos y las llaves de forma salían con puntas sueltas.
            geo = bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=18, radius=1.0)
            for v in geo["verts"]:
                x, yv, zz = v.co
                v.co = centro + np.array([x, zz, -yv]) * ro
            for f in {f for v in geo["verts"] for f in v.link_faces}:
                d = (np.array(f.calc_center_median()[:]) - centro) / ro
                f.material_index = 1 if d[1] < -IRIS_CORTE else 0
                for lazo in f.loops:
                    x, _, zz = (np.array(lazo.vert.co[:]) - centro) / ro
                    lazo[uv].uv = (0.5 + x / IRIS_R * 0.5, 0.5 + zz / IRIS_R * 0.5)
            # Párpado de arriba: casquete de piel; baja con la edad.
            corte = ro * (0.40 - 0.24 * edad)
            geo = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
            for v in geo["verts"]:
                x, yv, zz = np.array(v.co[:]) * ro * 1.08
                zz = max(zz, corte)  # aplastado en la línea del párpado (sin borrar: misma malla siempre)
                v.co = centro + np.array([x, yv, zz])
            for f in {f for v in geo["verts"] for f in v.link_faces}:
                f.material_index = 2
            # Pestañas: un aro oscuro en el borde del párpado, que se abre un poco hacia afuera. De
            # lejos es lo que dibuja el ojo (como el delineado natural de las pestañas).
            radio = math.sqrt(max(1e-8, (ro * 1.06) ** 2 - corte ** 2))
            geo = bmesh.ops.create_cone(bm, cap_ends=False, segments=24, radius1=1.0, radius2=1.0, depth=1.0)
            for v in geo["verts"]:
                x, yv, zz = v.co
                t = zz + 0.5  # 0 abajo, 1 arriba
                r = radio * (1 + 0.10 * t)
                v.co = centro + np.array([x * r, yv * r, corte + (t - 0.5) * ro * 0.16])
            for f in {f for v in geo["verts"] for f in v.link_faces}:
                f.material_index = 3
            # Párpado de abajo.
            geo = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
            for v in geo["verts"]:
                x, yv, zz = np.array(v.co[:]) * ro * 1.04
                v.co = centro + np.array([x, yv, min(zz, -ro * 0.56)])
            for f in {f for v in geo["verts"] for f in v.link_faces}:
                f.material_index = 2
        return bm

    bm = construir(1.0, 0.0)
    for v in bm.verts:
        v.co = _a_unity(np.array([v.co[:]]), R_CABEZA)[0]
    obj = _malla("Ojos", bm, [esclera, iris, piel, pestanas])
    bm.free()
    obj.shape_key_add(name="Basis")
    for nombre, (tam, edad) in (("ojos_grandes", (1.18, 0.0)), ("edad", (1.0, 0.8))):
        b = construir(tam, edad)
        llave = obj.shape_key_add(name=nombre)
        llave.data.foreach_set("co", _a_unity(np.array([v.co[:] for v in b.verts]), R_CABEZA).astype(np.float32).ravel())
        llave.value = 0.0
        b.free()
    return obj


def cejas(gruesas):
    """Cejas: una tira que sigue la frente y se afina hacia afuera. Tienen las llaves de los gestos
    (sonrisa, enojo, pena) para moverse con la piel; las de la forma de la cara no les hacen falta."""
    P = forma_cabeza({})
    grosor = 0.034 if gruesas else 0.022

    def puntos(rasgos):
        R = dict(BASE, **rasgos)
        todos = []
        for lado in (-1, 1):
            for j in range(11):
                u = (j - 5) / 5
                px = lado * (OJO_X + 0.03 + u * 0.13)
                pz = 0.205 + 0.03 * (1 - u * u) - 0.012 * u
                yy = _superficie(P, px, pz, 0.03) - 0.006
                g = grosor * (1.1 - 0.5 * max(0.0, u))
                gx, gz, gy = _gesto_en(px, pz, R)
                for dz, dy in ((-g, 0.0), (0.0, 0.012), (g, 0.0)):
                    todos.append((px + gx, yy - dy - gy, pz + dz + gz))
        return np.array(todos)

    bm = bmesh.new()
    verts = [bm.verts.new(p) for p in puntos({})]
    for lado in range(2):
        filas = [verts[(lado * 11 + j) * 3:(lado * 11 + j) * 3 + 3] for j in range(11)]
        for a, b in zip(filas, filas[1:]):
            for k in range(2):
                bm.faces.new((a[k], b[k], b[k + 1], a[k + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for v in bm.verts:
        v.co = _a_unity(np.array([v.co[:]]), R_CABEZA)[0]
    obj = _malla("Cejas gruesas" if gruesas else "Cejas finas", bm, [c.material("pelo", (1, 1, 1), aspereza=0.6)])
    bm.free()

    obj.shape_key_add(name="Basis")
    for nombre in GESTOS:
        llave = obj.shape_key_add(name=nombre)
        llave.data.foreach_set("co", _a_unity(puntos(LLAVES[nombre]), R_CABEZA).astype(np.float32).ravel())
        llave.value = 0.0
    return obj


def lentes():
    P = forma_cabeza({})
    marco = c.material("marco_lentes", (0.08, 0.08, 0.09), aspereza=0.3)
    vidrio = c.material("vidrio_lentes", (0.85, 0.88, 0.9), aspereza=0.05)
    bm = bmesh.new()
    for lado in (-1, 1):
        y = _superficie(P, lado * OJO_X, OJO_Z) - 0.07
        geo = bmesh.ops.create_circle(bm, cap_ends=False, segments=24, radius=0.135)
        anillo = geo["verts"]
        for v in anillo:
            x, z, _ = v.co
            v.co = (lado * OJO_X + x * 1.2, y, OJO_Z + z * 0.85)
        # Grosor del marco: el anillo se extruye hacia afuera.
        ext = bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if all(v in anillo for v in e.verts)])
        for v in [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]:
            d = np.array([v.co.x - lado * OJO_X, 0, v.co.z - OJO_Z])
            n = d / (np.linalg.norm(d) or 1)
            v.co = (v.co.x + n[0] * 0.022, v.co.y, v.co.z + n[2] * 0.022)
        # Patilla hacia la oreja.
        a = bm.verts.new((lado * (OJO_X + 0.16), y, OJO_Z + 0.03))
        b = bm.verts.new((lado * 0.72, 0.05, OJO_Z + 0.0))
        a2 = bm.verts.new((lado * (OJO_X + 0.16), y, OJO_Z + 0.05))
        b2 = bm.verts.new((lado * 0.72, 0.05, OJO_Z + 0.02))
        bm.faces.new((a, b, b2, a2))
    yp = _superficie(P, 0, OJO_Z + 0.03) - 0.075
    v1, v2 = bm.verts.new((-0.12, yp, OJO_Z + 0.03)), bm.verts.new((0.12, yp, OJO_Z + 0.03))
    v3, v4 = bm.verts.new((0.12, yp, OJO_Z + 0.05)), bm.verts.new((-0.12, yp, OJO_Z + 0.05))
    bm.faces.new((v1, v2, v3, v4))
    for v in bm.verts:
        v.co = _a_unity(np.array([v.co[:]]), R_CABEZA)[0]
    obj = _malla("Lentes", bm, [marco, vidrio])
    bm.free()
    return obj


# ------------------------------------------------------------------ cuerpos

def _cuello_polera(p):
    """Negativo dentro del cuello de la polera (donde se ve la piel). El borde va a 1,47 m atrás y
    baja en U hasta 1,415 m adelante, como una polera real; hacia los hombros sube, para que la
    polera los cubra."""
    x, y, z = p
    r = math.hypot(x, y)
    adelante = _suave(np.array((-y / max(r, 1e-6) - 0.2) / 0.6)).item()
    borde = 1.47 - 0.055 * adelante + 1.5 * max(0.0, r - 0.085)
    return borde - z if z > 1.3 else 1.0


def _cortar_por(bm, f):
    """Corta la malla justo donde f pasa por cero (un borde curvo y liso, no en escalones)."""
    valor = {v: f(v.co) for v in bm.verts}
    nuevos = []
    for e in [e for e in bm.edges if valor[e.verts[0]] * valor[e.verts[1]] < 0]:
        a, b = e.verts
        t = valor[a] / (valor[a] - valor[b])
        _, v = bmesh.utils.edge_split(e, a, t)
        valor[v] = 0.0
        nuevos.append(v)
    nuevos = set(nuevos)
    for cara in list({cara for v in nuevos for cara in v.link_faces}):
        en_cara = [v for v in cara.verts if v in nuevos]
        if len(en_cara) == 2:
            bmesh.ops.connect_verts(bm, verts=en_cara)


def cuerpo(tipo):
    """Cuerpo de 1,70 m (Unity lo escala a la estatura de cada persona) con ropa simple: polera,
    pantalón y zapatos. Los colores los pone Unity. Pies en el origen, mirando hacia -z de Unity."""
    mujer, nino = tipo == "mujer", tipo == "nino"
    P = {"pelvis": (0, 0, 0.95), "cintura": (0, 0, 1.08), "pecho": (0, 0, 1.30), "cuello": (0, 0, 1.60),
         "cadI": (0.10, 0, 0.92), "rodI": (0.105, -0.01, 0.50), "tobI": (0.105, 0.01, 0.09), "pieI": (0.105, -0.10, 0.04),
         "cadD": (-0.10, 0, 0.92), "rodD": (-0.105, -0.01, 0.50), "tobD": (-0.105, 0.01, 0.09), "pieD": (-0.105, -0.10, 0.04)}
    hombro = 0.185 if mujer else 0.205
    for lado, s in (("I", 1), ("D", -1)):
        P["hom" + lado] = (s * hombro, 0, 1.39)
        P["cod" + lado] = (s * (hombro + 0.045), 0.01, 1.14)
        P["mun" + lado] = (s * (hombro + 0.06), -0.01, 0.89)
        P["mano" + lado] = (s * (hombro + 0.06), -0.01, 0.84)
    R = {"pelvis": 0.17 if mujer else 0.154, "cintura": 0.132 if mujer else 0.148, "pecho": 0.17 if mujer else 0.187, "cuello": 0.062}
    for lado in "ID":
        R.update({"hom" + lado: 0.071, "cod" + lado: 0.052, "mun" + lado: 0.039, "mano" + lado: 0.044,
                  "cad" + lado: 0.12 if mujer else 0.116, "rod" + lado: 0.071, "tob" + lado: 0.049, "pie" + lado: 0.05})
    if nino:
        R.update({"pecho": 0.19, "cintura": 0.17, "pelvis": 0.17})
    aristas = [("pelvis", "cintura"), ("cintura", "pecho"), ("pecho", "cuello")]
    for lado in "ID":
        aristas += [("pecho", "hom" + lado), ("hom" + lado, "cod" + lado), ("cod" + lado, "mun" + lado), ("mun" + lado, "mano" + lado),
                    ("pelvis", "cad" + lado), ("cad" + lado, "rod" + lado), ("rod" + lado, "tob" + lado), ("tob" + lado, "pie" + lado)]
    claves = list(P)
    me = bpy.data.meshes.new("Cuerpo")
    me.from_pydata([P[k] for k in claves], [(claves.index(a), claves.index(b)) for a, b in aristas], [])
    obj = bpy.data.objects.new("Cuerpo", me)
    bpy.context.scene.collection.objects.link(obj)
    obj.modifiers.new("Piel", "SKIN")
    for i, k in enumerate(claves):
        me.skin_vertices[0].data[i].radius = (R[k], R[k] * 0.82)
    me.skin_vertices[0].data[0].use_root = True
    obj.modifiers.new("Suave", "SUBSURF").levels = 2
    bpy.context.view_layer.objects.active = obj
    for m in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    # Cortes rectos donde cambia la ropa (el borde de la polera, las mangas, el cuello, los zapatos).
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    manga = 0.88 if mujer else 1.25
    for z in (0.11, 0.93, manga):
        geo = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geo, plane_co=(0, 0, z), plane_no=(0, 0, 1))
    for x in (hombro + 0.02, -(hombro + 0.02)):
        geo = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geo, plane_co=(x, 0, 0), plane_no=(1, 0, 0))
    _cortar_por(bm, _cuello_polera)
    bm.to_mesh(obj.data)
    bm.free()
    for nombre, color in (("polera", (0.25, 0.38, 0.32)), ("pantalon", (0.20, 0.24, 0.32)), ("zapatos", (0.16, 0.13, 0.11)), ("piel", (0.86, 0.68, 0.56))):
        obj.data.materials.append(c.material(nombre, color, aspereza=0.8))
    for poly in obj.data.polygons:
        x, _, z = poly.center
        if z < 0.11:
            poly.material_index = 2
        elif abs(x) > hombro + 0.02 and z > 0.7:
            poly.material_index = 3 if z < manga else 0
        elif _cuello_polera(poly.center) < 0:
            poly.material_index = 3
        elif z < 0.93:
            poly.material_index = 1
        else:
            poly.material_index = 0
    obj.data.shade_smooth()
    # Manos y zapatos.
    for lado in (-1, 1):
        h = c.esfera("Mano", (0, 0, 0), 0.05, obj.data.materials[3], escala=(0.55, 1.25, 0.85), lados=12)
        h.location = (lado * (hombro + 0.06), -0.01, 0.80)
        z = c.esfera("Zapato", (0, 0, 0), 0.06, obj.data.materials[2], escala=(0.8, 0.75, 1.9), lados=12)
        z.location = (lado * 0.105, -0.06, 0.045)
    # Todo mira hacia -z de Unity: se gira medio vuelta y se dejan las transformaciones aplicadas.
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            o.location.x, o.location.y = -o.location.x, -o.location.y
            o.rotation_euler.z += math.pi
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return _esqueleto(P, R, tipo)


# ------------------------------------------------------------------ esqueleto

# Los huesos del cuerpo (D16b, "la escena 3D viva"): nombre, desde qué punto, hasta qué punto y su
# padre. Los puntos son los del cuerpo (P en cuerpo()). Unity los mueve por código para que la gente
# haga cosas (cocinar, sentarse, mirar el celular): ver PersonMotion.cs. "Izq" es la izquierda de la
# persona, que mira a la cámara. Los nombres no se cambian: Unity los busca así.
HUESOS = [
    ("Caderas", "pelvis", "cintura", None),
    ("Columna", "cintura", "pecho", "Caderas"),
    ("Pecho", "pecho", "cuello", "Columna"),
    ("Cuello", "cuello", "coronilla", "Pecho"),
    ("BrazoIzq", "homI", "codI", "Pecho"),
    ("AntebrazoIzq", "codI", "munI", "BrazoIzq"),
    ("ManoIzq", "munI", "puntaI", "AntebrazoIzq"),
    ("BrazoDer", "homD", "codD", "Pecho"),
    ("AntebrazoDer", "codD", "munD", "BrazoDer"),
    ("ManoDer", "munD", "puntaD", "AntebrazoDer"),
    ("MusloIzq", "cadI", "rodI", "Caderas"),
    ("PiernaIzq", "rodI", "tobI", "MusloIzq"),
    ("PieIzq", "tobI", "pieI", "PiernaIzq"),
    ("MusloDer", "cadD", "rodD", "Caderas"),
    ("PiernaDer", "rodD", "tobD", "MusloDer"),
    ("PieDer", "tobD", "pieD", "PiernaDer"),
]


def _peso_huesos(V, P, R):
    """Cuánto sigue cada vértice a cada hueso. Gana el hueso cuya superficie queda más cerca (la
    distancia al eje menos el grosor del cuerpo ahí), y cerca de una articulación se reparte con el
    hueso vecino (padre o hijo) para que el codo o la rodilla se doblen suave y no como bisagra."""
    n = len(HUESOS)
    D = np.empty((len(V), n))
    for i, (_, a, b, _) in enumerate(HUESOS):
        A, B = np.array(P[a]), np.array(P[b])
        ra, rb = R.get(a, R.get("cuello")), R.get(b, R.get(a, R.get("cuello")))
        AB = B - A
        t = np.clip(((V - A) @ AB) / max(AB @ AB, 1e-9), 0.0, 1.0)
        cerca = A + t[:, None] * AB
        D[:, i] = np.linalg.norm(V - cerca, axis=1) - (ra + (rb - ra) * t)
    vecinos = []
    nombres = [h[0] for h in HUESOS]
    for i, (nombre, _, _, padre) in enumerate(HUESOS):
        v = {i}
        if padre:
            v.add(nombres.index(padre))
        v.update(j for j, h in enumerate(HUESOS) if h[3] == nombre)
        vecinos.append(sorted(v))
    mejor = np.argmin(D, axis=1)
    W = np.zeros_like(D)
    SIGMA = 0.025
    for k in range(len(V)):
        b = mejor[k]
        dmin = D[k, b]
        for j in vecinos[b]:
            dif = D[k, j] - dmin
            if dif < 0.08:
                W[k, j] = math.exp(-dif / SIGMA)
    W /= W.sum(axis=1, keepdims=True)
    return W


def _esqueleto(P, R, tipo):
    """Une el cuerpo, las manos y los zapatos en una sola malla y le pone huesos con sus pesos.
    El cuerpo ya está girado medio vuelta (mira hacia -z de Unity): los puntos se giran igual."""
    mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in mallas:
        o.select_set(True)
    cuerpo_obj = next(o for o in mallas if o.name.startswith("Cuerpo"))
    bpy.context.view_layer.objects.active = cuerpo_obj
    bpy.ops.object.join()
    cuerpo_obj.name = "Cuerpo"

    P = dict(P)
    for lado in "ID":
        x, y, _ = P["mano" + lado]
        P["punta" + lado] = (x, y, 0.74)
    P["coronilla"] = (0.0, 0.0, 1.62 + 0.25)
    girado = {k: (-v[0], -v[1], v[2]) for k, v in P.items()}

    arm = bpy.data.armatures.new("Esqueleto")
    esq = bpy.data.objects.new("Esqueleto", arm)
    bpy.context.scene.collection.objects.link(esq)
    bpy.ops.object.select_all(action="DESELECT")
    esq.select_set(True)
    bpy.context.view_layer.objects.active = esq
    bpy.ops.object.mode_set(mode="EDIT")
    hechos = {}
    for nombre, a, b, padre in HUESOS:
        hueso = arm.edit_bones.new(nombre)
        hueso.head = girado[a]
        hueso.tail = girado[b]
        hueso.roll = 0.0
        if padre:
            hueso.parent = hechos[padre]
            hueso.use_connect = False
        hechos[nombre] = hueso
    bpy.ops.object.mode_set(mode="OBJECT")

    V = np.array([v.co[:] for v in cuerpo_obj.data.vertices])
    W = _peso_huesos(V, girado, R)
    for i, (nombre, _, _, _) in enumerate(HUESOS):
        grupo = cuerpo_obj.vertex_groups.new(name=nombre)
        for k in np.nonzero(W[:, i] > 0.001)[0]:
            grupo.add([int(k)], float(W[k, i]), "REPLACE")
    cuerpo_obj.parent = esq
    mod = cuerpo_obj.modifiers.new("Esqueleto", "ARMATURE")
    mod.object = esq
    return cuerpo_obj

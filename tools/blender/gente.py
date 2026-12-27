"""La gente del juego: piezas para armar cualquier persona (acuerdos con Isaias del 28-11 y del 27-12-2026).

El cuerpo, las caras, el pelo y la ropa salen del cuerpo humano base de `humano.py` (MakeHuman, dominio
público): proporciones y caras reales, con la cabeza un 13 % más grande que la real para que la cara se
lea en el teléfono (opción B de los bocetos del 27-12-2026).

Una persona se arma con piezas compartidas, así pesa poco:
- gente.cabeza: la cabeza y el cuello. Su forma cambia con "llaves de forma" (blend shapes en Unity), de 0 a
  100: mujer, nino, guagua y edad (de los 25 a los 85 años), los rasgos que se heredan (ancha, angosta,
  menton, nariz_grande, nariz_chica, labios_gruesos, pomulos, ojos_grandes), los gestos (sonrisa, enojo,
  pena) y parpadeo.
- gente.ojos (con pestañas), gente.cejas_finas, gente.cejas_rectas (las finas de los hombres), gente.cejas_gruesas, gente.lentes.
- gente.pelo_rapado, gente.pelo_corto, gente.pelo_melena (el corto de las mujeres), gente.pelo_largo,
  gente.pelo_mono (el moño).
- gente.barba_bigote, gente.barba_corta, gente.barba_completa.
- gente.cuerpo_hombre, gente.cuerpo_mujer, gente.cuerpo_nino: con ropa, zapatos, huesos y dos llaves,
  agarra_izq y agarra_der, que cierran la mano para sostener algo.
Todas las piezas de la cabeza tienen las mismas llaves: Unity les pone los mismos valores y calzan con
cualquier cara.

Colores: los materiales se llaman piel, pelo, pestanas, iris, esclera, polera, pantalon y zapatos, y Unity les pone
el color de cada persona. Las texturas son claras: multiplicadas por el color dan cualquier tono.
La piel de la cara cambia con la edad y el sexo: texturas gente.piel_<hombre|mujer>_<joven|media|mayor>.

Todo mira hacia -z de Unity (hacia la cámara de la maqueta). La cabeza tiene en el origen el centro del cráneo;
los cuerpos miden 1,70 m y tienen los pies en el origen.
"""

import math
import os

import bmesh
import bpy
import numpy as np

import comun as c
import humano as h

AQUI = os.path.dirname(os.path.abspath(__file__))
TEXTURAS = os.path.normpath(os.path.join(AQUI, "..", "..", "unity", "Assets", "MistakesLife", "Resources", "Modelos", "Texturas"))

CABEZON = 1.13       # cuánto más grande que la real es la cabeza
ALTO_ADULTO = 1.70   # estatura de los cuerpos

# Qué cambia cada llave al ponerla en 100: rasgos y gestos del cuerpo base (ver humano.persona).
LLAVES = {
    "ancha": dict(rasgos={"head/head-scale-horiz-incr": 0.55, "head/head-fat-incr": 0.45, "chin/chin-width-incr": 0.3}),
    "angosta": dict(rasgos={"head/head-scale-horiz-decr": 0.5, "head/head-fat-decr": 0.4, "head/head-oval": 0.3}),
    "menton": dict(rasgos={"chin/chin-prominent-incr": 0.5, "chin/chin-height-incr": 0.45, "chin/chin-width-incr": 0.25}),
    "nariz_grande": dict(rasgos={"nose/nose-scale-horiz-incr": 0.55, "nose/nose-scale-depth-incr": 0.6,
                                 "nose/nose-scale-vert-incr": 0.35, "nose/nose-hump-incr": 0.4}),
    "nariz_chica": dict(rasgos={"nose/nose-scale-horiz-decr": 0.4, "nose/nose-scale-depth-decr": 0.45,
                                "nose/nose-scale-vert-decr": 0.35}),
    "labios_gruesos": dict(rasgos={"mouth/mouth-upperlip-volume-incr": 0.7, "mouth/mouth-lowerlip-volume-incr": 0.7,
                                   "mouth/mouth-upperlip-height-incr": 0.35, "mouth/mouth-lowerlip-height-incr": 0.35}),
    "pomulos": dict(rasgos={"cheek/@cheek-bones-incr": 0.8, "cheek/@cheek-volume-decr": 0.35}),
    "ojos_grandes": dict(rasgos={"eyes/@eye-scale-incr": 0.45, "eyes/@eye-height2-incr": 0.35}),
    # Gestos sobrios de adulto, nunca de caricatura (D15-5g, idea 14).
    "sonrisa": dict(gestos={"mouthSmile@": 0.70, "cheekSquint@": 0.45, "eyeSquint@": 0.15}),
    "enojo": dict(gestos={"browDown@": 0.85, "mouthFrown@": 0.45, "eyeSquint@": 0.30, "mouthPress@": 0.3}),
    "pena": dict(gestos={"browInnerUp": 0.80, "mouthFrown@": 0.65}),
    "parpadeo": dict(gestos={"eyeBlink@": 1.0}),
}


# ------------------------------------------------------------------ la cabeza, para cualquier rasgo

_puntos = {}


def _medidas(V):
    """Dónde está el centro del cráneo y cuánto mide de la coronilla al mentón."""
    cabeza = _parte_cabeza()
    P = V[cabeza]
    alto = P[:, 1].max()
    # El mentón: lo más bajo de lo que sale más adelante que el cuello.
    menton = V[_MENTON]
    return np.array([0.0, (alto + menton[1]) / 2, (P[:, 2].min() + P[:, 2].max()) / 2]), alto - menton[1]


_MENTON = 5142  # se corrige al cargar (el punto del medio más bajo del mentón)


def _gente(sexo, edad, rasgos=None, gestos=None, **mas):
    """Una persona tranquila: la cara base de MakeHuman se ve seria, así que las cejas suben un poco y la boca
    apenas sonríe."""
    g = {"browInnerUp": 0.23, "mouthSmile@": 0.22}
    for k, v in (gestos or {}).items():
        g[k] = g.get(k, 0) + v
    return h.persona(sexo, edad, rasgos=rasgos, gestos=g, **mas)


def _parte_cabeza():
    if "cabeza" not in _puntos:
        global _MENTON
        V = h.persona(0.5, 25)
        _, nombres, W = h.esqueleto(V)
        solo = W[:h.PIEL, nombres.index("head")]
        _puntos["cabeza"] = np.nonzero(solo > 0.6)[0]
        medio = np.nonzero((np.abs(V[:h.PIEL, 0]) < 0.02) & (solo > 0.6) & (V[:h.PIEL, 2] > np.percentile(V[_puntos["cabeza"], 2], 80)))[0]
        _MENTON = int(medio[np.argmin(V[medio, 1] - 0.6 * V[medio, 2])])
    return _puntos["cabeza"]


def _agrandar(V):
    """Agranda la cabeza desde la base del cráneo; el cuello casi no engorda, para que quepa en la polera."""
    H, nombres, W = h.esqueleto(V)
    cuanto = W[:, [nombres.index("head")]] + 0.35 * W[:, [nombres.index("neck_01")]]
    return V + cuanto * (CABEZON - 1) * (V - H["head"][0])


def puntos_cabeza(llave=None):
    """El cuerpo entero en las medidas de MakeHuman, con la cabeza en el origen. Las llaves de edad quedan con la
    cabeza del mismo tamaño: Unity le pone el tamaño según la estatura."""
    if llave in _puntos:
        return _puntos[llave]
    _parte_cabeza()
    adulto = _agrandar(_gente(1, 25))
    centro, alto = _medidas(adulto)
    escala = ALTO_ADULTO * 10 / np.ptp(h.persona(1, 25)[:h.PIEL, 1])
    if llave in ("mujer", "nino", "guagua", "edad"):
        sexo, edad = {"mujer": (0, 25), "nino": (0.5, 8), "guagua": (0.5, 1.5), "edad": (1, 85)}[llave]
        V = _agrandar(_gente(sexo, edad))
        if llave == "edad":  # sirve para hombres y mujeres: el promedio de los dos
            V = adulto + 0.5 * (V - adulto) + 0.5 * (_agrandar(_gente(0, 85)) - _agrandar(_gente(0, 25)))
        c2, a2 = _medidas(V)
        V = (V - c2) * (alto / a2)
    else:
        V = _agrandar(_gente(1, 25, **(LLAVES[llave] if llave else {}))) - centro
    _puntos[llave] = _meter_cuello(V * escala, {"nino": 0.78, "guagua": 0.62}.get(llave, 0.86))
    return _puntos[llave]


def _meter_cuello(V, cuanto):
    """Hacia abajo el cuello se angosta hasta esta parte de su ancho: queda metido en la polera y no se asoma
    cuando la persona gira o baja la cabeza. Lo que se ve bajo él es la piel del cuerpo."""
    H, nombres, W = h.esqueleto(V)
    w = W[:, nombres.index("head")] + W[:, nombres.index("neck_01")]
    baja = 1 - _suave((w - 0.20) / 0.60)
    baja[w < 0.01] = 0
    eje = H["neck_01"][0] + (H["head"][0] - H["neck_01"][0]) * 0.2
    V = V.copy()
    for e in (0, 2):
        V[:, e] = eje[e] + (V[:, e] - eje[e]) * (1 - (1 - cuanto) * baja)
    return V


TODAS = ("mujer", "nino", "guagua", "edad") + tuple(LLAVES)


def _poner_llaves(obj, posiciones, llaves=TODAS):
    """`posiciones(llave)` da los puntos de la pieza (en Blender) con esa llave en 100."""
    base = posiciones(None)
    obj.shape_key_add(name="Basis")
    for nombre in llaves:
        P = posiciones(nombre)
        if np.abs(P - base).max() < 1e-5:
            continue
        llave = obj.shape_key_add(name=nombre)
        llave.data.foreach_set("co", P.astype(np.float32).ravel())
        llave.value = 0.0  # en reposo: Unity pone el valor de cada persona


# ------------------------------------------------------------------ mallas, imágenes y materiales

def _malla(nombre, P, caras, materiales, uv=None, cual=None):
    """Una malla; `uv` va por esquina de cara y `cual` dice qué material lleva cada cara."""
    usados = sorted({i for f in caras for i in f})
    nuevo = {i: k for k, i in enumerate(usados)}
    me = bpy.data.meshes.new(nombre)
    me.from_pydata([tuple(map(float, P[i])) for i in usados], [], [[nuevo[i] for i in f] for f in caras])
    obj = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(obj)
    for m in materiales:
        me.materials.append(m)
    if uv is not None:
        me.uv_layers.new().data.foreach_set("uv", np.array(uv, np.float32).ravel())
    if cual is not None:
        me.polygons.foreach_set("material_index", np.array(cual, np.int32))
    me.shade_smooth()
    return obj, np.array(usados)


def _leer(nombre):
    """Una textura de las prendas como arreglo (alto, ancho, 4), con la fila 0 abajo como en Blender."""
    img = bpy.data.images.load(h.textura(nombre))
    pix = np.empty(len(img.pixels), np.float32)
    img.pixels.foreach_get(pix)
    pix = pix.reshape(img.size[1], img.size[0], 4)
    bpy.data.images.remove(img)
    return pix


def _achicar(pix, veces):
    a, b, n = pix.shape
    return pix[:a // veces * veces, :b // veces * veces].reshape(a // veces, veces, b // veces, veces, n).mean((1, 3))


def _guardar(nombre, pix, jpg=False):
    """Deja la textura en Modelos/Texturas y la carga desde ahí (varias piezas usan la misma)."""
    ruta = os.path.join(TEXTURAS, nombre + (".jpg" if jpg else ".png"))
    if not os.path.exists(ruta) or nombre not in _hechas:
        pix = np.clip(pix, 0, 1).astype(np.float32)
        if pix.shape[2] == 3:
            pix = np.concatenate([pix, np.ones(pix.shape[:2] + (1,), np.float32)], 2)
        img = bpy.data.images.new("tmp", pix.shape[1], pix.shape[0], alpha=not jpg)
        img.pixels.foreach_set(pix.ravel())
        img.file_format = "JPEG" if jpg else "PNG"
        img.filepath_raw = ruta
        img.save(quality=88) if jpg else img.save()
        bpy.data.images.remove(img)
        _hechas.add(nombre)
    return bpy.data.images.load(ruta, check_existing=True)


_hechas = set()


def _difuminar(m, r):
    """Promedio con los vecinos a r pixeles (dos pasadas de caja: casi gaussiano)."""
    for _ in range(2):
        for eje in (0, 1):
            pad = [(0, 0)] * m.ndim
            pad[eje] = (r + 1, r)
            q = np.cumsum(np.pad(m, pad, mode="edge"), axis=eje, dtype=np.float64)
            n = q.shape[eje]
            m = (np.take(q, np.arange(2 * r + 1, n), axis=eje) - np.take(q, np.arange(0, n - 2 * r - 1), axis=eje)) / (2 * r + 1)
    return m


def _suave(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ cabeza

def _caras_cabeza():
    """Las caras de la cabeza y el cuello (del interior de la boca, solo el borde de los labios), con sus uv recortadas a la zona de la cara."""
    if "caras" not in _puntos:
        V = h.persona(1, 25)
        _, T, F, FT, G = h.base()
        H, nombres, W = h.esqueleto(V)
        w = W[:, nombres.index("head")] + W[:, nombres.index("neck_01")]
        en_cara, boca = {}, []
        cuales = []
        for i in range(len(F)):
            if G[i] != "body" or w[F[i]].min() <= 0.20:
                continue
            q = T[FT[i]]
            if q[:, 0].max() < 0.12 or (q[:, 0].min() > 0.6 and q[:, 1].max() < 0.17):
                boca.append(i)
                continue
            cuales.append(i)
            if q[:, 0].min() > 0.60:
                en_cara.update(zip(F[i], q))
        # Dos vueltas hacia adentro de los labios, la nariz y los oídos: sin ellas, por la rendija se ve el fondo.
        for _ in range(2):
            borde = {v for i in cuales for v in F[i]}
            cerca = [i for i in boca if borde & set(F[i])]
            cuales += cerca
            boca = [i for i in boca if i not in cerca]
        uv = np.array(list(en_cara.values()))
        _puntos["caja_uv"] = (uv.min(0) - 0.003, uv.max(0) + 0.003)
        # La parte de adelante del cuello está dibujada junto al pecho, lejos de la cara: toma el color del punto de
        # la cara que tiene más cerca.
        con = np.array(list(en_cara))
        caras_uv = []

        def dibujada(i):
            return T[FT[i], 0].min() > 0.60 and T[FT[i], 1].max() >= 0.17

        for i in cuales:
            if dibujada(i):
                caras_uv.append([T[t] for t in FT[i]])
            else:
                caras_uv.append([en_cara[v] if v in en_cara else en_cara[con[np.argmin(((V[con] - V[v]) ** 2).sum(1))]] for v in F[i]])
        _puntos["caras"] = [F[i] for i in cuales], caras_uv
        _puntos["dibujadas"] = [dibujada(i) for i in cuales]  # sin la parte de adelante del cuello
    caras, uv = _puntos["caras"]
    a, b = _puntos["caja_uv"]
    return caras, [[(np.array(t) - a) / (b - a) for t in f] for f in uv]


PIELES = {"joven": "young", "media": "middleage", "mayor": "old"}


def _texturas_piel():
    """Las seis pieles de la cara, casi blancas: Unity las multiplica por el color de piel de cada persona."""
    if "piel" in _hechas:
        return
    _caras_cabeza()
    a, b = _puntos["caja_uv"]
    for sexo, s in (("hombre", "male"), ("mujer", "female")):
        for edad, e in PIELES.items():
            pix = _leer(f"skin_{e}_caucasian_{s}_bare")[..., :3]
            n = pix.shape[0]
            q = pix[int(a[1] * n):int(b[1] * n), int(a[0] * n):int(b[0] * n)]
            # Se estira al tamaño de la textura del juego (512 x 1024).
            fy, fx = np.linspace(0, q.shape[0] - 1, 1024).astype(int), np.linspace(0, q.shape[1] - 1, 512).astype(int)
            q = _difuminar(q, 1)[fy][:, fx]
            _guardar(f"gente.piel_{sexo}_{edad}", _aclarar(q), jpg=True)
    _hechas.add("piel")


def _aclarar(q):
    """Divide la piel por su color más común: queda casi blanca, con los labios, el rubor y las sombras."""
    medio = np.median(q.reshape(-1, 3), 0)
    r = q / medio
    gris = r.mean(2, keepdims=True)
    return np.clip(gris + (r - gris) * 0.9, 0, 1.075) * 0.93


def cabeza():
    _texturas_piel()
    piel = c.material("piel", (1, 1, 1), aspereza=0.6, textura=bpy.data.images.load(os.path.join(TEXTURAS, "gente.piel_hombre_joven.jpg")))
    caras, uv = _caras_cabeza()
    obj, usados = _malla("Cabeza", h.a_blender(puntos_cabeza()), caras, [piel], [t for f in uv for t in f])
    _poner_llaves(obj, lambda k: h.a_blender(puntos_cabeza(k))[usados])
    return obj


# ------------------------------------------------------------------ pelo, cejas y ojos

def _prenda(nombre, id_prenda, material, filtro=None, cambiar=None, llaves=TODAS):
    """Un pelo (o cejas, o pestañas) puesto en la cabeza, con sus llaves."""
    p = h.prenda(id_prenda)

    def puntos(k):
        P = h.a_blender(h.amarrar(p, puntos_cabeza(k)))
        return cambiar(P) if cambiar else P

    cuales = range(len(p["caras"])) if filtro is None else [i for i in range(len(p["caras"])) if filtro(i)]
    caras = [p["caras"][i] for i in cuales]
    obj, usados = _malla(nombre, puntos(None), caras, [material], [p["uv"][t] for i in cuales for t in p["caras_uv"][i]])
    _poner_llaves(obj, lambda k: puntos(k)[usados], llaves)
    return obj


PELOS = {"corto": "short01", "melena": "toigo_curled_under_bob_with_bangs", "largo": "long01", "mono": "rehmanpolanski_hair_bun_brown"}


def _textura_pelo(peinado):
    """Las hebras en gris claro (Unity las tiñe) y su transparencia."""
    pix = _achicar(_leer(f"hair_{PELOS[peinado]}_dye"), 2)
    dentro = pix[..., 3] > 0.5
    gris = pix[..., :3].mean(2)
    lo, hi = np.percentile(gris[dentro], (4, 92))
    gris = 0.42 + 0.58 * np.clip((gris - lo) / (hi - lo), 0, 1)
    # Bajo lo transparente va el mismo gris, para que el borde de las hebras no salga negro.
    medio = gris[dentro].mean()
    gris = np.where(dentro, gris, medio)
    return _guardar(f"gente.pelo_{peinado}", np.dstack([gris] * 3 + [pix[..., 3]]))


def pelo(peinado):
    if peinado == "rapado":
        return _pelitos("Pelo rapado", "rapado")
    mat = c.material("pelo", (1, 1, 1), aspereza=0.5, textura=_textura_pelo(peinado))
    cambiar = None
    if peinado == "largo":
        # Llega bajo los hombros, no a la cintura: así no se mete en el sillón ni en el pecho al agacharse.
        def cambiar(P):
            P = P.copy()
            bajo = P[:, 2] < -0.10
            P[bajo, 2] = -0.10 + (P[bajo, 2] + 0.10) * 0.42
            return P
    if peinado == "mono":
        # El moño va arriba: atrás de la nuca no se ve de frente y la persona parece de pelo corto.
        p = h.prenda("hair_" + PELOS[peinado])
        P0 = h.a_blender(h.amarrar(p, puntos_cabeza()))
        grupo = _pedazos(len(P0), p["caras"])
        atras = {g: P0[grupo == g, 1].mean() for g in np.unique(grupo)}
        print("  moño:", {int(g): (int((grupo == g).sum()), P0[grupo == g].mean(0).round(3).tolist()) for g in atras})
        suelto = np.isin(grupo, [g for g in atras if atras[g] < -0.09])
        a = np.radians(-48)
        giro = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])

        def cambiar(P):
            P = P.copy()
            P[suelto] = P[suelto] @ giro.T
            return P
    return _prenda("Pelo " + peinado, "hair_" + PELOS[peinado], mat, cambiar=cambiar)


def cejas(cuales):
    n = "eyebrow010" if cuales == "finas" else "eyebrow009"
    alfa = _achicar(_leer("eyebrows_" + n), 2)[..., 3]
    if cuales == "rectas":
        alfa = alfa ** 1.7 * 0.8  # las mismas de las gruesas, más ralas
    tex = _guardar("gente.cejas_" + cuales, np.dstack([np.ones_like(alfa) * 0.8] * 3 + [np.clip(alfa * 1.3, 0, 1)]))
    return _prenda("Cejas", "eyebrows_" + n, c.material("pelo", (1, 1, 1), aspereza=0.7, textura=tex))


# Cuánto giran los ojos, en grados: hacia la izquierda de la persona y hacia abajo.
MIRADAS = {"mira_izq": (24, 0), "mira_der": (-24, 0), "mira_abajo": (0, 22)}


def _lado_izquierdo():
    """Si la izquierda de la persona es x positivo (1) o negativo (-1)."""
    return np.sign(h.a_blender(h.esqueleto(h.persona(1, 25))[0]["hand_l"][0][None])[0, 0])


def ojos():
    """Los ojos y las pestañas. El iris es un material aparte (gris: Unity lo tiñe con el color de ojos)."""
    p = h.prenda("eyes_high-poly")
    pix = _leer("eyes_brown")
    n = pix.shape[0]
    # Cada ojo tiene su círculo en la textura: centro y radio del iris.
    centros = [np.array(x) for x in ((0.294, 0.290), (0.705, 0.706))]
    yy, xx = (np.indices((n, n)) + 0.5) / n
    k = centros[1]
    d = np.hypot(xx - k[0], yy - k[1])
    gris = pix[..., :3].max(2)
    R = 0.118
    # Un cuadro con el iris: gris, pupila negra, borde oscuro y un brillo.
    m = 256
    v, u = (np.indices((m, m)) + 0.5) / m * 2 - 1
    r = np.hypot(u, v)
    fy, fx = np.clip(((k[1] + v * R) * n).astype(int), 0, n - 1), np.clip(((k[0] + u * R) * n).astype(int), 0, n - 1)
    fibra = gris[fy, fx]
    fibra = fibra / max(1e-3, np.percentile(fibra[(r > 0.5) & (r < 0.85)], 85))
    iris = np.clip(0.25 + 0.75 * fibra, 0, 1) * _suave((r - 0.34) / 0.06) * (1 - 0.55 * _suave((r - 0.82) / 0.14))
    brillo = np.exp(-((u + 0.30) ** 2 + (v - 0.34) ** 2) / 0.012)
    iris = np.clip(iris + brillo, 0, 1)
    t_iris = _guardar("gente.iris", np.dstack([iris] * 3))
    blanco = pix[..., :3].copy()
    dentro = _suave((R * 1.12 - d) / (R * 0.10)) + _suave((R * 1.12 - np.hypot(xx - centros[0][0], yy - centros[0][1])) / (R * 0.10))
    blanco = blanco * (1 - dentro[..., None]) + 0.55 * dentro[..., None]
    t_ojo = _guardar("gente.esclera", _achicar(blanco, 4), jpg=True)
    mats = [c.material("esclera", (1, 1, 1), aspereza=0.15, textura=t_ojo), c.material("iris", (1, 1, 1), aspereza=0.08, textura=t_iris)]
    caras, uvs, cual = [], [], []
    alfa = pix[..., 3]
    for f, fu in zip(p["caras"], p["caras_uv"]):
        q = p["uv"][fu]
        medio = q.mean(0)
        if alfa[int(np.clip(medio[1] * n, 0, n - 1)), int(np.clip(medio[0] * n, 0, n - 1))] < 0.5:
            continue  # la córnea transparente: no se ve y pesa
        o = min(centros, key=lambda a: np.hypot(*(a - medio)))
        es = np.hypot(*(medio - o)) < R
        caras.append(f)
        cual.append(1 if es else 0)
        uvs += [((t - o) / R * 0.5 + 0.5) if es else t for t in q]
    P = lambda k: h.a_blender(h.amarrar(p, puntos_cabeza(k)))
    obj, usados = _malla("Ojos", P(None), caras, mats, uvs, cual)
    base = P(None)

    def mira(k):
        """Los ojos giran en su sitio: a la izquierda o la derecha de la persona, o hacia abajo."""
        if k not in MIRADAS:
            return P(k)[usados]
        lado, abajo = MIRADAS[k]
        a, b = np.radians(-lado * _lado_izquierdo()), np.radians(-abajo)
        gz = np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]])
        gx = np.array([[1, 0, 0], [0, np.cos(b), -np.sin(b)], [0, np.sin(b), np.cos(b)]])
        Q = base.copy()
        for si in (base[:, 0] > 0, base[:, 0] <= 0):
            centro = (base[si].min(0) + base[si].max(0)) / 2
            Q[si] = (base[si] - centro) @ (gz @ gx).T + centro
        return Q[usados]
    _poner_llaves(obj, mira, TODAS + tuple(MIRADAS))
    a = _achicar(_leer("eyelashes_eyelashes01"), 2)[..., 3]
    t = _guardar("gente.pestanas", np.dstack([np.ones_like(a)] * 3 + [np.clip(a * 1.4, 0, 1)]))
    _prenda("Pestanas", "eyelashes_eyelashes01", c.material("pestanas", (0.10, 0.07, 0.06), aspereza=0.7, textura=t))
    return obj


# ------------------------------------------------------------------ pelo rapado y barba: capas de pelitos

def _mapa_cara(n=(1024, 512)):
    """Para cada pixel de la textura de la cara, en qué punto de la cabeza está (o nan)."""
    if "mapa" in _puntos:
        return _puntos["mapa"]
    caras, uv = _caras_cabeza()
    P = h.a_blender(puntos_cabeza())
    mapa = np.full(n + (3,), np.nan, np.float32)
    for f, t, si in zip(caras, uv, _puntos["dibujadas"]):
        if not si:
            continue
        for tri in ((0, 1, 2), (0, 2, 3)) if len(f) == 4 else ((0, 1, 2),):
            A = np.array([t[i] for i in tri]) * (n[1], n[0])
            Q = P[[f[i] for i in tri]]
            x0, y0 = np.floor(A.min(0)).astype(int) - 1
            x1, y1 = np.ceil(A.max(0)).astype(int) + 1
            x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, n[1]), min(y1, n[0])
            yy, xx = np.mgrid[y0:y1, x0:x1] + 0.5
            det = (A[1, 1] - A[2, 1]) * (A[0, 0] - A[2, 0]) + (A[2, 0] - A[1, 0]) * (A[0, 1] - A[2, 1])
            if abs(det) < 1e-9:
                continue
            l0 = ((A[1, 1] - A[2, 1]) * (xx - A[2, 0]) + (A[2, 0] - A[1, 0]) * (yy - A[2, 1])) / det
            l1 = ((A[2, 1] - A[0, 1]) * (xx - A[2, 0]) + (A[0, 0] - A[2, 0]) * (yy - A[2, 1])) / det
            l2 = 1 - l0 - l1
            ok = (l0 > -0.08) & (l1 > -0.08) & (l2 > -0.08)
            mapa[y0:y1, x0:x1][ok] = (l0[..., None] * Q[0] + l1[..., None] * Q[1] + l2[..., None] * Q[2])[ok]
    _puntos["mapa"] = mapa
    return mapa


def _en_cara(P):
    """Coordenadas de la cara: hacia el lado (sin signo), hacia arriba y hacia atrás desde los ojos, en mitades
    de la distancia entre los ojos."""
    V = h.a_blender(puntos_cabeza())
    a, b = V[14598:14670].mean(0), V[14670:14742].mean(0)
    medio, mitad = (a + b) / 2, np.linalg.norm(a - b) / 2
    q = (P - medio) / mitad
    return np.abs(q[..., 0]), q[..., 2], -q[..., 1]


def _donde(tipo, P):
    """Cuánto pelo hay (0 a 1) en cada punto de la cabeza."""
    x, z, y = _en_cara(P)
    with np.errstate(invalid="ignore"):
        if tipo == "rapado":
            # La línea del pelo: la frente, las sienes, sobre la oreja y la nuca.
            frente = 2.15 - 0.35 * np.clip(x - 0.9, 0, 2) ** 1.4
            lado = np.where(y < 3.4, -0.55 + 1.35 * _suave((y - 1.9) / 0.7), 0.75 - 2.6 * _suave((y - 3.4) / 1.6))
            t = _suave((y - 0.7) / 0.9)
            return _suave((z - (frente * (1 - t) + lado * t)) / 0.45)
        boca = 1 - _suave(((x / 1.02) ** 2 + ((z + 2.22) / 0.30) ** 2 - 1) / 0.45)
        bigote = _suave((1.22 - x) / 0.35) * _suave((-1.50 - 0.12 * x - z) / 0.16) * _suave((z + 2.16 + 0.22 * _suave((x - 0.6) / 0.5)) / 0.16) * _suave((1.6 - y) / 0.3)
        if tipo == "bigote":
            return bigote * (1 - boca * 0.9)
        mejilla = -2.15 + 1.75 * _suave((x - 0.95) / 1.25)
        barba = _suave((mejilla - z) / 0.40) * _suave((z + 4.7 + 0.25 * y) / 0.5) * _suave((2.75 + 0.5 * _suave((-1.6 - z) / 1.2) - y) / 0.45)
        return np.maximum(barba, bigote) * (1 - boca)


CAPAS = {"rapado": (3, 0.0035), "corta": (3, 0.0030), "completa": (6, 0.010), "bigote": (4, 0.0045)}


def _pelitos(nombre, tipo):
    """Pelo muy corto o barba: varias capas sobre la piel, cada una más lejos y con menos pelitos. De cerca se
    ven pelos con volumen y el borde se deshace en la piel, sin la línea de un casco."""
    capas, largo = CAPAS[tipo]
    mapa = _mapa_cara()
    cubre = np.nan_to_num(_donde(tipo, mapa))
    alto, ancho = cubre.shape
    rng = np.random.default_rng(5)
    ruido = rng.random((alto, ancho))
    ruido = 0.65 * ruido + 0.35 * np.roll(ruido, 1, 0)  # cada pelito mide un par de pixeles
    orden = np.argsort(np.argsort(ruido.ravel())).reshape(ruido.shape) / ruido.size
    dibujos = []
    for k in range(capas):
        t = k / max(1, capas - 1)
        densidad = cubre * ((0.85 if tipo != "rapado" else 0.92) - 0.55 * t)
        alfa = np.clip((densidad - orden) * 6 + 0.5, 0, 1) * (cubre > 0.03)
        if k == 0:
            alfa = np.maximum(alfa, _suave((cubre - 0.60) / 0.35) * (0.9 if tipo in ("rapado", "completa") else 0.3))
        dibujos.append(np.dstack([np.full_like(alfa, 0.72 + 0.23 * t) + 0.10 * (ruido - 0.5)] * 3 + [alfa]))
    # Las capas van una al lado de la otra en la misma imagen, a media resolución.
    columnas = 4
    filas = math.ceil(capas / columnas)
    hoja = np.zeros((filas * 512, columnas * 256, 4), np.float32)
    hoja[..., :3] = 0.7
    for k, d in enumerate(dibujos):
        f, q = divmod(k, columnas)
        d = d[::2, ::2]
        hoja[f * 512:(f + 1) * 512, q * 256:(q + 1) * 256] = d
    tex = _guardar("gente.pelitos_" + tipo, hoja)
    mat = c.material("pelo", (1, 1, 1), aspereza=0.8, textura=tex)
    caras, uv = _caras_cabeza()
    V = h.a_blender(puntos_cabeza())
    con = np.zeros(len(V))
    con[sorted({i for f in caras for i in f})] = 1
    con *= np.nan_to_num(_donde(tipo, V))
    cuales = [i for i, f in enumerate(caras) if con[f].mean() > 0.12 and _puntos["dibujadas"][i]]
    grosor = largo * (_suave(con / 0.9) if tipo in ("completa", "bigote") else _suave(con / 0.5))
    if tipo == "completa":  # más larga en el mentón que en la mejilla
        x, z, y = _en_cara(V)
        grosor = grosor * (0.45 + 0.9 * _suave((-1.9 - z) / 1.4) * _suave((2.2 - y) / 1.5))

    def puntos(k):
        Q = h.a_blender(puntos_cabeza(k))
        N = _normales(Q, caras)
        return np.concatenate([Q + N * (0.0007 + grosor * (j + 0.3) / capas)[:, None] for j in range(capas)])

    todas, uvs = [], []
    for j in range(capas):
        f, q = divmod(j, columnas)
        for i in cuales:
            todas.append([v + j * len(V) for v in caras[i]])
            uvs += [((t[0] + q) / columnas, (t[1] + f) / filas) for t in uv[i]]
    obj, usados = _malla(nombre, puntos(None), todas, [mat], uvs)
    _poner_llaves(obj, lambda k: puntos(k)[usados])
    return obj


def _normales(P, caras):
    N = np.zeros_like(P)
    for f in caras:
        n = np.cross(P[f[2]] - P[f[0]], P[f[-1]] - P[f[1]])
        for i in f:
            N[i] += n
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)


def barba(tipo):
    return _pelitos("Barba " + tipo, tipo)


def lentes():
    """Marco fino con dos vidrios y patillas hasta la oreja; sigue a los ojos y a las orejas de cada cara."""
    marco = c.material("marco_lentes", (0.08, 0.08, 0.09), aspereza=0.3)

    def datos(k):
        V = h.a_blender(puntos_cabeza(k))
        ojos_ = sorted([V[14598:14670].mean(0), V[14670:14742].mean(0)], key=lambda a: a[0])
        caras, _ = _caras_cabeza()
        piel = V[sorted({i for f in caras for i in f})]
        mitad = np.linalg.norm(ojos_[0] - ojos_[1]) / 2
        cerca = piel[(np.abs(piel[:, 0]) < mitad * 0.45) & (np.abs(piel[:, 2] - ojos_[0][2]) < mitad * 0.35)]
        adelante = cerca[:, 1].max()
        lado = np.abs(piel[(np.abs(piel[:, 2] - ojos_[0][2]) < mitad * 0.4) & (np.abs(piel[:, 1] - (ojos_[0][1] - mitad * 2.6)) < mitad * 0.6), 0])
        return ojos_, mitad, adelante, np.percentile(lado, 25)

    def puntos(k):
        ojos_, mitad, adelante, lado = datos(k)
        P = []
        g = mitad * 0.055
        for s, o in ((-1, ojos_[0]), (1, ojos_[1])):
            for j in range(28):
                a = 2 * math.pi * j / 28
                ca, sa = math.cos(a), math.sin(a)
                # Una elipse casi cuadrada.
                rx = mitad * 0.86 * math.copysign(abs(ca) ** 0.75, ca)
                rz = mitad * 0.56 * math.copysign(abs(sa) ** 0.75, sa)
                centro = np.array([o[0] + s * mitad * 0.12 + rx, adelante + mitad * 0.10 - (s * rx / mitad) ** 2 * mitad * 0.06 * (1 if s * rx > 0 else 0), o[2] - mitad * 0.05 + rz])
                afuera = np.array([ca, 0, sa])
                for b in range(4):
                    t = math.pi / 2 * b + math.pi / 4
                    P.append(centro + afuera * g * math.cos(t) + np.array([0, 1, 0]) * g * math.sin(t))
            # La patilla.
            ini = np.array([o[0] + s * mitad * 0.98, adelante + mitad * 0.04, o[2] + mitad * 0.18])
            fin = np.array([s * lado * 1.01, o[1] - mitad * 2.6, o[2] + mitad * 0.10])
            for q in (ini, ini + np.array([0, -mitad * 0.25, 0]), fin):
                for b in range(4):
                    t = math.pi / 2 * b + math.pi / 4
                    P.append(q + np.array([g * math.cos(t), 0, g * 1.4 * math.sin(t)]))
        # El puente.
        z = (ojos_[0][2] + ojos_[1][2]) / 2 + mitad * 0.12
        xs = ojos_[1][0] - mitad * 0.74
        for q in (-xs, 0.0, xs):
            for b in range(4):
                t = math.pi / 2 * b + math.pi / 4
                P.append(np.array([q, adelante + mitad * (0.12 if q else 0.20) + g * math.cos(t), z + g * math.sin(t)]))
        return np.array(P)

    caras = []
    por = 28 * 4 + 12
    for s in range(2):
        for j in range(28):
            for b in range(4):
                a0, a1 = s * por + j * 4, s * por + (j + 1) % 28 * 4
                caras.append([a0 + b, a1 + b, a1 + (b + 1) % 4, a0 + (b + 1) % 4])
        for j in range(2):
            for b in range(4):
                a0 = s * por + 112 + j * 4
                caras.append([a0 + b, a0 + 4 + b, a0 + 4 + (b + 1) % 4, a0 + (b + 1) % 4])
    for j in range(2):
        for b in range(4):
            a0 = 2 * por + j * 4
            caras.append([a0 + b, a0 + 4 + b, a0 + 4 + (b + 1) % 4, a0 + (b + 1) % 4])
    obj, usados = _malla("Lentes", puntos(None), caras, [marco])
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(obj.data)
    bm.free()
    _poner_llaves(obj, lambda k: puntos(k)[usados], ("mujer", "nino", "guagua", "edad", "ancha", "angosta", "nariz_grande", "nariz_chica"))
    return obj


# ------------------------------------------------------------------ cuerpos

# Los huesos del cuerpo (D16b, "la escena 3D viva"): nombre, desde qué articulación, hasta cuál, su padre y qué
# huesos de MakeHuman junta. Unity los mueve por código para que la gente haga cosas (cocinar, sentarse, mirar
# el celular): ver PersonMotion.cs. "Izq" es la izquierda de la persona, que mira a la cámara. Los nombres
# no se cambian: Unity los busca así.
HUESOS = [
    ("Caderas", "pelvis", "spine_01", None, ("Root", "pelvis")),
    ("Columna", "spine_01", "spine_03", "Caderas", ("spine_01", "spine_02")),
    ("Pecho", "spine_03", "neck_01", "Columna", ("spine_03", "clavicle_l", "clavicle_r")),
    ("Cuello", "neck_01", "head", "Pecho", ("neck_01", "head")),
]
for _l, _n in (("l", "Izq"), ("r", "Der")):
    _dedos = tuple(f"{d}_0{i}_{_l}" for d in ("thumb", "index", "middle", "ring", "pinky") for i in (1, 2, 3))
    HUESOS += [
        ("Brazo" + _n, "upperarm_" + _l, "lowerarm_" + _l, "Pecho", ("upperarm_" + _l,)),
        ("Antebrazo" + _n, "lowerarm_" + _l, "hand_" + _l, "Brazo" + _n, ("lowerarm_" + _l,)),
        ("Mano" + _n, "hand_" + _l, "middle_02_" + _l, "Antebrazo" + _n, ("hand_" + _l,) + _dedos),
        ("Muslo" + _n, "thigh_" + _l, "calf_" + _l, "Caderas", ("thigh_" + _l,)),
        ("Pierna" + _n, "calf_" + _l, "foot_" + _l, "Muslo" + _n, ("calf_" + _l,)),
        ("Pie" + _n, "foot_" + _l, "ball_" + _l, "Pierna" + _n, ("foot_" + _l, "ball_" + _l)),
    ]

CUERPOS = {
    "hombre": dict(sexo=1, edad=32, musculo=0.55, peso=0.55, ropa="outfit_male_casualsuit04", zapatos="shoes_shoes04"),
    "mujer": dict(sexo=0, edad=32, musculo=0.45, peso=0.52, ropa="outfit_female_casualsuit01", zapatos="shoes_shoes05"),
    "nino": dict(sexo=0.5, edad=8, musculo=0.5, peso=0.5, ropa="outfit_male_casualsuit04", zapatos="shoes_shoes05"),
}


def _giros(H, dedos, pulgar):
    """Los brazos abajo junto al cuerpo, los pies bajo la cadera y los dedos doblados estos grados."""
    R = {}
    for l in ("_l", "_r"):
        s = np.sign(H["upperarm" + l][0][0])
        junta = lambda a, b: H[b + l][0] - H[a + l][0]
        A = h.alinear(junta("upperarm", "lowerarm"), (s * 0.12, -0.02, -1))
        B = h.alinear(junta("lowerarm", "hand"), (s * 0.05, 0.07, -1))
        # La palma mira al muslo: se gira la mano sobre su eje hasta que el pulgar queda adelante.
        C = h.alinear(H["middle_01" + l][0] - H["hand" + l][0], (0.0, 0.05, -1))
        pulgar_en = C @ (H["index_01" + l][0] - H["pinky_01" + l][0])
        g = math.degrees(math.atan2(pulgar_en[0] * 1.0, pulgar_en[1]))
        C = h.giro((0, 0, 1), g) @ C
        B = h.giro((0, 0, 1), g * 0.5) @ B
        R["upperarm" + l], R["lowerarm" + l], R["hand" + l] = A, A.T @ B, B.T @ C
        R["thigh" + l] = h.alinear(junta("thigh", "calf"), (s * 0.035, -0.01, -1))
        largo = H["pinky_01" + l][0] - H["index_01" + l][0]
        dedo = H["middle_02" + l][0] - H["middle_01" + l][0]
        palma = np.cross(largo, dedo)
        # El dedo se cierra hacia la palma: el lado donde está el pulgar.
        hacia = 1 if palma @ (H["thumb_03" + l][1] - H["middle_01" + l][0]) > 0 else -1
        eje = largo * hacia
        prueba = h.giro(eje, 30) @ dedo
        if prueba @ palma * hacia < 0:
            eje = -eje
        for d in ("index", "middle", "ring", "pinky"):
            for k in (1, 2, 3):
                R[f"{d}_0{k}{l}"] = h.giro(eje, dedos[k - 1])
        t = H["thumb_02" + l][0] - H["thumb_01" + l][0]
        eje_p = np.cross(t, H["middle_01" + l][0] - H["thumb_01" + l][0])
        for k in (1, 2, 3):
            R[f"thumb_0{k}{l}"] = h.giro(eje_p, pulgar[k - 1])
    return R


RELAJADA = ((12, 18, 14), (4, 6, 8))
CERRADA = ((42, 58, 34), (16, 14, 20))


def _tela(d):
    """La ropa en gris claro: la polera lisa (sin el dibujo que trae) y el pantalón con sus costuras, su desgaste
    y la sombra de sus pliegues."""
    nombre = "gente.ropa_" + d["ropa"].rsplit("_", 1)[1] + ("_mujer" if "female" in d["ropa"] else "")
    pix = _achicar(_leer(d["ropa"] + "_dye"), 1)[..., :3].mean(2)
    n = pix.shape[0]
    normal = _leer(d["ropa"] + "_normal")
    normal = _achicar(normal, normal.shape[0] // n)
    # Los pliegues: lo que mira hacia abajo queda en sombra, como con la luz de la pieza.
    luz = 1 + 0.55 * (normal[..., 1] - 0.5) + 0.25 * (normal[..., 0] - 0.5) - 0.35 * (1 - np.clip(normal[..., 2], 0, 1))
    v = (np.arange(n) + 0.5) / n
    # En la textura el pantalón va abajo; en la de mujer, las mangas van a su derecha.
    es_pantalon = (v < 0.60)[:, None] & ((v < 0.78) if "female" in d["ropa"] else (v < 2))[None, :]
    pantalon = np.clip(pix / np.percentile(pix[: n // 2], 80), 0.35, 1.12) * luz * 0.86
    polera = 0.90 + c._ruido(n, n, 256, 31) * 0.05
    q = np.where(es_pantalon, pantalon, polera)
    return _guardar(nombre, np.dstack([q] * 3), jpg=True)


def _zapatos(d):
    nombre = "gente." + d["zapatos"].rsplit("_", 1)[1]
    pix = _achicar(_leer("outfit_" + d["zapatos"].rsplit("_", 1)[1]), 4)[..., :3].mean(2)
    con = pix[pix > 0.03]
    q = np.clip(0.25 + 0.75 * pix / np.percentile(con, 85), 0, 1)
    return _guardar(nombre, np.dstack([q] * 3), jpg=True)


def _piel_cuerpo():
    q = _aclarar(_achicar(_leer("skin_young_caucasian_male_bare")[..., :3], 2))
    # Solo se ven los brazos y las manos: lo demás va liso.
    n = q.shape[0]
    return _guardar("gente.piel_cuerpo", q, jpg=True) if n else None


def _pegar_pesos(obj, W):
    for i, hueso in enumerate(HUESOS):
        grupo = obj.vertex_groups.new(name=hueso[0])
        for k in np.nonzero(W[:, i] > 0.01)[0]:
            grupo.add([int(k)], float(W[k, i]), "REPLACE")


def cuerpo(tipo):
    d = CUERPOS[tipo]
    V = h.persona(d["sexo"], d["edad"], d["musculo"], d["peso"])
    V *= ALTO_ADULTO * 10 / np.ptp(V[:h.PIEL, 1])
    B = h.a_blender(V)
    H, nombres, W = h.esqueleto(B)
    G = np.stack([W[:, [nombres.index(q) for q in hueso[4] if q in nombres]].sum(1) for hueso in HUESOS], 1)
    poses = {"reposo": _giros(H, *RELAJADA), "cierra": _giros(H, *CERRADA)}
    listas = []   # (puntos en reposo, puntos con la mano cerrada, caras, uv, material, pesos)

    def agregar(P, w, w16, caras, uv, material):
        listas.append((h.posar(P, poses["reposo"], H, nombres, w)[0], h.posar(P, poses["cierra"], H, nombres, w)[0], caras, uv, material, w16))

    def pesos_prenda(p):
        q = np.abs(p["pesos"])
        q = q / q.sum(1, keepdims=True)
        return np.einsum("ij,ijk->ik", q, W[p["refs"]])

    # La ropa: la polera es la parte que llega al cuello, el pantalón el resto.
    ropa = h.prenda(d["ropa"])
    P = h.a_blender(h.amarrar(ropa, V))
    w = pesos_prenda(ropa)
    w16 = np.einsum("ij,ijk->ik", np.abs(ropa["pesos"]) / np.abs(ropa["pesos"]).sum(1, keepdims=True), G[ropa["refs"]])
    w16 = _quieto(w16, 0.12)  # el cuello de la polera se queda con el pecho cuando la cabeza gira
    grupo = _pedazos(len(P), ropa["caras"])
    alto = {g: P[grupo == g, 2].max() for g in np.unique(grupo)}
    arriba = np.array([alto[g] > H["spine_03"][0][2] for g in grupo])
    for es, material in ((True, 0), (False, 1)):
        k = [i for i, f in enumerate(ropa["caras"]) if arriba[f[0]] == es]
        agregar(P, w, w16, [ropa["caras"][i] for i in k], [ropa["uv"][t] for i in k for t in ropa["caras_uv"][i]], material)
    zap = dict(h.prenda(d["zapatos"]))
    # Los calcetines no se ven bajo el pantalón (y se asomaban): solo van los zapatos.
    alto_zapato = h.amarrar(zap, V)[:, 1]
    pedazo = _pedazos(len(alto_zapato), zap["caras"])
    calcetin = {g for g in np.unique(pedazo) if np.ptp(alto_zapato[pedazo == g]) > 1.25}
    van = [i for i, f in enumerate(zap["caras"]) if pedazo[f[0]] not in calcetin]
    zap["caras"], zap["caras_uv"] = [zap["caras"][i] for i in van], [zap["caras_uv"][i] for i in van]
    Z = h.a_blender(h.amarrar(zap, V))
    pie = np.zeros((len(Z), len(HUESOS)))
    pie_w = np.zeros((len(Z), len(nombres)))
    izquierda = np.sign(H["foot_l"][0][0]) * Z[:, 0] > 0
    for lado, si in (("l", izquierda), ("r", ~izquierda)):
        pie[si, [q[0] for q in HUESOS].index("Pie" + ("Izq" if lado == "l" else "Der"))] = 1
        pie_w[si, nombres.index("foot_" + lado)] = 1
    agregar(Z, pie_w, pie, zap["caras"], [zap["uv"][t] for f in zap["caras_uv"] for t in f], 2)
    # El tobillo, que asoma entre el zapato y el pantalón: del color del zapato, como un calcetín oscuro.
    _, _, F, _, Gr = h.base()
    suelo = Z[:, 2].min()
    k = [i for i in range(len(F)) if Gr[i] == "body" and B[F[i], 2].min() > suelo + 0.055 and B[F[i], 2].max() < suelo + 0.20]
    pata = B.copy()
    for lado in "lr":
        eje, si = H["foot_" + lado][0], B[:, 0] * H["foot_" + lado][0][0] > 0
        pata[si, :2] += (eje[:2] - pata[si, :2]) * 0.06
    agregar(pata, W, G, [F[i] for i in k], [(0.01, 0.01) for i in k for _ in F[i]], 2)
    # La piel que se ve: los brazos y las manos (el resto va bajo la ropa, y la cabeza es otra pieza).
    _, T, F, FT, Gr = h.base()
    brazos = W[:, [i for i, q in enumerate(nombres) if q.split("_")[0] in ("lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky")]].sum(1)
    brazos += W[:, [nombres.index("upperarm_l"), nombres.index("upperarm_r")]].sum(1) * (np.abs(B[:, 0]) > abs(H["upperarm_l"][0][0]) + 0.10 * abs(H["lowerarm_l"][0][0] - H["upperarm_l"][0][0]))
    # Y la base del cuello, que asoma por la polera: sigue al pecho y al cuello a la vez.
    cuello = W[:, [nombres.index("head"), nombres.index("neck_01")]].sum(1)
    base_cuello = (cuello < 0.60) & (B[:, 2] > H["neck_01"][0][2] - 0.075) & (np.hypot(B[:, 0], B[:, 1] - H["neck_01"][0][1]) < 0.115)
    brazos = np.where(base_cuello, 1.0, brazos)
    # Arriba se mete un poco dentro del cuello de la cabeza, para que no se asome su borde.
    eje = H["neck_01"][0][:2]
    B[base_cuello, :2] += (eje - B[base_cuello, :2]) * np.clip((cuello[base_cuello, None] - 0.25) / 0.35, 0, 1) * 0.12
    k = [i for i in range(len(F)) if Gr[i] == "body" and brazos[F[i]].min() > 0.45]
    agregar(B, W, np.where(base_cuello[:, None], _quieto(G, 0.45), G), [F[i] for i in k], [T[t] for i in k for t in FT[i]], 3)

    ropa_t = _tela(d)
    mats = [c.material("polera", (1, 1, 1), 0.9, ropa_t), c.material("pantalon", (1, 1, 1), 0.9, ropa_t),
            c.material("zapatos", (1, 1, 1), 0.6, _zapatos(d)), c.material("piel", (1, 1, 1), 0.6, _piel_cuerpo())]
    piso = min(q[0][:, 2][sorted({i for f in q[2] for i in f})].min() for q in listas)
    objetos = []
    for P0, P1, caras, uv, material, w16 in listas:
        obj, usados = _malla("Parte", P0 - (0, 0, piso), caras, [mats[material]], uv)
        _pegar_pesos(obj, w16[usados])
        if material == 2:
            _aligerar(obj, 0.42)
        if material == 3:
            obj.shape_key_add(name="Basis")
            lado = P0[usados][:, 0] * np.sign(H["hand_l"][0][0]) > 0
            for nombre, si in (("agarra_izq", lado), ("agarra_der", ~lado)):
                Q = np.where(si[:, None], P1[usados], P0[usados]) - (0, 0, piso)
                llave = obj.shape_key_add(name=nombre)
                llave.data.foreach_set("co", Q.astype(np.float32).ravel())
                llave.value = 0.0
        objetos.append(obj)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    cuerpo_obj = objetos[-1]  # el que tiene las llaves de la mano
    bpy.context.view_layer.objects.active = cuerpo_obj
    bpy.ops.object.join()
    cuerpo_obj.name = "Cuerpo"

    # Los huesos, con las articulaciones donde quedaron en reposo.
    _, M = h.posar(B, poses["reposo"], H, nombres, W)
    lugar = {k: (M[k] @ np.r_[H[k][0], 1])[:3] - (0, 0, piso) for k in nombres}
    arm = bpy.data.armatures.new("Esqueleto")
    esq = bpy.data.objects.new("Esqueleto", arm)
    bpy.context.scene.collection.objects.link(esq)
    bpy.ops.object.select_all(action="DESELECT")
    esq.select_set(True)
    bpy.context.view_layer.objects.active = esq
    bpy.ops.object.mode_set(mode="EDIT")
    hechos = {}
    for nombre, a, b, padre, _ in HUESOS:
        hueso = arm.edit_bones.new(nombre)
        hueso.head, hueso.tail, hueso.roll = lugar[a], lugar[b], 0.0
        if nombre == "Cuello":
            hueso.tail = lugar[b] + np.array([0, 0, 0.2])
        if padre:
            hueso.parent, hueso.use_connect = hechos[padre], False
        hechos[nombre] = hueso
    bpy.ops.object.mode_set(mode="OBJECT")
    cuerpo_obj.parent = esq
    cuerpo_obj.modifiers.new("Esqueleto", "ARMATURE").object = esq
    # Dónde va la cabeza de esta persona, para PersonBuilder.cs.
    centro, alto_cabeza = _medidas(_agrandar(V))
    c0, a0 = _medidas(_agrandar(h.persona(1, 25)))
    a0 *= ALTO_ADULTO * 10 / np.ptp(h.persona(1, 25)[:h.PIEL, 1])
    en = h.a_blender(centro[None])[0]
    print(f"gente.cuerpo_{tipo}: centro de la cabeza a {en[2] - piso:.4f} m de alto y {en[1]:.4f} adelante; cabeza de {alto_cabeza / 10:.4f} m, escala {alto_cabeza / a0:.4f}")
    print("  articulaciones:", {q: [round(float(x), 3) for x in lugar[q]] for q in ("pelvis", "spine_01", "spine_03", "neck_01", "head", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "foot_l")})
    print("  triángulos:", sum(len(f.vertices) - 2 for f in cuerpo_obj.data.polygons))
    return cuerpo_obj


def _quieto(pesos, cuanto):
    """Lo que seguía al cuello pasa a seguir al pecho, menos esta parte."""
    nombres = [q[0] for q in HUESOS]
    cuello, pecho = nombres.index("Cuello"), nombres.index("Pecho")
    pesos = pesos.copy()
    pesos[:, pecho] += pesos[:, cuello] * (1 - cuanto)
    pesos[:, cuello] *= cuanto
    return pesos


def _aligerar(obj, cuanto):
    bpy.context.view_layer.objects.active = obj
    m = obj.modifiers.new("Menos", "DECIMATE")
    m.ratio = cuanto
    bpy.ops.object.modifier_apply(modifier=m.name)


def _pedazos(n, caras):
    """A qué pedazo suelto de la malla pertenece cada punto."""
    padre = list(range(n))

    def raiz(a):
        while padre[a] != a:
            padre[a] = padre[padre[a]]
            a = padre[a]
        return a

    for f in caras:
        for q in f[1:]:
            padre[raiz(q)] = raiz(f[0])
    return np.array([raiz(a) for a in range(n)])

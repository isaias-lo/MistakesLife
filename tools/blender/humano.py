"""El cuerpo humano base del juego y todo lo que se le amarra (D16b-3, 27-12-2026).

El cuerpo, los rasgos, los pelos, las cejas, las pestañas, la ropa y las pieles son de MakeHuman, que los
liberó como dominio público (CC0) en septiembre de 2020: se pueden usar en un juego que se vende. No
van en git porque pesan: se bajan una vez de dos paquetes públicos y quedan en una carpeta aparte.

    python tools/blender/humano.py        # baja y revisa los datos

- `persona(...)` mezcla sexo, edad y rasgos y da los puntos del cuerpo, siempre en el mismo orden.
- `amarrar(prenda, V)` pone un pelo o una prenda sobre ese cuerpo: cada punto va amarrado a tres puntos
  de la piel, así sigue a cualquier edad y a cualquier cara.
"""

import gzip
import hashlib
import io
import json
import os
import struct
import tarfile
import urllib.request
import zipfile

import numpy as np

CARPETA = os.environ.get("MISTAKESLIFE_HUMANO", os.path.join(os.path.expanduser("~"), ".cache", "mistakeslife-humano"))
PAQUETES = {
    "rasgos": "https://pypi.org/pypi/anny/0.6.2/json",
    "prendas": "https://registry.npmjs.org/ara3d-data/-/ara3d-data-1.4.0.tgz",
}
PIEL = 13380  # los primeros puntos del cuerpo base son la piel; el resto son guías (ropa, pelo, ojos)

_guardado = {}


def _bajar(url):
    with urllib.request.urlopen(url) as r:
        return r.read()


def preparar():
    """Baja los datos si no están."""
    rasgos, prendas = os.path.join(CARPETA, "rasgos"), os.path.join(CARPETA, "prendas")
    if not os.path.isdir(rasgos):
        archivo = next(u for u in json.loads(_bajar(PAQUETES["rasgos"]))["urls"])
        datos = _bajar(archivo["url"])
        assert hashlib.sha256(datos).hexdigest() == archivo["digests"]["sha256"]
        nombres = {}
        if archivo["filename"].endswith(".whl"):
            z = zipfile.ZipFile(io.BytesIO(datos))
            nombres = {n: z.read(n) for n in z.namelist() if "/data/" in n and not n.endswith("/")}
        else:
            t = tarfile.open(fileobj=io.BytesIO(datos))
            nombres = {m.name: t.extractfile(m).read() for m in t if "/data/" in m.name and m.isfile()}
        for n, b in nombres.items():
            _escribir(rasgos, n.split("/data/", 1)[1], b)
    if not os.path.isdir(prendas):
        t = tarfile.open(fileobj=io.BytesIO(_bajar(PAQUETES["prendas"])))
        for m in t:
            if m.isfile() and m.name.startswith("package/assets/"):
                _escribir(prendas, m.name[len("package/assets/"):], t.extractfile(m).read())
    return rasgos, prendas


def _escribir(carpeta, nombre, datos):
    ruta = os.path.normpath(os.path.join(carpeta, nombre))
    assert ruta.startswith(os.path.normpath(carpeta) + os.sep)
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    with open(ruta, "wb") as f:
        f.write(datos)


def _rasgos(*partes):
    return os.path.join(preparar()[0], *partes)


def textura(nombre):
    """La ruta de una textura de las prendas, sin importar si es .png o .jpg."""
    for fin in (".png", ".jpg"):
        ruta = os.path.join(preparar()[1], "textures", nombre + fin)
        if os.path.exists(ruta):
            return ruta
    raise FileNotFoundError(nombre)


# ------------------------------------------------------------------ cuerpo

def base():
    """(puntos, uv, caras, uv de cada cara, grupo de cada cara) del cuerpo base, en decímetros."""
    if "base" not in _guardado:
        V, T, F, FT, G = [], [], [], [], []
        grupo = None
        for linea in open(_rasgos("mpfb2", "3dobjs", "base.obj")):
            p = linea.split()
            if not p:
                continue
            if p[0] == "v":
                V.append([float(a) for a in p[1:4]])
            elif p[0] == "vt":
                T.append([float(a) for a in p[1:3]])
            elif p[0] == "g":
                grupo = p[1]
            elif p[0] == "f":
                F.append([int(a.split("/")[0]) - 1 for a in p[1:]])
                FT.append([int(a.split("/")[1]) - 1 for a in p[1:]])
                G.append(grupo)
        _guardado["base"] = (np.array(V), np.array(T), F, FT, np.array(G))
    return _guardado["base"]


def _cambio(ruta):
    """Cuánto mueve cada punto un rasgo (un archivo .target de MakeHuman)."""
    if ruta not in _guardado:
        d = np.zeros((len(base()[0]), 3))
        abrir = gzip.open if ruta.endswith("gz") else open
        with abrir(ruta, "rt") as f:
            for linea in f:
                if linea.strip() and not linea.startswith("#"):
                    a = linea.split()
                    d[int(a[0])] = [float(x) for x in a[1:4]]
        _guardado[ruta] = d
    return _guardado[ruta]


def _entre(x, anclas):
    for (a, na), (b, nb) in zip(anclas, anclas[1:]):
        if x <= b:
            t = (x - a) / (b - a)
            return {na: 1 - t, nb: t}
    return {anclas[-1][1]: 1.0}


# La gente de Chile y Argentina: mezcla de rasgos europeos, de pueblos originarios (la malla más cercana es
# la asiática) y algo africanos. Es una estimación para la forma base; los rasgos de cada cara van aparte.
MEZCLA = {"african": 0.12, "asian": 0.38, "caucasian": 0.50}


def persona(sexo, edad, musculo=0.5, peso=0.5, rasgos=None, gestos=None):
    """Los puntos del cuerpo en decímetros (y hacia arriba, mira hacia +z), como los da MakeHuman.
    `sexo` va de 0 (mujer) a 1 (hombre); `edad` en años; `rasgos` y `gestos` son {nombre: cuánto}, con @
    en el nombre para los dos lados de la cara."""
    V = base()[0].copy()
    macro = _rasgos("mpfb2", "targets", "macrodetails")
    edades = _entre(edad, [(1, "baby"), (11, "child"), (25, "young"), (90, "old")])
    musculos = _entre(musculo, [(0, "minmuscle"), (0.5, "averagemuscle"), (1, "maxmuscle")])
    pesos = _entre(peso, [(0, "minweight"), (0.5, "averageweight"), (1, "maxweight")])
    for s, ws in (("female", 1 - sexo), ("male", sexo)):
        for a, wa in edades.items():
            for r, wr in MEZCLA.items():
                if ws * wa * wr > 1e-4:
                    V += ws * wa * wr * _cambio(f"{macro}/{r}-{s}-{a}.target.gz")
            for m, wm in musculos.items():
                for p, wp in pesos.items():
                    w = ws * wa * wm * wp
                    if w > 1e-4:
                        V += w * _cambio(f"{macro}/universal-{s}-{a}-{m}-{p}.target.gz")
                        ideal = f"{macro}/proportions/{s}-{a}-{m}-{p}-idealproportions.target.gz"
                        if os.path.exists(ideal):
                            V += 0.35 * w * _cambio(ideal)
    for nombre, cuanto in (rasgos or {}).items():
        V += cuanto * rasgo(nombre)
    for nombre, cuanto in (gestos or {}).items():
        V += cuanto * gesto(nombre)
    return V


def rasgo(nombre):
    lados = ["l-", "r-"] if "@" in nombre else [""]
    return sum(_cambio(_rasgos("mpfb2", "targets", nombre.replace("@", l) + ".target.gz")) for l in lados)


def gesto(nombre):
    lados = ["Left", "Right"] if "@" in nombre else [""]
    return sum(_cambio(_rasgos("faceunits01", "targets", "faceunits", nombre.replace("@", l) + ".target")) for l in lados)


def a_blender(V):
    """De MakeHuman a Blender: metros, z hacia arriba, mirando a +y (así mira a -z en Unity)."""
    return np.stack([-V[:, 0], V[:, 2], V[:, 1]], 1) * 0.1


# ------------------------------------------------------------------ esqueleto

def esqueleto(V):
    """{hueso: (comienzo, fin)} para estos puntos, los nombres y cuánto sigue cada punto a cada hueso."""
    huesos = json.load(open(_rasgos("mpfb2", "rigs", "standard", "rig.game_engine.json")))
    huesos = huesos.get("bones", huesos)
    grupos = json.load(open(_rasgos("mpfb2", "mesh_metadata", "basemesh_vertex_groups.json")))

    def punto(e):
        if e["strategy"] == "CUBE":
            return V[[i for a, b in grupos[e["cube_name"]] for i in range(a, b + 1)]].mean(0)
        if e["strategy"] == "VERTEX":
            return V[e["vertex_index"]]
        return V[e["vertex_indices"]].mean(0)

    H = {k: (punto(b["head"]), punto(b["tail"]), b["parent"]) for k, b in huesos.items()}
    pesos = json.load(open(_rasgos("mpfb2", "rigs", "standard", "weights.game_engine.json")))["weights"]
    nombres = list(H)
    W = np.zeros((len(V), len(nombres)))
    for j, k in enumerate(nombres):
        for i, x in pesos.get(k, []):
            W[i, j] = x
    W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
    return H, nombres, W


def giro(eje, grados):
    e = np.array(eje, float)
    e /= np.linalg.norm(e)
    a = np.radians(grados)
    K = np.array([[0, -e[2], e[1]], [e[2], 0, -e[0]], [-e[1], e[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K


def alinear(a, b):
    """El giro más corto que lleva la dirección a hacia b."""
    a, b = np.array(a, float) / np.linalg.norm(a), np.array(b, float) / np.linalg.norm(b)
    eje = np.cross(a, b)
    largo = np.linalg.norm(eje)
    return np.eye(3) if largo < 1e-6 else giro(eje, np.degrees(np.arctan2(largo, a @ b)))


def posar(V, giros, H, nombres, W):
    """Dobla el cuerpo: `giros` es {hueso: matriz} en los ejes del mundo. Da los puntos y las matrices."""
    M = {}

    def mundo(k):
        if k not in M:
            inicio, _, padre = H[k]
            local = np.eye(4)
            local[:3, :3] = giros.get(k, np.eye(3))
            local[:3, 3] = inicio - local[:3, :3] @ inicio
            M[k] = (mundo(padre) if padre else np.eye(4)) @ local
        return M[k]

    T = np.stack([mundo(k) for k in nombres])
    A = np.einsum("ij,jkl->ikl", W, T)
    A[W.sum(1) < 0.5] = np.eye(4)
    return np.einsum("ikl,il->ik", A, np.c_[V, np.ones(len(V))])[:, :3], M


# ------------------------------------------------------------------ prendas (pelo, cejas, ropa...)

def prenda(nombre):
    """Lee un pelo o una prenda (hair_short01, outfit_male_casualsuit04, shoes_shoes01...)."""
    clave = "prenda." + nombre
    if clave not in _guardado:
        with open(os.path.join(preparar()[1], "proxies", nombre + ".pack"), "rb") as f:
            datos = f.read()
        if datos[:2] == b"\x1f\x8b":
            datos = gzip.decompress(datos)
        assert datos[:4] == b"MHP1"
        largo = struct.unpack("<I", datos[4:8])[0]
        cabeza = json.loads(datos[8:8 + largo])
        cuerpo = datos[8 + largo:]
        tipos = {"Uint32Array": np.uint32, "Float32Array": np.float32, "Uint8Array": np.uint8, "Uint16Array": np.uint16}
        A = {a["name"]: np.frombuffer(cuerpo, tipos[a["type"]], a["length"], a["offset"]) for a in cabeza["arrays"]}
        cortes = np.cumsum(A["faceSizes"].astype(int))[:-1]
        _guardado[clave] = dict(
            refs=A["refs"].reshape(-1, 3).astype(int), pesos=A["weights"].reshape(-1, 3).astype(float),
            corridos=A["offsets"].reshape(-1, 3).astype(float), escala=cabeza["meta"]["scale"],
            caras=[c.tolist() for c in np.split(A["faceVerts"].astype(int), cortes)],
            caras_uv=[c.tolist() for c in np.split(A["faceUVs"].astype(int), cortes)],
            uv=A["uvs"].reshape(-1, 2).astype(float), tapa=A["deleteVerts"].astype(int))
    return _guardado[clave]


def amarrar(p, V):
    """Los puntos de la prenda sobre el cuerpo V (los dos en las medidas de MakeHuman)."""
    escala = np.array([abs(V[a, eje] - V[b, eje]) / d for eje, (a, b, d) in enumerate(p["escala"])])
    return np.einsum("ij,ijk->ik", p["pesos"], V[p["refs"]]) + p["corridos"] * escala


if __name__ == "__main__":
    preparar()
    V = persona(0.5, 25)
    print("Listo:", CARPETA, "| alto de un adulto sin escalar:", round(float(np.ptp(V[:PIEL, 1])) / 10, 3), "m")

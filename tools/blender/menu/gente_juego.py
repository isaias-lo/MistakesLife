"""Las personas del juego (gente.*.fbx, las mismas que se ven en la casa) con huesos, para el video del menú.

Las posturas siguen los mismos números que `unity/.../PersonPoses.cs`, pero aquí todo se repite justo cada
`periodo` cuadros, para que el video dé la vuelta sin saltos.

Ángulos y giros van como en Unity (x: adelante y atrás, y: girar, z: hacia el lado). `mira` dice hacia dónde
mira la persona en el suelo: 0 es hacia +y (la cámara del menú), 90 es hacia +x.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Matrix, Vector
from kit import c, DESTINO

FPS = 24
PIERNA = 0.83
PASO = 22.0
M = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))  # de los ejes de Unity a los de Blender
HUESOS = ("Columna", "Pecho", "Cuello", "BrazoIzq", "AntebrazoIzq", "ManoIzq", "BrazoDer", "AntebrazoDer", "ManoDer",
          "MusloIzq", "PiernaIzq", "PieIzq", "MusloDer", "PiernaDer", "PieDer")
PIELES = [(0.92, 0.79, 0.70), (0.86, 0.68, 0.56), (0.78, 0.58, 0.44), (0.62, 0.44, 0.32), (0.42, 0.29, 0.21)]
sen, cos, rad = math.sin, math.cos, math.radians


def _giro(e):
    """Un giro de Unity (primero z, después x, después y) llevado a los ejes de Blender."""
    x, y, z = (rad(v) for v in e)
    r = Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X') @ Matrix.Rotation(z, 3, 'Z')
    return M @ r @ M.transposed()


def _entre(valor, tabla):
    for (a, b), (d, e) in zip(tabla, tabla[1:]):
        if valor <= d:
            return b + (e - b) * max(0, valor - a) / (d - a)
    return tabla[-1][1]


def _medidas(edad, alto, nino):
    """Escala del cuerpo, altura de la cabeza y escala de la cabeza (los números de BodySize.cs)."""
    r = _entre(edad, [(1, .241), (2, .225), (4, .2), (6, .184), (8, .171), (11, .157), (14, .153), (18, .148), (30, .1415)])
    cuello = lambda v: 1 - .413 * v - .63 * v
    return alto / 1.7 * cuello(r) / cuello(.171 if nino else .1415), (1 - .413 * r) * alto + .014 * alto / 1.7, r * alto / .2406


def _tenir(o, colores, piel):
    for ranura in o.material_slots:
        if not ranura.material:
            continue
        n = ranura.material.name.split(".")[0]
        m = ranura.material = ranura.material.copy()
        m.use_nodes = True
        t = m.node_tree
        b = t.nodes.get("Principled BSDF")
        if b is None:
            continue
        color = colores.get(n, (1, 1, 1))
        b.inputs["Metallic"].default_value = 0
        b.inputs["Roughness"].default_value = {"iris": .08, "esclera": .15}.get(n, .65)
        im = next((q for q in t.nodes if q.type == "TEX_IMAGE"), None)
        if im is None:
            b.inputs["Base Color"].default_value = (*[v ** 2.2 for v in color], 1) if n in colores else (.05, .05, .06, 1)
            continue
        if n == "piel" and piel:
            im.image = bpy.data.images.load(os.path.join(DESTINO, "Texturas", piel), check_existing=True)
        mx = t.nodes.new("ShaderNodeMixRGB"); mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1
        mx.inputs[2].default_value = (*[v ** 2.2 for v in color], 1)
        t.links.new(im.outputs[0], mx.inputs[1]); t.links.new(mx.outputs[0], b.inputs["Base Color"])
        if n == "piel":
            b.inputs["Subsurface Weight"].default_value = 0.06
            b.inputs["Subsurface Radius"].default_value = (0.9, 0.4, 0.25)
        if n in ("pelo", "pestanas"):
            q = t.nodes.new("ShaderNodeMath"); q.operation = "GREATER_THAN"; q.inputs[1].default_value = .4
            t.links.new(im.outputs[1], q.inputs[0]); t.links.new(q.outputs[0], b.inputs["Alpha"])


class Persona:
    """Una persona de pie en `pos` (metros, z es la altura del suelo). Se anima con `animar`."""

    def __init__(self, pos, mira=0, sexo="hombre", edad=30, alto=None, polera=(.85, .45, .4), pantalon=(.2, .26, .4), piel=2,
                 pelo="corto", color=(.13, .08, .05), zapatos=(.3, .27, .26), extra=()):
        nino = edad < 13
        self.alto = alto or {"hombre": 1.71, "mujer": 1.59}[sexo]
        self.escala, hasta, cabeza = _medidas(edad, self.alto, nino)
        # Todo cuelga de una raíz sin giro; al final la raíz se lleva a su lugar.
        self.raiz = bpy.data.objects.new("persona", None)
        bpy.context.scene.collection.objects.link(self.raiz)
        cuerpo = self._traer("gente.cuerpo_" + ("nino" if nino else sexo), 0, self.escala)
        self.esq = next(o for o in cuerpo if o.type == "ARMATURE")
        cabezas = []
        adelante = M @ Vector((0, 0, -.058 * self.alto / 1.7))
        for pid in ["cabeza", "ojos", "cejas_finas" if sexo == "mujer" else "cejas_gruesas"] + (["pelo_" + pelo] if pelo else []) + list(extra):
            nuevos = self._traer("gente." + pid, hasta, cabeza)
            for o in nuevos:
                if o.parent is None:
                    o.matrix_world = Matrix.Translation(adelante) @ o.matrix_world
            cabezas += nuevos
        self._llaves(cabezas, sexo, edad)
        bpy.context.view_layer.update()
        colores = dict(piel=PIELES[piel], pelo=color, iris=(.2, .12, .06), polera=polera, pantalon=pantalon, zapatos=zapatos, pestanas=(.10, .07, .06))
        etapa = "joven" if edad < 38 else "media" if edad < 60 else "mayor"
        textura = f"gente.piel_{'mujer' if sexo == 'mujer' or nino else 'hombre'}_{etapa}.jpg"
        for o in cuerpo + cabezas:
            if o.type == "MESH":
                _tenir(o, colores, textura if o in cabezas else None)
        for o in cabezas:
            if o.parent is None:
                donde = o.matrix_world.copy()
                o.parent = self.esq; o.parent_type = "BONE"; o.parent_bone = "Cuello"
                bpy.context.view_layer.update()
                o.matrix_world = donde
        self._ejes = self.esq.matrix_world.to_3x3().normalized().transposed()
        self._agranda = self.esq.matrix_world.to_scale()[0]
        for o in cuerpo:
            if o.parent is None:
                donde = o.matrix_world.copy(); o.parent = self.raiz; o.matrix_world = donde
        for pb in self.esq.pose.bones:
            pb.rotation_mode = "QUATERNION"
        self.raiz.location = pos
        self.mira = mira
        self.raiz.rotation_euler = (0, 0, -rad(mira))

    def _traer(self, pid, altura, escala):
        antes = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(DESTINO, pid + ".fbx"))
        nuevos = [o for o in bpy.data.objects if o not in antes]
        t = Matrix.Translation((0, 0, altura)) @ Matrix.Scale(escala, 4)
        for o in nuevos:
            if o.parent is None:
                o.matrix_world = t @ o.matrix_world
        bpy.context.view_layer.update()
        return nuevos

    @staticmethod
    def _llaves(objetos, sexo, edad):
        k = {"mujer": 1.0 if sexo == "mujer" else 0.0}
        if edad < 13:
            f = max(0, min(1, (8 - edad) / 6.5))
            k.update(mujer=.25 if sexo == "mujer" else 0, guagua=f, nino=(1 - f) if edad <= 8 else (18 - edad) / 10)
        elif edad < 18:
            k["nino"] = (18 - edad) / 10
        if edad > 25:
            k["edad"] = min(1, (edad - 25) / 60)
        for o in objetos:
            if o.type == "MESH" and o.data.shape_keys:
                for llave in o.data.shape_keys.key_blocks[1:]:
                    llave.value = k.get(llave.name, 0)

    def _poner(self, postura, cadera, cuadro):
        hacia = self._ejes
        for n in HUESOS:
            pb = self.esq.pose.bones[n]
            b = pb.bone.matrix_local.to_3x3()
            d = hacia @ _giro(postura.get(n, (0, 0, 0))) @ hacia.transposed()
            q = (b.transposed() @ d @ b).to_quaternion()
            if cuadro > 1 and q.dot(pb.rotation_quaternion) < 0:
                q.negate()
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=cuadro)
        pb = self.esq.pose.bones["Caderas"]
        b = pb.bone.matrix_local.to_3x3()
        pb.location = b.transposed() @ (hacia @ (M @ Vector(cadera))) * (self.escala / self._agranda)
        pb.keyframe_insert("location", frame=cuadro)

    def animar(self, haciendo, periodo, fase=0.0, cada=3, **mas):
        """Llena los huesos de los cuadros 1 a periodo + 1 con la postura `haciendo(giro_completo)`."""
        for f in range(1, periodo + 2, cada):
            a = 2 * math.pi * (f - 1) / periodo
            self._poner(*haciendo(a, fase, **mas), f)
        return self

    def caminar(self, periodo, pasos=14, fase=0.0, desde=0.0):
        """Camina derecho hacia donde mira durante todo el video, sin que el pie apoyado resbale. En el cuadro 1
        va en la parte `desde` (0 a 1) de su camino; `pos` es el medio del camino. Al llegar al final vuelve al
        principio de un salto, así que los dos extremos deben quedar fuera de cuadro."""
        self.animar(caminando, periodo, fase, cada=1, pasos=pasos)
        largo = 4 * PIERNA * sen(rad(PASO)) * pasos * self.escala
        d = Vector((sen(rad(self.mira)), cos(rad(self.mira)), 0))
        inicio = self.raiz.location - d * largo / 2
        salto = 1 + round(periodo * (1 - desde))
        for f, parte in ((1, desde), (salto, desde + (salto - 1) / periodo), (salto + .5, desde + (salto - .5) / periodo - 1), (1 + periodo, desde)):
            self.raiz.location = inicio + d * largo * parte
            self.raiz.keyframe_insert("location", frame=f)
        from gente_hd import curvas
        for fc in curvas(self.raiz):
            for k in fc.keyframe_points:
                k.interpolation = 'LINEAR'
        return self


# --- Posturas: reciben `a` (de 0 a 2π en todo el video) y devuelven (giros de cada hueso, cadera) ---

def _pierna(p, lado, fase):
    alza = max(0.0, cos(fase))
    dobla = 4 + 48 * alza * alza
    muslo = PASO * sen(fase) + 10 * alza
    p["Muslo" + lado] = (muslo, 0, 0)
    p["Pierna" + lado] = (-dobla, 0, 0)
    p["Pie" + lado] = (-(muslo - dobla) * (1 - .55 * alza), 0, 0)
    return PIERNA / 2 * (cos(rad(muslo)) + cos(rad(muslo - dobla)))


def caminando(a, fase, pasos=14):
    p = {}
    f = a * pasos + fase
    baja = max(_pierna(p, "Izq", f), _pierna(p, "Der", f + math.pi))
    v = sen(f)
    p.update(Columna=(-3, 4 * v, 0), Pecho=(0, -7 * v, 0), BrazoIzq=(2 - 19 * v, 0, 1), AntebrazoIzq=(20 - 9 * v, 0, 0),
             BrazoDer=(2 + 19 * v, 0, -1), AntebrazoDer=(20 + 9 * v, 0, 0), Cuello=(1.5 * sen(2 * f), 3 * v + 8 * sen(a + fase), 0))
    return p, (.012 * cos(f), baja - PIERNA, 0)


def parado(a, fase, mirada=0.0):
    corre = .022 * sen(a + fase)
    inclina = -math.degrees(math.asin(corre / PIERNA))
    p = dict(MusloIzq=(0, 0, inclina), MusloDer=(0, 0, inclina), PieIzq=(0, 0, -inclina), PieDer=(0, 0, -inclina),
             Columna=(0, 0, corre * 60), Pecho=(.9 * sen(4 * a + fase), 0, 0),
             BrazoIzq=(3 + 1.5 * sen(2 * a), 0, 1), AntebrazoIzq=(14, 0, 0), BrazoDer=(3 - 1.5 * sen(2 * a), 0, -1), AntebrazoDer=(14, 0, 0),
             Cuello=(2 * sen(a + fase), mirada + 13 * sen(a + fase) + 7 * sen(2 * a + fase), 0))
    return p, (corre, 0, 0)


def conversando(a, fase, mirada=0.0):
    p, cadera = parado(a, fase)
    h = min(1, max(0, 1.6 * sen(2 * a + fase) + .6)); h = h * h * (3 - 2 * h)
    p.update(BrazoDer=(8 + 14 * h, 0, -6 - 6 * h), AntebrazoDer=(14 + h * (66 + 14 * sen(7 * a)), -12 * h * sen(5 * a), 0),
             AntebrazoIzq=(14 + h * (28 + 10 * sen(5 * a + 1)), 0, 0), Cuello=(3 * h * sen(7 * a), mirada + 8 * sen(a + fase), 0))
    return p, cadera


def esperando(a, fase, mirada=0.0):
    """Espera la micro: brazos cruzados bajos y, dos veces por vuelta, se asoma a mirar si viene."""
    p, cadera = parado(a, fase)
    m = max(0, sen(2 * a + fase)) ** 2
    p.update(Columna=(-6 * m, mirada * .15 * m, 0), Cuello=(0, mirada * m + 6 * sen(a), 0),
             BrazoIzq=(20, 0, 2), AntebrazoIzq=(72, 44, 0), BrazoDer=(16, 0, -2), AntebrazoDer=(80, -44, 0))
    return p, cadera


def con_celular(a, fase):
    p, cadera = parado(a, fase)
    p.update(Pecho=(-5, 0, 0), BrazoDer=(17, 0, 4), AntebrazoDer=(88, -26, 0), BrazoIzq=(12, 0, -2),
             AntebrazoIzq=(84, 34 + 3 * max(0, sen(20 * a)), 0), Cuello=(-26 + 3 * sen(2 * a + fase), 0, 0))
    return p, cadera


def saludando(a, fase, mirada=0.0):
    """Levanta la mano y saluda un rato; después la baja."""
    p, cadera = parado(a, fase)
    h = min(1, max(0, 2.2 * sen(a + fase) - .4)); h = h * h * (3 - 2 * h)
    p.update(BrazoDer=(3 + 40 * h, 0, -1 - 95 * h), AntebrazoDer=(14 + 40 * h, 0, h * 18 * sen(12 * a)), Cuello=(3 * h, mirada, 4 * h))
    return p, cadera


def pateando(a, fase, vueltas=3):
    """Se pasa la pelota: lleva la pierna derecha atrás, patea justo al empezar cada vuelta y espera que vuelva."""
    p, cadera = parado(a, fase, 0)
    u = (a * vueltas - fase) / (2 * math.pi) % 1
    u = u - 1 if u > .5 else u  # -0,5 a 0,5: el golpe es en 0
    onda = lambda centro, ancho: math.exp(-((u - centro) / ancho) ** 2)
    atras, golpe = onda(-.10, .06), onda(.035, .06)
    p.update(MusloDer=(48 * golpe - 28 * atras, 0, 0), PiernaDer=(-4 - 55 * atras, 0, 0), PieDer=(-20 * golpe, 0, 0),
             Columna=(-5 + 6 * golpe - 6 * atras, 0, 0), BrazoIzq=(3 + 34 * golpe - 14 * atras, 0, 12 * (golpe + atras) + 2),
             BrazoDer=(3 - 26 * golpe + 16 * atras, 0, -12 * (golpe + atras) - 2), AntebrazoIzq=(26, 0, 0), AntebrazoDer=(26, 0, 0),
             Cuello=(-14, 5 * sen(a), 0))
    return p, (0, -.004, 0)

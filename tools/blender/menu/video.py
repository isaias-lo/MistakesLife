import os
"""Video del menú A: un bucle de 15 segundos (360 cuadros, 24 por segundo) por mitad.

La gente es la misma del juego (gente_juego.py). Para que el bucle dé la vuelta sin saltos: quien camina entra y
sale de cuadro dentro de los 15 segundos, los autos y los pájaros pasan de un borde al otro, quienes están quietos
se mueven con ritmos que se repiten justo cada 360 cuadros y el viento mueve las hojas en un círculo de 360 cuadros.

Uso: python video.py rica|apretada <desde> <hasta> [ancho] [muestras] [cuántos cuadros sueltos, para revisar]
"""
import sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from realismo2 import *
import gente_hd as G
import gente_juego as J
from mathutils import noise

T = 360


def viento(fuerza=0.05):
    """Mueve las hojas con un ruido que gira en círculo cada T cuadros: el cuadro 241 es igual al 1."""
    em = bpy.data.objects.new("viento", None); bpy.context.scene.collection.objects.link(em)
    for i, eje in enumerate(("cos", "sin")):
        d = em.driver_add("location", i).driver
        d.type = 'SCRIPTED'
        d.expression = f"0.6*{eje}(2*pi*frame/{T})"
    tex = bpy.data.textures.new("viento", "CLOUDS"); tex.noise_scale = 1.5
    for o in bpy.data.objects:
        if o.name.endswith("_hojas"):
            md = o.modifiers.new("viento", "DISPLACE")
            md.texture = tex; md.texture_coords = 'OBJECT'; md.texture_coords_object = em
            md.strength = fuerza; md.mid_level = 0.5


def auto_que_pasa(mid, color, y, x0, x1, giro):
    raiz, partes = poner(mid, x0, y, 0, giro)
    mat_color(partes, "pintura", color)
    raiz.keyframe_insert("location", frame=1)
    raiz.location.x = x1
    raiz.keyframe_insert("location", frame=1 + T)
    for fc in G.curvas(raiz):
        for k in fc.keyframe_points:
            k.interpolation = 'LINEAR'
    return raiz


def pajaros(cuantos, desde, hasta, semilla=1):
    """Una bandada que cruza el cielo de un borde al otro, aleteando."""
    rng = random.Random(semilla)
    negro = c.material("pajaro", (0.05, 0.05, 0.06), aspereza=0.9)
    for i in range(cuantos):
        me = bpy.data.meshes.new("pajaro")
        me.from_pydata([(-.12, 0, 0), (.16, 0, 0), (0, .55, 0), (0, -.55, 0)], [], [(0, 1, 2), (1, 0, 3)])
        o = bpy.data.objects.new("pajaro", me); bpy.context.scene.collection.objects.link(o)
        me.materials.append(negro)
        o.shape_key_add(name="base")
        arriba = o.shape_key_add(name="alas"); arriba.slider_min = -1
        for v in (2, 3):
            arriba.data[v].co.z += .38
        ritmo = rng.choice((10, 12, 15))
        for f in range(1, T + 2, ritmo // 2 if ritmo % 2 == 0 else 5):
            arriba.value = math.cos(2 * math.pi * (f - 1) / ritmo) * .9
            arriba.keyframe_insert("value", frame=f)
        lado = Vector((rng.uniform(-3, 3), rng.uniform(-3, 3), rng.uniform(-1.2, 1.2)))
        d = Vector(hasta) - Vector(desde)
        o.rotation_euler = (0, 0, math.atan2(d.y, d.x))
        for f, p in ((1, desde), (1 + T, hasta)):
            o.location = Vector(p) + lado; o.keyframe_insert("location", frame=f)
        for fc in G.curvas(o):
            for k in fc.keyframe_points:
                k.interpolation = 'LINEAR'


def cordillera_real(y=-1300, ancho=3400, alto=620, color=(0.30, 0.33, 0.42)):
    """La cordillera con filos y quebradas (ruido de crestas), nieve arriba y el azul de la distancia."""
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=420, y_subdivisions=70, size=1, location=(0, y, 0))
    g = bpy.context.object; g.scale = (ancho, 700, 1); bpy.ops.object.transform_apply(scale=True)
    for v in g.data.vertices:
        fondo = v.co.y - y + 40  # de -350 a 350, de la cara de atrás a la de adelante
        p = Vector((v.co.x / 420, v.co.y / 420, 3.1))
        cresta = noise.ridged_multi_fractal(p, 0.95, 2.1, 7, 1.0, 2.0)
        largo = 0.62 + 0.38 * noise.noise(Vector((v.co.x / 700, 0, 9)))
        borde = max(0, 1 - (fondo / 350) ** 2) if abs(fondo) < 350 else 0
        v.co.z = alto * largo * borde * (0.25 + 0.42 * cresta)
    m = bpy.data.materials.new("cordillera"); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = 1
    geo = nt.nodes.new("ShaderNodeNewGeometry"); sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geo.outputs["Position"], sep.inputs[0])
    ru = nt.nodes.new("ShaderNodeTexNoise"); ru.inputs["Scale"].default_value = 0.02; ru.inputs["Detail"].default_value = 8
    nt.links.new(geo.outputs["Position"], ru.inputs["Vector"])
    suma = nt.nodes.new("ShaderNodeMath"); suma.operation = 'MULTIPLY_ADD'; suma.inputs[1].default_value = 160
    nt.links.new(ru.outputs["Fac"], suma.inputs[0]); nt.links.new(sep.outputs["Z"], suma.inputs[2])
    mr = nt.nodes.new("ShaderNodeMapRange"); mr.inputs["From Min"].default_value = alto * .74; mr.inputs["From Max"].default_value = alto * .95
    nt.links.new(suma.outputs[0], mr.inputs["Value"])
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'
    mx.inputs[6].default_value = (*color, 1); mx.inputs[7].default_value = (0.86, 0.88, 0.94, 1)
    nt.links.new(mr.outputs["Result"], mx.inputs[0]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
    # el aire entre medio: un poco de luz azul propia
    b.inputs["Emission Color"].default_value = (0.42, 0.52, 0.68, 1); b.inputs["Emission Strength"].default_value = 0.22
    g.data.materials.append(m)


def pelota(a, b, vueltas):
    """La pelota va y vuelve entre dos puntos: sale rápida y llega frenando, girando sobre sí misma."""
    raiz, _ = poner("escena.casa.pelota_futbol", *a)
    a, b = Vector(a), Vector(b)
    tramo = T // (vueltas * 2)
    for f in range(1, T + 2, 2):
        n, u = divmod((f - 1) / tramo, 1)
        u = 1 - (1 - u) ** 1.6
        de, al = (a, b) if int(n) % 2 == 0 else (b, a)
        raiz.location = de.lerp(al, u); raiz.keyframe_insert("location", frame=f)
    return raiz


def rica_video():
    c.escena_vacia(); random.seed(2)
    cielo_real(7, -50, 0.28)
    sol(3.2, elev=7, az=-50, color=(1, 0.74, 0.50))
    piso((0.20, 0.30, 0.12)); pasto(bpy.data.materials[-1])
    asfalto("calle", (0, 30, 0.0), (500, 9, 0.05))
    bloque("vereda1", (0, 25, 0.07), (500, 2.2, 0.14), (0.55, 0.53, 0.50), 0.9); variar(bpy.data.materials[-1])
    bloque("vereda2", (0, 35.2, 0.07), (500, 2.2, 0.14), (0.55, 0.53, 0.50), 0.9)
    cordillera_real()
    poner("vivienda.casa_piscina", 0, 0, 0)
    poner("vivienda.casa_piscina", -32, 0, 0)
    for x, y, g in ((-42, -55, 0), (-8, -95, 8), (34, -70, -6), (70, -120, 4), (-85, -130, 0), (110, -90, 0)):
        poner("vivienda.depto_amenities", x, y, 0, g)
    _, a1 = poner("barrio.auto", 8, 28.5, 0, 0); mat_color(a1, "pintura", (0.03, 0.04, 0.06))
    # un auto blanco pasa por la pista del frente (unos 28 km/h)
    auto_que_pasa("barrio.auto", (0.85, 0.85, 0.86), 31.5, 60, -40, 180)
    for i, (x, tipo, h) in enumerate(((-24, "platano", 12), (-10, "jacaranda", 8.5), (18, "platano", 11), (30, "platano", 12.5))):
        AR.arbol(f"arbol{i}", (x, 24.3, 0.14), tipo, h, 10 + i)
    for x in (-20, 12): poste_luz(x, 24.3, energia=0)
    cambiar_arboles(30, ((0, -40), 70))
    # una familia pasea por la vereda de acá y alguien vuelve en la otra dirección
    J.Persona((5.0, 35.5, 0.14), 90, "hombre", 36, polera=(.16, .36, .44), pantalon=(.55, .50, .42), piel=1, color=(.16, .10, .06)).caminar(T, 14, 0, .19)
    J.Persona((4.6, 34.4, 0.14), 90, "mujer", 34, polera=(.93, .88, .78), pantalon=(.22, .28, .42), piel=1, pelo="largo", color=(.30, .17, .09)).caminar(T, 15, 1.2, .19)
    J.Persona((6.0, 34.9, 0.14), 90, "mujer", 7, 1.21, polera=(.95, .72, .20), pantalon=(.35, .42, .62), piel=1, pelo="melena", color=(.28, .16, .09)).caminar(T, 20, 2.2, .19)
    J.Persona((4.6, 36.1, 0.14), -90, "mujer", 27, polera=(.80, .30, .34), pantalon=(.12, .13, .17), piel=2, pelo="mono").caminar(T, 16, .5, .03)
    J.Persona((4.9, 35.0, 0.14), 90, "hombre", 66, polera=(.52, .48, .62), pantalon=(.30, .28, .27), piel=2, color=(.70, .69, .67)).caminar(T, 14, 2, .72)
    # en la vereda del frente, dos vecinos conversan junto al portón y otra persona saluda desde el auto
    J.Persona((1.2, 25.2, 0.14), 60, "hombre", 62, polera=(.86, .86, .82), pantalon=(.34, .30, .26), piel=1, color=(.62, .60, .57)).animar(J.conversando, T, 0, mirada=10)
    J.Persona((2.3, 25.5, 0.14), -60, "mujer", 58, polera=(.42, .56, .50), pantalon=(.24, .24, .30), piel=2, pelo="melena", color=(.36, .24, .16)).animar(J.conversando, T, math.pi, mirada=-10)
    J.Persona((6.0, 26.1, 0.14), 10, "hombre", 30, polera=(.92, .92, .90), pantalon=(.15, .18, .28), piel=2).animar(J.saludando, T, 4.0, mirada=-15)
    pajaros(7, (34, 8, 15), (-44, 2, 21))
    mejorar(todos())
    viento(0.06)
    cam = camara((10.5, 43.2, 2.5), (-1, 4, 5.3), lente=27)
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 12; cam.data.dof.aperture_fstop = 16


def apretada_video():
    c.escena_vacia(); random.seed(5)
    cielo_real(-1.5, -120, 0.6)
    bpy.context.scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
    sol(0.6, elev=3, az=-120, color=(1, 0.5, 0.32))
    piso((0.28, 0.25, 0.20)); variar(bpy.data.materials[-1], 0.4, 2, 0.3)
    asfalto("calle", (0, 9, 0.0), (400, 7, 0.05))
    bloque("vereda", (0, 4.8, 0.07), (400, 1.6, 0.14), (0.42, 0.40, 0.38), 0.9); variar(bpy.data.materials[-1], 0.35)
    bloque("vereda2", (0, 13.3, 0.07), (400, 1.6, 0.14), (0.42, 0.40, 0.38), 0.9)
    x = -30; rnd = random.Random(5)
    while x < 34:
        mid = "barrio.almacen" if abs(x - 2.0) < 3 else rnd.choice(["barrio.casa_humilde", "barrio.casa_humilde", "barrio.casa_media"])
        _, n = poner(mid, x, 0, 0, 0); mat_color(n, "pintura", rnd.choice([(0.70, 0.42, 0.30), (0.55, 0.62, 0.66), (0.78, 0.70, 0.48), (0.48, 0.56, 0.42), (0.80, 0.55, 0.55)]))
        x += 5.6
    for x in (-40, 0, 40): poner("vivienda.depto_block", x, -30, 0, 0)
    poner("barrio.paradero", 9, 6.2, 0, 0)
    postes = [(-24, 4.3), (0, 4.3), (24, 4.3)]
    for px, py in postes: poste_luz(px, py, energia=700, color=(1, 0.58, 0.28))
    for i in range(len(postes) - 1):
        for dz in (7.0, 6.6, 6.2):
            cable((postes[i][0], postes[i][1] + 0.3, dz), (postes[i + 1][0], postes[i + 1][1] + 0.3, dz), 0.7)
    for k in range(3):
        cable((-30, 4.6, 6.8 - k * 0.3), (40, 14, 7.2 - k * 0.3), 1.2, 0.01)
    AR.arbol("arbolp", (19.5, 4.4, 0.14), "platano", 7.5, 21, hojas=0.8)
    # esperan la micro: cada tanto se asoman a ver si viene
    J.Persona((8.2, 6.9, 0.14), -10, "hombre", 45, polera=(.62, .30, .22), pantalon=(.22, .25, .34), piel=3).animar(J.esperando, T, 0, mirada=55)
    J.Persona((9.6, 7.0, 0.14), 12, "mujer", 24, polera=(.24, .42, .62), pantalon=(.14, .15, .19), piel=2, pelo="largo").animar(J.con_celular, T, 1)
    # dos vecinas conversan afuera del almacén
    J.Persona((2.9, 4.5, 0.14), -65, "mujer", 55, polera=(.72, .42, .55), pantalon=(.26, .24, .28), piel=2, pelo="mono", color=(.42, .38, .36)).animar(J.conversando, T, 0, mirada=-8)
    J.Persona((1.8, 4.4, 0.14), 65, "mujer", 38, polera=(.86, .62, .28), pantalon=(.20, .26, .40), piel=3, pelo="melena").animar(J.conversando, T, math.pi, mirada=8)
    # dos niños se pasan la pelota en la vereda de acá
    J.Persona((6.6, 12.9, 0.14), -90, "hombre", 9, 1.33, polera=(.85, .25, .22), pantalon=(.20, .24, .36), piel=2).animar(J.pateando, T, 0, cada=1, vueltas=3)
    J.Persona((2.4, 12.9, 0.14), 90, "mujer", 10, 1.38, polera=(.25, .55, .45), pantalon=(.18, .20, .30), piel=3, pelo="melena").animar(J.pateando, T, math.pi, cada=1, vueltas=3)
    pelota((6.2, 13.0, 0.14), (2.8, 13.0, 0.14), 3)
    # dos personas vuelven del trabajo, una en cada dirección
    J.Persona((6.3, 5.4, 0.14), -90, "hombre", 33, polera=(.72, .66, .26), pantalon=(.24, .22, .20), piel=3, pelo="rapado").caminar(T, 15, 0, .01)
    J.Persona((6.3, 5.0, 0.14), 90, "mujer", 42, polera=(.40, .34, .56), pantalon=(.16, .16, .20), piel=2, pelo="largo").caminar(T, 16, 1, .7)
    _, a = poner("barrio.auto", -14, 10.8, 0, 0); mat_color(a, "pintura", (0.55, 0.12, 0.10))
    # un auto pasa con las luces de la tarde
    auto_que_pasa("barrio.auto", (0.20, 0.24, 0.30), 7.6, -40, 60, 0)
    mejorar(todos(), noche=True)
    for m in bpy.data.materials:  # el panel del paradero es una luz suave, no una ventana encendida
        brillo = 0.35 if m.name.startswith("vidrio_paradero") else 0 if m.name.startswith("vidrio_auto") else None
        if brillo is not None:
            m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = brillo
    viento(0.04)
    cam = camara((3.4, 17.2, 1.75), (6.2, 0, -0.1), lente=26)
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 11; cam.data.dof.aperture_fstop = 5.6


if __name__ == "__main__":
    q = sys.argv[1]; a = int(sys.argv[2]); b = int(sys.argv[3])
    ancho = int(sys.argv[4]) if len(sys.argv) > 4 else 780
    muestras = int(sys.argv[5]) if len(sys.argv) > 5 else 24
    globals()[q + "_video"]()
    esc = bpy.context.scene
    esc.render.resolution_x = ancho; esc.render.resolution_y = int(ancho * 1000 / 1080)
    esc.cycles.samples = muestras; esc.cycles.use_denoising = True
    esc.render.use_persistent_data = True
    esc.render.fps = 24
    esc.frame_start = a; esc.frame_end = b
    esc.render.image_settings.file_format = 'PNG'
    esc.render.filepath = f"/tmp/menu_video/video/{q}/f_"
    if len(sys.argv) > 6:  # solo unos cuadros sueltos entre los dos, para revisar
        for k in range(int(sys.argv[6])):
            f = a + (b - a) * k // max(1, int(sys.argv[6]) - 1)
            esc.frame_set(f); esc.render.filepath = f"/tmp/menu_video/{q}_{f:04d}.png"
            bpy.ops.render.render(write_still=True)
        sys.exit()
    esc.render.use_overwrite = False; esc.render.use_placeholder = True
    bpy.ops.render.render(animation=True)

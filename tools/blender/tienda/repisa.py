"""Boceto de la Tienda del menú: una repisa de madera con lo que se vende, cada cosa como un objeto.
Uso: python3.13 repisa.py salida.png todo|creador|reloj|desfibrilador [muestras]. Medidas en metros."""
import sys, math, bpy
from mathutils import Vector
salida, vista = sys.argv[1], sys.argv[2]
muestras = int(sys.argv[3]) if len(sys.argv) > 3 else 64
bpy.ops.wm.read_factory_settings(use_empty=True)
S = bpy.context.scene

def mat(n, color, asp=0.5, metal=0.0, vidrio=False, luz=0):
    m = bpy.data.materials.new(n); m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1); p.inputs["Roughness"].default_value = asp; p.inputs["Metallic"].default_value = metal
    if vidrio: p.inputs["Transmission Weight"].default_value = 1; p.inputs["IOR"].default_value = 1.12; p.inputs["Roughness"].default_value = 0.02
    if luz: p.inputs["Emission Color"].default_value = (*color, 1); p.inputs["Emission Strength"].default_value = luz
    return m

def madera():
    m = mat("madera", (0.3, 0.16, 0.08), 0.45); t = m.node_tree; p = t.nodes["Principled BSDF"]
    co = t.nodes.new("ShaderNodeTexCoord"); mp = t.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1.2, 14, 14)
    n = t.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 3.5; n.inputs["Detail"].default_value = 9
    r = t.nodes.new("ShaderNodeValToRGB"); r.color_ramp.elements[0].position = 0.35; r.color_ramp.elements[1].position = 0.68
    r.color_ramp.elements[0].color = (0.17, 0.075, 0.03, 1); r.color_ramp.elements[1].color = (0.42, 0.22, 0.10, 1)
    t.links.new(co.outputs["Object"], mp.inputs[0]); t.links.new(mp.outputs[0], n.inputs[0]); t.links.new(n.outputs[0], r.inputs[0]); t.links.new(r.outputs[0], p.inputs["Base Color"])
    return m
MAD = madera()
PARED = mat("pared", (0.012, 0.085, 0.115), 0.85)
NEG = mat("negro", (0.018, 0.018, 0.02), 0.35); GRIS = mat("gris", (0.35, 0.36, 0.38), 0.4)
BRONCE = mat("bronce", (0.75, 0.48, 0.17), 0.22, 1); VID = mat("vidrio", (0.95, 0.98, 1), vidrio=True)
ARENA = mat("arena", (0.86, 0.62, 0.28), 0.9); BLANCO = mat("blanco", (0.85, 0.84, 0.8), 0.4)
ROJO = mat("rojo", (0.62, 0.05, 0.035), 0.35); AMAR = mat("amarillo", (0.88, 0.62, 0.03), 0.4)
VERDE = mat("verde", (0.05, 0.42, 0.2), 0.4); CEL = mat("celeste", (0.25, 0.55, 0.82), 0.5); AZUL = mat("azul", (0.02, 0.07, 0.28), 0.5)
ARO = mat("aro", (1, 0.93, 0.8), luz=2.6); PANT = mat("pantalla", (0.9, 0.2, 0.14), luz=0.45)
CUERO = mat("cuero", (0.33, 0.11, 0.045), 0.5)

def fin(o, m, bisel=0, suave=True):
    o.data.materials.append(m)
    if bisel:
        b = o.modifiers.new("b", "BEVEL"); b.width = bisel; b.segments = 4
    if suave:
        for f in o.data.polygons: f.use_smooth = True
        if bisel: o.modifiers.new("n", "WEIGHTED_NORMAL")
    return o
def caja(p, d, m, bisel=0.003, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p, rotation=rot); o = bpy.context.object; o.scale = d
    bpy.ops.object.transform_apply(location=False, rotation=False); return fin(o, m, bisel)
def cil(p, r, h, m, rot=(0, 0, 0), r2=None, bisel=0.002):
    bpy.ops.mesh.primitive_cone_add(vertices=64, radius1=r, radius2=r if r2 is None else r2, depth=h, location=p, rotation=rot); return fin(bpy.context.object, m, bisel)
def entre(a, b, r, m):
    a, b = Vector(a), Vector(b); d = b - a
    return cil((a + b) / 2, r, d.length, m, rot=d.to_track_quat("Z", "Y").to_euler(), bisel=0)
def toro(p, R, r, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_segments=96, minor_segments=20, major_radius=R, minor_radius=r, location=p, rotation=rot); return fin(bpy.context.object, m)
def giro(perfil, p, m, rot=(0, 0, 0)):
    """Cuerpo de revolución (vidrio del reloj, micrófono, megáfono)."""
    n, v, c = 72, [], []
    for r, z in perfil:
        for i in range(n):
            a = 2 * math.pi * i / n; v.append((r * math.cos(a), r * math.sin(a), z))
    for k in range(len(perfil) - 1):
        for i in range(n):
            j = (i + 1) % n; c.append((k*n+i, k*n+j, (k+1)*n+j, (k+1)*n+i))
    me = bpy.data.meshes.new("g"); me.from_pydata(v, [], c); o = bpy.data.objects.new("g", me); S.collection.objects.link(o)
    o.location = p; o.rotation_euler = rot; return fin(o, m)

# --- el mueble: 1,10 de ancho, tres repisas ---
Z = [0.0, 0.52, 1.04]              # cara de arriba de cada repisa (abajo, medio, arriba)
caja((0, 0.22, 0.85), (3, 0.02, 3), PARED, 0)
for z in Z + [1.72]: caja((0, 0.03, z - 0.016), (1.12, 0.36, 0.032), MAD, 0.004)
for x in (-0.575, 0.575): caja((x, 0.03, 0.84), (0.034, 0.36, 1.86), MAD, 0.004)

# --- Creador de contenido: celular en trípode con aro de luz, micrófono y cámara ---
x, y, z = -0.10, 0.03, Z[2]
for a in (90, 210, 330):
    q = math.radians(a); entre((x, y, z + 0.17), (x + 0.13 * math.cos(q), y + 0.11 * math.sin(q), z + 0.006), 0.007, NEG)
cil((x, y, z + 0.25), 0.008, 0.2, NEG)
toro((x, y, z + 0.43), 0.135, 0.017, ARO, (math.radians(90), 0, 0)); toro((x, y + 0.012, z + 0.43), 0.137, 0.02, NEG, (math.radians(90), 0, 0))
entre((x, y + 0.01, z + 0.3), (x, y + 0.01, z + 0.36), 0.006, NEG)
caja((x, y - 0.012, z + 0.43), (0.086, 0.01, 0.17), NEG, 0.006); caja((x, y - 0.0185, z + 0.43), (0.078, 0.002, 0.158), PANT, 0)
toro((x, y - 0.0205, z + 0.44), 0.02, 0.0035, BLANCO, (math.radians(90), 0, 0))
x = 0.22                               # micrófono de mesa
cil((x, 0.0, z + 0.008), 0.055, 0.016, NEG); cil((x, 0.0, z + 0.07), 0.006, 0.12, GRIS)
giro([(0.0, 0), (0.026, 0.002), (0.029, 0.05), (0.029, 0.052)], (x, 0, z + 0.12), NEG)
giro([(0.029, 0), (0.033, 0.012)] + [(0.033 * math.cos(k * math.pi / 24), 0.05 + 0.034 * math.sin(k * math.pi / 24)) for k in range(13)], (x, 0, z + 0.172), GRIS)
toro((x, 0, z + 0.172), 0.031, 0.003, ROJO)
caja((0.42, 0.02, z + 0.05), (0.14, 0.07, 0.09), NEG, 0.01); caja((0.42, 0.02, z + 0.103), (0.05, 0.05, 0.022), NEG, 0.006)   # cámara
cil((0.42, -0.045, z + 0.05), 0.037, 0.07, NEG, (math.radians(90), 0, 0)); cil((0.42, -0.083, z + 0.05), 0.029, 0.006, mat("lente", (0.03, 0.05, 0.12), 0.05, 0.6), (math.radians(90), 0, 0))
caja((0.366, -0.018, z + 0.082), (0.012, 0.004, 0.007), ROJO, 0.001)
caja((-0.42, 0.09, z + 0.129), (0.2, 0.014, 0.26), NEG, 0.004, (math.radians(-10), 0, 0))       # placa de los 100 mil (sin marca)
caja((-0.42, 0.08, z + 0.129), (0.16, 0.012, 0.22), mat("plata", (0.8, 0.82, 0.86), 0.2, 1), 0.004, (math.radians(-10), 0, 0))
cil((-0.42, 0.071, z + 0.14), 0.036, 0.006, BRONCE, (math.radians(80), 0, 0))

# --- Volver al pasado: reloj de arena de bronce ---
x, y, z = -0.29, 0.0, Z[1]
for h in (0.012, 0.318): cil((x, y, z + h), 0.098, 0.022, BRONCE, bisel=0.006); 
for h in (0.03, 0.30): cil((x, y, z + h), 0.082, 0.012, MAD)
for a in (90, 210, 330):
    q = math.radians(a); cil((x + 0.083 * math.cos(q), y + 0.083 * math.sin(q), z + 0.165), 0.0065, 0.28, BRONCE)
per = []
for i in range(41):
    t = i / 40; h = t * 0.258; u = abs(t - 0.5) * 2; r = 0.007 + 0.057 * (math.sin(min(u * 1.25, 1) * math.pi / 2) ** 1.7)
    if u > 0.9: r *= 1 - 0.25 * ((u - 0.9) / 0.1)
    per.append((r, h))
giro(per, (x, y, z + 0.036), VID)
giro([(0, 0), (0.046, 0), (0.054, 0.02), (0.056, 0.035), (0.03, 0.055), (0, 0.072)], (x, y, z + 0.04), ARENA)
giro([(0, 0), (0.006, 0.004), (0.026, 0.028), (0.045, 0.052), (0.042, 0.054), (0, 0.05)], (x, y, z + 0.171), ARENA)
cil((x, y, z + 0.135), 0.0014, 0.07, ARENA, bisel=0)

# --- Segundo aliento: desfibrilador de pared, como los del mall o el metro ---
x, y, z = 0.27, 0.02, Z[1]
caja((x, y, z + 0.13), (0.30, 0.13, 0.25), AMAR, 0.022); caja((x, y - 0.066, z + 0.115), (0.24, 0.012, 0.17), NEG, 0.012)
caja((x, y, z + 0.275), (0.13, 0.03, 0.02), NEG, 0.008)
for s in (-1, 1): caja((x + s * 0.055, y, z + 0.262), (0.02, 0.03, 0.04), NEG, 0.006)
caja((x - 0.035, y - 0.074, z + 0.14), (0.12, 0.006, 0.075), mat("latido", (0.02, 0.09, 0.06), 0.2), 0.003)
pts = [(-0.055, 0), (-0.03, 0), (-0.022, 0.01), (-0.012, -0.012), (-0.002, 0.03), (0.008, -0.02), (0.018, 0.004), (0.026, 0), (0.055, 0)]
LUZV = mat("luz verde", (0.15, 1, 0.45), luz=4)
for a, b in zip(pts, pts[1:]): entre((x - 0.035 + a[0], y - 0.079, z + 0.14 + a[1]), (x - 0.035 + b[0], y - 0.079, z + 0.14 + b[1]), 0.0017, LUZV)
cil((x + 0.075, y - 0.074, z + 0.145), 0.024, 0.014, ROJO, (math.radians(90), 0, 0))
for k in range(3): cil((x - 0.075 + k * 0.03, y - 0.074, z + 0.07), 0.008, 0.008, GRIS, (math.radians(90), 0, 0))

# --- Sin anuncios: un megáfono con su tapa puesta ---
x, y, z = -0.29, -0.02, Z[0]
R = (0, math.radians(78), math.radians(-128))
def meg(p, m): return giro(p, (x + 0.02, y + 0.02, z + 0.125), m, R)
meg([(0.028, -0.09), (0.03, -0.03), (0.042, 0.02), (0.07, 0.08), (0.105, 0.13), (0.11, 0.135), (0.104, 0.135)], BLANCO); meg([(0, -0.12), (0.03, -0.12), (0.033, -0.09), (0.03, -0.075)], ROJO)
meg([(0.108, 0.128), (0.116, 0.13), (0.116, 0.142), (0.11, 0.147), (0, 0.15)], ROJO)
caja((x + 0.02, y + 0.02, z + 0.05), (0.028, 0.034, 0.1), NEG, 0.008)

# --- Países: la maleta de siempre, con Chile y Argentina pegados ---
x, y, z = 0.25, 0.03, Z[0]
caja((x, y, z + 0.15), (0.40, 0.16, 0.27), CUERO, 0.025)
for s in (-1, 1): caja((x + s * 0.12, y, z + 0.15), (0.025, 0.168, 0.278), MAD, 0.004); caja((x + s * 0.12, y - 0.088, z + 0.2), (0.032, 0.01, 0.03), BRONCE, 0.003)
for s in (-1, 1): caja((x + s * 0.045, y, z + 0.3), (0.012, 0.02, 0.035), BRONCE, 0.002)
caja((x, y, z + 0.32), (0.11, 0.022, 0.016), CUERO, 0.007)
def pega(px, pz, rot, partes):
    for (dx, dz, w, h, m) in partes:
        a = math.radians(rot); caja((x + px + dx * math.cos(a) - dz * math.sin(a), y - 0.0815, z + pz + dx * math.sin(a) + dz * math.cos(a)), (w, 0.0025, h), m, 0, (0, -a, 0))
pega(-0.005, 0.185, 5, [(0, -0.0145, 0.09, 0.029, ROJO), (0.015, 0.0145, 0.06, 0.029, BLANCO), (-0.03, 0.0145, 0.03, 0.029, AZUL)])
pega(0.01, 0.095, -6, [(0, 0.02, 0.09, 0.02, CEL), (0, 0, 0.09, 0.02, BLANCO), (0, -0.02, 0.09, 0.02, CEL)])

# --- luz: una tira cálida bajo cada tabla y una ventana suave al frente ---
def area(p, d, e, col, rot, sy=None):
    l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.color = col; l.shape = "RECTANGLE"; l.size = d; l.size_y = sy or d
    o = bpy.data.objects.new("l", l); o.location = p; o.rotation_euler = rot; S.collection.objects.link(o)
for zt in (Z[1], Z[2], 1.72): area((0, -0.06, zt - 0.045), 1.0, 3.2, (1, 0.78, 0.52), (0, 0, 0), 0.04)
area((-1.6, -2.2, 2.2), 1.6, 34, (1, 0.93, 0.85), (math.radians(58), 0, math.radians(-36)))
area((1.8, -1.8, 1.0), 1.2, 9, (0.6, 0.8, 1), (math.radians(80), 0, math.radians(45)))
w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.13, 0.16, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.5

V = {"todo": ((0, 0.03, 0.835), 6.0, 1.80, (1080, 1660), 0, 2), "creador": ((0.02, 0, 1.30), 3.0, 0.98, (1080, 720), -14, 4),
     "reloj": ((-0.29, 0, 0.69), 2.4, 0.47, (900, 900), 16, 5), "desfibrilador": ((0.27, 0, 0.66), 2.4, 0.5, (900, 900), -18, 6),
     "megafono": ((-0.27, 0, 0.17), 2.4, 0.52, (900, 900), 14, 5), "maleta": ((0.25, 0, 0.19), 2.4, 0.55, (900, 900), -14, 5)}
obj, dist, ancho, (W, H), az, alt = V[vista]
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); S.collection.objects.link(cam); S.camera = cam
a, e = math.radians(az), math.radians(alt)
cam.location = Vector(obj) + Vector((dist * math.sin(a) * math.cos(e), -dist * math.cos(a) * math.cos(e), dist * math.sin(e)))
cam.rotation_euler = (Vector(obj) - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.data.sensor_fit = "VERTICAL" if H > W else "HORIZONTAL"
cam.data.angle = 2 * math.atan(ancho / 2 / dist)
S.render.engine = "CYCLES"; S.cycles.samples = muestras; S.cycles.use_denoising = True; S.cycles.max_bounces = 8; S.cycles.transparent_max_bounces = 8
S.render.resolution_x, S.render.resolution_y = W, H; S.view_settings.view_transform = "AgX"; S.view_settings.look = "AgX - Medium High Contrast"; S.view_settings.exposure = 0.55
S.render.filepath = salida; S.render.image_settings.file_format = "PNG"; bpy.ops.render.render(write_still=True)

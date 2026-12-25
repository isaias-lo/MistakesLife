"""La consulta de tu psicóloga por dentro (salida.psicologa, D8-4b): donde pasan las sesiones de tu
terapia. Una sala chica y cálida, con medidas reales: piso flotante de madera, muros color hueso y una
alfombra tejida. Al fondo, dos sillones tapizados (0,8 x 0,85 m, asiento a 0,42 m) puestos en ángulo,
no frente a frente: el tuyo y el de tu psicóloga, con su libreta y su lápiz en el brazo. Entre los dos,
la mesita redonda con la caja de pañuelos y el vaso de agua (lo que nunca falta en una sesión). En el
muro, el título de psicóloga enmarcado y un cuadro de cordillera; el reloj chico queda de cara a la
psicóloga, para que tú no mires la hora. A un lado, el estante con libros, la lámpara de pie con luz
cálida y una planta grande; la ventana con cortina de lino deja entrar la luz de la tarde.

Tú y tu psicóloga quedan adelante (OutingBuilder.cs pone a las personas en ±0,55; 0; -1,2): ahí no
va nada. Los sillones quedan justo detrás, como si se hubieran parado a saludar.
"""

import barrio as b

PISO = (0.62, 0.46, 0.32)
MURO = (0.93, 0.89, 0.82)
TAPIZ_TUYO = (0.36, 0.45, 0.42)
TAPIZ_ELLA = (0.55, 0.40, 0.30)
MADERA = (0.42, 0.29, 0.19)
METAL = (0.22, 0.22, 0.23)
PAPEL = (0.96, 0.95, 0.91)
LINO = (0.90, 0.86, 0.78)


def sillon(pos, giro, tapiz):
    """Sillón de un cuerpo con brazos; giro 0 = mira a la cámara (-z)."""
    x, y, z = pos
    partes = [
        b.caja("Base del sillón", (x, y + 0.24, z), (0.8, 0.3, 0.82), tapiz, bisel=0.05),
        b.caja("Cojín del asiento", (x, y + 0.45, z - 0.04), (0.6, 0.12, 0.66), tapiz, bisel=0.05),
        b.caja("Respaldo del sillón", (x, y + 0.7, z + 0.33), (0.8, 0.6, 0.18), tapiz, bisel=0.06),
        b.caja("Cojín del respaldo", (x, y + 0.7, z + 0.21), (0.56, 0.42, 0.1), tapiz, bisel=0.05),
    ]
    for dx in (-0.33, 0.33):
        partes.append(b.caja("Brazo del sillón", (x + dx, y + 0.5, z), (0.14, 0.26, 0.82), tapiz, bisel=0.05))
    for dx in (-0.34, 0.34):
        for dz in (-0.34, 0.34):
            partes.append(b.cilindro("Pata del sillón", (x + dx, y + 0.045, z + dz), 0.022, 0.09, MADERA, lados=8))
    b._girar_grupo(partes, (x, z), giro)
    return partes


def armar():
    b.sala(PISO, MURO, zocalo=(0.88, 0.84, 0.77))
    # Las tablas del piso flotante.
    for i in range(-9, 10):
        b.caja("Junta del piso", (i * 0.2, 0.002, 0.0), (0.004, 0.004, 5.5), (0.54, 0.40, 0.28))
    b.caja("Alfombra tejida", (0.1, 0.006, 1.25), (2.4, 0.012, 1.7), (0.74, 0.66, 0.56))
    b.caja("Borde de la alfombra", (0.1, 0.008, 1.25), (2.3, 0.012, 1.6), (0.68, 0.58, 0.48))

    # Los dos sillones en ángulo: el tuyo a la izquierda, el de tu psicóloga a la derecha.
    sillon((-0.75, 0, 1.45), 25, TAPIZ_TUYO)
    sillon((0.95, 0, 1.45), -25, TAPIZ_ELLA)
    b.caja("Cojín chico", (-0.78, 0.6, 1.5), (0.34, 0.3, 0.1), (0.82, 0.72, 0.52), bisel=0.04)
    # La libreta y el lápiz de la psicóloga, sobre el brazo de su sillón.
    b.caja("Libreta de notas", (0.66, 0.645, 1.36), (0.15, 0.02, 0.21), (0.20, 0.24, 0.30), bisel=0.004)
    b.caja("Hojas de la libreta", (0.66, 0.657, 1.36), (0.14, 0.004, 0.2), PAPEL)
    b.cilindro("Lápiz", (0.7, 0.662, 1.3), 0.005, 0.14, (0.12, 0.22, 0.45), eje="z", lados=6)

    # La mesita redonda entre los sillones, con la caja de pañuelos y el vaso de agua.
    b.mesa_redonda((0.1, 0, 1.95), radio=0.24, alto=0.5, cubierta=MADERA)
    b.caja("Caja de pañuelos", (0.02, 0.54, 1.95), (0.22, 0.08, 0.12), (0.92, 0.90, 0.86), bisel=0.005)
    b.caja("Pañuelo asomado", (0.02, 0.6, 1.95), (0.05, 0.05, 0.04), (0.98, 0.98, 0.97))
    b.cilindro("Vaso de agua", (0.2, 0.55, 1.9), 0.035, 0.1, b.mat("Vaso", (0.80, 0.90, 0.95), 0.1), lados=12)

    # El título y el cuadro de cordillera en el muro del fondo.
    b.caja("Marco del título", (-0.6, 1.75, 2.73), (0.42, 0.32, 0.02), (0.20, 0.16, 0.12))
    b.caja("Título de psicóloga", (-0.6, 1.75, 2.72), (0.36, 0.26, 0.005), PAPEL)
    b.caja("Marco del cuadro", (0.75, 1.7, 2.73), (0.9, 0.6, 0.025), (0.86, 0.82, 0.74))
    b.caja("Cielo del cuadro", (0.75, 1.8, 2.715), (0.82, 0.36, 0.004), (0.62, 0.74, 0.86))
    b.caja("Cordillera del cuadro", (0.75, 1.62, 2.712), (0.82, 0.2, 0.004), (0.40, 0.42, 0.50))
    b.caja("Nieve del cuadro", (0.75, 1.71, 2.71), (0.5, 0.05, 0.004), (0.96, 0.96, 0.98))

    # El reloj chico, sobre el estante, de cara a la psicóloga.
    b.caja("Estante", (-3.2, 0.9, 1.6), (0.36, 1.8, 1.1), MADERA, bisel=0.01)
    colores = ((0.55, 0.20, 0.18), (0.18, 0.30, 0.45), (0.30, 0.42, 0.30), (0.62, 0.55, 0.40), (0.40, 0.30, 0.45))
    for fila, y in enumerate((0.45, 0.95, 1.45)):
        for i in range(7):
            b.caja("Libro", (-3.08, y + 0.13, 1.15 + i * 0.12), (0.22, 0.26 + (i % 3) * 0.03, 0.09), colores[(i + fila) % 5])
    b.cilindro("Reloj de mesa", (-3.05, 1.92, 1.3), 0.07, 0.04, (0.90, 0.88, 0.84), eje="x", lados=18)

    # La lámpara de pie con luz cálida y la planta grande.
    b.cilindro("Lámpara de pie", (1.85, 0.75, 2.1), 0.015, 1.5, METAL, lados=6)
    b.cilindro("Pantalla de la lámpara", (1.85, 1.55, 2.1), 0.2, 0.26, b.mat("Pantalla encendida", (0.99, 0.92, 0.76), 0.4), lados=18)
    b.cilindro("Base de la lámpara", (1.85, 0.015, 2.1), 0.16, 0.03, METAL, lados=14)
    # Un ficus de interior de 1,6 m en su macetero de greda.
    b.cilindro("Macetero de greda", (-1.9, 0.22, 2.3), 0.22, 0.44, (0.66, 0.42, 0.30), lados=18)
    b.cilindro("Tierra", (-1.9, 0.43, 2.3), 0.2, 0.02, (0.25, 0.18, 0.12), lados=16)
    b.cilindro("Tronco del ficus", (-1.9, 0.85, 2.3), 0.025, 0.85, (0.40, 0.30, 0.20), lados=6)
    hojas = b.mat("Hojas del ficus", b.HOJAS[1], 0.85)
    for dx, dy, dz, r in ((0.0, 1.45, 0.0, 0.26), (-0.18, 1.2, 0.05, 0.2), (0.17, 1.25, -0.04, 0.21),
                          (0.05, 1.05, 0.12, 0.17), (-0.08, 1.62, -0.06, 0.16), (0.2, 1.5, 0.08, 0.15)):
        b.esfera("Follaje del ficus", (-1.9 + dx, dy, 2.3 + dz), r, hojas, detalle=2)

    # La ventana con cortina de lino.
    b.ventana((2.6, 1.55, 2.75), 1.0, 1.1, frente="-z")
    for dx in (-0.62, 0.62):
        b.caja("Cortina de lino", (2.6 + dx, 1.5, 2.66), (0.26, 1.6, 0.05), LINO)
    b.caja("Cielo de la tarde", (2.6, 1.6, 3.3), (1.2, 1.4, 0.05), (0.92, 0.80, 0.62))
    b.lampara_colgante((0.1, 2.25, 1.5), color_luz=(0.99, 0.90, 0.72), largo=0.45)

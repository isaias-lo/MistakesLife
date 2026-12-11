"""La máquina de coser a pedal que heredaste (escena.casa.maquina_coser, herencia idea 13).

La máquina negra con sus filetes dorados sobre su mueble de madera, con el cajón de los hilos, las patas de
fierro fundido, el volante grande y el pedal ancho abajo; un carrete puesto y un retazo de tela bajo la aguja.
Va en el piso junto al muro del costado (ancla.muro_lateral: x crece hacia la pieza, z a lo largo del muro),
lejos del reloj y de los cuadros. Medidas de una máquina a pedal de las de antes: mueble de 90 × 45 cm y 78 cm
de alto.
"""

import comun as c

X = 0.27      # centro del mueble, medido desde el muro
Z = -0.95     # a lo largo del muro, hacia la ventana
TAPA = 0.78   # alto de la tapa del mueble


def armar():
    veta = c.textura_madera("veta_maquina", claro=(0.50, 0.33, 0.20), oscuro=(0.34, 0.21, 0.12), semilla=137)
    madera = c.material("madera_maquina", (1, 1, 1), aspereza=0.4, textura=veta)
    fierro = c.material("fierro_fundido", (0.07, 0.07, 0.075), aspereza=0.55)
    negro = c.material("laca_maquina", (0.03, 0.03, 0.035), aspereza=0.18)
    dorado = c.material("filete_dorado", (0.82, 0.64, 0.26), aspereza=0.3)
    acero = c.material("acero_maquina", (0.72, 0.73, 0.75), aspereza=0.2)
    hilo = c.material("hilo_rojo", (0.70, 0.12, 0.14), aspereza=0.8)
    tela = c.material("retazo", (1, 1, 1), aspereza=0.95,
                      textura=c.textura_tela("retazo_maquina", (0.30, 0.42, 0.60), semilla=58, rayas=((0.92, 0.90, 0.84), 18)))

    # El mueble: la tapa y el cajón de los hilos a la izquierda, con su tirador de bronce.
    c.uv_cubo(c.caja("Tapa del mueble", (X, TAPA - 0.015, Z), (0.45, 0.03, 0.9), madera, bisel=0.006), escala=1.0)
    c.uv_cubo(c.caja("Cajon de los hilos", (X, TAPA - 0.11, Z - 0.3), (0.42, 0.16, 0.24), madera, bisel=0.004), escala=1.0)
    c.cilindro("Tirador del cajon", (X + 0.215, TAPA - 0.11, Z - 0.3), 0.012, 0.02, dorado, eje="x", lados=12)

    # Las patas de fierro fundido a cada lado: dos pilares, el travesaño de abajo y una cruz al medio.
    for lado, dz in (("izquierda", -0.4), ("derecha", 0.4)):
        for nombre, dx in (("delante", 0.17), ("atras", -0.17)):
            c.caja(f"Pata {lado} {nombre}", (X + dx, (TAPA - 0.03) / 2, Z + dz), (0.03, TAPA - 0.03, 0.035), fierro, bisel=0.006)
        c.caja(f"Pie {lado}", (X, 0.03, Z + dz), (0.44, 0.04, 0.05), fierro, bisel=0.008)
        cruz = c.caja(f"Cruz {lado}", (X, 0.4, Z + dz), (0.42, 0.025, 0.02), fierro)
        c.girar_z(cruz, 38)
        cruz2 = c.caja(f"Cruz {lado} 2", (X, 0.4, Z + dz), (0.42, 0.025, 0.02), fierro)
        c.girar_z(cruz2, -38)
    c.caja("Barra de abajo", (X - 0.17, 0.12, Z), (0.03, 0.03, 0.8), fierro)

    # El pedal ancho, un poco inclinado, y el volante grande a la derecha con su correa.
    pedal = c.caja("Pedal", (X + 0.03, 0.13, Z), (0.3, 0.02, 0.56), fierro, bisel=0.004)
    c.girar_z(pedal, 8)
    c.aro("Volante", (X - 0.02, 0.42, Z + 0.34), 0.19, 0.018, fierro, eje="z", lados=40)
    for i in range(4):
        rayo = c.caja(f"Rayo del volante {i}", (X - 0.02, 0.42, Z + 0.34), (0.37, 0.018, 0.012), fierro)
        c.girar_z(rayo, i * 45)
    c.caja("Correa", (X - 0.02, 0.6, Z + 0.34), (0.006, 0.36, 0.006), c.material("correa", (0.38, 0.24, 0.14), aspereza=0.8))

    # La máquina: la base, el brazo que sube y cruza, el cabezal con la aguja y la rueda de mano.
    y0 = TAPA
    c.caja("Base de la maquina", (X, y0 + 0.02, Z + 0.02), (0.18, 0.04, 0.38), negro, bisel=0.01)
    c.caja("Columna", (X, y0 + 0.12, Z + 0.15), (0.1, 0.18, 0.09), negro, bisel=0.02, segmentos=4)
    c.caja("Brazo", (X, y0 + 0.2, Z + 0.0), (0.09, 0.075, 0.36), negro, bisel=0.025, segmentos=4)
    c.caja("Cabezal", (X, y0 + 0.15, Z - 0.16), (0.08, 0.15, 0.07), negro, bisel=0.015, segmentos=3)
    c.caja("Filete del brazo", (X + 0.046, y0 + 0.2, Z + 0.0), (0.002, 0.012, 0.3), dorado)
    c.caja("Filete de la columna", (X + 0.051, y0 + 0.12, Z + 0.15), (0.002, 0.12, 0.012), dorado)
    c.cilindro("Barra de la aguja", (X + 0.01, y0 + 0.07, Z - 0.17), 0.005, 0.06, acero)
    c.cilindro("Aguja", (X + 0.01, y0 + 0.035, Z - 0.17), 0.0012, 0.02, acero, lados=6)
    c.caja("Prensatela", (X + 0.01, y0 + 0.045, Z - 0.17), (0.03, 0.004, 0.02), acero)
    c.cilindro("Rueda de mano", (X, y0 + 0.19, Z + 0.215), 0.06, 0.025, negro, eje="z", lados=32)
    c.aro("Aro de la rueda", (X, y0 + 0.19, Z + 0.229), 0.055, 0.006, acero, eje="z", lados=32)

    # El carrete de hilo arriba del brazo y el retazo de tela a medio coser.
    c.cilindro("Pasador del carrete", (X, y0 + 0.26, Z + 0.06), 0.003, 0.05, acero)
    c.cilindro("Carrete", (X, y0 + 0.265, Z + 0.06), 0.014, 0.03, hilo, lados=16)
    retazo = c.caja("Retazo", (X + 0.02, y0 + 0.042, Z - 0.12), (0.2, 0.003, 0.24), tela)
    c.uv_plano_arriba(retazo)
    c.girar_y(retazo, 12)

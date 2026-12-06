"""Con visión reducida y lupa con luz (escena.casa.lupa_luz, D8-3b parte 3).

La lámpara con lupa sobre la mesa: base redonda, brazo articulado y el aro blanco con el vidrio y
su luz, inclinado sobre una hoja para leer. Desde el ancla de la mesa (ancla.mesa): la cara de
arriba de la mesa queda a 0,44 m.
"""

import comun as c
import papeles as p

MESA = p.MESA


def armar():
    blanco = c.material("plastico_lupa", (0.92, 0.92, 0.9), aspereza=0.45)
    vidrio = c.material("vidrio_lupa", (0.78, 0.88, 0.95), aspereza=0.05)
    luz = c.material("luz_lupa", (1.0, 0.97, 0.85), aspereza=0.3)
    x, z = -0.35, 0.15
    c.cilindro("Base lupa", (x, MESA + 0.015, z), 0.08, 0.03, blanco, lados=24)
    c.cilindro("Brazo bajo", (x, MESA + 0.2, z), 0.01, 0.36, blanco, lados=10)
    c.esfera("Codo", (x, MESA + 0.38, z), 0.016, blanco)
    c.cilindro("Brazo alto", (x + 0.11, MESA + 0.38, z), 0.01, 0.22, blanco, eje="x", lados=10)
    c.cilindro("Cuello", (x + 0.22, MESA + 0.36, z), 0.01, 0.05, blanco, lados=10)
    c.aro("Aro lupa", (x + 0.3, MESA + 0.33, z), 0.09, 0.016, blanco, eje="y", lados=28)
    c.cilindro("Vidrio lupa", (x + 0.3, MESA + 0.33, z), 0.085, 0.006, vidrio, lados=28)
    c.aro("Luz lupa", (x + 0.3, MESA + 0.322, z), 0.075, 0.004, luz, eje="y", lados=28)
    pix = p.hoja(160, 220, p.PAPEL, 51)
    p.renglones(pix, 0.08, 0.92, 0.08, 0.9, p.TINTA, 51, paso=0.035, grueso=0.25)
    p.en_mesa("Hoja letra chica", p.mat_hoja("hoja_lupa", pix), x + 0.3, z, 0.21, 0.28, giro=8)

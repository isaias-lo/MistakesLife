# El video del menú inicial (menú A, "dos vidas partidas")

Scripts de Blender que arman las dos escenas del menú inicial y renderizan su video en bucle. Diseño aprobado por Isaias el 05 y 06-12-2026 (ver "Menú inicial" en `docs/publicacion.md`).

- **Arriba, "una vida que salió así":** calle de casas grandes con torres y la cordillera, plátanos orientales y un jacarandá, una familia que pasea, dos vecinos que conversan junto al portón, alguien que saluda, pájaros y un auto que pasa.
- **Abajo, "y otra que salió así":** población al atardecer con cables, faroles y blocks, gente esperando la micro, vecinas que conversan afuera del almacén, dos niños que se pasan la pelota, personas que vuelven del trabajo y un auto que pasa.

Estas escenas son solo para el video: los árboles tienen mucho más detalle que los modelos del juego (`tools/blender/modelos/`), que deben ser livianos para el celular. **Las personas sí son las del juego** (`gente.*.fbx`), con los mismos movimientos que se ven en la casa y en la calle.

| Archivo | Qué hace |
|---|---|
| `kit.py` | Ayudas: poner un modelo del juego (`.fbx`), cielo, sol, cámara, foto |
| `escenas.py`, `persona.py` | La cordillera, el cielo y las personas simples de la primera versión |
| `realismo.py` | Materiales con ruido (pasto, vidrio, asfalto), cielo real, faroles y cables |
| `arbol_hd.py` | Árboles con ramas que se dividen y miles de hojas con forma real (plátano oriental, jacarandá) |
| `gente_hd.py` | Las personas de la primera versión (ya no salen en el video). Personas con esqueleto: ropa por zonas (polera o chaqueta, falda, mochila), cabeza y pelo del juego, `caminar()` y `quieto_vivo()` |
| `gente_juego.py` | Las personas del juego con huesos: caminar sin resbalar, conversar, esperar, saludar, mirar el celular y patear una pelota, todo en bucle |
| `realismo2.py` | Las dos escenas quietas (imagen del menú) |
| `video.py` | Las dos escenas animadas: bucle de 15 segundos (360 cuadros) |

## Cómo se arma

```bash
pip install bpy            # Blender 5.3 como módulo de Python (Python 3.13)
python tools/blender/menu/video.py rica 1 361 480 6 9      # nueve cuadros sueltos y rápidos, para revisar
python tools/blender/menu/video.py rica 1 360 800 12       # cuadros 1 a 360 de arriba
python tools/blender/menu/video.py apretada 1 360 800 12   # cuadros 1 a 360 de abajo
ffmpeg -framerate 24 -i /tmp/menu_video/video/rica/f_%04d.png -c:v libx264 -crf 20 -pix_fmt yuv420p arriba.mp4
```

La imagen quieta (`Resources/Menu/arriba.jpg` y `abajo.jpg`) es el cuadro 180 del mismo video.

Cada mitad tarda cerca de 75 minutos en un computador de 4 núcleos. Si se corta, se vuelve a correr igual: salta los cuadros que ya existen.

## Por qué el bucle no salta

- Quien camina da un número entero de pasos y vuelve al principio de su camino cuando ya salió de cuadro.
- Los autos y los pájaros van de un borde al otro.
- Quienes conversan, esperan o juegan se mueven con ritmos que se repiten justo cada 360 cuadros.
- El viento mueve las hojas con un ruido que da una vuelta completa en 360 cuadros.

Con "Menos movimiento" activado, el menú muestra la imagen quieta en vez del video.

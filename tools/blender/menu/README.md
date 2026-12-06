# El video del menú inicial (menú A, "dos vidas partidas")

Scripts de Blender que arman las dos escenas del menú inicial y renderizan su video en bucle. Diseño aprobado por Isaias el 05 y 06-12-2026 (ver "Menú inicial" en `docs/publicacion.md`).

- **Arriba, "una vida que salió así":** calle de casas grandes con torres y la cordillera, plátanos orientales y un jacarandá, dos personas que se cruzan en la vereda y un auto que pasa.
- **Abajo, "y otra que salió así":** población al atardecer con cables, faroles y blocks, gente esperando la micro, alguien que sale de detrás del paradero y cruza, y un auto que pasa.

Estas escenas son solo para el video: los árboles y las personas tienen mucho más detalle que los modelos del juego (`tools/blender/modelos/`), que deben ser livianos para el celular.

| Archivo | Qué hace |
|---|---|
| `kit.py` | Ayudas: poner un modelo del juego (`.fbx`), cielo, sol, cámara, foto |
| `escenas.py`, `persona.py` | La cordillera, el cielo y las personas simples de la primera versión |
| `realismo.py` | Materiales con ruido (pasto, vidrio, asfalto), cielo real, faroles y cables |
| `arbol_hd.py` | Árboles con ramas que se dividen y miles de hojas con forma real (plátano oriental, jacarandá) |
| `gente_hd.py` | Personas con esqueleto: ropa por zonas (polera o chaqueta, falda, mochila), cabeza y pelo del juego, `caminar()` y `quieto_vivo()` |
| `realismo2.py` | Las dos escenas quietas (imagen del menú) |
| `video.py` | Las dos escenas animadas: bucle de 15 segundos (360 cuadros) |

## Cómo se arma

```bash
pip install bpy            # Blender 5.3 como módulo de Python (Python 3.13)
python tools/blender/menu/realismo2.py rica2 1080 96       # imagen quieta de arriba
python tools/blender/menu/video.py rica 1 360 720 16       # cuadros 1 a 360 de arriba
python tools/blender/menu/video.py apretada 1 360 720 16   # cuadros 1 a 360 de abajo
ffmpeg -framerate 24 -i /tmp/menu_video/video/rica/f_%04d.png -c:v libx264 -crf 20 -pix_fmt yuv420p arriba.mp4
```

Cada mitad tarda cerca de 75 minutos en un computador de 4 núcleos. Si se corta, se vuelve a correr igual: salta los cuadros que ya existen.

## Por qué el bucle no salta

- Quien camina por la vereda de arriba entra y sale de cuadro dentro de los 15 segundos (la vereda muestra unos 15 m).
- Abajo, quien cruza sale de detrás del paradero y se va por un costado.
- Los autos van de un borde al otro.
- La gente del paradero se mueve con ritmos que se repiten justo cada 360 cuadros.
- El viento mueve las hojas con un ruido que da una vuelta completa en 360 cuadros.

## Pendiente

- El caminar se ve raro de cerca (Isaias, 06-12-2026): la animación es hecha a mano por código. Más adelante, usar movimiento grabado de personas reales.
- Con "Menos movimiento" activado, el menú muestra la imagen quieta en vez del video.

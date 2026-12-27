# La repisa de la Tienda del menú

`repisa.py` arma el mueble con un objeto por cada compra (diseño A "La repisa", elegido por Isaias el 26-12-2026; ver `docs/publicacion.md`, sección 7.7) y saca sus fotos.

| Vista | Archivo en `unity/Assets/MistakesLife/Resources/Tienda/` |
|---|---|
| `todo` | `repisa.jpg` |
| `creador` | `creador.jpg` |
| `reloj` | `volver_al_pasado.jpg` |
| `desfibrilador` | `segundo_aliento.jpg` |
| `megafono` | `sin_anuncios.jpg` |
| `maleta` | `paises.jpg` |

```bash
pip install bpy            # Blender como módulo de Python (Python 3.13)
python tools/blender/tienda/repisa.py salida.png todo 64
```

Cada foto tarda cerca de un minuto. Se guarda como JPG con calidad 88. Si un objeto cambia de lugar en `todo`, hay que mover su zona tocable en `StoreScreen.Spots`.

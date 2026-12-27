# Música y sonido del juego

Aquí se fabrican la música y los ambientes, con números y no con grabaciones: cada nota, cada plato
y cada auto sale de estos scripts. **No se usa ninguna muestra ni tema ajeno**, así que no hay
licencias que pagar ni autores que nombrar, y se puede vender con el juego.

```bash
pip install numpy scipy      # también hace falta el programa ffmpeg
python tools/sonido/armar_sonidos.py                      # todo (menos de un minuto)
python tools/sonido/armar_sonidos.py musica.menu          # solo uno
python tools/sonido/armar_sonidos.py --muestras CARPETA   # además .mp3 para oírlos en el teléfono
```

Quedan en `unity/Assets/MistakesLife/Resources/Sonido/<id>.ogg` y los toca `SoundScape.cs`.

| Archivo | Qué tiene |
|---|---|
| `musica.py` | Los tres temas, escritos nota por nota: `musica.menu` ("Por delante"), `musica.vida_1` ("La semana") y `musica.vida_2` ("Tarde") |
| `ambiente.py` | El fondo de 8 lugares (`ambiente.*`) y los detalles sueltos (`detalle.*`: loza, autos, pájaros) |
| `sintesis.py` | Los instrumentos, el eco de una sala y cómo se guarda cada archivo |

**Agregar un tema a la vida:** escríbelo en `musica.py`, ármalo y súmalo a `LifeThemes` en `SoundScape.cs`.

**Cambiar uno por una grabación real:** pon el `.ogg` con el mismo nombre. Solo sirve si su licencia
permite uso comercial dentro de una app (por ejemplo CC0, o comprada para juegos; nunca "solo uso
personal" ni "NC"). Anota aquí la fuente, el autor y la licencia:

| Archivo | Fuente | Autor | Licencia |
|---|---|---|---|
| todos los de hoy | este código | el proyecto | propia |

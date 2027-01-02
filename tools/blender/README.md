# Modelos 3D con Blender (por scripts)

Los objetos de la maqueta se pueden hacer en Blender **solo con código Python**, sin abrir
Blender a mano. Así un agente los arma y Isaias los revisa con fotos desde el celular.

## Cómo funciona

1. Cada modelo es un archivo `modelos/<id>.py` con una función `armar()`.
   El nombre es el id del objeto en el juego (`mueble.mesa`, `escena.casa.cuaderno_apuntes`).
2. `armar_modelos.py` corre esos archivos y deja cada modelo en
   `unity/Assets/MistakesLife/Resources/Modelos/<id>.fbx`.
3. El juego busca primero ese archivo (ver `unity/Assets/MistakesLife/Scripts/Models.cs`).
   Si está, lo usa; si no, dibuja la forma simple de siempre. Borrar el `.fbx` deshace el cambio.

Las medidas se escriben en coordenadas de Unity y desde el ancla del objeto, igual que las
formas simples de `SceneObjectBuilder.cs` y `RoomBuilder.cs`: así cada modelo calza en el mismo
lugar y a la misma altura que la forma que reemplaza.

## Comandos

```bash
pip install bpy                     # Blender como módulo de Python (necesita Python 3.13)
python tools/blender/armar_modelos.py               # arma todos los modelos
python tools/blender/armar_modelos.py mueble.mesa   # arma solo uno
python tools/blender/vista_previa.py foto.png mueble.mesa escena.casa.cuaderno_apuntes
```

`vista_previa.py` vuelve a abrir los `.fbx` exportados y saca una foto con luz de día, para
revisar el modelo sin Unity. La prueba de verdad es la fila "Capturas 3D" del PR, que saca
fotos dentro del juego.

## Piezas comunes

`barrio.py` tiene lo que se repite entre los lugares del mapa del barrio (`mapa.<forma>`) y de
las salidas: vereda, árboles, techos de dos aguas, ventanas, bancas, faroles, rejas y autos. Así
todos los lugares se ven del mismo barrio.

Los cuerpos de `gente.py` traen huesos (`HUESOS`): Unity los gira por código (`PersonMotion.cs` y
`PersonPoses.cs`). Los nombres de los huesos no se cambian. `gente_cosas.py` tiene lo que usan mientras hacen
algo: celular, libro, cuchara, olla, cuaderno, cubos y la silla, y lo de la pega: tabla con papeles, bandeja, pala, llana y casco.

`calle.py` arma la calle del barrio que se ve detrás de la casa (`NeighborhoodBuilder.cs`): las
casas por nivel del hogar (`barrio.casa_humilde`, `barrio.casa_media`, `barrio.casa_acomodada`),
el colegio, el almacén, la plaza, el paradero, el árbol, el auto y los escombros del terremoto.
El muro de las casas y la carrocería del auto usan materiales que se llaman `pintura_...`: Unity
les pone el color de cada casa o de cada auto con `Models.Paint`, así un modelo sirve para todos.

`comunas.py` tiene lo que hace distinta la calle de cada comuna (D7a-5d): la feria libre
(`barrio.feria`), la entrada del metro (`barrio.metro`), el supermercado (`barrio.supermercado`),
y el mall (`barrio.mall`). Van al sur de la calle y la cámara del barrio los ve desde atrás y desde
arriba: el techo y la espalda llevan detalle, y los altos van retirados de la calle para no taparla.
Qué va en la calle de cada comuna se elige en el paquete del país (`calle` de la comuna).

`viviendas.py` tiene las 9 viviendas de los avisos de Chile (`vivienda.<tipo>`, el mismo id del
paquete del país) y la maqueta de Santiago del mapa (`ciudad.santiago`, el id de la ciudad). Son
las fotos de Dónde vives (`HousingPhotos.cs`): se ven desde la calle, de frente y un poco desde la
izquierda, así que lo que importa va adelante y nada alto tapa la fachada. Una vivienda nueva de
otro país se agrega igual: su script con el id de la vivienda, y la foto sale sola.

`viviendas_ar.py` hace lo mismo para Buenos Aires (D7a-6b): las 9 viviendas de los avisos de
Argentina (habitación en casa de familia, depto de monoblock, casa de ladrillo de barrio, 2 ambientes,
PH, 3 ambientes con portero, depto con amenities, PH reciclado y casona) y la maqueta del mapa
(`ciudad.buenos_aires`): la Ciudad plana hasta el Río de la Plata, las torres de Palermo, la General
Paz y el conurbano de casas bajas. Los edificios porteños van entre medianeras, con vereda de baldosas,
cordón y árbol en su cantero.

`calle_ar.py` tiene lo que va al frente en la calle de cada lugar de Buenos Aires: el kiosco de barrio
(`barrio.kiosco`), la boca del subte con el cartel del color de su línea (`barrio.subte_a`, celeste,
Caballito; `barrio.subte_d`, verde, Palermo) y la estación del tren Roca con su andén elevado, las vías
y la catenaria (`barrio.estacion_roca`, Florencio Varela). Los peldaños del subte van pintados: el
suelo del juego tapa todo lo que queda bajo la vereda.

`interiores_ar.py` tiene las 9 viviendas de Buenos Aires por dentro (`interior.<tipo>`, D7a-6d), con las
mismas reglas que `interiores.py`. Lo porteño va en los detalles: mosaico granítico en el monoblock,
parquet de roble en los departamentos de los 70, pinotea y techos de 3,2 m en los PH, la estufa de tiro
balanceado, el portero eléctrico, la pava y el mate, y la parrilla de ladrillo en el patio. Las
puertas-ventana del frente se llaman "Muro ventanal" para esconderse junto con el muro del frente.

`interiores.py` tiene esas 9 viviendas por dentro (`interior.<tipo>`, D7a-5e): lo que se ve en
"Tu casa" cuando el jugador la arrienda. Son maquetas cortadas con las medidas del aviso: el living
a la izquierda (con la puerta de entrada y la cocina) y los dormitorios a la derecha, los tabiques
cortados a 1,1 m y los muros de adelante y de la derecha enteros, porque el juego los esconde
cuando quedan entre la cámara y la casa (todo lo que se llama "Muro ..."). Los pisos se llaman
"Piso ..." (también la terraza, el patio o el segundo piso): con ellos el juego encuadra la cámara.
Cada interior trae sus anclas con `comun.ancla("ancla.cama", (x, y, z))`: puntos vacíos que viajan
en el .fbx y que dicen dónde van los muebles y los objetos de la vida del jugador (todas las de
`interiores.ANCLAS`). Un mueble que va contra un muro del costado lleva además su espalda
(`anclas(..., espaldas={"ancla.escritorio": (1, 0, 0)})`): otro punto, "ancla.escritorio.espalda",
hacia donde queda el muro, y Unity gira el mueble. Un interior nuevo de otro país se agrega igual: su script con el nombre de la
vivienda después de `interior.`, y el juego lo usa solo.

`gente.py` tiene las piezas para armar personas (`gente.*`): una cabeza con llaves de forma (blend shapes),
ojos con pestañas, cejas, lentes, peinados, barbas y cuerpos. Las llaves son: sexo y edad (`mujer`, `nino`, `guagua`,
`edad`), los rasgos que se heredan (`ancha`, `angosta`, `menton`, `nariz_grande`, `nariz_chica`,
`labios_gruesos`, `pomulos`, `ojos_grandes`) y los gestos (`sonrisa`, `enojo`, `pena`, `parpadeo`). Los ojos
tienen además `mira_izq`, `mira_der` y `mira_abajo` (`PersonFace.cs` los mueve). El pelo y la
barba tienen las mismas llaves que la cabeza; los cuerpos tienen `agarra_izq` y `agarra_der`, que cierran la mano.

Todo sale de un **cuerpo humano base de uso libre** (MakeHuman, licencia CC0: se puede vender el juego), que lee
`humano.py`. La primera vez baja los datos (paquete `anny` de PyPI y `ara3d-data` 1.4.0 de npm) y los guarda en
`~/.cache/mistakeslife-humano`; la variable `MISTAKESLIFE_HUMANO` cambia la carpeta. No se usan los datos de
MakeHuman que reparte Ubuntu (licencia AGPL) ni la forma `smplx` de `anny` (no comercial). Al terminar, `gente.py`
imprime dónde va la cabeza en cada cuerpo: si cambia, se corrige en `PersonBuilder.cs`.

## Reglas

- Las mismas del juego: medidas y objetos reales (un cuaderno universitario de espiral, una mesa
  de comedor de 1,40 m), estilo adulto y sobrio, nada de juguete.
- Sin azar suelto: las texturas (veta de madera, apuntes) usan semillas fijas, para que el mismo
  script dé siempre el mismo modelo.
- Pocos polígonos: es un juego para celular.

`pieza_bebe.py` tiene la pieza que se prepara en un embarazo (`salida.pieza_bebe_1`, `_2` y `_3`: vacía, a
medio armar y lista), con las mismas paredes y ventana en las tres para que se note que es la misma pieza.

`ecografias.py` no exporta modelos: esculpe al bebé de cada mes, le toma un corte como el de un ecógrafo y deja
las fotos en `unity/Assets/MistakesLife/Resources/Ecografias/mes_2.jpg` a `mes_9.jpg`:

```bash
python tools/blender/ecografias.py
```

## Texturas de las superficies

El dibujo fino de cada cosa (veta, trama, estuco, poros) no va dentro de cada modelo: lo pone el juego según el nombre del material, con una imagen que se repite y que comparten todos los modelos.

- Al crear un material, empieza su nombre con de qué es (`madera_clara`, `tela_cortina`, `fierro_negro`). La lista de palabras está en `unity/Assets/MistakesLife/Resources/Superficies/nombres.txt`; si falta una, agrégala ahí.
- Un material que no está en la lista queda como "pintado" (una variación apenas visible). Los de la línea `liso` (vidrio, pantallas, papeles, fotos, gente) no llevan dibujo.
- Una entrada de dos palabras manda sobre la de una: `muro_block` es ladrillo aunque `muro` sea un muro de adentro. El cuarto número de una superficie es cuánto se ensucia con la lluvia: solo para muros de afuera.
- `python tools/blender/superficies.py` vuelve a hacer las imágenes (con un nombre al final, solo esa).
- **Árboles y arbustos:** siempre con `arboles.arbol(...)` y `arboles.arbusto(...)`, nunca con esferas. Son láminas con una ramita dibujada (`ramas.png`) que Unity recorta y mece con `Shaders/Hojas.shader`.
- **Ropa:** `ropa.py` saca de cada prenda su color parejo y sus pliegues al armar la gente; la trama la pone `Shaders/Ropa.shader`.

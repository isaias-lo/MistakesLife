# Diseño del juego: acuerdos del rediseño (16-11-2026)

Este documento junta todo lo que Isaias y Claude acordaron el 16 de noviembre de 2026 en una conversación larga sobre cómo se juega y cómo se ve MistakesLife. **Isaias lo aprobó** y desde ahora **manda sobre cómo se juega y cómo se ve**. Reemplaza a `docs/rediseno-vida.md` y `docs/diseno-app.md`, que quedan en `docs/archivo/` solo como historia.

- Versión para comentar: https://claude.ai/artifact/8rdETRHaNTCSfMfcjJm1sA
- Bocetos aprobados (lienzo): https://claude.ai/artifact/G5wzsBKMZgw7BebafBjGk8

**La ley del proyecto sigue igual:** todo tiene que sentirse real y nada puede ser inventado. Cada gasto, cada resultado y cada persona nace de una decisión del jugador o de un dato real del país.

**Forma de trabajar:** ningún módulo se programa sin bocetos aprobados por Isaias. Los bocetos se presentan con opciones para que él elija.

## Resumen

- **El tiempo avanza por mes**, con un botón para avanzar un año, y siempre avanza el período completo: lo importante se junta y sale seguido al final, el momento clave primero. La fecha, la edad y el curso siempre se ven.
- **Con el tiempo parado el jugador actúa** en sus módulos: estudiar, hablar con alguien, pedir un aumento, ir al médico. Cada acción gasta tiempo libre del mes y da una mejora o un empeoramiento al tiro.
- **Nueve grupos** ordenan todo: Tu gente, Estudios y trabajo, Dinero, Dónde vives, Compras, Salud, Celular, Trámites y leyes, Tu historia.
- **Pantalla principal aprobada:** 3D arriba, lo que pasa abajo, cinco barras grandes con ícono propio y porcentaje, botones Un mes y Un año, y el círculo chico de Volver al pasado.
- **Estilo adulto y legible**, nunca infantil. Se toman las cualidades de BitLife (claro, rápido, con sonido en cada acción) pero con la profundidad que a BitLife le falta, y sin copiar su aspecto.
- **Arquitectura C:** una base de datos con una página web para llenar contenido sin programar, que genera paquetes descargables. El juego sigue funcionando sin internet (ver `docs/architecture.md`).

## Cómo avanza el tiempo

**Opción C elegida.** Avanzar por semana era lento y confuso. Avanzar por año, como BitLife, pierde profundidad. La mezcla queda así:

- **"Seguir un mes"** es el botón principal. Avanza el mes completo.
- **"Un año"** está al lado, para quien quiere ir rápido. Avanza el año completo.
- **El tiempo no se corta a mitad (pedido de Isaias del 10-12-2026).** Antes, apretar mes paraba a las 2 semanas y apretar año paraba a los 3 meses, en el momento importante: confundía y cansaba. Ahora los momentos que pasan en el período se juntan y, al cerrarlo, salen todos seguidos (3, 4, 5 o 6, como With Life y BitLife), con el momento clave primero, luego lo marcado "importante" (lo que también detiene la Vida ágil) y después por fecha; cada uno dice cuándo pasó. Como mucho se juntan 6: con 6 esperando no llegan más ese período. Solo la muerte del jugador o una cita que él agendó cortan el período antes. **Cómo se ve (P4g-2, aprobado por Isaias el 11-12-2026):** si salen dos o más, primero baja la hoja "Pasó un año · 4 momentos de tu año esperan tu decisión" con cada uno (mes, lugar, cara de quien está y el texto), el clave arriba con su timbre "Clave · va primero", y cuántas cosas decidió tu costumbre; el botón dice "Vivirlos, uno a la vez". Cada momento dice "2 de 4" y, si pasó hace meses, "Pasó en junio · semana 3", con la escena un poco apagada, como un recuerdo. Al terminar, la cartola timbrada "Registrado": lo que decidiste tú (con el mes), lo que ya no corría y lo que hizo tu costumbre; y recién después el capítulo del año.
- **Lo de la rutina que tiene fecha** (prepararse o copiar en la prueba anunciada, la tarea o la entrega de la pega) no puede esperar al cierre, porque la prueba o la tarea llegan antes. Al avanzar por mes o año lo decide la costumbre en su semana, según los rasgos (nunca al azar); quien quiere decidirlo avanza por semana. Lo que el jugador agendó (ir a ver una casa, la entrevista, la hora médica, la cita) no espera: el período termina en la semana de esa cita y la tanda sale ahí, porque lo agendaste tú y tiene su fecha. Si al cierre un momento ya no se puede vivir (perdiste la pega, terminaste con tu pareja, o lo que elegiste en otro momento de la tanda lo cambió), se cae sin pasar nada.
- **Siempre a la vista:** fecha, edad y curso o cargo, para que el jugador nunca se pierda en el tiempo.
- **Con el tiempo parado** el jugador entra a sus módulos y actúa. Su **tiempo libre** del mes es el presupuesto real de esas acciones: si su vida está llena (pega, estudio, casa, hijos chicos), puede hacer menos cosas.

El núcleo sigue avanzando de a una semana por dentro; "Un mes" y "Un año" son varias semanas seguidas (`LifeSession.AdvancePeriod`) y los momentos esperan juntos al final. Las herramientas y pruebas pueden seguir avanzando como antes (`LifeSession.Advance`, que se detiene en el momento).

**Nada se cuenta en días (regla de Isaias del 05-12-2026).** El jugador vive el tiempo en meses y años (y en semanas solo si lo elige en Configuración, más adelante); nunca vive un día suelto. Por eso ninguna pantalla, correo, idea ni mecánica cuenta días: nada de "15 días hábiles", "día 9 de 30", calendarios por día ni horarios diarios. Los plazos legales en días se muestran como el mes en que vencen ("puedes reclamar hasta julio") o como "el plazo es corto". Por dentro el núcleo puede seguir midiendo en semanas.

**Cómo se escribe la fecha (elegido por Isaias el 05-12-2026):** la cabecera dice el mes y la semana, "Marzo · semana 1", y la semana que cierra el mes dice "última semana" (nunca "semana 5"). En los momentos clave, el mes va grande con "semana 1 · 40 años" debajo, y la hora del paquete se muestra como la parte del día ("en la mañana", "a mediodía", "en la tarde", "en la noche"). En Vida ágil la semana podrá ocultarse cuando se programen las formas de jugar.

### Dos formas de vivir: Vida intensa y Vida ágil (acuerdo con Isaias del 05-12-2026)

El jugador elige al crear la vida (paso "¿Cómo la vives?" de la ficha de Nueva vida) y puede cambiarla en Configuración; el cambio rige al cerrar el año.

- **Vida intensa:** semana a semana y mes a mes. Más decisiones, más responsabilidades y más uso de los módulos: el jugador hace casi todo.
- **Vida ágil:** mes a mes y año a año. El simulador decide las cosas chicas **según los rasgos del personaje y lo que el jugador eligió antes**, nunca al azar (ley del proyecto), y el capítulo del año muestra "lo que hiciste por costumbre". Solo lo importante detiene el tiempo y la semana se puede ocultar en la fecha.
- Las dos viven **el mismo mundo con las mismas leyes**: no es un modo fácil. Los "ajustes finos" de Configuración dejan elegir, cosa por cosa, si decide el jugador ("Yo") o la costumbre.
- Los nombres se eligieron para que las dos suenen a vida vivida ("Narrador" se descartó porque suena a no vivirla).
- **Qué te detiene en Vida ágil (Isaias, 10-12-2026):** los días clave, lo que pasa una sola vez en la vida, el error que vuelve, lo que tú pides y las decisiones marcadas `"importante"` en el paquete (casarse, hijos, ofertas de trabajo, juicios, estafas, comprar casa…). La costumbre repite lo que elegiste tú la última vez o, si nunca te pasó, decide según cómo eres.
- **Pantallas (bocetos aprobados el 10-12-2026, https://claude.ai/artifact/UtjdASrzH3ZVcd4Win1u8n):** el capítulo del año trae la hoja "Lo que hiciste por costumbre" (boceto A: cada decisión con la cara de quien estaba, el mes y el timbre "Como la última vez" o "Por cómo eres"); "Lo que pasa" muestra lo último que hizo la costumbre. Botones: Vida intensa "Una semana" y "Un mes"; Vida ágil "Seguir un mes" y "Un año". La forma de vivir **no** se escribe en la tira de la fecha (Isaias no la quiere ahí). Ideas 38 a 45 aprobadas.
- **Lo que se ve de la costumbre fuera del capítulo (ideas 38, 41 y 44):** después de tu año en cifras llega **"Tu año por costumbre"** (de Spotify Wrapped): cuántas cosas decidió la costumbre, con quién (foto carnet y veces), lo que más repetiste y dos cajas que comparan "Como la última vez" con "Por cómo eres". Al avanzar, lo que decidió la costumbre baja en un **solo aviso agrupado** "Tu costumbre" con la cara de cada uno (del resumen programado de iOS); tocarlo abre tu diario. En la ficha de una persona, **la racha de tu costumbre** con ella ("4 veces seguidas", o "3 años seguidos" si cruza años) dice lo que haces siempre con ella y que se rompe cuando decides tú (de Duolingo y Habitica). Todo sale de lo que ya decidió la costumbre: no cambia ninguna regla del mundo.
- **Tú mandas sobre tu costumbre (ideas 39 y 45):** "Tus costumbres" (desde Más y desde la hoja del capítulo) lista cada momento de rutina que decide la costumbre, con la cara de con quién pasa, lo que hace, cuántas veces y la última vez; con **"Decido yo desde ahora"** ese momento deja de decidirlo la costumbre y te detiene (de las instrucciones al asistente de Football Manager). En la ficha de una persona, en Vida ágil, **"Detenerme con…"** le pone una estrella: todo lo que pase con ella te detiene, aunque sea rutina (de pausar en eventos de Football Manager y Cities). Las dos cosas se guardan con la partida.
- **El rasgo que pesó y la costumbre en 3D (ideas 40 y 43):** cuando la costumbre decide por cómo eres, al lado del timbre "Por cómo eres" dice en palabras el rasgo que más empujó hacia esa opción ("te cuesta decir que no", "prefieres tu espacio"; de Crusader Kings). Los rasgos siguen sin número: se descubren por estas frases. Tu año por costumbre agrega "Lo que más pesó". En el capítulo, antes de la hoja, va la foto 3D de lo que más hizo tu costumbre ese año, en su lugar y con quien estaba, con la edad de entonces (del libre albedrío de Los Sims); si no tiene un lugar que se pueda armar, no hay foto.
- **La costumbre que vuelve (idea 42, del "error que vuelve"):** lo que repites con alguien deja una semilla y años después vuelve como momento. Cuenta igual si lo eliges tú o tu costumbre (mismo mundo en las dos formas de vivir). Primeras cuatro, elegidas midiendo 15 vidas en Vida ágil: vas 5 veces cuando tu amigo te invita → te propone un viaje juntos; le dices que no 4 veces → te escribe "ya no te invito porque siempre dices que no" (la cercanía se enfría sin contacto: Roberts y Dunbar, 2011); con tu pareja se quedan 4 veces en la casa → "siento que somos roomies"; de niño dejas 4 pruebas para después → la profe jefe cita a tu apoderado. Las veces y cuánto tardan en volver son **estimaciones**. En 30 vidas vuelven 18 veces (cerca de una cada dos vidas).

### La vida está en los módulos; las decisiones son su consecuencia (ley de Isaias del 11-12-2026)

Lo que hace distinto a este juego de BitLife es que **el jugador no vive solo de responder cuadros de decisión**. El protagonismo lo tiene la vida *entre* los módulos: hablar con tu gente, usar las apps del celular (Mensajito, Flechazo, MiTubo, Mercado, el banco), la casa y la pega. Lo que haces ahí es lo que después genera polémicas y decisiones.

- **Las decisiones son causa o consecuencia.** Un cuadro de decisión nace de algo que el jugador hizo en un módulo (le prestaste plata a alguien, publicaste algo, dejaste la casa sola y te roban) o de algo del mundo (un terremoto, una crisis). Nada de decisiones sueltas sin origen.
- **Pocas y buenas, no una cuota.** Las cifras no se sacan por matemática (3 al mes no significa 36 al año): vale más un año con 10 decisiones importantes que con 20 tediosas. Lo chico lo decide la costumbre según tus rasgos y lo que elegiste antes.
- **Cuántas salen juntas cuando el tiempo se detiene:** avanzando por semana, de 1 a 3; por mes, de 3 a 6; por año, de 10 a 16 importantes. Casi todas las semanas y muchos meses pasan sin detenerse. Es la misma vida en Vida intensa y Vida ágil: cambia cómo llegan, no cuántas cosas importantes te pasan.
- **Importantes, a veces de broma, siempre nuevas.** Puede haber decisiones con humor, pero que importen. Que no se repitan: si el jugador ya vio una, pierde el interés. Cada tanda nueva se mide con el simulador (paradas por año y repeticiones).

### Mensajes con el tiempo

- Con el tiempo parado, los mensajes son en vivo: la persona contesta en ese minuto o te deja en visto.
- Al avanzar, los mensajes quedan en espera y llegan cuando paras, con su fecha real.
- Los que tienen fecha límite (una entrevista, una cita, una deuda) detienen el tiempo.
- **Avanzar no castiga.** La persona solo se enoja si viste el mensaje y no contestaste.

### Volver al pasado

Es un **botón circular chico** al lado de los botones de avanzar, y **solo aparece si el jugador lo compró**. Isaias vio 8 formas de ordenar los tres botones y eligió la 1: el círculo chico de Volver al pasado, "Seguir un mes" ancho y "Un año" al lado (boceto M1Ancho, y S1Filas con las barras). Mientras no exista la tienda, el círculo aparece si quedan cargas y un momento al que volver.

**Cambio del 21-11-2026 (ver `docs/publicacion.md`, decisión 8):** el círculo es un **ícono de reloj de arena** sin texto. Al tocarlo se abre un cuadro "Volver al pasado" con los momentos a los que se puede volver y las cargas que quedan. Es una compra, con una sola prueba gratis en todo el juego (con un anuncio, en la primera muerte), junto con **Segundo aliento**, que te salva de una muerte con secuelas reales.

**Regla del 06-12-2026 (Isaias):** Volver al pasado es para volver a **antes de una decisión ya tomada**. Frente a una decisión pendiente no aparece nunca: ni el botón abajo, ni dentro de "Esto viene de acá" (el recorte solo cuenta de dónde viene). Vive siempre en la pantalla principal y, cuando la vida terminó, como botón para deshacer el final. **Antes de gastar una carga se pregunta:** "¿Vuelves a tus 17 años? Gastas una de tus 3 cargas. Todo lo que viviste después se borra y solo te queda una intuición. Esa etapa de tu vida ya no se podrá volver a vivir." con "Sí, volver" y "Me quedo aquí". Configuración tiene la opción de no preguntar (pestaña Tu vida, encendida por defecto; diseño aprobado el 06-12-2026, ver `docs/publicacion.md` sección 5).

## Pantalla principal, barras, íconos y letras

### Pantalla principal (rediseño aprobado por Isaias el 26-12-2026, después de jugar el APK)

Bocetos: https://claude.ai/artifact/HP6ddzeEhZPbe4bQpfMHav. Lo que pidió: que no se junte todo con el mismo tamaño y que quede solo lo esencial. De arriba hacia abajo:

1. **La escena 3D, más de la mitad de la pantalla.** Encima flotan pocas pastillas: **tú** (cara, nombre, edad y mes; se toca y abre Tu historia), **tu plata** (se toca y abre Tu dinero), **tu tiempo libre** en rosa y **el lugar** (se toca, o se pasa el dedo rápido de lado, para ir de tu casa a tu barrio o a tu pega; arrastrar con calma gira la maqueta). Abajo a la derecha, cerca del pulgar, está **tu celular** (27-12-2026): ya no es un botón de la barra, muestra la cara de quien te escribió y cuántas cosas te esperan, y no aparece hasta que tienes uno (con correo y sin celular aparece el computador de la casa). La tira de papel con la fecha y el año del mundo ya no va.
2. **Una sola noticia:** la que más pesa, con su cara o dibujo y un botón ("Leer", "Ver"). Lo demás está en el diario. La hoja del mes ya no baja sola: se abre desde la noticia; en enero sí sale tu año en cifras.
3. **Cinco estadísticas en una línea:** dibujo, número, barra fina y nombre. Bajo 35 va en rojo y con ▼. Al tocar una se abre una **ventanita** encima con lo que la mueve, sin cambiar de pantalla.
4. **Dos botones:** "Vivir un mes" grande y amarillo, y al lado "Una semana" (Vida intensa) o "Un año" (Vida ágil).
5. **Barra de grupos** abajo, del mismo color de la hoja, con punto rojo si hay algo nuevo.

**Volver al pasado** está en Tu historia (tocando tu foto), y ahí mismo una **tuerca** abre los ajustes de esta vida (sonido, guardar y salir, más ajustes, terminar esta vida): ya no hay Pausa, porque el tiempo no avanza hasta que tocas "Vivir". **Los números cuentan qué pasó:** bajo cada estadística y bajo tu plata va cuánto cambió desde que avanzaste ("▼ 6"), y al tocarlos se abre la ventanita con el porqué y con lo que puedes hacer. **Tu gente te muestra el camino:** la primera vez, a los 14, una amistad te invita y se destaca Tiempo libre; a los 18, tu mamá o tu papá te manda al banco y se destaca Ciudad. Es un globo con su cara que se puede cerrar, sale una vez por teléfono y nunca tapa una decisión. **Tu cara reacciona:** la foto se ve cansada con poca energía o salud, con pena con la felicidad baja y sonriendo si andas bien. **Los cambios saltan:** cuando un número cambia, el cambio aparece y cae en su barra o en tu plata, una sola vez y se apaga con "Menos movimiento".

Al entrar al colegio, la universidad o el trabajo, la escena muestra el lugar con su gente.

### La escena sigue lo que te pasa (regla de Isaias, 22-11-2026)

La escena 3D **sigue el momento, la decisión o lo que le está pasando al jugador**: una cita, algo en la pega, un tema en la casa. No sigue el calendario. "Eso es el realismo que buscamos: que el usuario vea y sienta lo que pasa y decide." Como se juega por mes o por año, si la escena solo cambiara con la etapa no se sentiría el cambio. Por eso:

1. **Cuando un momento detiene el tiempo,** la escena va al lugar donde ocurre, con esa persona destacada. La tarea del IVA con tu jefa muestra la oficina; la prueba, el aula con tu profe; la once con tu mamá, la casa.
2. **Al terminar un mes o un año,** la escena queda en el lugar de lo más importante que pasó, junto al resumen: la oficina nueva si te ascendieron, la ceremonia si te titulaste.
3. **Sin nada especial,** se ve el lugar principal de tu etapa (la sala, el aula, la pega). Con un botón chico vuelves a la casa.
4. **Los lugares cambian con tu vida** aunque no los mires seguido: los compañeros nuevos de cada año, el colega que renunció ya no está, el que entró aparece, tu escritorio mejora al ascender.

Todo momento nuevo dice dónde pasa y con quién, para que la escena lo pueda mostrar. Es la forma de la regla de siempre: toda decisión que se pueda ver, se ve en 3D.

### Todo el 3D se hace con Blender (regla de Isaias, 22-11-2026)

Isaias aprobó la prueba de la mesa y el cuaderno hechos con Blender ("es para donde apuntamos: busco ese realismo, esa figura familiar"). Desde ahora **todo lo 3D nuevo se hace con Blender**, por scripts de Python en `tools/blender/` (sin abrir Blender a mano; ver `tools/blender/README.md`). Las formas simples hechas con cajas en código quedan solo como reserva mientras un objeto no tenga su modelo.

1. **Estilo: realismo suave.** Objetos reales y reconocibles (madera con veta, papel con cuadro, un cuaderno universitario de espiral), con medidas reales, sin llegar a fotorrealismo: tiene que ser posible hacer cientos de objetos y correr bien en un celular.
2. **La gente con forma de persona**, no figuras de madera. El jugador elige la cara de su personaje (piel, peinado y color de pelo, cejas, barba, lentes; después forma de cara, ojos y nariz). No tan real que sea imposible de hacer. Isaias eligió el 22-11-2026 la **opción B: proporción real con la cabeza un poco más grande**, para que la cara se distinga en la pantalla del celular sin verse de muñeco.
3. **Orden:** primero los objetos (los muebles y cosas de la casa, empezando por lo que más se ve), después los lugares (sala, aula, oficina) y después la ciudad. Las ciudades serán de distintos países y con barrios de clase alta, media y baja: todo con Blender.
4. **Un modelo por id.** Cada modelo es `tools/blender/modelos/<id>.py` y se exporta a `unity/Assets/MistakesLife/Resources/Modelos/<id>.fbx`; el juego lo usa en vez de la forma simple (`Models.cs`). Las texturas van aparte en `Modelos/Texturas/`.

### La gente y su cara (acuerdo con Isaias, 28-11-2026)

Bocetos: https://claude.ai/artifact/PuJhYhmY4D8ZYbTmacKJfi. Isaias decidió:

1. **Rasgos marcados** (estilo A de los bocetos): nariz, pómulos y mandíbula con relieve, "siempre y cuando sea bueno y no ocupe mucho espacio". Todas las personas comparten una cabeza base; cada cara es una lista de números (ancho, mentón, nariz, labios, pómulos) más colores. Desde el 27-12-2026 las formas salen de un cuerpo humano base de uso libre, con la cabeza un 13 % más grande que la real (opción B que eligió Isaias) y piel, manos y pelo más reales; cada persona usa los mismos triángulos que antes (cerca de 25 mil).
2. **Tres formas de empezar una vida:** una vida al azar que trae a la persona ya armada y se juega altiro (como en BitLife), armar la cara pieza por pieza (piel, pelo, ojos, nariz, boca, barba, lentes), o un botón "Al azar" dentro del editor para armar una cara y después cambiar lo que se quiera.
3. **La cara se hereda** ("realismo puro, me encanta"): tu cara sale de la de tus padres, y tus hijos sacan rasgos de ti y de tu pareja (piel, ojos, pelo, forma de la nariz y de la cara). Cuando juegas con un hijo su cara ya viene armada; solo cambias peinado, barba y lentes.
4. **Las piezas** viven en `tools/blender/gente.py` (ids `gente.*`): cabeza con llaves de forma, ojos, cejas, lentes, cinco peinados, tres barbas y cuerpos de hombre, mujer y niño. Los colores los pone Unity (materiales piel, pelo, iris, polera, pantalon y zapatos).
5. **Cómo se hereda (en el núcleo, `Life/FaceRules.cs`):** de los ojos y del color de pelo cada persona trae un color de su mamá y otro de su papá, y se ve el más oscuro. Así dos papás de ojos café pueden tener un hijo de ojos azules si los dos lo traen escondido, uno de cada cuatro, como en la vida real. La piel, la forma de la cara y la edad de las canas quedan cerca del promedio de los dos papás. Las cejas gruesas vienen de uno de ellos, y la miopía es más común con papás miopes. Quien no tiene papás en el juego saca su cara de cómo es la gente de su país (campo `rostros` de `country.json`). Si el jugador arma su cara pieza por pieza al empezar la primera vida, sus papás y hermanos se arman "al revés", para que esa cara pueda haber salido de ellos.

### Barras de la vida

| Barra | Ícono propio | Nota |
|---|---|---|
| Felicidad | carita | |
| Salud | corazón con pulso | |
| Inteligencia | ampolleta | |
| Apariencia | estrella | Se hereda de la mamá y el papá (más el azar de la partida). Cambia con deporte, sueño, carrete y salud; sube en la juventud y baja desde los 45. Pesa al buscar pega |
| Energía | rayo | Baja con la pega, el estudio, un horario lleno, los hijos chicos y la enfermedad; sube con tiempo libre, dormir temprano y vacaciones. Con los años cuesta más recuperarla. Bajo 30 rindes menos. La batería del celular la refleja |

Colores según el nivel (ver "Identidad visual": verde desde 60, tinta clara entre 35 y 59, rojo bajo 35). **Reputación** existe como barra aparte. **Fama** queda preparada pero apagada hasta que lleguen MiTubo y Mercado. Los **talentos heredables** quedan para más adelante.

### Íconos de los grupos

- Estilo **A, línea fina**, por defecto.
- En Configuración, "Estilo de íconos" permite cambiar a C (objetos de la vida) o B (color). Cada ícono nuevo se dibuja en los tres estilos.
- Idea abierta: estilos extra como compra cosmética, a decidir cuando se vea la monetización.

### Identidad visual (aprobada por Isaias el 29-11-2026)

La identidad del juego es **un diario y un expediente de tu vida**: titulares de diario para lo que pasa, fichas de expediente (hora, lugar, con quién, timbre) para lo grave. La maqueta 3D es la que le da vida y color al juego; la interfaz es la base sobria que la acompaña. Bocetos elegidos: https://claude.ai/artifact/9QCZYL7P8XvFQuYzPF51No (ronda 6; las anteriores en `/mnt/project-files/identidad/`).

**El color de marca: Pacífico** (`#0F4C5C`, elegido por Isaias el 29-11-2026 en la ronda 8: https://claude.ai/artifact/454crPcKng196fqXpQADq1). El azul verdoso del mar de invierno: calma, profundidad, la vida es larga y tiene mareas. Es lo que hace reconocible al juego, como el verde de BitLife, y está en los dos modos. **Desde el 26-12-2026 el juego va en día claro y el modo oscuro es el mismo Pacífico, nunca negro** (Isaias: el fondo negro "hace sentir muerta la app"):

- **Día claro** (como viene): fondo `#EAF1F2`, tarjetas blancas, tinta azul noche `#0B2E38`; el Pacífico queda en los dibujos, las barras y los botones chicos.
- **Pacífico** (modo oscuro, en Configuración): fondo `#0F4C5C`, tarjetas `#16586A`, tinta crema `#F6F2E8`.
- **Las franjas** de arriba y abajo son del color del fondo de la pantalla: ya no hay una banda azul que ocupe espacio.
- Es también el color del ícono y de la portada del juego.

**Reglas de forma** (después de las capturas de Dónde vives, 29-11-2026, que se vieron "puro texto, confuso, sin vida"):

1. **Una pantalla, una idea.** Si hay dos, son dos pantallas.
2. **Primero una imagen o un número grande:** la foto del lugar, la cara de la persona, la escena 3D o el monto principal. Nunca una pantalla que empieza con texto.
3. **Una tarjeta, máximo dos líneas** (qué es y cuánto cuesta o cómo va). El resto aparece al tocarla.
4. **Listas cortas:** máximo 4 o 5 cosas a la vista; más que eso se agrupa o se filtra.
5. **Usar las piezas comunes** (cabecera, foto, fila con monto, ficha, botón recto): ninguna pantalla inventa su propia forma.
6. **Los montos nunca se cortan** en dos líneas, y el rojo y el verde solo se usan para lo malo y lo bueno, nunca como adorno.

**Cuatro colores, cada uno con un trabajo** dentro de la pantalla. Ningún otro color se usa en la interfaz, aparte del Pacífico. **Los valores de hoy, de día y de noche, están en `Theme.cs`**; la tabla dice el trabajo de cada uno. Sobre fondo claro, el texto de "lo tuyo" va en mostaza oscura (`Theme.YoursInk`), porque el amarillo no se lee:

| Color | Valor (modo negro) | Trabajo |
|---|---|---|
| Amarillo destacador | `#F2DC3A` | Lo tuyo: tu botón principal, lo que eliges, lo que debes leer (como pasar un destacador) |
| Verde billete | `#4CC38A` (sobre papel `#1E8A55`) | Lo que ganas: plata que entra, barras sanas, un ascenso, una buena noticia |
| Rojo de imprenta | `#E5484D` (sobre papel `#C8211F`) | Lo que sale mal: momentos graves, el timbre de lo que queda registrado, el número del capítulo, barras en peligro, notas rojas |
| Tinta y papel | Día: fondo `#EAF1F2`, tinta `#0B2E38`. Noche: fondo `#0F4C5C`, tinta `#F6F2E8` | Todo lo demás |

**Tres letras, cada una con su uso:**

- **Archivo Black** para titulares: nombres de pantallas, momentos, capítulos y nombres de personas.
- **Source Serif 4** para todo lo que se lee: texto, botones y opciones, como papel impreso.
- **IBM Plex Mono** para fechas, horas, montos, UF y fichas de expediente.
- Gochi Hand sigue solo para lo que el personaje escribe a mano, con moderación.

**Dos voces.** La rutina habla tranquila (pantalla principal, listas, botones). Los momentos graves, los capítulos y las cosas malas hablan como expediente: la hora grande sobre la escena, una ficha con lugar y persona, el titular en rojo, la franja "Última hora" y el timbre "Registrado". Las buenas noticias llevan su franja verde.

**Cada sección es una página del diario.** Al nacer sales en portada; Tu gente es la página de fotos; buscar pega son los clasificados; comprar casa son los avisos de propiedades; las noticias son la portada del diario de tu mundo; al morir sale tu obituario; tu historia es el archivo de portadas. La licencia médica y los juicios son expedientes con timbre.

**El presente a color, el pasado en blanco y negro.** La gente, los lugares y la escena 3D de hoy van a color. Lo que ya pasó (archivo de portadas, obituario, recuerdos) se ve en blanco y negro con trama de imprenta.

**Una sola forma de botón:** recto (esquina mínima), de 46 de alto como mínimo. Amarillo para la acción principal, con borde de tinta para las demás, con borde rojo solo para la opción urgente de un momento grave.

**Barras:** verde desde 60, tinta clara entre 35 y 59, roja bajo 35.

**Modo claro y modo oscuro.** Claro por defecto; en Configuración se cambia a oscuro (Pacífico). Mismas letras, botones y sonidos.

**Las apps del celular no siguen esta identidad.** Cada app que se instala en el juego tiene su propio diseño, como las de verdad.

**Pero toda app respeta el modo del jugador** (Isaias, 30-11-2026): si eligió modo oscuro o claro para cuidar su vista, las apps del celular también cambian. Por eso cada app se diseña con sus dos juegos de colores, el oscuro y el claro, con la misma identidad. El oscuro nunca es negro: es un color oscuro con tono (como el café tinta de Instante). Instante: en modo oscuro "Revelado" (café tinta #17130F, papel #241E19, rojo tomate #FF7A4D); en modo claro "Postal" (fondo #EEF1F8, tarjetas blancas, azul cobalto #2747D9 y amarillo #FFD23F). Bocetos: https://claude.ai/artifact/3acDLxDweakhATfs3X7rXE

Flechazo, la app de citas (Isaias eligió la identidad A "Vino" el 01-12-2026): en modo oscuro granate profundo #1A1014, tarjetas #2A1A21 y rosado #E0577E; en modo claro fondo #FBF3F5, tarjetas blancas y vino #A8264F. Titulares en Fraunces (Google Fonts, OFL), el resto en la letra del juego. Bocetos: https://claude.ai/artifact/3nXwTSPSLgocs3U3j4m5xW

**Sonidos del sistema** (objetos reales del mundo del diario, siempre el mismo para la misma acción): botón amarillo = pasada de destacador; seguir un mes = hojas de diario que pasan; un año = fajo de diarios que cae; momento de rutina = papel que se desliza; momento grave = golpe grave y teletipo; algo queda registrado = timbre de goma; capítulo = rotativa de imprenta; mensaje o correo = vibración corta; dinero = clic de cajero, más grave si sale; no se puede = golpe seco. Todo botón que no tiene su propio sonido hace un toque suave.

**Música y sonido del lugar** (idea 4, aprobada por Isaias el 26-12-2026: "Tu casa suena"). El menú tiene su tema. Mientras vives, la música es suave, termina y deja un silencio largo antes de la siguiente, para no cansar; cuando llega algo grave se apaga sola. Lo que se ve en el 3D se oye: la casa (tele en la otra pieza, loza, la calle; más callada si vives solo), el barrio, la plaza, la sala, la oficina, el café y los lugares con mucha gente. Efectos, música y sonido del lugar se apagan por separado en Configuración. Solo música propia o con licencia que permita vender el juego (`tools/sonido/README.md`). Todo lugar nuevo del 3D dice cómo suena en `SoundScape.cs`.

**Dos reglas para cuidarla:**

1. **El color nunca va solo.** Cerca de 1 de cada 12 hombres no distingue bien el rojo del verde. Todo lo rojo o verde va también con una palabra, un signo (+ / −) o un número.
2. **Toda pantalla nueva se revisa contra esta hoja.** Si necesita un color fuera de los cuatro, o una forma de botón distinta, se conversa con Isaias antes de programarla.

Los valores viven en `unity/.../Scripts/Theme.cs` (colores), `Fonts.cs` (letras) y `TextSize.cs` (tamaños).

**Las piezas comunes** (`unity/.../Scripts/Pieces.cs`): toda pantalla se arma con ellas, así todas se ven iguales y un rediseño cambia un solo archivo. Son las franjas Pacífico de arriba (`Pieces.TopBar`, con el título y el botón Volver) y de abajo (`Pieces.BottomBar`, los grupos), el número grande (`Pieces.BigNumber`), el botón (`Pieces.Button`, con `ButtonKind.Primary`, `Secondary` o `Urgent`), la cabecera de una sección (`Pieces.Header`) y la portada (`Pieces.Masthead`) con una línea fina abajo, el recorte de diario en papel (`Pieces.Clipping`), la fila de lista (`Pieces.Row`, con el valor en verde o rojo según `RowTone`), la ficha de expediente (`Pieces.CaseFile`), el timbre (`Pieces.Stamp`), la franja "Última hora" o de buena noticia (`Pieces.Band`) la foto (`Pieces.Photo`, a color o del pasado), el clasificado con foto y dos líneas (`Pieces.PhotoCard`) y las pestañas para filtrar una lista (`Pieces.Tabs`). Si una pantalla necesita una pieza que no está, se agrega ahí.

**Papel beige oscuro** (Isaias, 29-11-2026): sobre el fondo oscuro ningún bloque va en un color casi blanco, porque molesta a los ojos. Los recortes, recuerdos y hojas usan un papel de diario viejo (`Theme.Paper` y su familia). El modo blanco tendrá su propio papel. **En un capítulo y en un momento clave** se esconde la franja de las secciones y no se ofrece el botón Volver al pasado.

**Sin doble línea** (Isaias, 29-11-2026): las dos líneas blancas juntas de los bocetos no se usan en ninguna pantalla. Las cabeceras llevan una sola línea fina.

**Accesible para todos** (regla de Isaias del 29-11-2026: "el juego tiene que tener accesibilidad para todos los usuarios, sin importar enfermedades"). Vale para toda pantalla, momento, minijuego y sonido, nuevo o viejo:
- **Leer:** todo texto tiene buen contraste con su fondo (al menos 4.5 a 1; 3 a 1 solo en letra muy grande). La letra a mano (Gochi Hand) va solo en frases cortas que se anotan encima; lo que hay que leer para decidir (preguntas, alternativas, montos, reglas) va en letra impresa. Ningún texto bajo `TextSize.Note`.
- **Ver:** el color nunca va solo (siempre una palabra, un ícono, un tachado o una raya), para quien no distingue colores. Nada parpadea más de 3 veces por segundo (epilepsia fotosensible).
- **Oír:** ningún aviso depende solo del sonido: todo lo que suena también se ve o se lee.
- **Tocar:** todo lo que se toca mide al menos lo de un botón (46 de alto) y nada exige rapidez, precisión fina ni mantener apretado sin otra forma de hacerlo; los minijuegos con tiempo tienen una opción sin apuro.
- **Pensar:** una idea por pantalla, palabras simples y el detalle al tocar; nada se pierde por no leer a tiempo.
- **Configuración** (cuando se haga, D14b/D15-4) trae: tamaño de letra más grande, letra sin la mano (todo impreso, ayuda con la dislexia), menos movimiento, sin vibración, sonidos y música por separado, y alto contraste además del modo blanco. Las pantallas toman los tamaños de `TextSize` y los colores de `Theme`, así esas opciones cambian todo el juego de una vez.

**Pantalla principal y momentos (D15-2, elegidos por Isaias el 29-11-2026;** bocetos en `/mnt/project-files/mistakeslife/d15/`):

- **Pantalla principal A, "escena y lista"** (reemplazada el 26-12-2026, ver "Pantalla principal")**:** franja Pacífico arriba con tu cara, nombre, edad y plata; la fecha en letra de máquina; la escena 3D; "Lo que pasa" en recortes de diario de papel beige (tres como máximo); las barras como barras (no como números); el círculo de Volver al pasado, "Seguir un mes" amarillo y "Un año" con borde; franja Pacífico abajo con los grupos.
- **Lo que pasa se toca:** al tocar un recorte se abre el diario de lo que pasa, con las noticias del país y todo lo de tu diario, cada cosa como recorte.
- **Momentos de rutina:** la escena con dónde y con quién, la fecha y la hora en letra de máquina, el titular tranquilo, una línea de contexto y las opciones como botones rectos con lo que cuestan a la derecha.
- **Momentos graves:** la escena ocupa toda la parte de arriba y se esconde la franja con tu nombre y tu plata, para que pese: la hora grande sobre la escena, la franja roja "Última hora", el titular rojo, la ficha de expediente y la opción urgente con borde rojo. Al elegir cae el timbre "Registrado" y lo que te toca aparece en filas.
- **El error (o el acierto) que vuelve:** lo de hace años aparece como recorte en blanco y negro con trama, con la fecha y lo que elegiste ese día.
- **El capítulo del año:** a pantalla completa, como un cambio de página, y **siempre con una imagen** (la escena o la foto de lo que más marcó ese año): quien avanza año a año también tiene que ver episodios, no solo un número y un título. El número va en tinta, no en rojo. La imagen es la escena 3D del lugar donde pasó el momento que le dio el título, con esa persona; si ese momento no tenía lugar, la del momento más importante del año; si no hubo ninguno, tu casa. Debajo van el título, la ficha de ese día (cuándo, lugar, con), los últimos tres meses en que pasó algo como recortes y el botón "Pasar la página". El año completo queda en el diario.

## Los 9 grupos y actuar con el tiempo parado

| Grupo | Qué tiene |
|---|---|
| Tu gente | Familia, amistades, pareja, conocidos, gente interesante |
| Estudios y trabajo | Colegio, universidad, talleres, la pega, minijuegos |
| Dinero | Banco, presupuesto, tarjetas, deudas, ahorro |
| Dónde vives | Arriendo, compra de casa, roomies, mapa de comunas |
| Compras | Tiendas, auto, lujo, lo que tienes |
| Salud | Plan de salud, ficha médica, médicos, salud mental |
| Celular | Correo, Mensajito, Instante, citas, apps |
| Trámites y leyes | Juzgado, Registro Civil, papeles, delitos, cárcel |
| Tu historia | Capítulos del año, diario de decisiones, el error que vuelve |

### Cómo se ve cada grupo

Dos niveles:

1. **Sección compacta**, al estilo BitLife: cara o ícono, nombre y una palabra o barra. Se entiende de un vistazo y la letra es grande.
2. **Ficha profunda** al tocar: lo vivido, lo que puedes hacer, lo que viene. Ahí está la profundidad que a BitLife le falta.

### Acciones inmediatas

Con el tiempo parado, cada grupo ofrece acciones que **dan resultado al tiro** (la barra sube o baja en verde o rojo, con sonido) y **gastan tardes libres** del mes. Ejemplos: estudiar un ramo, hablarle a alguien, pedir un aumento, ir al médico, abrir una cuenta. Las acciones no son cuestionarios para avanzar: son decisiones con consecuencia.

Isaias eligió (17-11-2026) **el contador del mes**: "Te quedan 5 tardes libres", y cada acción gasta una. El número sale del horario real: los bloques vacíos o con tiempo muerto (tele, celular). También eligió que las acciones vivan **dentro de cada grupo** (boceto D3Grupo), con una franja del contador en la pantalla principal (boceto D3Contador) y el resultado al tiro (boceto D3Resultado). Las primeras acciones son estudiar para la prueba, repasar, estudiar con un compañero, juntarte con un amigo, salir con tu pareja, pasar la tarde con tu hijo, hacer deporte y descansar. Pedir un aumento ya está en la pega. Ir al médico llega con Salud (D8), porque necesita la previsión y las listas de espera reales.

### Tiempo libre (acordado con Isaias el 12-12-2026)

Reemplaza a las "tardes libres" (las fichas se entendían como tardes o noches y confundían). Un solo nombre en todo el juego: **tiempo libre**, contado como "3 tiempos libres". **El tiempo dice cuántas cosas haces; la energía, qué tan bien te salen.**

- **De dónde sale:** de tu vida, no de un horario. Cada país dice cuántos tiene un mes sin nada encima (`tiempo_libre.base`, hoy 16) y lo que se lleva cada cosa: el colegio, los estudios, la pega (la jornada del país), el viaje desde tu comuna, los hijos chicos y en el colegio, la casa si vives por tu cuenta (menos en pareja) y la salud baja. Queda entre el mínimo (1: siempre algo para ti) y el tope (12). Medido en 60 vidas: con pega y casa propia, 4 al mes (2 a 6); con pega viviendo con tu familia, 7; con un hijo chico, 2; en el colegio, 10; jubilado, 9.
- **Ganar tiempo pagando:** los servicios del presupuesto con `"aporta": {"tiempo_libre": n}` devuelven tiempo cada mes y se cobran todos los meses: súper a domicilio (+1), ayuda en la casa un día (+2) o media jornada (+3), jardín para los hijos chicos (+2). Todo con su costo y algo malo; el precio sale del sueldo mínimo y las cotizaciones reales (ver SOURCES.md de cada país).
- **La energía:** si estás bajo 30, lo bueno de lo que haces rinde la mitad, y el resultado lo dice ("Estabas sin energía: lo bueno te rindió la mitad").
- **Cómo se ve:** el **reloj de la tarde** (ícono B) en **rosa de la tarde** (color 3: #F4A3A8 en oscuro, #A8434B en claro), siempre con su número (el color nunca solo). Va en la cabecera debajo de tu plata, en la franja de la pantalla principal, en el costo de cada acción, en pedir hora, ir a ver una casa y en las respuestas de las cartas. Piezas: `Pieces.FreeTimeChip`, `FreeTimeClocks`, `FreeTimeMonthBar`, `FreeTimeCause`, `WithFreeTime` (`Pieces.FreeTime.cs`).
- **Tu tiempo libre** (se abre tocando el reloj rosa): tres pestañas. *Este mes*: los relojes que quedan en grande, la boleta del mes con cada causa y su signo (timbrada con el mes) y en qué lo usaste. *A qué se va*: tu mes repartido en una barra (cada cosa su tramo, lo tuyo en rosa) y cada causa con su frase. *Ganar tiempo*: lo que puedes pagar cada mes; cada opción abre una carta al centro con el fondo bloqueado, y al activarla se timbra el comprobante. Rige el mes que viene, como todo el presupuesto.

### La barra de abajo: adónde ir para cada cosa (aprobada por Isaias el 27-12-2026)

"Tu vida" y "Más" desaparecen. **La barra crece con la edad y nunca tiene un botón apagado:** de guagua solo Tu gente; en el colegio, Tu gente, Tiempo libre y Colegio; desde los 18 se suman Dinero y Ciudad, con Tiempo libre siempre al centro (el reloj con su número). Al jubilar, Salud toma el lugar de la pega. El celular va sobre la escena.

- **Ciudad resuelve, Tiempo libre es para pasarlo bien.** Ciudad pregunta "¿Qué necesitas?" y cada cuadro dice lo que haces ("Ver a un médico"), no el nombre de un lugar. Lo que no te toca no sale: sin causas no hay juzgado.
- **Para elegir, un ícono; para vivirlo, el 3D.** Tiempo libre muestra dos planes con alguien y su motivo real, y lo demás en íconos por grupo. El lugar en 3D sale al decidir con quién vas.
- **Las estadísticas son puertas:** la ventanita de cada una dice qué la mueve y hasta tres cosas que puedes hacer, con el nombre del lugar al que llevan.
- **Dónde va un módulo nuevo:** donde te atienden, Ciudad; pasarlo bien, Tiempo libre; una app, el celular; algo tuyo que se ve, la escena; ganarse la vida, Trabajo; plata, Dinero; tu pasado, Tu historia (tu foto).
- **Cuidarte es decisión tuya (salud, B3):** en Salud, "Cuidarte" tiene el chequeo del año y dejar de fumar. El chequeo no evita enfermarse, pero encuentra a tiempo lo grave. El cáncer depende de la edad, de si fumas, de tu familia y de tus exámenes, con las cifras oficiales de cada país; a gente sana también le da. Fumar cuesta plata cada mes y tu mamá lo nota. Dejarlo se decide cuando vuelven las ganas, no con un dado.
- **Lo que dejas pasar no se olvida (salud, B3, aprobado el 27-12-2026):** si aguantas una enfermedad en vez de ir al médico, casi siempre se pasa sola; si no, queda puesto el aviso «Ir al médico», tu cara se ve cansada, la casa se apaga, estás en cama si es de las que botan y tu mamá o tu pareja te escriben. Si empeora, terminas en urgencia. Nunca tranca el juego y nunca dice el nombre de lo que tienes: eso lo dice un médico.

## Tu gente y la pareja

**Una pantalla que resume todo (D16c, regla de Isaias del 27-12-2026, vale para todo rediseño):** cada módulo abre en **una sola pantalla** que lo resume, con lo que puedes hacer a la vista; al tocar una persona, un lugar o una empresa sale una **ventanita** con más interacciones, no otra lista. En Tu gente: las caras arriba como estados (el anillo avisa y la palabra lo dice), una persona que te necesita con dos cosas que alcanzas a hacer ahora, salir con alguien con la foto 3D del lugar, y tu familia. Bocetos: https://claude.ai/artifact/EVqYgxVEEfeN5Q1yr4Eqb1. Reemplaza a la lista de D15-3 y al mapa como entrada: el mapa del barrio queda en "Ver el barrio".

**Estudios y Trabajo con esa regla (D16c, partes 2 y 3, bocetos aprobados el 27-12-2026; reemplazan a las entradas de D15-3b y D15-3c):**

- **Estudios:** tu sala en 3D arriba; abajo, qué conviene estudiar este mes, con quién (se elige la cara) y tus notas. Tocar una nota trae ese ramo a la tarjeta. "Ver todo" abre la libreta de papel, con el timbre "En riesgo", la asistencia con la raya del mínimo y dos botones para repasar el ramo rojo.
- **Tocar a alguien de tu sala o de tu pega** abre su ventanita, la misma de Tu gente, sin carteles con nombres encima de la escena. Si puede estudiar contigo, "Estudiar" va primero. Es un solo gesto para la gente en todo el juego.
- **Trabajo:** tu empresa se toca y abre todo lo que puedes hacer ahí (tiempo libre, lo que puedes pedir y lo que todavía no, con su motivo, tu sueldo, la bolsa y otras pegas). La tarea del mes va en un papelito y se puede hacer sin esperar el plazo. Un medidor dice cómo te ve tu jefa. "Ver el mapa" muestra el equipo por jerarquía.
- La barra de abajo se queda a la vista en las dos.

**El botón de la barra se llama como tu vida:** Colegio, La U (La facu en Argentina) o Trabajo. Si haces las dos cosas, pregunta a cuál entras.

**Cómo se ve (D15-3, aprobado por Isaias el 29-11-2026):** cada persona tiene su **foto carnet**: su busto en 3D, con su misma cara y ropa, sobre un fondo liso y chica. Sirve igual para tu mamá que para alguien que viste una vez, y quien murió sale en blanco y negro. La lista parte con cuántos cercanos tienes, en número grande, y cuatro filas; el resto, los conocidos y la gente que podrías conocer van detrás de un toque. La ficha de una persona va toda en una página: foto carnet, la barra de lo unidos que son, su ficha de expediente (lo que no sabes de ella dice "todavía no lo sabes"), lo que pueden hacer en filas y lo vivido en recortes. Las acciones de todos los grupos van en filas: a la derecha lo que cuestan y abajo lo que traen, verde lo bueno y rojo lo malo.

**Estudios, cómo se ve (D15-3b, aprobado por Isaias el 29-11-2026):** al entrar se ve tu sala en 3D arriba y, abajo, lo que viene: la próxima prueba en un recorte y tus dos ramos más urgentes (primero el de la prueba, después los que menos dominas), cada uno con su promedio, lo que pasan ahora y la barra de cuánto lo dominas. La libreta, el curso y la malla son páginas propias: la libreta empieza con el promedio en grande y, cuando son notas finales, el **timbre** de cómo cerró el año ("Aprobado" o "Repitió", tal como quedó anotado ese día); el curso usa la misma fila con foto carnet de Tu gente; la malla dice en qué semestre vas en grande y marca el que cursas con una raya amarilla. **Estudiar un ramo** es escribir en tu cuaderno (opción B, elegida por Isaias el 29-11-2026): arriba quien estudia contigo con su foto carnet; la pregunta y las alternativas van **impresas** (Source Serif) en una hoja beige con líneas, como una guía del colegio, para que se lean fácil en cualquier celular; **a mano (Gochi Hand) va solo lo que se anota encima** (decisión de Isaias del 29-11-2026, "mezcla: impresa y a mano"): al responder se corrige como un cuaderno (lo malo tachado en rojo, lo bueno en verde, "era esta" al lado, la explicación y lo que dice quien te ayuda en tintas más oscuras para leerse cómodo) y al final se ve la hoja con lo que anotaste.

**Trabajo, cómo se ve (D15-3c, aprobado por Isaias el 29-11-2026):** al entrar se ve tu pega en 3D arriba y, abajo, cómo te ve tu jefa en grande con su frase y su barra, la tarea que viene en un recorte (al tocarlo se abre la agenda) y tres puertas: **tu equipo** (cuántos son en grande, tu jefa con la barra de cómo te ve y cada colega con su foto carnet, como el curso), **la agenda del mes** ("2 de 4" hechas en grande y cada tarea en una fila con su plazo y cómo va: lo hecho apagado, lo atrasado en rojo y con la palabra, la que viene con la raya amarilla) y **lo que decides** (pedir aumento, vacaciones, ascenso o renunciar, cada uno con una línea de lo que significa, escrita en el paquete como clave del botón + ".nota"). **Buscar pega** será una app del celular, "Vacante" en Chile y "Laburo" en Argentina (D15-3d): avisos reales con requisitos, postular, respuestas al minuto o en días, mini entrevista por llamada o en persona y la oferta.

### Quién aparece

- **Cercanos arriba** y una sección **"Conocidos" cerrada** debajo.
- **Cada persona tiene vida real:** oficio o profesión, cargo, empresa, lo que le pasa.
- **La relación se ve con barra, cara y palabra.** Con un desconocido la barra está gris y casi vacía. Nada de números.
- **Boceto elegido (18-11-2026): A.** Los cercanos van en tarjetas de papel con su vida en una línea, la barra y la palabra; la familia primero, después amistades, rivales y ex; quien murió al final, sin barra. "Conocidos · N" va plegado abajo. Al tocar a alguien se abre su ficha: su vida, lo que han vivido juntos y lo que pueden hacer.
- **Las pegas de la gente son reales (regla de Isaias, 18-11-2026).** La gente solo trabaja en los trabajos que existen enteros en el juego (hoy software, contabilidad, psicología, vendedor, garzón y maestro); no hay listas de pegas con solo el nombre. Y solo la parte real según el INE tiene una de esas pegas; el resto muestra lo que es real (estudia, jubilado, busca pega). Cuando se agrega una carrera u oficio, aparece gente trabajando en ella.

### Cómo nacen las amistades

- **No se forman solas.** Solo una amistad de la infancia llega automática.
- Las demás nacen de decisiones del jugador en momentos (por ejemplo, aceptar estudiar con Tomás) o de buscarlas.
- El juego empuja mostrando **gente interesante o influyente** donde de verdad estaría según tu horario: en tu trabajo, tu empresa, tu club.
- **Lo que una persona te puede aportar** se descubre después de la primera conversación.
- **Cómo se hizo la gente interesante (D4b2, Isaias eligió el 20-11-2026 una sección propia arriba y el boceto A, tarjetas que se deslizan):** "Gente que podrías conocer" muestra hasta 3 personas reales de tu horario: alguien con un cargo más alto en tu empresa (solo cargos que existen en una empresa de ese tamaño) o alguien que hace clases en tu carrera y trabaja en ella. Antes de hablarle, lo que te puede aportar está oculto y solo puedes acercarte a conversar (gasta una tarde y te puede no pescar; a la segunda vez se cierra la puerta). Después se ve lo que de verdad puede hacer por ti: un consejo de lo tuyo, recomendarte para un ascenso si manda en tu área, recomendarte en su pega o prestarte plata. Si dejas esa pega o esa carrera, ya no la ves. Quedan para cuando existan: clientes y proveedores de tu empresa propia, y tu club.
- **Cómo se hizo (D4b, aprobado por Isaias el 18-11-2026):** cuando con alguien del curso, la sección o la pega se tienen cariño de ida y vuelta, esa persona te invita a algo real (un cumpleaños, estudiar juntos, un café después de la pega). Si aceptas nace la amistad; si no, queda como conocido. Ya no se forman solas como en R3a, R5c y R6a.

### Acciones

Hay acciones base (hablar, invitar a salir, pedir ayuda) y otras que **nacen de lo vivido** juntos (recomendarlo en tu pega, ser socios, vivir juntos). Todas gastan tiempo libre.

### La gente actúa sola

Las personas también escriben, invitan o piden cosas por su cuenta, **sin repetirse**. Los cercanos se simulan mes a mes y los conocidos una vez al año.

**Cómo se hizo (D4c, Isaias eligió "la mezcla" el 19-11-2026):** lo chico llega por Mensajito y lo contestas cuando quieras; sale de la vida real de quien escribe (tu mamá jubilada quiere conocer tu casa, tu papá se quedó sin pega, tu amiga te avisa de una vacante en su empresa y si le dices que sí te recomienda, te invitan a un cumpleaños la semana del cumpleaños) y cada mensaje tiene su tope por persona. Lo grande para el tiempo como momento: que un amigo te pida ser aval de su arriendo (si no paga, te toca a ti). En la ficha de cada persona se puede conversar, invitar a salir, pedir plata prestada, pedir que te recomiende en su pega y hacer las paces; la persona puede decir que no.

### Pareja

- **La iniciativa es del jugador**, con empujón del juego (app de citas, Instante, gente que conoces).
- **Etapas reales:** conocerse, andar, una noche, pololeo, convivir, acuerdo de unión civil o matrimonio, separación o divorcio.
- **Mundo propio de pareja:** citas, planes, viajes, celos, infidelidad, negocio juntos, capítulos propios. La separación conecta con el juzgado.
- **Infecciones de transmisión sexual** (incluido VIH) como consecuencia real, con la recomendación de ir al médico.
- Lo sexual es solo para adultos, por las reglas de Google Play.
- Se toman muchas mecánicas de BitLife como referencia, sin copiar su aspecto.

**Cómo se hizo (D4d1, aprobado por Isaias el 19-11-2026, con "conocidos y gente de tu horario"):** la pareja siempre es alguien real de tu vida. Sale de tus conocidos (tu curso, tu pega, tus amistades) o de gente nueva con nombre que conoces en los lugares reales de tu horario (un carrete, la cancha, la casa de tus amigos, la pega, el campus), que queda como conocido. Desde su ficha la invitas a una cita y la relación avanza por etapas: saliendo, pololeo, vivir juntos, matrimonio o acuerdo de unión civil (con las leyes del país), terminar (si están casados, sigue el juzgado) y la viudez que pidió Isaias (el duelo, el primer año, y en Tu gente sigue como "Fue tu pareja"). La ficha dice la etapa ("Pololeando desde hace 2 años", "Casados"). La otra persona también toma la iniciativa: te invita a salir, te pide pololeo, te propone vivir juntos; y si a esa persona no le gustas, te dice que no. Los hijos, las cuentas de la casa y la herencia de la pareja piden vivir juntos. Se sacó el evento que inventaba una pareja de la nada y la marca de "pololeando" sin persona.

**Cómo se hizo (D4d2, Isaias eligió "insinuada, solo adultos" el 20-11-2026):** la infidelidad siempre es con alguien real y se cuenta sin detalles. Si cedes, queda una semilla con esa persona como testigo, que años después le cuenta todo a tu pareja (el error que vuelve). Tu pareja también puede engañarte con alguien con nombre de su vida, sobre todo si la relación anda mal; tú decides si perdonas o terminas. Los celos nacen de lo que haces (una amistad con química, tu ex que te escribe). Los viajes se hacen desde la ficha de tu pareja, con su costo, y dejan la foto en la casa. Cada cosa tiene su capítulo del año.

## Estudios, trabajo y minijuegos

### Los lugares

Colegio, universidad y trabajo se ven **en 3D con su gente**. Al tocar a alguien se abre su ficha. El diario de decisiones queda escondido, porque el estilo diario de BitLife no le gusta a Isaias.

### Cada sección es un lugar que se toca (aprobado por Isaias, 22-11-2026)

Isaias aprobó la opción B de D5c (bocetos en https://claude.ai/artifact/6m1J7WBdkLmvhwX4wdkUFZ): **cada sección es interactiva, con su lugar, sus opciones y su mundo propio**. Una lista de nombres sola pierde la conexión con el 3D. Así:

1. **Estudios** abre tu sala o tu aula, más grande. Tocas a un compañero y abajo salen sus opciones (conversar, estudiar juntos, invitarlo). Tocas tu libreta y ves tus notas; tocas la pizarra y ves lo que viene.
2. **Trabajo** abre la oficina. Tocas a tu jefa y puedes pedirle un aumento o tus vacaciones; tu agenda muestra las tareas del mes; la cocina y los avisos también se tocan.
3. **Tu gente** abre un mapa chico de tu barrio con lugares reales: tu casa, la plaza, el parque, el mall con cine, el gimnasio, un café, la casa de tus amigos y tu colegio (un bar cuando eres adulto). Tocas un lugar, eliges **qué hacer** y **con quién**, y la salida se ve en la escena con esa persona (por ejemplo, el cine con tu amigo, o una cita).
4. **Cada opción dice lo que cuesta y lo que trae:** tiempo libre (con el reloj rosa), energía y plata (con los precios reales del país), y lo bueno que puede traer (más relación, felicidad, apariencia).
5. **"Con quién" no es una lista larga:** salen 3 sugeridos grandes, cada uno con un motivo real ("le encanta el cine", "hace meses no salen"), y un botón para elegir a otra persona con buscador, pestañas por grupo (amigos, familia, pareja, curso, conocidos) y filas grandes, primero los más cercanos.
6. **La lista con nombres sigue** como respaldo, debajo, para quien la prefiera.

Isaias pidió cuidar estos detalles visuales en todo el juego: nada de listas largas con letra chica; que se note un juego bien pensado.

### Estudiar

- Con el tiempo parado, estudiar es **un texto breve más preguntas reales del ramo**. Se vuelve al plan inicial de preguntas por carrera.
- Cada ramo tiene una **barra de dominio**. Subirla mejora las notas que vienen, no cambia las pasadas. Cada sesión gasta una tarde libre. Hay recuperativas reales.
- **Notas según el país**, en su paquete: Chile de 1 a 7, Argentina de 1 a 10.
- El contenido parte por Lenguaje, Matemática, Historia y Ciencias (programas del Mineduc), más los primeros ramos de las tres carreras.
- **También se puede:** pedir ayudantías, hablar con profesores o el director, copiar, sobornar (con consecuencias), hacer la cimarra, entrar al centro de alumnos (con certificado) y tomar talleres (actuación, música, fútbol) que abren carreras futuras.

**Cómo se hizo (D5a, Isaias eligió el 21-11-2026 "mezcla", "texto breve y 3 preguntas", "por año, con olvido real", "básica primero", "con gente" y la lista A, filas con barra):** en Estudios están tus ramos, cada uno con su barra de dominio, su palabra (te cuesta, vas a medias, vas bien, lo dominas), el promedio y la prueba que viene. Una tarde de estudio es un texto breve del tema que va y 3 preguntas reales del programa del Mineduc: al acertar suena y sube la barra; al fallar se ve por qué y la barra no baja. Se puede estudiar sola, con una compañera real del curso que te quiere (responde lo mismo y se suben el cariño) o con el profe jefe, que te explica lo que fallas. Tú estudias y el personaje rinde: la nota sale del dominio, la inteligencia y la energía. El dominio es por año, parte de lo que llevabas el año anterior y se olvida de a poco si no estudias. La recuperativa es la real: si faltas el día de la prueba, la das la semana siguiente. Si estudias seguido, en la mesa de la casa 3D aparece tu cuaderno de apuntes. Primero de 1º a 8º básico (1.280 preguntas); media, carreras, copiar, cimarra, centro de alumnos y talleres vienen en sus propios PR.

### La pega

- **Misiones mes a mes** para llegar a 100 y ascender.
- Hablar con la jefa o los colegas, capacitaciones, certificaciones, ascensos, y llegar hasta **accionista**.
- Una barra muestra **cómo te ve tu jefa**, con una frase que lo explica.

**Cómo se hizo (D5b, Isaias eligió el 22-11-2026 "mezcla de las dos" y, para el 100, "las dos cosas"):** cada mes te toca una tarea real de tu cargo con su plazo (de 6 a 8 distintas por área, que se turnan) (un viernes del mes, o su fecha real: el IVA el 20, Previred el 13). Cuando vence, es un momento con tu jefa o un colega y eliges cómo hacerla: con calma (te quedas tarde), rápido (si te la puedes sale bien, si no con errores), con ayuda de un colega (sale bien, pero se nota que no fue solo tuyo) o dejarla para la otra semana. En la pantalla del equipo está la barra "cómo te ve tu jefa" con su frase y la agenda del mes. Con 100 tu jefa te ofrece el ascenso si el cargo siguiente ya se puede; antes lo puedes pedir y arriesgarte. En el cargo nuevo hay que volver a mostrarse (la barra parte en 60). Los oficios siguen con sus metas. **Cómo se hizo (D5b2):** casi todas las tareas (45 de 50) se pueden resolver "con lo que aprendiste en la carrera": tres preguntas reales de los temas de tus ramos que tienen que ver con esa tarea (el IVA pregunta del IVA y del F29; el finiquito, del término de contrato). Si aciertas las tres te luces (+4, mejor que con calma); con ninguna sale mal (-3) y queda en tu diario. Así lo que estudiaste sirve en la pega.

### Minijuegos

Deben ser **jueguitos reales**: cortos, visuales, de dedo y bien adornados. Nunca un cuadro con texto. Cada uno es una tarea real del oficio. Ejemplos:

- **Contabilidad:** arrastrar boletas a su lugar y revisar con lupa.
- **Software:** atrapar bugs.
- **Psicología:** leer la cara del paciente. Esta sí puede llevar el texto del caso.

Los bocetos de minijuegos de R6e fueron rechazados por genéricos. Se rehacen con esta regla.

## Vida en las pantallas: ideas de otros juegos y movimiento

**Regla de Isaias del 03-12-2026:** cada vez que se hacen bocetos de una pantalla nueva o se retoca una pantalla, los bocetos traen además **ideas numeradas sacadas de otros juegos y de otras plataformas** (juegos de vida y de gestión, apps de banco, el celular de verdad), cada una con su mini boceto y de dónde viene, para que Isaias elija por número. "No importa si te demoras, pero es importante": es lo que le da vida al juego y hace que se sienta profesional. Se toma la idea de la mecánica, nunca el aspecto de otro juego; adulto, nunca infantil; con datos reales; y siempre accesible.

La vida la ponen **el movimiento, los papeles de verdad y los datos que cuentan algo**, no los dibujos ni los colores chillones. Ideas aprobadas el 03-12-2026 (tablero https://claude.ai/artifact/VjSMMDzkMyxosroppXx8jm; se rechazaron la 8, metas que se llenan, y la 9, el año en doce cuadros):

- **Dinero:** 1 la plata sube o baja contando; 2 tu plata en una línea de 12 meses con la causa del bajón; 3 un anillo con a dónde se va tu sueldo; 4 tu liquidación de sueldo como papel real; 5 timbres "Pagada" y "Atrasada" que golpean; 6 tu tarjeta con tu nombre y su nivel; 7 el puntaje como dial; 10 tú frente al país (solo con fuente oficial).
- **Todo el juego:** 11 estados con su causa; 12 la hoja del calendario al avanzar; 13 avisos que bajan con el color de su app; 14 caras que reaccionan en la foto carnet; 15 la línea de tu vida con sus hitos; 16 sellos al cerrar una vida; 17 decisiones rápidas en carta que se desliza (siempre con botones también); 18 barras que se llenan y muestran cuánto cambiaron; 19 la carpeta con tus papeles reales; 20 entradas con movimiento y sonido.

**Cómo estás (ideas 11 y 18, bocetos aprobados el 05-12-2026: https://claude.ai/artifact/WL21Fjk9X65gUXW1k1fkwD).** Isaias eligió como esenciales los estados con su causa, las barras que se llenan, los avisos que bajan, la línea de tu vida y la carpeta de papeles; después la hoja del mes, los sellos y las caras; la carta (17) queda fuera por ahora, porque deslizar puede quitarle peso a decidir. En la pantalla principal, arriba de las barras, van las **fichas de lo que te mueve** ("Jornada de trabajo · −energía", con su flecha). Tocar una abre su **ficha de expediente en papel**: de qué viene, cuánto lleva (en meses o años, nunca días), cómo se va y qué te hace en cada barra. Nada aparece sin causa: cada ficha sale de la misma regla que mueve la barra (la pega, los estudios, los hijos chicos, la enfermedad, cada actividad del horario, cada gasto del presupuesto que da o quita algo, la cuenta en rojo y el duelo), y la suma de las fichas de energía es la energía hacia la que te lleva tu vida. Cada barra deja **una rayita donde estaba al empezar el mes**, una flecha con cuánto cambió y se llena desde lo último que mostró; tocarla abre lo que la mueve.

**Lo demás de las ideas elegidas el 05-12-2026** (mismo tablero de bocetos): **avisos que bajan** (13): lo nuevo del celular baja arriba con la franja y el nombre escrito de su app, de quién viene y qué dice; como mucho tres, no se van solos y tocarlo abre esa app. **Tu carpeta** (19): desde Más, los papeles que la vida te dio (licencias, títulos, contratos, finiquitos, créditos, escrituras) con su mes y año. **La línea de tu vida** (15): desde Más → Tu historia y las fotos de la casa, un año por parada con su título y las marcas de lo que volvió, con lo que elegiste. **La hoja del mes** (12): al pasar el mes, hasta cuatro cosas que vienen en una hoja de calendario que se va. **Los sellos de una vida** (16): al cerrar una vida, el expediente cerrado con ocho sellos; lo no logrado va escrito, no solo en color. **Las caras que reaccionan** (14): la foto carnet de tu gente cambia de gesto según cómo está contigo, hecho en Blender con tres gestos sobrios de adulto (sonrisa, enojo, pena); la cara nunca va sola: al lado va la palabra ("Contenta", "Molesto") y en la ficha el motivo con su mes, sacado de lo que vivieron. La carta (17) quedó fuera por ahora.

**Toda decisión es una carta al centro (regla de Isaias del 11-12-2026, "es lo que buscaba desde el inicio del juego").** El ejemplo es la carta A de la invitación del grupo (https://claude.ai/artifact/Hpm3trH8W7CT6aTURERvfb). Ninguna pregunta va en casilleros bajo el 3D, porque ahí "se junta todo visualmente". La decisión sale en una carta al medio de la pantalla, con la escena detrás oscurecida y bloqueada hasta que respondes. La carta lleva la identidad de donde pasa: el logo, los colores de la app o del lugar y las caras de la gente. Así se entiende de qué se trata sin leer. Cada respuesta va corta, con su ícono y su precio. Al tocarla se abre lo que te cambia (▲ lo malo, ✓ lo bueno), y se confirma con un botón: un toque equivocado no cuenta. Las respuestas mezclan cosas buenas y malas, nunca una sola positiva, para que de verdad haya que elegir. El juego puede marcar la que te conviene solo con una franja de color, sin escribir "el juego recomienda"; el jugador elige lo que quiera. También van un dado que elige al azar (de BitLife), "1 de 4" si vienen varios, lo que tienes (plata y energía), tocar el fondo para mirar la escena y "responder así las próximas veces". Al responder, la escena se queda en el lugar con su gente y debajo aparece **"Lo que pasó"**: las caras, lo que pagaste con su timbre y lo que te cambió. Una X vuelve a la hoja de siempre. **Rediseño del 26-12-2026:** la carta parte con la foto 3D del lugar, después la pregunta en letra grande, "¿Qué haces?" y las respuestas; el dado va al lado del botón "Hacer esto". Salieron la fecha de hoy y la línea de lo que tienes. También van en carta las que seguían bajo el 3D: la llamada, la entrevista, la carta oferta, la noche y el juicio con el banco. La pieza común está en `LifeScreen.MomentCard.cs` y `Pieces.Moment.cs`. Los datos vienen de `LifePresenter.MomentCard()`. Ronda 2 del hilo de pantallas sin vida (aprobada por Isaias el 13-12-2026, ideas 13 a 16): el momento en persona lleva el **sello de su lugar** (💼 Tu pega, 🏠 Tu casa, 📚 Colegio y U, 🧾 Plata y trámites, 🩺 Salud, 🌙 La calle y la noche; `MomentSeals`), siempre con dibujo y nombre; la Última hora lleva la hora grande del paquete; la respuesta que puede salir mal lo avisa antes ("! Puede salir con errores", idea 16) y al confirmar **la carta se da vuelta una vez** y por detrás dice lo que pasó, con cómo salió y su timbre (idea 15, se apaga con el movimiento).

**La foto 3D del lugar va solo si todo cabe (Isaias, 27-12-2026).** Con pregunta y respuestas cortas, la carta parte con la foto. Si con la foto habría que deslizar para ver las respuestas, la carta va sin ella: solo el sello del lugar, la pregunta y las opciones. Lo decide la medida real de la carta al abrirse, así sirve para cualquier teléfono y tamaño de letra.

**Decisiones chicas en carta (ideas 17 y 32, aprobadas el 06-12-2026, de Reigns).** Las decisiones chicas no detienen el tiempo: se juntan durante el mes (como mucho cuatro) y al cerrarlo llegan como cartas, una a la vez, con "2 de 4 decisiones del mes" arriba. Cada carta dice cuándo llegó, "Decisión pequeña · no detiene el tiempo", quién te pregunta y qué; se desliza a la izquierda (primera opción) o a la derecha (segunda), o se responde con dos botones, porque nada exige deslizar ni rapidez. Al pie, puntos con su ícono y su palabra dicen qué cosas de tu vida mueve (dinero, energía, ánimo, salud, tu gente, la pega, el estudio), sin decir si suben o bajan: eso lo descubres al decidir. Son carta solo los momentos de rutina con dos opciones que no cambian el rumbo de tu vida (`"carta": true` en el paquete); lo que cambia el rumbo (una oferta, renunciar, una casa, un juicio) sigue deteniendo el tiempo. Una carta que ya no corresponde al responderla (murió su persona, perdiste la pega) se cae sin pasar nada, y si sigues sin responder se decide por costumbre, según tus rasgos.

**Toda pantalla con vida; dentro de una app, se vive como la app (regla de Isaias del 07-12-2026).** Al ver el rediseño de Arrendarla (https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL) Isaias dijo: "esto era lo que estoy buscando... tómalo como ejemplo para que se replique en todas las pantallas". Ese boceto es el **ejemplo modelo** para cualquier pantalla nueva o retocada, sea de una app o de un módulo:
- **Nunca una pantalla de solo texto** sobre fondo oscuro o blanco, sin separación o con separación confusa: abruma al jugador. Cada idea va en su **bloque** (tarjeta con borde), una decisión a la vez.
- **Lo que pasa en una app ES esa app:** sus colores, su forma (el aviso como se ve publicado, el recibo con timbre, la carta con carnet), y su **logo** en la franja de arriba (`Pieces.AppTopBar`, `Pieces.AppLogo`, `AppLogos.cs`). El nombre de la app solo va bajo su ícono en la pantalla del celular; dentro de la app, en sus avisos y correos, la identifica el logo.
- **Personas con cara** (foto carnet), **plata con recibo y timbre**, **números grandes con cajas que se comparan** (lo que entra contra lo que sale, con su barra y su signo), **foto o escena 3D** de lo que se habla, y **decisiones en carta que se desliza, siempre con botones**.
- Mezcla la identidad del juego con **ideas de otras apps** (tablero numerado) y conecta con tu gente (quién conoce a quién, el último mensaje).
- Las piezas comunes de "dentro de una app" están en `unity/.../Scripts/Pieces.Apps.cs`: úsalas en vez de filas.
- Pantallas que Isaias aprobó sin esta vida se vuelven a diseñar (hilo "Revisar y rediseñar pantallas sin vida").

**Reglas del movimiento** (`unity/.../Scripts/Moves.cs`): cada movimiento dura menos de un segundo, pasa una sola vez al entrar y nunca parpadea; nada se entiende solo por el movimiento (el número final, la palabra del timbre y la línea completa quedan a la vista); y con `Moves.Enabled` apagado todo aparece ya en su lugar (irá en Configuración).

## Dinero, Dónde vives y Compras

### Dinero

**La pantalla queda igual al boceto aprobado (27-12-2026).** Ninguna pantalla está lista hasta poner cada boceto al lado de su captura real, de día y de noche: tamaños, letras, colores, etiquetas, botones y que todo quepa. Lo distinto se corrige o se dice en el PR con su razón, con la comparación adjunta.

**Tu dinero es "Tu mesa" (27-12-2026).** La pantalla resume tu plata con objetos en 3D sobre una mesa (`MoneyTablePhoto.cs`): el sobre del sueldo, las cuentas, el chanchito y la tarjeta, los mismos modelos de tu casa. La mesa cambia con tu vida: el chanchito crece con lo que guardas, las boletas la tapan si te atrasas y lo que no tienes no está. Cada cosa se toca y abre su ventanita; el banco y el presupuesto se abren desde ahí y al volver la mesa está al día. Abajo hay una frase con tu mes, **una sola propuesta** (la que más conviene según tu plata de verdad, con lo que cuesta dicho) y hasta tres cosas para hacer. Si algo está cerrado, dice qué pide. Qué hay en la mesa y qué se propone lo decide el núcleo (`LifePresenter.MoneyTable()`).

- **Sección propia y con vida** (D15-3h, bocetos aprobados por Isaias el 03-12-2026: https://claude.ai/artifact/QxRJky9UETb6DBHRLLWxG6). **Tu dinero:** lo que tienes en grande, que sube contando; la línea de tus últimos meses; la boleta del mes en papel con su timbre; puertas a tu banco y tu presupuesto. Al tocar "Sueldo líquido" se abre **tu liquidación**, y debajo, **tu sueldo frente al país**: una barra de diez marcas y la frase "Ganas más que 6 de cada 10 trabajadores", con la encuesta oficial escrita como fuente (idea 10). **Tu presupuesto: elegir pesa.** La pantalla solo muestra lo que elegiste; cada gasto se cambia en su hoja de decisión (fichas con precio, lo que ganas, lo que pierdes y la diferencia al mes y al año) y al confirmar sale un comprobante con timbre. Cada gasto se cambia **una vez al mes y rige desde el mes siguiente** (elegido por Isaias). Como el cambio no se deshace en el mes, el comprobante primero se lee sin timbre y se confirma con un segundo botón (nada depende de un toque sin querer); el timbre dice "Contratado" cuando una empresa te lo confirma por correo (celular, internet) y "Decidido" cuando depende solo de ti (transporte, cuentas, tus gastos, el súper). **Tu banco:** tu tarjeta arriba y puertas con un dato cada una; el puntaje como dial con lo que lo sube y lo baja. La tarjeta lleva tu nombre, el saldo y el nivel de tu tarjeta de crédito escrito (Débito si no tienes); su color es el de tu banco o, con una Gold, Platinum o Black, el de ese nivel, igual que la tarjeta que queda sobre la mesa en la escena. Si estás en el registro de morosos o tienes una cuota atrasada, una franja roja dice "Bloqueada" y por qué: es la misma regla con que el banco rechaza tus compras con tarjeta. Cada puerta dice un dato de hoy (lo que entró y salió, cuántos movimientos tiene la cartola del mes, tu puntaje con su frase, lo que debes y tu tarjeta, tu ahorro); si el dato es malo va en rojo y además lo dice con palabras. El dial muestra los tramos del país con su frase y desde qué puntaje parte cada uno, y marca el tuyo con "estás aquí".
- **El jugador arma su presupuesto.** Cada cosa que activa entrega algo positivo con una razón real: el auto da tiempo y puntualidad, el plan del celular da contacto, el gimnasio da salud, energía y gente.
- **Productos, en orden:** cuenta, tarjeta, crédito de consumo y ahorro primero. El hipotecario llega con Dónde vives y las inversiones con Mercado. También depósito a plazo y fondo a tasa fija.
- **Puntaje bancario de 1 a 999**, con la forma de cada país (Equifax en Chile, Veraz o BCRA en Argentina: por verificar). Estar en DICOM lo hunde.
- **Tarjetas** clásica, gold, platinum y black. Sus beneficios (millas, cashback, descuentos) se conectan con compras, gimnasio y universidad.
- **El banco por dentro** (bocetos aprobados por Isaias el 26-12-2026: https://claude.ai/artifact/Epc8AxrzymsFmtKj2G7LHR). Es **una sola app**, la misma desde Tu dinero y desde el celular, con los colores del logo de tu banco. El inicio dice **qué puedes hacer** con verbos y un dato de hoy; lo que no te darían va al final, apagado y con lo que te falta. La cartola muestra **a qué se fue la plata**, cuánto de cada $100 se llevó cada cosa, y lleva a cambiarla. En vez de una ejecutiva, el banco tendrá un **chat que avisa cosas raras**: robos, depósitos o retiros fuera de lo normal. En el crédito se **mira antes de firmar**: qué parte del sueldo se lleva la cuota y lo que quedaría al mes; el banco contesta en una carta al centro, con el papel aprobado o con lo que cumples y lo que falta, y el crédito se puede **pagar antes** con lo que la ley de cada país deja cobrar. Las **tarjetas** van apiladas por nivel con la tuya abierta y el **ahorro** muestra cada meta con su objeto en 3D, cuántos meses vivirías con la de emergencia y lo que gana cada lugar donde guardar; cuánto pagar del estado de cuenta y cuánto guardar se deciden en la carta al centro.
- **Tres bancos por país** con nombres parodia: uno estatal, uno grande y uno digital.
- **Deudas:** el juicio se lleva a fondo en Trámites y leyes, con aviso en Deudas, un correo y "lo que se dice de ti".
- **Pagos automáticos sin avisos** para lo que se repite, con un resumen de gastos.
- Para más adelante: una **mochila**, colección de las cosas de la vida.
- **Seguro de Cesantía (acordado con Isaias el 22-11-2026):** se cobra solo al perder la pega, sin que el jugador haga nada, pero se tiene que notar. El núcleo ya lo paga (N13). Cuando se haga esta sección: el seguro como un plan visible en Dinero con su saldo, la notificación del banco cuando llega cada pago y la cartola con la descripción de cada movimiento. El correo de la AFC trae el documento como adjunto cuando existan los adjuntos (Correo).

### Dónde vives

- Arrendar, comprar con pie y crédito hipotecario, subsidio según el país (DS1 y DS49 en Chile), dividendo y contribuciones.
- **Roomies:** vivir hasta con tres personas y pagar a medias.
- Vender, y arrendar tu casa a otros.
- **Mapa:** cada país tiene 4 lugares (2 de clase baja, 1 media, 1 alta). En Santiago son las comunas **Puente Alto, La Pintana, Maipú y Las Condes**.
- **9 viviendas por país** (3 por clase), distintas en cada país y en 3D.
- **Mudarse se siente:** con datos reales (Casen, precios, delitos) y gente acorde al lugar, sin estereotipos.
- Después: un mapa mundial para la migración.

**Acuerdos del 28-11-2026 (Isaias, hilo "Diseñar dónde vives y las compras"):**

- **D7 va por partes:** D7a Dónde vives (comunas, viviendas, arriendo, roomies), D7b Casa propia (pie, hipotecario, subsidio DS1/DS49, dividendo, contribuciones, vender o arrendar a otros) y D7c Auto y compras (licencia, auto, tiendas, lujo).
- **Buscar dónde vivir es como en la vida real:** tocas una comuna en el mapa de la ciudad y salen los avisos como en un portal, con la vivienda en 3D, metros, precio y gastos comunes. Ir a verla gasta una tarde. Como en la vida real, te piden ganar unas 3 veces el arriendo o tener aval.
- **Las 9 viviendas de Chile:** clase baja (Puente Alto, La Pintana): pieza en una casa, departamento en block de vivienda social, casa pareada de villa. Clase media (Maipú): departamento de 2 dormitorios en edificio, casa pareada de 2 pisos, casa con patio. Clase alta (Las Condes): departamento de 3 dormitorios con conserje, casa en condominio, casa grande con jardín y piscina.
- **El barrio cambia con la comuna** y se siente vivo: al mudarte cambia la calle, las casas y lo que hay alrededor.
- **Los 4 lugares de Argentina** (Gran Buenos Aires): La Matanza y Florencio Varela (clase baja), Caballito (media) y Palermo (alta).
- **Roomies:** con gente que conoces (amigos, hermanos, compañeros de la u o la pega), que acepta según el cariño y su plata, y también con desconocidos por un aviso de "busco roomie", con lo que pasa de verdad (que no pague su parte, el ruido, que se vaya antes). Primero se muestran los conocidos.
- **Lo que piden para arrendar, como en Chile de verdad:** liquidaciones de sueldo, ganar 3 veces el arriendo, no estar en DICOM, un mes de garantía y un mes por adelantado, y la comisión del corredor si es por corredora. Si no te alcanza: aval (tu mamá, por ejemplo) o arrendar directo al dueño, que pide menos.
- **El barrio vivo:** al mudarte cambia la calle en 3D (casas, veredas, árboles, autos, almacenes o malls según la comuna), hay una ficha de la comuna con datos reales (delitos, áreas verdes, colegios, salud) y vecinos con nombre con momentos del barrio (la feria, la junta de vecinos, un robo según la tasa real de la comuna).
- **El viaje a la pega o al estudio cuenta:** el tiempo real de traslado según la comuna se lleva tiempo libre cada mes y cansa (decidido el 12-12-2026: se mide en tiempo libre; la energía dice qué tan bien te sale lo que haces).
- Por ahora el 3D sigue con Blender; Isaias buscará más adelante un formato de diseño más profesional.
- **Bocetos de D7a aprobados el 28-11-2026** (https://claude.ai/artifact/HABn7tVsxU6HLBT2cBZMK7): el mapa es una maqueta 3D de la ciudad con etiquetas grandes (opción B); los avisos son una lista como en un portal con la foto 3D chica (opción A) y la vivienda en 3D grande al abrir el aviso; la ficha de la comuna, el aviso con "lo que te piden", la respuesta con salidas (aval, roomie que suma su sueldo, dueño directo), los roomies y tu casa con vecinos quedan como en los bocetos. Las 9 viviendas con esos tamaños son la base. La identidad visual se está rediseñando aparte (D14).

- **D7b Casa propia, camino aprobado el 29-11-2026** (bocetos v2: https://claude.ai/artifact/KyHvojaBKJ3H4cmsgRpMGS). Comprar casa no es una pantalla: es un camino con lugares, personas y esperas, como en la vida real. (1) Buscas en la app de casas del celular, "Mi Techo" en Chile y "Mudate" en Argentina, con avisos de venta, fotos 3D, precio en UF, metros, lo que pagarías al mes y lo que cumples de lo que piden (✓ y ✗), o con un corredor en persona (en una parte posterior). (2) Vas a ver la casa: un momento dentro del interior 3D con el corredor, y opina quien vaya contigo; ahí puedes quedártela, ofrecer menos (el dueño contesta en días por el corredor), preguntar o seguir buscando. (3) "¿Cómo la pagas?" aparece recién al elegir la casa: contado, crédito o subsidio más crédito; pides la preaprobación desde la app y cada banco responde días después en su app y por correo, con el motivo; si falta pie, las salidas reales (FOGAES, ayuda de la familia por Mensajito, subsidio, meta de ahorro). (4) Los papeles en "Mis trámites": promesa, tasación, estudio de títulos; la firma es un momento en la notaría 3D y semanas después llega por correo el "INSCRITO" del Conservador. (5) La sección Casa aparece solo cuando la casa es tuya: dividendo, contribuciones, arrendarla, venderla (publicándola en la misma app) y dejarla de herencia. El subsidio DS1 se pide antes de elegir casa, como en la vida real (certificado que dura 21 meses). Partes: 1) Mi Techo, visita y "¿Cómo la pagas?"; 2) papeles, notaría e inscripción; 3) sección Casa; 4) subsidios DS1 y DS49; 5) vender, arrendar y corredor en persona.

### Compras

- Tiendas por tipo, con precios reales, más lujo: yates, aviones, cruceros.
- **Todo lo comprado se usa** y tiene algo que hacer (la diferencia con BitLife), en 3D cuando se pueda.
- Pago al contado, con débito o en cuotas, con beneficios de la tarjeta.
- **Auto:** licencia con examen de señales (preguntas), aprobar o reprobar, auto nuevo, usado o heredado, crédito, permiso de circulación, SOAP, revisión técnica, mantención, bencina, TAG y multas, con seguro.
- **Fiestas** (18+) como lugares del mapa: con alcohol, volver en auto o caminando puede terminar en multa, robo, choque o cárcel.
- **Lo que tienes se gasta:** desgaste, robos según la comuna, embargo del auto o la casa.

## Salud

Isaias aprobó todo lo recomendado, más sus agregados. Cada cosa gasta tiempo y plata.

- **Plan según el país.** Fonasa e Isapre solo en Chile. Cada país trae su sistema en su paquete.
- **Ficha médica** como documento real: diagnósticos, remedios, alergias y **riesgos por hábitos** (sedentarismo, comida, alcohol), con gravedad y alertas.
- **Atención:** Cesfam gratis con espera, o particular pagado. Urgencias.
- **Calidad según la comuna**, con una barra y datos reales (en Las Condes el pronóstico es mejor).
- **Chequeos** con distintos especialistas y precios.
- **Salud mental:** taller con preguntas, psicólogo y psiquiatra.
- **Fertilidad:** examen de semen, congelar óvulos. También adopción y cambio de género, según las leyes de cada país.
- **Enfermedades con aviso** y un sonido triste propio.

### Salud parte 1: ficha y médico (bocetos aprobados por Isaias el 29-11-2026)

Bocetos: https://claude.ai/artifact/EhZqs14ioCrcFASc2z6kSe. Isaias aprobó los tres bocetos de la entrada, para usarlos uno tras otro:

- **Entrada (boceto C):** tu salud en grande, tu previsión, la calidad de la salud en tu comuna y los lugares donde atenderte con su foto (Cesfam, consulta particular, urgencia).
- **El lugar (boceto A):** al tocar un lugar se ve ese lugar en 3D, con sus acciones. Ahí pides la hora con el bono que tengas (Fonasa o isapre). En el Cesfam a veces te toca vivir la fila del SOME temprano (un momento), no siempre.
- **Tu ficha médica (boceto B):** el papel con diagnósticos, remedios, alergias y riesgos por hábitos (con palabra y flecha además del color).
- **Con quién te atiendes:** como en BitLife, eliges con qué médico, más barato o más caro. Los médicos son personas del mundo. Si te atiendes con la misma persona en tu ciudad, es tu médico de cabecera y con el tiempo te da una conclusión de tu salud. Más adelante el médico podrá ser un conocido, tu pareja, o alguien de quien te enamoras.
- **El diagnóstico** es un momento grave (hora, lugar y persona) y queda escrito en la ficha con el timbre "Registrado".
- **Correo:** la ficha médica, los resultados de exámenes y los diagnósticos graves llegan por correo con un documento adjunto bien hecho. Todo lo de Salud se conecta con lo que ya existe (correo, celular, tu gente, la escena 3D) para que se sienta vivo.
- **Calidad de la comuna:** va en Salud (decisión que Isaias dejó al agente), con datos reales que se guardan en el paquete del país: cuánto se vive en la comuna y cuántos Cesfam tiene.
- Lo que no tiene dato real todavía (por ejemplo, cuánto se espera una hora de medicina general en un Cesfam: no hay una cifra nacional publicada) se marca como estimación en `SOURCES.md`.

### Licencias médicas (S2, se hace dentro de D8)

Isaias lo pidió el 22-11-2026, después de ver la propuesta de S2 (le gustó, pero se hace junto con D8):

- **Licencias que se noten.** Como el tiempo avanza por mes o por año, una licencia de 10 días no se sentiría. Las licencias del juego son largas y notorias: **un mes, dos o tres meses**, por un accidente grave o una enfermedad seria. Nacen siempre de algo que te pasó y de ir al médico, nunca de la nada.
- **Mientras dura, toda la pantalla lo dice.** El menú muestra que estás con licencia, cambia el color de la pantalla principal y cambia la escena 3D de la casa, para que se entienda que tienes algo de salud peligroso. Es lo mismo que pasará con la cárcel: todo cambia mientras dura.
- **Si avanzas un año, queda el registro.** Si el jugador aprieta "Un año", el tiempo solo para en lo importante, pero la licencia y su causa quedan anotadas: qué te pasó, qué accidente o enfermedad fue y qué secuelas te dejó.
- **Enfermedad grave.** Con cáncer u otra enfermedad que no te deja volver a trabajar, existe la salida real de Chile: la **pensión de invalidez**, que decide la comisión médica. Hay que revisar la ley antes de programarla.
- Sigue en pie lo de la propuesta: el subsidio por incapacidad laboral de Fonasa (COMPIN) o de la isapre, que la isapre te la pueda rechazar (llega un correo y puedes reclamar), no ir a la pega mientras dura, que tu jefa lo note, y el papel de la licencia en la casa 3D.

**Bocetos D8-2 aprobados por Isaias el 30-11-2026** ("Dale" a todas las recomendaciones; https://claude.ai/artifact/UjQCPw8Yp6dwhHpDEmLYEa):

- **De qué nacen:** de las enfermedades que ya existen y, en esta parte, de accidentes reales (caída en la micro o la calle, accidente de tránsito, accidente en la pega) y de una operación. El accidente en la pega lo paga la mutual al 100 % (Ley 16.744), no Fonasa ni la isapre. La licencia se da en la consulta, con la médica que te atiende, y puedes pedir menos días o no tomarla.
- **Llega por correo** con la licencia adjunta (folio, días, diagnóstico, profesional, estado) y otro correo cuando la autorizan o la rechazan.
- **Mientras dura**, las dos pantallas: en la principal una franja roja con la palabra y el día ("Con licencia · día 12 de 45"), tu pieza en 3D con la cama, los remedios, la licencia en el velador y lo que te pasó (muletas, yeso), y la pega dice que no vas; en Salud el expediente de la licencia con su timbre, quién paga, cuánto y lo que te protege.
- **La plata, con la ley real:** el subsidio se paga desde el día 1 si la licencia dura más de 10 días y desde el día 4 si dura 10 o menos; se calcula con tus últimos sueldos sin tus descuentos; llega aparte del sueldo; y la liquidación dice cuántos días trabajaste.
- **El rechazo:** la isapre o la COMPIN a veces la rechazan, con la tasa real (SUSESO 2024: 23 % en isapres y 6,5 % en Fonasa en primera instancia). Llega por correo y puedes reclamar a la COMPIN, con un plazo corto que se muestra como el mes en que vence (cuesta tardes; con informe de tu médica es más probable ganar); la respuesta llega semanas después por correo.
- **Tu pega y tu gente:** no vas a la pega y no te pueden despedir por necesidades de la empresa mientras dura (Código del Trabajo, art. 161); tu jefa, tu familia y tus compañeros reaccionan por Mensajito según cómo te llevas con ellos.
- **Correcciones a lo de antes:** a honorarios **sí** hay licencia pagada si cotizaste en la Operación Renta (Ley 21.133, desde 2019); sin contrato (informal) no hay. En Argentina la licencia la paga el empleador, con el sueldo completo hasta 3 meses (6 si llevas más de 5 años, el doble con hijos a cargo; Ley de Contrato de Trabajo, art. 208): va en un PR aparte.
- **La invalidez** va en una parte propia, después.
- **Orden:** D8-2a la licencia en el núcleo; D8-2b las pantallas y la pieza en Blender; D8-2c los accidentes como causas; D8-2d Argentina; después la invalidez.

### Invalidez (D8-3)

**Bocetos D8-3 aprobados por Isaias el 03-12-2026** ("La idea que propones es perfecta, y me gustan tus recomendaciones"; el diseño queda sujeto a cambios; https://claude.ai/artifact/NAUsxWFpnAxQNdwP5pTqw2):

- **La idea de fondo:** la invalidez no es el final de la partida. Es un cambio grande de tu vida, con su trámite, su plata y sus decisiones, y después la vida sigue (pareja, hijos, estudiar, amigos, viajar).
- **De qué nace:** de las enfermedades graves que ya existen cuando se complican (cáncer, infarto, diabetes complicada), de un accidente grave que deja secuela y de una licencia que se alarga. Siempre pasa por tu médica, que te lo dice en la consulta; tú decides pedirla, intentar volver a la pega igual o pedir otra opinión.
- **La comisión médica** es un momento en su sala 3D: tres médicos, tu carpeta y tu silla sola al frente. Lo que cuentas cambia el resultado: decir la verdad es lo mejor; hacerte el fuerte baja el porcentaje; exagerar puede notarse. El dictamen llega por correo unos dos meses después (el plazo real es de 60 días) y un rechazo se reclama pronto (el plazo legal es corto; en el juego se muestra el mes en que vence).
- **La plata, por los tres caminos reales:** cotizabas en la AFP (70 % del ingreso base con invalidez total, 50 % con parcial); trabajabas sin contrato (la pensión básica solidaria de invalidez del Estado); fue un accidente de la pega (la mutual: 70 % o 35 % del sueldo base). El camino sin contrato es duro a propósito: es la consecuencia real de una decisión de años antes.
- **Tu pega la decides tú:** la invalidez no es causa de despido (Código del Trabajo, art. 161 bis). Media jornada, seguir igual o dejarla. Los avisos inclusivos de Vacante (Ley 21.015) van después, en un PR chico aparte.
- **La vida después:** secuelas con nombre (movilidad reducida, corazón delicado, fatiga crónica, visión reducida), cada una con lo que se ve en tu casa (silla de ruedas, bastón, barra de apoyo, o nada visible). La pantalla no queda roja para siempre: la franja es solo del trámite. A los tres años te evalúan de nuevo y lo que hiciste en esos años cambia el resultado.
- **Argentina** va al final, con su regla real: retiro por invalidez de ANSES con un solo grado (66 % o más), sin trabajar en relación de dependencia, y la ART paga de una vez si fue en el laburo.
- **Orden:** D8-3a la invalidez en el núcleo de Chile; D8-3b las pantallas y el 3D en Blender (con tablero de ideas de otros juegos y apps, como pidió Isaias el 04-12-2026); D8-3c la nueva evaluación a los tres años y la mutual; D8-3d Argentina; después, los avisos inclusivos en Vacante.
- **Pantallas de la invalidez (D8-3b, tablero de 14 ideas aprobado por Isaias el 05-12-2026 menos la 2 y la 10, que contaban días; https://claude.ai/artifact/DhjZv9TwVmb2mbztV9TvHe).** Parte 1: el expediente "Tu invalidez" en Salud, con el trámite en pasos como el seguimiento de un envío (pedida, comisión, dictamen, reclamo, cada uno con su mes), la regla del porcentaje en una escala (menos de 50 %, parcial desde 50 %, total desde 70 %, con tu marca), antes y ahora (tu ingreso base contra tu pensión, al mes y al año), quién te paga a lo largo del tiempo (sueldo, licencia, pensión, vejez) y el dictamen adjunto en el correo, que abre el mismo papel como estaba ese día. Parte 2: la sala de la comisión en Blender (la mesa de los tres médicos, la silla sola al frente, la camilla y el computador donde se escribe el acta), con quien la preside de pie para saludarte; la carpeta que llevas (carnet, informe de tu médica y tus licencias por la misma causa) y el acta de lo que contaste, con letra de máquina. La carpeta no sube la probabilidad: según la Superintendencia de Pensiones los antecedentes ayudan pero no deciden solos, no hace falta llevar exámenes y, si faltan, los pide la comisión y se pagan entre el afiliado y la AFP según su ingreso. Parte 3: la pieza adaptada en 3D (antes y después) y lo que puedes y no puedes hacer. Después, con D8-3c y Vacante: tu gente, la credencial de discapacidad (por confirmar), la nueva evaluación y el kinesiólogo.

## Celular, correos, noticias y capítulos

### Celular

- **Un celular real:** hora, fecha, batería y todas las apps. La batería refleja la barra de Energía.
- **Orden de las apps:** Instante y citas, luego banco, luego Mercado y MiTubo (con Fama).
- **Vitrina**, la tienda de apps del celular (igual en todos los países, logo del vidrio con apps): las apps se bajan gratis y con requisitos reales, como en la vida real. Lo que se paga con plata real, como el paquete Creador de contenido, se compra afuera, en la Tienda del menú. Ver `docs/publicacion.md` sección 7.8.
- **Instante:** fotos de los momentos tomadas de la escena 3D, que el jugador sube o se suben solas. Los likes vienen de personas con nombre (amigo, pareja, mamá, conocido, famoso) y se puede hablar con quien dio like. Deja huella digital.
- **App de citas** (18+), estilo deslizar con X o like. El perfil muestra lo que muestra una app real (edad, trabajo, comuna, intereses, fotos según Apariencia). Las barras de la otra persona salen grises y se descubren en las citas.

### Correo

- Leer todo, archivar, eliminar y filtros discretos.
- **Adjuntos reales:** contrato, carta de despido, denuncia, certificados.
- Los títulos se reciben **en persona**, con ceremonia y 3D. Por correo solo llega lo que en la vida real llega por correo.

### Noticias de tu mundo

Al centro de la pantalla y con animación, en dos tamaños:

- **Portada del diario:** solo cuando es una noticia de verdad (hechos del año, de hace dos años).
- **"Lo que se dice de ti":** chismes y lo que comenta tu gente.

### Tu historia

- **Capítulos del año** al centro, impactantes.
- **Diario de decisiones** escondido, para quien quiera revisarlo.
- **El error que vuelve**, con el recorte de dónde viene (Volver al pasado no se ofrece ahí: frente a una decisión se decide).

## Trámites y leyes, delitos y cárcel

Es un grupo propio. Se ve como **edificios del mapa** (juzgado, Registro Civil, notaría, comisaría), no como una carpeta.

- **Juzgado:** con abogado de la Corporación de Asistencia Judicial o particular. Deudas, alimentos, divorcio, despidos.
- **Registro Civil:** nacimiento, matrimonio, unión civil, cambio de nombre.
- **Papeles:** impuestos (SII), licencia de conducir, certificados.
- **Notaría y policía.**
- **Migración**, más adelante.

### Delitos propios

- El jugador puede cometer delitos, cada uno con su **minijuego**.
- **La víctima se elige de tu círculo** y el impacto se conecta con todo: robarle el auto al jefe cambia tu pega, tu relación con él y tu reputación.
- Quedan **antecedentes** que pesan después (trabajo, visas, arriendo).

### Cárcel

Un **módulo grande con mundo propio**: reglas, gente y mecánicas propias. Mientras estás preso cambian los módulos que puedes usar y cambia la escena 3D.

## Arquitectura C y el mapa por país

**Decisión definitiva de Isaias**, pensando en 20 a 100 países. El detalle técnico está en `docs/architecture.md`.

1. **Base de datos** con todo el contenido: países, comunas, carreras, eventos, precios, leyes, bancos.
2. **Página web con formularios** para llenar y revisar esos datos **sin programar**.
3. La página **genera paquetes** (los mismos paquetes JSON que ya usa el núcleo).
4. **El juego descarga** los paquetes y después **juega sin internet**.
5. Países nuevos y casas 3D llegan **como descargas**, que también pueden ser expansiones pagadas.

**Nombres propios de cada país (regla de Isaias, 22-11-2026):** lo que en Chile tiene un nombre conocido (Seguro de Cesantía, AFC, Fonasa, isapre, SII, DICOM) se llama así solo en el paquete de Chile. El núcleo usa un nombre general (por ejemplo, "seguro de desempleo") y cada país pone su nombre, su institución y sus reglas en su paquete y en sus textos, para que cambiarlos sea fácil al agregar un país.

**Se compra el país, y cada país trae algo que no existe en otro (regla de Isaias, 22-11-2026).** Si todos los países fueran iguales, nadie querría comprar uno nuevo. Por eso hay dos capas:

1. **La base, igual en todos lados:** los tipos de lugar (cine, mall, gimnasio, plaza, parque, café, bar) con sus acciones, y las piezas 3D armables. Se hace una vez y sirve para todos.
2. **El país, lo que lo hace distinto:** su cara (nombres, letreros, precios, cómo se ven las calles) y además lugares, acciones, eventos, momentos históricos, modalidades y al menos un minijuego que solo existen ahí, junto con sus leyes. Por ejemplo, Chile trae la feria libre, la fonda del 18 (que aparece en el mapa en septiembre) y el cerro San Cristóbal; Argentina, el asado en la quinta, la cancha del barrio y la milonga.

Las ciudades van dentro del país.

Cada país trae la misma forma con datos propios: 4 lugares (2 de clase baja, 1 media, 1 alta) y 9 viviendas en 3D; escala de notas, sistema de salud, puntaje bancario, 3 bancos y leyes; precios, salarios y datos reales con su fuente.

## Lo que sigue valiendo de los documentos anteriores

Todo lo que este documento no cambia sigue igual: el ritmo "rutina + momentos" (un momento detiene el tiempo solo si tiene persona o lugar con nombre y algo en juego), el horario de 14 bloques, lo que quiero, el error que vuelve, los capítulos del año, la regla de no repetir sin razón, y toda decisión que se pueda ver se ve en 3D. Los colores y la escena 3D modificable de `docs/archivo/diseno-app.md` siguen como referencia técnica hasta que se boceteen las pantallas nuevas.

## Para más adelante y próximos pasos

### Para más adelante

- Fama (preparada, apagada), talentos heredables, la mochila de cosas de la vida.
- Mercado e inversiones, MiTubo.
- Migración con mapa mundial.
- Estilos de íconos como compra cosmética (decidir con la monetización).
- Pantalla de inicio y Configuración.

### Próximos pasos

1. **Bocetos antes de programar** cada módulo, con opciones para que Isaias elija: los botones de avanzar ya están elegidos; siguen la ficha de persona, Estudios y Dinero.
2. Recién con bocetos aprobados se programa, un módulo por PR (ver la serie D en `docs/roadmap.md`).

## La casa viva (ideas 1 a 3 aprobadas el 27-12-2026)

Crítica de Isaias tras jugar: la gente del 3D estaba parada, "es solo una imagen que se puede mover en 360". Prueba en una sola escena, tu casa:

- **Cada persona hace algo que sale de su vida**, no de un dado: tú, lo que pusiste en tu horario; quien busca pega mira avisos en el celular; quien va al colegio hace tareas o juega; quien jubiló lee o ve tele; los adultos se turnan para cocinar. Cambia una vez al mes. Lo elige el núcleo (`HomeActivityRules`) y no cambia nada de la partida. Una actividad nueva lleva: su valor en `HomeActivity`, su postura en `PersonPoses.cs`, su lugar en `HomePeople.cs` y su frase `ui.casa.haciendo.*`.
- **Se toca a una persona** y sale una ventanita con su cara, lo que hace, cómo está contigo y hasta tres cosas para hacer juntos.
- **La luz sigue la estación** (`SeasonLight.cs`): sol alto en verano, dorado en otoño, bajo y pálido en invierno.
- Con "Menos movimiento" la gente queda quieta en su postura. Los movimientos son lentos y nada parpadea.

# Reglas para agentes de IA en MistakesLife

MistakesLife es un simulador de vida para celulares, hecho en Unity, que busca ser una "réplica de la vida real": semana a semana, con decisiones cuyas consecuencias aparecen años después. El dueño del proyecto (Isaias) dirige y revisa; los agentes programan. **Isaias tiene poca experiencia en C# y Unity**: todo lo que entregues debe poder entenderse leyendo el resumen del PR.

Fuentes de verdad (léelas antes de decisiones de diseño):
- Diseño: https://claude.ai/artifact/TLyFxfHXuytpZFXHUHY3B9
- Técnico: https://claude.ai/artifact/Rv74yh2pBA6kTHmLLQ7nSL
- Resumen local: `docs/architecture.md` y `docs/roadmap.md`
- Formato de eventos, semillas y lenguaje de condiciones: `docs/content-language.md` (actualízalo si agregas datos al lenguaje)
- **Diseño del juego (manda sobre cómo se juega y cómo se ve):** `docs/diseno-juego.md`, los acuerdos del 16-11-2026. Léelo antes de cualquier decisión de diseño y antes de tocar `unity/`. Ningún módulo nuevo se programa sin bocetos aprobados por Isaias.
- Documentos viejos de diseño (solo historia y referencia técnica de la escena 3D): `docs/archivo/`

## Mapa del repositorio

| Carpeta | Qué es |
|---|---|
| `core/MistakesLife.Core/` | Núcleo de simulación en C# puro (`netstandard2.1`, C# 9) |
| `core/MistakesLife.Core.Tests/` | Pruebas del núcleo (xUnit, `net8.0`) |
| `packs/` | Paquetes de contenido en JSON (base, países, carreras, ajustes, extras) |
| `tools/` | Consola de juego, simulador de vidas, exportador a Unity (usan el núcleo) |
| `unity/` | Proyecto de Unity (solo gráficos e interfaz) |
| `docs/` | Documentos que viven junto al código |

## Reglas de arquitectura (no negociables)

1. **El núcleo no conoce Unity.** Nada de `using UnityEngine` ni paquetes gráficos en `core/`. Solo `netstandard2.1` y C# 9: no uses características de C# 10+ (file-scoped namespaces, `record struct`, `required`, global usings, etc.).
2. **Las reglas de la vida viven en el núcleo; el contenido vive en los paquetes.** Si algo es propio de un país, una carrera o un evento, va en JSON, no en código. El código solo sabe *leer* y *aplicar* paquetes.
3. **Unity solo dibuja.** Ninguna lógica de simulación en `unity/`.
4. **Ciclo semanal fijo:** decisiones → sistemas → personajes → semillas → eventos → consecuencias. Cada sistema es un módulo independiente; agregar uno no obliga a tocar los demás.
5. **Azar reproducible.** Nunca uses `System.Random` suelto, `Guid.NewGuid()` ni `DateTime.Now` dentro de la simulación. Todo el azar sale del generador de la partida (a partir de su semilla), para que una vida se pueda repetir exacta.
6. **Identificadores estables.** Todo contenido tiene un id en minúsculas con puntos (`carrera.software.area.ciberseguridad`). Un id publicado nunca se renombra ni se reutiliza.
7. **Sin textos para el jugador en código ni en paquetes.** Usa claves (`opcion.reconocer_error`); las frases van en tablas de idioma. Idiomas de inicio: español (variantes de Chile y Argentina), inglés, portugués de Brasil.
8. **Guardado versionado.** Si cambias cómo se guarda una partida, sube `CoreInfo.SaveFormatVersion` y agrega su migración en `core/MistakesLife.Core/Saving/SaveMigrations.cs`. Si agregas un dato al personaje o al mundo, guárdalo también en `Saving/WorldWriter.cs` y `Saving/WorldReader.cs` (la prueba `DatosNuevosDelPersonajeODelMundo_ObliganARevisarElGuardado` te lo recuerda).
9. **Primero local, después nube.** El juego funciona completo sin internet.
10. **Toda decisión que se pueda ver, se ve en 3D.** Si agregas algo al juego (un sistema, un evento, una marca) que se pueda mostrar con un objeto en la escena 3D, agrégale su objeto: una línea en `packs/*/scene/*.json` con su condición y su forma en `unity/.../SceneObjectBuilder.cs` (ver "Objetos de la escena" en `docs/content-language.md`). Así la escena se mantiene viva con las decisiones del jugador. Además, **la escena sigue lo que le pasa al jugador** (regla de Isaias del 22-11-2026): cuando un momento detiene el tiempo, se ve el lugar donde ocurre con esa persona; todo momento nuevo dice dónde pasa y con quién (ver "La escena sigue lo que te pasa" en `docs/diseno-juego.md`).
11. **Todo el 3D nuevo se hace con Blender** (regla de Isaias del 22-11-2026). Cada objeto, lugar o persona nueva se modela con un script de Python en `tools/blender/modelos/<id>.py` y se exporta con `python tools/blender/armar_modelos.py <id>` a `unity/Assets/MistakesLife/Resources/Modelos/<id>.fbx` (ver `tools/blender/README.md`). Estilo realismo suave y medidas reales. No agregues formas nuevas hechas con cajas en `SceneObjectBuilder.cs` salvo como reserva mínima (ver "Todo el 3D se hace con Blender" en `docs/diseno-juego.md`).

12. **Todo se conecta** (pedido de Isaias del 29-11-2026). Nada de lo que le pasa al jugador queda encerrado en su módulo: todo PR que agrega un módulo, un momento o una línea del diario responde en su resumen la lista de verificación de `docs/conexiones.md` (cómo lo empieza el jugador, cómo se entera en la vida real: correo, Mensajito o en persona, dónde pasa y con quién, si se ve en 3D, si deja recuerdo, qué le cambia, si lo nota su gente). La prueba `ConnectionTests` falla si un momento nuevo no tiene `"lugar"` o si una línea nueva del diario no llega a ningún correo, mensaje ni capítulo; los huecos viejos están en `docs/conexiones-pendientes.json` y esa lista solo se achica.

## Convenciones de código

- **El juego es accesible para todos, sin importar enfermedades o discapacidades** (regla de Isaias del 29-11-2026): buen contraste, el color nunca solo, la letra a mano solo en frases cortas, nada que dependa solo del sonido, nada que parpadee, todo lo tocable del tamaño de un botón y nada que exija rapidez sin otra forma. Ver "Accesible para todos" en `docs/diseno-juego.md`.
- **Toda pantalla con vida; dentro de una app, se vive como la app** (regla de Isaias del 07-12-2026): el ejemplo modelo es el boceto de Arrendarla (https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL). Nunca pantallas de solo texto sin separación: bloques con una idea cada uno, personas con cara, plata con recibo y timbre, cajas que se comparan, 3D y una decisión a la vez (carta que se desliza + botones). Si pasa en una app, la pantalla es esa app con su logo (`Pieces.AppTopBar`, `AppLogos.cs`); el nombre de la app solo va bajo su ícono del celular. Piezas en `unity/.../Scripts/Pieces.Apps.cs`. Ver "Vida en las pantallas" en `docs/diseno-juego.md`.
- **La pantalla queda igual al boceto aprobado** (regla de Isaias del 27-12-2026): antes de decir que una pantalla está lista, pon cada boceto al lado de su captura (tamaños, letras, colores, íconos, qué cabe sin deslizar) y corrige lo que quedó distinto. Lo que cambie a propósito se dice en el PR con su razón. Nunca digas "quedó como el boceto" sin haberlos puesto juntos.
- **La vida está en los módulos; las decisiones son su consecuencia** (ley de Isaias del 11-12-2026): el protagonismo es interactuar con tu gente, las apps, la casa y la pega; los cuadros de decisión (momentos y cartas) nacen de lo que el jugador hizo en un módulo o de algo del mundo, nunca sueltos. Pocas, importantes y nuevas: al detenerse salen 1-3 por semana, 3-6 por mes o 10-16 por año; lo chico lo decide la costumbre. No repetir: mide paradas y repeticiones con el simulador. Ver "La vida está en los módulos" en `docs/diseno-juego.md`.
- **Toda acción va con su ícono** (regla de Isaias del 27-12-2026): nada que el jugador pueda hacer o pedir queda como puro texto, porque cuesta leerlo y entender qué significa. Todo `a_pedido` lleva `"icono"` (un dibujo `accion.*` de `Icons.cs`; la prueba `TodoLoQueElJugadorPuedePedir_TraeUnDibujoQueExiste` lo revisa) y los botones y filas de acción de Unity lo muestran. Las empresas no llevan logo ni iniciales: llevan el dibujo de su rubro.
- **Toda pantalla se compara con su boceto antes de darla por lista** (regla de Isaias del 28-12-2026): pon cada boceto al lado de su captura, corrige lo que no calza y muéstrale a Isaias las comparaciones con lo que quedó distinto y por qué. Una pantalla programada que nadie vio en captura no está lista.
- **Todo boceto trae ideas de otros juegos y plataformas** (regla de Isaias del 03-12-2026): al hacer bocetos de una pantalla nueva o retocar una pantalla, agrega ideas numeradas tomadas de la mecánica de otros juegos de vida y de gestión y de apps reales, para que Isaias elija. El movimiento de las piezas va con `unity/.../Scripts/Moves.cs` (corto, una sola vez, nunca parpadea, se puede apagar). Ver "Vida en las pantallas" en `docs/diseno-juego.md`.
- Identificadores de C# en inglés (`Character`, `WeekCycle`); comentarios y documentación en español.
- Ids y claves de contenido en español, como en los documentos (`carrera.`, `evento.`, `semilla.`, `dilema.`).
- Un tipo público por archivo; nombre de archivo = nombre del tipo.
- `Nullable` activado y advertencias tratadas como errores.
- Prefiere código simple y legible a código ingenioso.
- **Ninguna pantalla de Unity escribe un color ni un tamaño de letra propio** (pedido de Isaias del 28-11-2026, para poder rediseñar el juego después): los colores de la interfaz van con nombre en `unity/.../Scripts/Theme.cs`, los tamaños de letra en `TextSize.cs` y las letras en `Fonts.cs`. Si una pantalla necesita un color o un tamaño nuevo, se agrega ahí con un nombre según para qué se usa. La identidad visual (cuatro colores con trabajo, tres letras, una forma de botón) está en "Identidad visual" de `docs/diseno-juego.md`: respétala en toda pantalla nueva. Las pantallas se arman con las piezas comunes de `unity/.../Scripts/Pieces.cs` (botón, cabecera, fila, ficha de expediente, timbre, franja, foto); no copies una pieza dentro de una pantalla: si falta una, se agrega en `Pieces.cs`.

## Pruebas (obligatorias)

- Todo cambio en `core/` trae sus pruebas en `core/MistakesLife.Core.Tests/`.
- Nombres de pruebas que describan el comportamiento: `Semilla_ConTestigoEnEmpresa_DespiertaEnEntrevista`.
- Para verificar antes de proponer un cambio (todas menos las de muchas vidas, que corren en GitHub):

```bash
dotnet test MistakesLife.sln --filter "Tipo!=MuchasVidas"
```

- Mientras trabajas, las rápidas bastan: `dotnet test MistakesLife.sln --filter "Tipo!=MuchasVidas"`. Las de muchas vidas (marcadas con `[Trait(TestKinds.Name, TestKinds.ManyLives)]`) juegan cientos de vidas para revisar el equilibrio y tardan más de 20 minutos: **no las corras en el computador** (acuerdo con Isaias del 22-11-2026). Corren solas en GitHub en su propia fila, "Pruebas de muchas vidas"; revisa esa fila en el PR y, si falla, arréglala antes de que se una. Una prueba nueva que juegue cientos de vidas lleva esa marca.

- Todo JSON en `packs/` debe ser válido (la integración continua lo revisa).
- Para armar una partida usa siempre `LifeSession` (núcleo): registra los sistemas en el orden correcto. No armes el `WeekCycle` a mano en herramientas ni en Unity.
- El núcleo compilado y el archivo de paquetes de Unity (`MistakesLife.Core.dll`, `packs.bundle.json`) **no se guardan en git**: GitHub los arma para el APK y las capturas, y Unity los arma solo al abrirse. Para verlos al día en Unity local: `dotnet run --project tools/MistakesLife.UnityExport`. No los agregues a un commit.
- Varios hilos trabajan a la vez: sigue `docs/trabajo-en-paralelo.md` (ramas cortas, ponerse al día con `main`, dueños por carpeta).
- Para probar el juego a mano: `dotnet run --project tools/MistakesLife.Console -- <número de partida>`.
- Después de cambiar contenido, revisa el equilibrio: `dotnet run --project tools/MistakesLife.Simulator -- 200 25` (ningún evento debe faltar ni repetirse sin parar; 200 vidas tardan cerca de un minuto. Un evento muy raro puede no salir en 200 vidas: antes de arreglarlo, revisa si sale con más vidas).

## Cómo entregar el trabajo

- Una tarea = una rama = un pull request pequeño, con un criterio de éxito comprobable.
- El resumen del PR va **en español y en lenguaje simple**: qué cambió, por qué, cómo se comprueba y qué debe hacer Isaias (si algo).
- Actualiza `docs/roadmap.md` cuando una tarea avanza.
- No mezcles en un PR cambios que no pidió la tarea.

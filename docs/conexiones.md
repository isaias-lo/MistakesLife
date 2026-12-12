# Que los módulos se conecten

Pedido de Isaias del 29-11-2026: jugando se dio cuenta de que no había un portal para buscar trabajo, y teme que otras cosas importantes no estén conectadas (con el correo, con Mensajito, con la escena). En la vida real nada pasa encerrado: si te aprueban un crédito te llega un correo del banco, si se muere alguien tu gente te escribe, si te despiden lo sabe tu familia. Este documento dice cómo se revisa eso en cada cambio, para que no dependa de que Isaias lo note jugando.

Hay tres partes:

1. **Una lista de verificación** que responde todo PR que agrega o cambia un módulo, un evento o una línea del diario.
2. **Una prueba automática** (`ConnectionTests`) que falla si algo nuevo queda sin conectar.
3. **El mapa de conexiones** de lo que ya existe, con sus huecos, que se revisa cada cierto tiempo.

## 1. Lista de verificación (todo PR de un módulo o de contenido nuevo)

Para cada cosa nueva que le pasa al jugador, el PR responde estas preguntas en su resumen. Si la respuesta es "no", dice por qué (por ejemplo: "en la vida real esto no llega por correo").

| # | Pregunta | Cómo se conecta en el juego |
|---|---|---|
| 1 | **¿Cómo lo empieza el jugador?** ¿Puede buscarlo él, o solo le llega? Si en la vida real uno lo busca (trabajo, médico, arriendo, crédito), tiene que haber una acción o un lugar para hacerlo. | Acción en `acciones/`, lugar del mapa, botón en su sección |
| 2 | **¿Cómo se entera en la vida real?** En persona, por correo, por mensaje, por el diario o por una llamada. | Correo (`mail/`, `al_anotar`), Mensajito (`chats/`, `al_anotar`), momento, noticia (`news/`); llamada del celular (`JobCallRules`, por ahora solo de las empresas del portal) |
| 3 | **¿Dónde pasa y con quién?** | `"lugar"` y `"con"` del momento (la escena lo sigue) |
| 4 | **¿Se ve en 3D?** Si deja algo que se puede ver (un papel, una foto, un mueble, una persona nueva). | Objeto en `scene/` con su modelo de Blender |
| 5 | **¿Deja recuerdo?** ¿Es de lo que marca el año? | Línea del diario (`diario('...')`) y, si pesa, capítulo (`chapters/`) |
| 6 | **¿Qué le cambia a la vida?** Plata, salud, energía, tardes libres, relaciones con gente con nombre. | Efectos del evento; movimientos del banco con su descripción |
| 7 | **¿Lo nota tu gente?** ¿Alguien te escribe, te pregunta, te felicita o se enoja? | Mensajito por la línea del diario; momento con `"con"` |
| 8 | **¿Vuelve después?** ¿Tiene consecuencia años más tarde? | Semilla con testigo (`seeds/`) |
| 9 | **¿Dónde lo revisa el jugador?** En su sección (Dinero, Salud, Estudios...) y, si existe en la vida real, en una app del celular. | Presentador y pantalla; app en `apps/` |

La regla de siempre manda sobre la lista: nada se inventa. No se agrega un correo o un mensaje porque sí; se agrega porque en la vida real ese aviso llega.

## 2. Lo que revisa la prueba sola

`core/MistakesLife.Core.Tests/ConnectionTests.cs` corre con las pruebas rápidas y falla si:

- **Un momento nuevo no dice dónde pasa** (`"lugar"`). Sin lugar, la escena 3D no lo puede mostrar ("La escena sigue lo que te pasa" en `docs/diseno-juego.md`).
- **Una línea nueva del diario no llega a ningún lado**: ningún correo, mensaje de Mensajito ni capítulo la escucha. Si de verdad es solo un recuerdo (una anécdota que nadie más comenta), se anota con el porqué en `diario_solo_recuerdo_a_proposito` de `docs/conexiones-pendientes.json`.

Los huecos que ya existían el 29-11-2026 están en `docs/conexiones-pendientes.json`. **Esa lista solo se achica**: nada nuevo entra a las listas de pendientes (la prueba tiene un tope que solo baja), y cuando se arregla un hueco la prueba pide sacarlo de la lista. Así la deuda vieja queda a la vista y no crece.

Lo que la prueba no puede ver (si el jugador puede empezar algo solo, si tiene sentido que tu mamá te escriba) lo cubre la lista de verificación.

## 3. Revisión periódica

Al cerrar cada serie (D7, D8...) o una vez al mes, un agente vuelve a armar el mapa de abajo: cuenta por módulo los momentos, cuántos tienen lugar, cuántas líneas del diario llegan al correo, a Mensajito o a un capítulo, y qué apps del celular hacen algo. Compara con la vez anterior y le manda a Isaias los huecos nuevos o los que más pesan, con opciones. No arregla los grandes sin su visto bueno.

## 4. Mapa de conexiones (29-11-2026)

Cuenta hecha sobre los paquetes de `main` del 29-11-2026: 542 momentos en total, 323 sin lugar (60 %); 414 líneas del diario, 228 que no llegaban a ningún correo, mensaje ni capítulo (55 %). Ese mismo día se arreglaron 23 (correos del banco y reacciones de tu gente) después 9 avisos chicos (roomie, renuncia, finiquito, negocio) y 4 de la pega: quedan 192. El 30-11, 82 momentos de la pega ganaron su lugar: quedan 241 sin lugar.

| Módulo | Cómo lo empieza el jugador | Correo | Mensajito | Escena 3D | Diario y capítulo | Huecos principales |
|---|---|---|---|---|---|---|
| Buscar trabajo | Solo llega: eventos o pedirle a un conocido. **No hay portal ni botón para postular.** | Sí (llamado, rechazo, contrato) | No (y no hay llamadas: en la vida real te llaman para la entrevista) | No (8 momentos sin lugar) | Sin capítulo | Portal de empleo con entrevista (lo diseña el hilo de pantallas); la ropa de entrevista y las cartas no se ven |
| La pega | Acciones (aumento, renunciar, iniciativas) | Sí: liquidación, ascenso, despido, renuncia y finiquito (primer día no) | Sí: tu jefa te escribe por la tarea atrasada o con errores y por el ascenso pedido; un colega en tu último día | Sí: desde el 30-11 las tareas del mes y los momentos de cada área muestran tu pega con tu jefa o tu equipo | 27 líneas de la pega sin aviso | La jefa no avisa por correo las tareas nuevas |
| Oficios (garzón, vendedor, maestro) | Eventos | No | No | Sí (28 de 31 momentos con lugar) | Sin capítulo en la mayoría | Despido y amonestación sin aviso |
| Colegio | Llega solo (calendario) | No (está bien de niño) | No | Sí (todos con lugar) | Capítulos sí; talleres y centro de alumnos no | Grupo del curso por Mensajito desde los 12; comunicaciones a los papás |
| Universidad y PAES | Acción y eventos | Sí (admisión, ramo reprobado, titulación, inscripción) | No | Sí (todos con lugar) | Semestre aprobado, tesis y electivos sin aviso | Grupo de la sección por Mensajito; aviso de la defensa de tesis |
| Dinero y banco | Pantalla del banco (abrir cuenta, crédito, tarjeta, ahorro); en Argentina también al entrar a un laburo en blanco (cuenta sueldo, D7b-1d-1) | Sí (desde el 29-11: cuenta abierta, rechazos, crédito y tarjeta aprobados, pago mínimo, meta de ahorro, depósito vencido, cuentas vencidas; en Argentina los mismos correos en voseo desde D7b-1d-1; desde D15-3h2 la compañía de celular y la de internet confirman por correo el cambio de plan que pides en Tu presupuesto) | No | Sí (libreta, certificado) | Sí | Deuda castigada sin aviso |
| Negocio propio | Eventos | No | Sí (un amigo al abrir y al cerrar, tu socio en el mejor mes) | Sí (negocio) | Sí | Aviso del SII: solo cuando el juego sepa si el negocio está formalizado (hoy no lo sabe, y muchos microemprendimientos en Chile no lo están) |
| Tu gente | Ficha de la persona (conversar, invitar, pedir ayuda) | No | Sí (iniciativas, cumpleaños, nacimientos) | A medias (los 12 momentos de relaciones no tienen lugar) | Sí | Desde el 29-11 te escriben tu mamá, tu papá, tu pareja y tus amigos por el ascenso, el despido, el título, el trabajo nuevo y la casa nueva. |
| Pareja | Ficha (cita, pololeo, vivir juntos) | No | A medias (cumpleaños, pésame, ascenso, despido, título, trabajo nuevo) | A medias (5 de 11 momentos con lugar) | Sí | Los futuros juntos sin aviso |
| Duelo | Llega solo | No | Sí (pésame por mamá, papá, pareja e hijos; desde el 29-11 también un amigo después del velorio, y tu mamá al año) | Sí (vela) pero los momentos no tienen lugar | 2 líneas sin aviso | El velorio no se ve |
| Dónde vives y roomies | Pantalla Dónde vives (avisos, arrendar) | A medias: arriendo y contrato sí; garantía y mudanza no | Sí: responder aviso y el roomie que no paga | Sí (calle, interiores) | 5 líneas de roomies y 4 de vivienda sin aviso | La junta de vecinos tiene su grupo |
| Comprar casa (D7b) | App Mi Techo del celular (avisos de venta, desde D7b-1a); en Argentina, Mudate (D7b-1d-2) | Sí: cada banco contesta la preaprobación por correo con el motivo (D7b-1c); en Argentina, los tres bancos del crédito UVA también (D7b-1d-3); si le pides a tu pareja que firme el crédito contigo, te contesta por Mensajito si acepta o no, y el banco te dice por correo si lo que revisó de tu pareja no alcanzó (D7b-1d-4); el banco manda por correo la tasación, buena o baja (D7b-2a-1); el "INSCRITO" del Conservador llega por correo con foja y número (D7b-2a-2); tu arrendador te contesta por correo cuando le avisas que te vas (D7b-2a-3); en Argentina el banco manda la tasación y la escribanía te escribe con la escritura firmada (D7b-2b-1) | Sí: el corredor confirma la visita y avisa si el dueño aceptó tu oferta (desde D7b-1b); tu mamá o tu papá contesta si te ayuda con el pie (D7b-1c2); el corredor avisa por Mensajito la promesa firmada, lo que contestaron los dueños a tu cláusula o a la rebaja, y lo que salió en los títulos (D7b-2a-1); el corredor avisa una semana antes de que venza la promesa, cuando firmas y si se corre la firma; al inscribir te escriben tu mamá y tu pareja (D7b-2a-2); el corredor te recuerda avisarle al arrendador, y con las llaves y la mudanza te escriben tu mamá y tu pareja (D7b-2a-3); el corredor te escribe si denunciaste al falso dueño, si la estafa salió en los títulos o si te cobraron la deuda de gastos comunes, y tu mamá si apareció humedad o ruido al mudarte (D7b-2a-4); en Argentina la inmobiliaria te cuenta si el vendedor está inhibido (D7b-2b-1); si denunciaste al falso dueño o si el escribano descubrió la estafa en la reserva (D7b-2b-2) | Sí (foto 3D de cada aviso; la visita es un momento dentro de la casa en 3D con el corredor y tu pareja, D7b-1b; la promesa es un momento en la notaría en 3D con el corredor, y la tasación baja y los títulos pasan en tu casa, D7b-2a-1; la firma de la escritura es un momento en la notaría con el corredor, D7b-2a-2; las llaves son un momento en tu casa vacía con el corredor, y al mudarte tu casa 3D es la que compraste, con las llaves y la escritura sobre la mesa, D7b-2a-3; la vuelta al barrio es un momento en la casa 3D con el vecino, y el certificado de dominio llega en la notaría, D7b-2a-4; en Argentina la reserva es en la propiedad con la inmobiliaria, la escritura en la escribanía y las llaves en la casa ese mismo día, D7b-2b-1; la vuelta al barrio es un momento en la propiedad con el vecino, D7b-2b-2) | Sí: la inscripción queda como capítulo del año ("El año en que la casa quedó a mi nombre") y en "Tus papeles" de Mis trámites (D7b-2a-2); las llaves titulan el año ("El año en que recibí las llaves de mi casa"), con la foto de la casa vacía (D7b-2a-3) | Tu pareja va a la visita y opina (D7b-1b); tu mamá o tu papá te ayuda con el pie si puede, y te quiere más o menos según cómo le contestas (D7b-1c2); tu gente se entera al inscribir; tu pareja y tus hijos se cambian contigo, y conoces a tus vecinos nuevos (D7b-2a-3); el vecino al que le preguntaste por la casa pasa a ser tu vecino al mudarte (D7b-2a-4) |
| Salud | Eventos (todavía sin botón de ir al médico; lo trae D8) | Sí (Fonasa, isapre, bono) | No | No (6 momentos sin lugar) | Sin capítulo | Lo trae D8: Cesfam en 3D, ficha y exámenes por correo |
| Juzgados | Eventos y la carpeta del juzgado | Sí (causa, sentencias, remate) | No | Sí (carta, sello, foto) | Acuerdos, absoluciones y cuidado personal sin aviso | Correo del Poder Judicial al cerrar cada causa |
| Noticias | Llegan solas (diario mural) | No | No | Sí (4 objetos) | Algunas | No existe "Lo que se dice de ti" (chismes de tu gente), aprobado en el diseño |
| Celular y apps | Acción (comprar, instalar) | Sí | Sí | Sí (celular se ilumina) | Sí | Desde el 30-11, Instante funciona en el núcleo: lo que te pasa deja una foto para subir, tu gente le da me gusta y tu huella muestra lo que vería una empresa; desde el 02-12 esa huella baja la probabilidad de que te llamen a una entrevista (70 % de las empresas revisa las redes). Desde el 01-12, Flechazo funciona: perfiles de tu ciudad, match, conversación en la app y la primera cita como momento en el café, el bar o el parque; después te escribe por Mensajito y sigue en Tu gente. Desde el 04-12, Mercado funciona: la bolsa con empresas que son empresas del mundo (donde trabaja tu gente y puedes trabajar tú), comprar y vender desde tu cuenta del banco, dividendos con correo e impuesto en la declaración; desde el 05-12 los hechos de las empresas llegan por correo a sus accionistas y el desplome de la bolsa es un momento en tu pieza que tu gente comenta por Mensajito; quien trabaja en una empresa de la bolsa te puede contar lo que viene (y un amigo pasarte un rumor), y si lo usas la CMF te puede multar, con oficio y multa por correo; si trabajas en una empresa de la bolsa, sus malos resultados traen un rumor de recorte en la pega (y semanas después la lista) y los buenos un bono. Desde el 11-12, MiTubo funciona en su parte gratis: tu gente tiene canal y sube videos que ves en la portada con su cara; me gusta, suscribirte, comentar, compartir por Mensajito y apoyar con plata le cambian lo que siente por ti, y te contesta tu comentario. **Sonar existe solo de nombre** |
| Tu historia | Llega sola | — | — | — | 162 líneas con capítulo | — |

### Huecos ya conocidos

- **Portal de empleo**: existe desde D15-3d (Vacante/Laburo en el celular; el descarte llega por correo). Desde D15-3e el llamado es una llamada al celular con mini entrevista de tres preguntas y la oferta en la misma llamada; si no contestas, llega un correo y puedes devolverla. Desde D15-3f, los avisos que piden experiencia o título citan a la oficina (correo de citación, sala de reuniones 3D en Blender con quien sería tu jefa o jefe, pretensión de renta) y la oferta llega en persona en empresas chicas o como carta oferta por correo en las grandes; quien te entrevistó queda de jefatura si aceptas.
- **Llamadas entrantes** en el celular: existen desde D15-3e (pantalla escrita, sin voz ni apuro, y la app Llamadas con el historial), por ahora solo para las empresas del portal. En la vida real también te llaman para una urgencia o una mala noticia (un accidente, el hospital): se pueden sumar con el mismo `JobCallRules`/app Llamadas.
- **Salud**: lo cubre D8 (hilo "Seguir con el plan D8").

## 5. Cómo se arregla un hueco

1. Se conecta lo que corresponde (lugar, correo, mensaje, capítulo, objeto 3D), con datos reales.
2. Se saca el id de `docs/conexiones-pendientes.json` y se baja el tope en `ConnectionTests.cs` en lo mismo que se sacó.
3. Se actualiza la fila del mapa de arriba.

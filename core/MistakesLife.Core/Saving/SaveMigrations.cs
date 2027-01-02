using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace MistakesLife.Core.Saving
{
    /// <summary>
    /// Pasos para adaptar partidas guardadas con un formato viejo al formato actual.
    /// Regla: cada vez que cambia lo que se guarda, se sube
    /// <see cref="CoreInfo.SaveFormatVersion"/> y se agrega aquí un paso que lleva
    /// un guardado de la versión anterior a la nueva (por ejemplo, poner un valor
    /// por defecto a un dato nuevo). Así las partidas viejas nunca se pierden.
    /// </summary>
    internal static class SaveMigrations
    {
        /// <summary>
        /// Pasos por versión de origen: el paso con clave N convierte un guardado
        /// de la versión N en uno de la versión N + 1.
        /// </summary>
        private static readonly IReadOnlyDictionary<int, Action<JObject>> Steps = new Dictionary<int, Action<JObject>>
        {
            // 1 → 2: aparecen los meses cotizados. Las partidas viejas no los
            // contaron, así que parten en 0. El fondo de pensión ya ahorrado no
            // cambia: solo se pierde el conteo de meses anteriores.
            [1] = save =>
            {
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    character["contributedMonths"] ??= 0;
                }
            },

            // 2 → 3: aparecen las relaciones (cariño, confianza, respeto, rencor y
            // lazos). Las partidas viejas no tenían ninguna guardada: todos parten
            // con lo que corresponde a su lazo familiar, sin amigos ni rivales.
            [2] = save =>
            {
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    character["relationships"] ??= new JArray();
                }
            },

            // 3 → 4: aparecen las áreas, los cargos y el desempeño. Los trabajos
            // guardados antes no tenían área ni cargo: siguen igual (sin escalera) y
            // con desempeño normal; el próximo trabajo de su carrera ya tendrá cargo.
            [3] = save =>
            {
                foreach (JObject job in save.SelectTokens("world.characters[*].job").OfType<JObject>())
                {
                    job["performance"] ??= Economy.Job.StartingPerformance;
                    job["monthsInPosition"] ??= 0;
                }
            },

            // 4 → 5: aparece volver al pasado. Las partidas viejas no tienen fotos
            // del mundo: reciben las cargas de una partida nueva y la primera foto
            // se saca apenas se sigue jugando (el inicio de la etapa en que van).
            [4] = save =>
            {
                save["timeMachine"] ??= new JObject { ["charges"] = Game.TimeMachine.StartingCharges };
            },

            // 5 → 6: aparecen las empresas. Los trabajos guardados antes no tenían
            // empresa: siguen igual (sin tope de cargo ni sueldo por tamaño) y el
            // próximo trabajo de su carrera ya llega a una empresa. Las fotos del
            // mundo guardadas adentro se convierten solas al volver a ellas.
            [5] = save =>
            {
                if (save["world"] is JObject world)
                {
                    world["companies"] ??= new JArray();
                    world["nextCompanyId"] ??= 1;
                }
            },

            // 6 → 7: aparece la jubilación de reparto (Argentina), con el sueldo
            // promedio de los últimos años. Hasta ahora solo se jugaba en Chile, que
            // no la usa: todos parten en 0.
            [6] = save =>
            {
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    character["pensionSalaryBase"] ??= 0;
                }
            },

            // 7 → 8: el arriendo sale de un contrato que eligió el jugador (antes era
            // un gasto fijo con las marcas vive_independiente y arrienda_pieza). Quien
            // vivía por su cuenta recibe su contrato (pieza o departamento) sin
            // garantía; el arriendo toma el precio de su comuna el primer mes.
            [7] = save =>
            {
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    if (!(character["flags"] is JArray flags))
                    {
                        continue;
                    }

                    bool room = flags.Any(f => (string?)f == "arrienda_pieza");
                    foreach (JToken old in flags.Where(f => (string?)f == "arrienda_pieza").ToList())
                    {
                        old.Remove();
                    }

                    if (character["lease"] == null && flags.Any(f => (string?)f == Economy.HousingRules.LivesOnOwnFlag) && character["communeId"] != null)
                    {
                        character["lease"] = new JObject
                        {
                            ["typeId"] = room ? "vivienda.pieza" : "vivienda.departamento",
                            ["communeId"] = character["communeId"],
                            ["baseRent"] = 0,
                            ["adjustedPriceIndex"] = 1,
                            ["monthsSinceAdjustment"] = 0,
                            ["monthsLeft"] = 12,
                            ["deposit"] = 0,
                        };
                    }
                }
            },

            // 8 → 9: aparece la búsqueda de trabajo. Las partidas viejas no tenían
            // ninguna: quien estaba buscando ("buscando_trabajo") elige ahora qué y
            // cómo buscar con los eventos, como alguien que recién empieza.
            [8] = save => { },

            // 9 → 10: aparecen las noticias del mundo (temblores, temporales, crisis,
            // elecciones). Las partidas viejas no tenían ninguna: el diario de
            // noticias empieza vacío y se llena desde la semana siguiente.
            [9] = save =>
            {
                if (save["world"] is JObject world)
                {
                    world["news"] ??= new JArray();
                }
            },

            // 10 → 11: la comida deja de ser un monto fijo y sale de la compra que
            // elige el jugador. Quien ya vivía por su cuenta sigue con la canasta
            // básica (lo mínimo para comer bien) hasta que decida otra.
            [10] = save =>
            {
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    if (character["groceryBasketId"] == null && character["flags"] is JArray flags
                        && flags.Any(f => (string?)f == Economy.HousingRules.LivesOnOwnFlag))
                    {
                        character["groceryBasketId"] = "compra.basica";
                    }
                }
            },

            // 11 → 12: aparecen el celular y el correo. En las partidas viejas nadie
            // tiene: los eventos se los dan (los papás, comprarlo, crear el correo).
            [11] = save => { },

            // 12 → 13: aparecen los servicios que contrata el jugador, y el plan del
            // celular deja de ser un monto fijo. Las partidas viejas no tenían
            // ninguno: el jugador elige su plan con los eventos, como alguien que recién empieza.
            [12] = save => { },

            // 13 → 14: llegan los juzgados (causas judiciales) y la unión civil de cada
            // persona (casada o con unión civil). Los guardados viejos no tienen causas y
            // nadie estaba unido ante la ley.
            [13] = save =>
            {
                if (save["world"] is JObject world)
                {
                    world["courtCases"] ??= new JArray();
                }
            },

            // 14 → 15: aparece con quién viven los hijos de papás separados (el cuidado
            // personal): las partidas viejas no lo habían decidido. Y el monto de las
            // causas pasa a guardarse en dinero de los paquetes (para que una
            // pensión se reajuste con los precios): se divide por el índice de precios
            // del país donde vive el dueño de la causa.
            [14] = save =>
            {
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    character["livesWithId"] ??= JValue.CreateNull();
                    character["sharedCustody"] ??= false;
                }

                foreach (JObject courtCase in save.SelectTokens("world.courtCases[*]").OfType<JObject>())
                {
                    int owner = courtCase.Value<int?>("ownerId") ?? 0;
                    string? country = save.SelectTokens("world.characters[*]").OfType<JObject>()
                        .FirstOrDefault(c => c.Value<int?>("id") == owner)?.Value<string?>("countryId");
                    double index = save.SelectTokens("world.economies[*]").OfType<JObject>()
                        .FirstOrDefault(e => e.Value<string?>("countryId") == country)?.Value<double?>("priceIndex") ?? 1;
                    if (index > 0)
                    {
                        courtCase["amount"] = (courtCase.Value<decimal?>("amount") ?? 0) / (decimal)index;
                    }
                }
            },

            // 15 → 16: aparecen la antigüedad en el trabajo, el último trabajo que dejó y
            // la herencia pendiente de trámite. Las partidas viejas no contaron la
            // antigüedad: se toma la del cargo (lo más parecido que había); no recuerdan su
            // último trabajo ni tienen herencias pendientes.
            [15] = save =>
            {
                foreach (JObject job in save.SelectTokens("world.characters[*].job").OfType<JObject>())
                {
                    job["monthsInJob"] ??= job.Value<int?>("monthsInPosition") ?? 0;
                }

                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    character["lastJob"] ??= JValue.CreateNull();
                    character["pendingInheritance"] ??= 0;
                }
            },

            // 16 → 17: aparece Mensajito (las conversaciones con la gente de la vida del
            // jugador). En las partidas viejas nadie tiene chats: empiezan la próxima
            // semana, sin mensajes por cosas de antes.
            [16] = save => { },

            // 17 → 18: en Mensajito el jugador puede escribir primero. En las partidas viejas no
            // le había escrito a nadie: ningún chat espera respuesta suya.
            [17] = save => { },

            // 18 → 19: aparece el horario (qué hace el jugador cada tarde y noche). En las
            // partidas viejas nadie tiene uno: la próxima semana se le sugiere uno y se
            // detiene el tiempo para que lo arme.
            [18] = save => { },

            // Versión 19 → 20: un evento pendiente puede pasar con alguien (PersonId).
            // En partidas viejas ningún evento pendiente tiene persona: no hay nada que cambiar.
            [19] = save => { },

            // Versión 20 → 21: reglas propias y lo que quiero. Las partidas viejas no tienen
            // ninguna: las listas quedan vacías y los deseos nacen con la etapa que sigue.
            [20] = save => { },

            // Versión 21 → 22: el curso del colegio. En partidas viejas nadie tiene curso:
            // se arma la próxima semana de clases, con los amigos de su edad adentro.
            [21] = save => { },

            // Versión 22 → 23: las notas del colegio. En partidas viejas nadie tiene notas:
            // empiezan a llegar la próxima semana de clases.
            [22] = save => { },

            // Versión 23 → 24: ya no se escriben los valores que son los de siempre (0, false).
            // Los guardados viejos los traen escritos y se leen igual: no hay nada que cambiar.
            [23] = save => { },

            // Versión 24 → 25: cada semilla recuerda de dónde viene. Las semillas viejas no lo
            // saben: simplemente no muestran "Esto viene de acá".
            [24] = save => { },

            // Versión 25 → 26: notas en la universidad, el CFT y el instituto. Quien ya estudiaba
            // tiene sus semestres aprobados "con notas": las notas llegan desde el próximo.
            [25] = save =>
            {
                foreach (JToken studies in save.SelectTokens("$..Studies").ToList())
                {
                    if (studies is JObject s && s["CompletedSemesters"] != null)
                    {
                        s["GradedSemesters"] = s["CompletedSemesters"];
                    }
                }
            },

            // 26 → 27: semestres cursados (aprobados o no). En un guardado viejo, lo mejor
            // que se sabe es cuántos aprobó.
            [26] = save =>
            {
                foreach (JToken studies in save.SelectTokens("$..Studies").ToList())
                {
                    if (studies is JObject s && s["CompletedSemesters"] != null)
                    {
                        s["SemestersTaken"] = s["CompletedSemesters"];
                    }
                }
            },

            // 27 → 28: cada evento vivido guarda con quién fue (PersonId). Los viejos no lo
            // saben: quedan sin persona.
            [27] = save => { },
            // 28 → 29: el equipo del trabajo (se arma solo la próxima semana).
            [28] = save => { },
            // 29 → 30: la meta, las amonestaciones y lo variable de los oficios (todo parte en cero).
            [29] = save => { },
            // 30 → 31: los días de vacaciones legales de cada trabajo (parten en cero y se ganan mes a mes) y el último día de quien renunció con aviso (nadie).
            [30] = save => { },
            // 31 → 32: con quién comparte el arriendo y a quiénes recomendó en su equipo (nadie todavía).
            [31] = save => { },
            // 32 → 33: el negocio con un socio (nadie tiene uno todavía).
            [32] = save => { },
            // 33 → 34: la empresa que te llamó a la entrevista (quien estaba esperando una sigue sin nombre: "una empresa").
            [33] = save => { },

            // 34 → 35: aparece la previsión de salud (Fonasa o un plan de isapre) y la última
            // atención. En las partidas viejas todos están en la previsión pública, como
            // cualquiera que nunca firmó con una isapre, y nadie se ha atendido: los datos
            // que faltan ya se leen así.
            [34] = save => { },

            // 35 → 36: aparecen la energía y la apariencia. En las partidas viejas todos parten
            // descansados (la energía se ajusta sola en pocas semanas según su vida) y la
            // apariencia heredada se calcula la próxima semana, de sus papás: los datos que
            // faltan ya se leen así.
            [35] = save => { },

            // 36 → 37: aparecen las tardes libres usadas este mes en acciones con el tiempo
            // parado. En las partidas viejas nadie ha usado ninguna: el dato que falta ya se lee así.
            [36] = save => { },

            // 37 → 38: aparece en qué anda la gente que nadie juega (trabaja, busca
            // pega, estudia, jubilada) y la pega real de algunos. En las partidas viejas nadie se
            // ha mirado todavía: el dato que falta se lee como "sin mirar" y se mira la próxima semana.
            [37] = save => { },

            // 38 → 39: Mensajito cuenta cuántas veces llegó cada mensaje con tope por persona
            // (una invitación a un cumpleaños no llega todos los años). En las partidas viejas
            // todavía no llegó ninguno: el dato que falta se lee vacío.
            [38] = save => { },

            // 39 → 40: la pareja tiene etapa (saliendo, pololeo, viven juntos) y se recuerda a la
            // pareja que murió (la viudez). En las partidas viejas las parejas ya vivían juntas: el
            // dato que falta se lee como "viven juntos", y nadie quedó registrado como viudo.
            [39] = save => { },

            // 40 → 41: aparece la gente interesante de tu horario (D4b2). En las partidas viejas
            // todavía no apareció nadie: el dato que falta se lee vacío y aparecen de a poco.
            [40] = save => { },

            // 41 → 42: aparece el dominio de cada ramo con preguntas (D5a) y la recuperativa. En
            // las partidas viejas nadie ha estudiado con preguntas: el dominio que falta parte la
            // próxima semana desde la base de las clases, y ninguna prueba es recuperativa.
            [41] = save => { },

            // 42 → 43: aparecen copiar en la prueba anunciada y las faltas a clases (la cimarra,
            // D5a3). En las partidas viejas nadie copió ni faltó: los datos que faltan se leen así.
            [42] = save => { },

            // 43 → 44: aparecen el taller del colegio y la lista del centro de alumnos (D5a3b).
            // En las partidas viejas nadie está en un taller ni postuló: se leen vacíos.
            [43] = save => { },

            // 44 → 45: aparecen las entregas de los proyectos de la carrera (talleres, electivos
            // y seminario de tesis, D5a4). En las partidas viejas no hay entregas: se leen vacías.
            [44] = save => { },

            // 45 → 46: aparece el seguro de desempleo (el Seguro de Cesantía en Chile): su cuenta,
            // las cotizaciones desde el último cobro, el sueldo promedio y el cobro. En las partidas
            // viejas la cuenta parte vacía y se llena desde el próximo sueldo con contrato.
            [45] = save => { },

            // 46 → 47: aparecen los puntajes de la PAES (NEM, ranking y pruebas, D5a5). En las
            // partidas viejas nadie la ha dado con puntaje: se leen en 0 y vacíos.
            [46] = save => { },

            // 47 → 48: aparece el duelo por la gente de tu vida que muere (N14). En las partidas viejas
            // nadie está de duelo: los duelos se leen vacíos y nacen con la próxima muerte.
            [47] = save => { },

            // 48 → 49: aparecen las tareas del mes en la pega (D5b). En las partidas viejas el mes
            // que va no tiene tareas: las primeras llegan el mes que viene.
            [48] = save => { },

            // 49 → 50: cada relación recuerda la última vez que hicieron algo juntos (D5c2, para
            // sugerir con quién salir). En las partidas viejas nadie lo recuerda: se lee vacío.
            [49] = save => { },

            // 50 → 51: aparece la cuenta del banco con su cartola (D6-1b). En las partidas viejas
            // nadie tiene cuenta: se maneja efectivo hasta que el jugador abre una.
            [50] = save => { },

            // 51 → 52: cada persona tiene su cara (B8 P2). En las partidas viejas nadie la tiene
            // guardada: se arma la primera vez que se pide, de sus papás y de la semilla de la partida.
            [51] = save => { },

            // 52 → 53: la app del banco en el celular guarda los avisos sin mirar (D6-1d). En las
            // partidas viejas no hay ninguno sin mirar: los nuevos llegan con la próxima plata.
            [52] = save => { },

            // 53 → 54: el banco le pone puntaje a cómo pagas (D6-2a). En las partidas viejas la
            // cuenta no tiene puntaje: lo arma el primer mes, partiendo del inicial del país.
            [53] = save => { },

            // 54 → 55: la tarjeta de crédito de la cuenta (D6-2c). Las partidas viejas no tienen.
            [54] = save => { },

            // 55 → 56: las cuentas atrasadas de quien no tiene línea de crédito (D6-2d). Las partidas
            // viejas no tienen; lo que ya deben en la línea se sigue pagando como antes.
            [55] = save => { },

            // 56 → 57: las metas de ahorro y lo que se aparta del sueldo (D6-3c). Las partidas viejas
            // no tienen metas ni apartan nada: se leen vacías y en cero.
            [56] = save => { },

            // 57 → 58: los arriendos por aviso (D7a): gastos comunes, meses pagados por adelantado y
            // aval. Los contratos viejos no tienen nada de eso: se leen en cero y sin aval.
            [57] = save => { },

            // 58 → 59: varios roomies (D7a-2). Antes el contrato tenía un solo "roommateId"; ahora es
            // una lista "roommateIds" con ese mismo, o vacía si no compartía.
            [58] = save =>
            {
                foreach (JObject lease in save.SelectTokens("world.characters[*].lease").OfType<JObject>())
                {
                    JToken? old = lease["roommateId"];
                    var ids = new JArray();
                    if (old != null && old.Type == JTokenType.Integer)
                    {
                        ids.Add(old.Value<int>());
                    }

                    lease.Remove("roommateId");
                    lease["roommateIds"] ??= ids;
                }
            },

            // 59 → 60: roomies desconocidos por aviso (D7a-2b). Los contratos viejos no tienen aviso
            // publicado ni roomies que llegaron por aviso: se leen vacíos.
            [59] = save => { },

            // 60 → 61: la ficha médica (D8-1). Las partidas viejas no tienen líneas: los diagnósticos
            // que ya tenían (sus marcas) se muestran igual, sin fecha.
            [60] = save => { },

            // 61 → 62: dónde atenderse y las horas médicas (D8-1b). Las partidas viejas no tienen horas
            // pedidas ni consultas anotadas: se leen vacías.
            [61] = save => { },

            // 62 → 63: el portal de empleo (D15-3d). Las búsquedas viejas no tienen postulaciones
            // en el portal ni cargo de aviso: se leen vacías.
            [62] = save => { },

            // 63 → 64: comprar casa (D7b-1b). Las partidas viejas no están viendo ninguna casa: se lee vacía.
            [63] = save => { },

            // 64 → 65: Instante, la app de fotos (conexiones, hueco 4). Las partidas viejas no
            // tienen cuenta: se crea al tener la app, sin fotos de antes.
            [64] = save => { },

            // 65 → 66: cómo pagas la casa (D7b-1c). Las casas que se estaban viendo no tienen
            // preaprobaciones ni forma de pago: se leen vacías.
            [65] = save => { },

            // 66 → 67: las licencias médicas (D8-2a). Las partidas viejas no tienen licencias: se leen vacías.
            [66] = save => { },

            // 67 → 68: las llamadas del celular (D15-3e). La app Llamadas viene de fábrica: los
            // celulares viejos la reciben. No hay llamadas en curso ni historial: se leen vacíos.
            [67] = save =>
            {
                foreach (JObject phone in save.SelectTokens("world.characters[*].phone").OfType<JObject>())
                {
                    if (phone["apps"] is JArray apps && !apps.Any(a => (string?)a == "app.llamadas"))
                    {
                        apps.Add("app.llamadas");
                    }
                }
            },

            // 68 → 69: la ayuda de la familia para el pie (D7b-1c2). Nadie la había pedido: se lee vacía.
            [68] = save => { },

            // 69 → 70: Flechazo, la app de citas (conexiones, hueco 4). Las partidas viejas no
            // tienen cuenta: se crea al tener la app, con perfiles desde esa semana.
            [69] = save => { },

            // 70 → 71: la entrevista en persona y la oferta según el canal (D15-3f). Las partidas
            // viejas no tienen citas ni ofertas en persona o por correo: se leen vacías.
            [70] = save => { },

            // 71 → 72: licencias por accidente del trabajo o de trayecto (D8-2c). Las licencias
            // guardadas antes no eran por accidente: se leen como licencias comunes.
            [71] = save => { },

            // 72 → 73: la bolsa y la app Mercado. Las partidas viejas no tienen bolsa ni cuenta en
            // la corredora: la bolsa abre la próxima semana con sus precios iniciales.
            [72] = save => { },

            // 73 → 74: pedir el crédito de la casa sumando el sueldo de tu pareja (D7b-1d-4). Las
            // compras guardadas antes se pidieron solo con tu sueldo: se leen así.
            [73] = save => { },

            // 74 → 75: la pensión de invalidez (D8-3a). Las partidas viejas no tienen invalidez ni
            // media jornada: se leen sin ellas.
            [74] = save => { },

            // 75 → 76: los cambios del presupuesto rigen al mes siguiente (D15-3h2). Las partidas
            // viejas no tienen cambios pendientes ni la fecha desde la que rige cada gasto: se leen vacíos.
            [75] = save => { },

            // 76 → 77: órdenes con precio límite en Mercado. Las partidas viejas no tienen
            // órdenes esperando: se leen vacías.
            [76] = save => { },

            // 77 → 78: los papeles de la casa (D7b-2a-1: promesa, tasación y títulos). Una compra guardada
            // que ya sabía cómo pagarse no tiene papeles: se queda esperando la firma, como antes.
            [77] = save => { },

            // 78 → 79: la firma de la casa (D7b-2a-2: plata para la firma, escritura e INSCRITO). Unos
            // papeles guardados listos para firmar no tienen día de firma: la notaría lo da la semana siguiente.
            [78] = save => { },

            // 79 → 80: quien preside la comisión médica de la invalidez (D8-3b parte 2). Una invalidez
            // guardada queda sin esa persona: si ya estaba citada, la comisión la nombra esa misma semana.
            [79] = save => { },

            // 80 → 81: los hechos de las empresas de la bolsa (Mercado, parte 3b). Las partidas
            // viejas no tienen hechos ni días contados: se leen vacíos y se cuentan desde ahí.
            [80] = save => { },

            // 81 → 82: las llaves y la mudanza (D7b-2a-3): la casa que es tuya, el aviso al arrendador y la
            // tasa propia de una deuda (el crédito hipotecario). Un guardado viejo no tiene nada de eso; una
            // escritura firmada sin crédito hipotecario lo recibe la semana siguiente.
            [81] = save => { },

            // 82 → 83: el vecino y el certificado de dominio (D7b-2a-4). Una casa guardada no esconde nada
            // y nadie preguntó; unos papeles guardados no tienen certificado ni falso dueño.
            [82] = save => { },

            // 83 → 84: los datos de la bolsa (Mercado, parte 3c-2): los hechos se deciden una semana antes
            // y tu gente te los puede contar. Una partida vieja no tiene hechos por venir ni datos: la
            // primera semana no se informa ningún hecho y desde ahí se deciden con una semana de adelanto.
            [83] = save => { },

            // 84 → 85: estados con su causa y barras que se llenan (D15-5). Las partidas viejas no
            // saben desde cuándo tienen cada estado ni cómo estaban sus barras el mes pasado: se leen
            // vacíos y se anotan al empezar el mes siguiente.
            [84] = save => { },

            // 85 → 86: la carpeta de papeles (D15-5c). Un guardado viejo no tiene carpeta: la primera
            // semana se anota lo que ya tiene (contrato vigente, títulos, arriendo, casa, licencias).
            [85] = save => { },

            // 86 → 87: las ayudas técnicas de la invalidez (D8-3b parte 3). Una invalidez guardada no
            // tiene ayudas: la persona las compra o las postula desde hoy.
            [86] = save => { },

            // 87 → 88: aparece con quién se cría cada persona ("upbringing", familias distintas al nacer). Si
            // falta, se crió con sus papás, como todas las vidas de antes.
            [87] = save => { },

            // 88 → 89: las deudas con cuenta regresiva (idea 23 de Dinero). Una deuda guardada no sabe
            // con cuántas cuotas empezó: se lee con 0 y Tu dinero muestra solo las que le quedan.
            [88] = save => { },

            // 89 → 90: las juntas de accionistas (Mercado parte 4a). Una bolsa guardada no tiene
            // juntas: la primera citación llega en marzo o abril.
            [89] = save => { },

            // 90 → 91: tu año en cifras (ideas 25 y 27). Una partida vieja no tiene libro de años: empieza
            // a contar desde hoy y el primer año que se anota es el que está corriendo.
            [90] = save => { },

            // 91 → 92: la flecha de cómo va cada relación (idea 28). Una partida vieja no sabe cómo
            // estaba tu gente el mes pasado: se anota al empezar el mes siguiente y desde ahí hay flecha.
            [91] = save => { },

            // 92 → 93: tu firma (idea 34). Una partida vieja no tiene firma: la pide el primer papel
            // que se firma al abrirlo en tu carpeta.
            [92] = save => { },

            // 93 → 94: la ficha médica guarda las causas que vio el médico (enfermedades comunes,
            // parte 1). Las líneas guardadas no tienen causas: se leen vacías.
            [93] = save => { },

            // 94 → 95: la ficha médica guarda dónde sacó el remedio y cuánto pagó (remedios con precio,
            // D8-E1c). Las recetas guardadas se leen sin compra.
            [94] = save => { },

            // 95 → 96: ir a la junta de accionistas en persona (Mercado parte 4b). Una partida vieja no
            // fue a ninguna y ninguna empresa tiene todavía a quien preside el directorio: llega la
            // primera vez que vas.
            [95] = save => { },

            // 96 → 97: las herencias que te tocaron y lo heredado siendo menor (herencia F2c). Una partida
            // vieja no anotó sus herencias ni guardó nada hasta los 18: se leen vacías.
            [96] = save => { },

            // 97 → 98: la noche (D8-E2). Una partida vieja nunca salió con el juego anotándolo: no
            // tiene noches en "Tus noches", ni costumbre para volver, ni denuncias.
            [97] = save => { },

            // 98 → 99: las decisiones chicas en carta (ideas 17 y 32). Una partida vieja no tiene
            // cartas esperando: las primeras llegan en el mes que viene.
            [98] = save => { },

            // 99 → 100: arrendar tu casa propia (D7b-3b). Una casa guardada no tiene aviso ni arrendatario:
            // se lee sin arriendo y el dueño la publica cuando quiera.
            [99] = save => { },

            // 100 → 101: llegar a gerente general (Mercado parte 4c). Una partida vieja no compitió en
            // ninguna búsqueda: la primera se abre cuando se vaya el gerente de tu empresa.
            [100] = save => { },

            // 101 → 102: cada herencia guarda lo que le tocó a cada heredero y el índice de precios de esa semana
            // (la ficha "Lo que heredaste", herencia F2c-2). Las herencias anotadas en la versión 97 a la 101 se leen sin
            // reparto (la ficha muestra solo tu parte) y con índice 1.
            [101] = save => { },

            // 102 → 103: lo que hicieron con tu celular robado (la noche, parte E2b). Una partida vieja
            // no tuvo ningún fraude: se lee vacío.
            [102] = save => { },

            // 103 → 104: cuando el arriendo sale mal (D7b-3b-2). Un arrendatario guardado paga siempre: no
            // tiene mes en que deje de pagar, ni deuda, ni juicio.
            [103] = save => { },

            // 104 → 105: aviso copiado, contraoferta del reajuste y referencia del arrendatario (D7b-3b-2,
            // parte 2). Un guardado no tiene aviso copiado, ni contraoferta, ni referencia pendiente.
            [104] = save => { },

            // 105 → 106: la casa heredada en comunidad (herencia F2c-3). Las herencias guardadas no dejaron casa por
            // decidir: se leen sin parte de casa ni decisión.
            [105] = save => { },

            // 106 → 107: Vida intensa y Vida ágil (P4a). Una partida vieja se jugó deteniéndose en cada
            // decisión: se lee como Vida intensa, sin cambio esperando y sin nada decidido por costumbre.
            [106] = save => { },

            // 107 → 108: el recuerdo de la familia que te quedó en una herencia (idea 13). Las herencias guardadas se leen
            // sin recuerdo.
            [107] = save => { },

            // 108 → 109: el juicio con el banco con su jueza o juez y "Tus pruebas" (D8-E2c-2). Un fraude guardado
            // se lee sin quien juzga (la audiencia sale sin su cara) y sin el detalle de cada cuidado.
            [108] = save => { },

            // 109 → 110: vender tu casa (D7b-3c). Un guardado no está vendiendo su casa ni vendió una: se lee sin
            // venta ni liquidación.
            [109] = save => { },

            // 110 → 111: tu testamento (idea 18). Un guardado no tiene testamento firmado ni por firmar, y sus herencias
            // se leen sin el testamento de quien murió ni parte para una fundación.
            [110] = save => { },

            // 111 → 112: MiTubo, la parte gratis (ver videos, me gusta, suscribirse, comentar). Una partida
            // vieja no abrió nunca la app y nadie de su gente tiene canal todavía: se lee sin nada.
            [111] = save => { },

            // 112 → 113: ordenar tu celular y descargar apps (ideas 10 y 7 de los logos). Un celular guardado
            // nunca se ordenó (sus apps quedan en el orden de siempre) y se lee sin apps conocidas: la próxima
            // vez que se mira, todas las que tiene cuentan como conocidas y ninguna sale "Nueva".
            [112] = save => { },

            // 113 → 114: tus costumbres una por una y la pausa por persona (ideas 39 y 45 de Vida ágil). Un
            // guardado se lee sin momentos que decidas tú y sin personas con estrella.
            [113] = save => { },

            // 114 → 115: si dejas de pagar el dividendo, la cobranza, el juicio y el remate (D7b-3d). Un guardado no
            // tiene cobranza ni juicio ni casa rematada: se lee sin ellos (si debía dividendos, la cobranza empieza
            // el mes siguiente).
            [114] = save => { },

            // 115 → 116: ofrecerle una parte a quien quedó fuera del testamento (boceto D). Las herencias guardadas se
            // leen sin haberlo ofrecido.
            [115] = save => { },

            // 116 → 117: Vitrina, parte 2. Las apps ya no aparecen solas: se bajan. Para que nadie pierda
            // lo que veía, los celulares guardados reciben Vitrina y las apps que antes salían solas: la
            // del banco si tiene cuenta, el portal si está buscando trabajo, y la de casas y Mercado
            // desde los 18 (Chile y Argentina las tienen).
            [116] = save =>
            {
                int week = (int?)save.SelectToken("world.week") ?? 0;
                foreach (JObject character in save.SelectTokens("world.characters[*]").OfType<JObject>())
                {
                    if (!(character["phone"] is JObject phone) || !(phone["apps"] is JArray apps))
                    {
                        continue;
                    }

                    void Install(string appId, bool seenBefore = true)
                    {
                        if (!apps.Any(a => (string?)a == appId))
                        {
                            apps.Add(appId);

                            // Las apps que ya veía no salen "Nueva" (idea 7 de los logos); Vitrina sí, porque es nueva.
                            if (seenBefore && phone["known"] is JArray known && !known.Any(k => (string?)k == appId))
                            {
                                known.Add(appId);
                            }
                        }
                    }

                    Install("app.vitrina", seenBefore: false);
                    if (character["account"] is JObject)
                    {
                        Install("app.banco");
                    }

                    if (character["flags"] is JArray flags && flags.Any(f => (string?)f == "buscando_trabajo"))
                    {
                        Install("app.vacante");
                    }

                    int age = (week - ((int?)character["birthWeek"] ?? week)) / 52;
                    if (age >= 18)
                    {
                        Install("app.mi_techo");
                        Install("app.mercado");
                    }
                }
            },

            // 117 → 118: el canal propio de MiTubo (paquete Creador de contenido, parte 2). Las cuentas guardadas se
            // leen sin canal: el jugador lo abre cuando tiene el paquete.
            [117] = save => { },

            // 118 → 119: "Qué te detiene el tiempo" (Configuración). Las partidas guardadas se leen con todo encendido.
            [118] = save => { },

            // 119 → 120: Desde los 18 (P4d). Las partidas guardadas se vivieron desde que nace.
            [119] = save => { },

            // 120 → 121: MiTubo parte 3, después de subir (comentarios, avisos y estadísticas de tus videos). Los
            // videos guardados se leen sin comentarios ni avisos guardados; su porcentaje de clics se saca del
            // título y la miniatura al leerlos.
            [120] = save => { },

            // 121 → 122: salidas del remate (D7b-3d-3): repactar, el seguro de cesantía del crédito y la plata que te
            // presta tu gente. Las partidas guardadas se leen sin seguro, sin repactación y sin préstamo.
            [121] = save => { },

            // 122 → 123: la foto familiar de cada año (pantallas de tu familia). Las partidas guardadas se leen sin
            // fotos: la del año que cumples se saca la primera semana que se juega.
            [122] = save => { },
            // 123 → 124 (D8-4): las terapias con psicóloga (Character.Therapies) y los meses tristes seguidos (Character.SadMonths).
            // Los guardados viejos no tienen terapias y parten con 0 meses tristes.
            [123] = save => { },
            // 124 → 125 (D8-5a): el embarazo en curso (Character.Pregnancy), desde cuándo buscan un hijo, la última
            // pérdida y la última vez sin condón con alguien nuevo (Character.LastUnprotected). Los guardados viejos no tienen embarazo: quien tenía la marca buscando_hijo empieza a contar desde hoy.
            [124] = save => { },
            // 125 → 126 (D8-5b): el tratamiento de fertilidad en curso (Character.FertilityTreatment). Los guardados
            // viejos no tienen tratamiento.
            [125] = save => { },

            // 126 → 127 (paso 1b): el contrato de cada trabajo (Job.ContractSet, ContractEndMonth, ContractRenewals). Los
            // trabajos guardados se leen con el contrato ya decidido e indefinido, como eran todos antes.
            [126] = save => { },

            // 127 → 128: MiTubo parte 4, el directo (MiTuboStudio.Live y lo que queda de él). Los canales guardados se
            // leen sin directos hechos.
            [127] = save => { },

            // 128 → 129 (D7b-3d-4): tu pareja paga la cuota de la casa contigo (OwnedHome.PartnerPaysId y
            // PartnerRefusedWeek). Las partidas guardadas se leen pagándola solo.
            [128] = save => { },

            // 129 → 130 (familias F4c-2, idea 34): el grupo de la familia en Mensajito (ChatInbox.Family). Los guardados
            // viejos no lo tienen: empieza solo la semana siguiente.
            [129] = save => { },

            // 130 → 131 (JD2a): la hora para casarse (Character.WeddingDate) y el régimen de bienes (PropertyRegime,
            // MoneyAtUnion). Las parejas ya casadas se leen sin régimen elegido: no reparten nada al terminar, como antes.
            [130] = save => { },

            // 131 → 132 (Tienda del menú): si en esta generación ya llegaron las cargas de Volver al pasado compradas
            // (TimeMachine.Refilled). Las partidas guardadas se leen sin haberlas recibido.
            [131] = save => { },

            // 132 → 133 (D16c, parte 3): para qué mes ya se repartieron las tareas de la pega (Job.TasksWeek). Los
            // guardados viejos no lo traen: la tarea les toca al avanzar, como antes.
            [132] = save => { },

            // 133 → 134 (los números te cuentan qué pasó): qué movió tus barras y tu plata desde que avanzaste por última
            // vez (Character.Ledger). Las partidas guardadas se leen sin esa cuenta: empieza al vivir otra semana o mes.
            [133] = save => { },
            // 134 → 135 (B3): la enfermedad que dejaste pasar (Character.Untreated) y los meses con la salud baja
            // (Character.WeakMonths). Los guardados viejos parten sin nada pendiente.
            [134] = save => { },
            // 135 → 136 (B3): cuándo fue el último chequeo (Character.LastCheckup). Los guardados viejos parten sin ninguno.
            [135] = save => { },
        };

        /// <summary>Lleva un guardado de cualquier versión anterior a la actual.</summary>
        public static void MigrateToCurrent(JObject save, int version)
        {
            for (int from = version; from < CoreInfo.SaveFormatVersion; from++)
            {
                if (!Steps.TryGetValue(from, out Action<JObject>? step))
                {
                    throw new SaveFormatException($"No hay cómo convertir un guardado de la versión {from} a la {from + 1}.");
                }

                step(save);
                save["version"] = from + 1;
            }
        }
    }
}

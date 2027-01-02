using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// Un personaje visto desde el lenguaje de condiciones ("jugador").
    /// Datos: edad, edad_semanas, salud, felicidad, inteligencia, vivo, sexo,
    /// genero, identidad, orientacion,
    /// apertura, responsabilidad, extraversion, amabilidad, neuroticismo,
    /// pais, ciudad, comuna, nivel_hogar, etapa, madre, padre,
    /// estudia, nivel_estudio, institucion, semestres_aprobados, semestres_carrera, titulado,
    /// pareja, hijos, adoptado, dinero, trabaja, tipo_trabajo, sueldo, sueldo_liquido,
    /// declaracion_pendiente, declaracion_saldo, hijos_menores, hijos_en_casa, hijos_con_otro,
    /// hijos_a_cargo, hijos_por_acordar, coprogenitor, gastos, meses_en_rojo, meses_en_trabajo, contrato, meses_para_fin_contrato,
    /// ultimo_sueldo, meses_ultimo_trabajo, tipo_ultimo_trabajo, herencia_pendiente, recuerdo_heredado, testamento_forma, tiene_testamento,
    /// vivienda, vivienda_forma (pieza, departamento o casa: la vivienda genérica a la que se parece), arriendo, meses_contrato, cuentas_incluidas, compra,
    /// fondo_pension, pension_estimada, meses_cotizados, jubilado, pension, pension_universal,
    /// deuda, cuotas_deudas, moroso, puede_repactar, amigos, amigo, colega, rival, ex,
    /// area, cargo, cargo_anterior, ultimo_cargo, ultima_area, meses_en_cargo, desempeno (se puede cambiar),
    /// oficio, meta, meses_bajo_meta y amonestaciones (se pueden cambiar), pago_variable, en_desafio,
    /// puede_ascender, caminos_ascenso, en_la_cima, busqueda, busca_en, semanas_buscando,
    /// postulaciones, entrevistas, rechazos, entrevista_pendiente, tiene_oferta, oferta_area,
    /// entrevista_por_llamada (la entrevista o la oferta son por teléfono, D15-3e), llamada_entrante (suena el celular),
    /// cita_entrevista (tiene una cita en la oficina a la que no ha ido, D15-3f), dia_de_entrevista (la cita es esta semana),
    /// oferta_en_persona (te la ofrecen en la oficina), oferta_por_correo (llega como carta oferta), correo_en_camino (la carta o la respuesta vienen en camino),
    /// oferta_negociada, oferta_mejorada, contacto, mensajes_sin_leer,
    /// dias_vacaciones (días de vacaciones ganados y no tomados en su trabajo),
    /// pago_vacaciones (lo que le pagarían por ellos al salir; de su último trabajo si ya no trabaja),
    /// renuncio (si ya avisó que se va), semanas_para_irse (cuántas semanas le quedan del aviso),
    /// tiene_negocio, negocio_formal, meses_negocio, ganancia_negocio (su parte del último mes) y
    /// ganado_negocio (todo lo que ha recibido) de su negocio con un socio,
    /// tiene_equipo (si trabaja con su equipo armado: jefe y colegas),
    /// comparte_arriendo (si alguien se vino a vivir con él y paga su parte),
    /// prevision, prevision_privada, tramo_salud, precio_plan_salud, semanas_desde_atencion,
    /// en_que_anda (de la gente que nadie juega: 'trabaja', 'busca_pega', 'estudia', 'jubilado',
    /// 'nada', o nada si el juego todavía no la mira o es el jugador; ver PeopleWorkSystem),
    /// cumple_esta_semana (si esta semana es su cumpleaños),
    /// etapa_pareja ('saliendo', 'pololeo', 'convive' o nada), semanas_en_etapa, vive_con_pareja,
    /// en_viudez y semanas_viudez (D4d1, ver Life.CoupleRules).
    /// En otra persona a la que se llegó desde alguien (jugador.madre, jugador.amigo):
    /// carino, confianza, respeto, rencor (lo que siente por ese alguien, 0 a 100, se
    /// pueden cambiar) y vinculo ('amistad', 'colega', 'rival', 'ex' o nada), en_tu_equipo (si
    /// trabaja en el equipo de ese alguien), recomendado (si entró a ese equipo recomendado por él)
    /// vive_contigo (si comparte el arriendo de ese alguien), es_tu_socio (si es su socio en un negocio), es_tu_pareja (si es su pareja de hoy)
    /// quiere_amistad (si hay química para una amistad con ese alguien: ver SchoolRules.ReadyForFriendship),
    /// te_puede_gustar (si ese alguien podría invitarla a salir), pueden_salir (si además le gusta) y
    /// hay_quimica (adultos que se pueden gustar, aunque alguno tenga pareja),
    /// manda_en_tu_area (trabaja en la empresa y el área de ese alguien con un cargo más alto) y
    /// sabe_de_lo_tuyo (trabaja en la carrera u oficio en que ese alguien trabaja o estudia; D4b2).
    /// Del jugador: gente_interesante_conocida (cuántas personas interesantes de su horario ya conoce).
    /// Del jugador: ramos_con_preguntas, prueba_con_preguntas, recuperativa y tardes_de_estudio (D5a, ver Education.StudyRules).
    /// Del jugador: copiando, pillado_copiando, faltas y asistencia (D5a3, ver Education.GradeRules).
    /// Del jugador: taller, cargo_centro, resultado_centro y en_campana (D5a3b, ver Education.WorkshopRules y StudentCouncilRules).
    /// Del jugador: entrega_pendiente, numero_entrega, entregas_del_ramo, semestre_carrera y electivo (D5a4, ver Education.ProjectRules).
    /// Del jugador: puntaje_paes, puntaje_nem, puntaje_ranking y veces_paes; alcanza('nivel') y ponderado('nivel');
    /// efecto rendir_paes(preparación de 0 a 3) (D5a5, ver Education.AdmissionRules).
    /// Métodos: tiene('marca'), marcar('marca'), desmarcar('marca'),
    /// titulado_en('carrera o nivel'), titularse(), desertar(),
    /// formar_pareja() o formar_pareja('género') (solo pruebas: crea una pareja de la nada),
    /// salir_con() (con la persona del evento), pololear(), convivir(), terminar_pareja(), tener_hijo(),
    /// cambiar_genero('género'), cambiar_nombre(), adoptar(),
    /// trabajar(sueldo) o trabajar(sueldo, 'honorarios'), dejar_trabajo(), declarar(),
    /// arrendar('vivienda.pieza'), renovar_arriendo(), dejar_arriendo(),
    /// jubilarse(), recibir_pension_universal(), endeudarse('tipo', monto), deuda_de('tipo'), repactar(),
    /// conocer('amistad' | 'colega' | 'rival'); en otra persona, vincular('lazo') y alejarse(),
    /// trabajar_en('área') o trabajar_en('área', 'honorarios'), puede_trabajar_en('área'),
    /// ascender() o ascender('cargo'), puede_ascender_a('cargo'), bajar_cargo(), cambiar_de_empresa(),
    /// nuevo_contrato() (mismo empleador y mismo equipo, antigüedad desde cero: la obra siguiente),
    /// pedir_aumento(porcentaje) (con su jefe: puede recibir todo, la mitad o nada; ver Work.RaiseRules),
    /// abrir_negocio(aporte, 'formal' | 'informal') (con la persona del evento como socio; el aporte en la moneda de hoy),
    /// cerrar_negocio(),
    /// recomendar() (recomienda en su equipo a la persona del evento; ver Work.ReferralRules),
    /// compartir_arriendo() (la persona del evento se viene a vivir con él y paga su parte), dejar_de_compartir(),
    /// avisar_renuncia(semanas) (renuncia con aviso: se va en esas semanas),
    /// tomar_vacaciones(días), cobrar_vacaciones() (recibe el pago de los días no tomados y quedan en cero),
    /// desafio('marca') (en un oficio: el desafío de este mes; si cierra el mes sobre el 118 %, gana la marca),
    /// postular_en('área' o 'cualquier_trabajo'), buscar_trabajo('forma'), puede_buscar_con('forma'),
    /// dar_entrevista(puntos), aceptar_oferta(), negociar_oferta(), rechazar_oferta(), dejar_de_buscar(),
    /// contestar_llamada() (la entrevista por teléfono, con lo que respondió), cortar_llamada() (queda perdida),
    /// ir_entrevista() (la entrevista en la oficina, con lo que respondió), faltar_entrevista(), pensar_oferta() (la oferta
    /// en persona pasa a carta oferta por correo), pedir_mas_por_correo() (responde la carta oferta pidiendo más),
    /// dar_celular(), perder_celular(), instalar_app('app'), desinstalar_app('app'), tiene_app('app'),
    /// bajar_app_mintiendo('app'), puede_mentir_edad('app'), borrar_apps_edad_falsa(),
    /// bajar_app_pedida_mintiendo(), dejar_app_pedida(), pide_app (Vitrina),
    /// pide_permiso_app, pedir_permiso_app(puntos), dejar_permiso_pedido(), volver_a_bajar_red() (Vitrina parte 3),
    /// pide_app_falsa, app_falsa('clave'|'revisar'|'borrar'), pide_permisos_app, permisos_app('todo'|'fotos'|'nada'),
    /// crear_correo(), recibir_correo('correo'),
    /// afiliarse('previsión'), puede_atenderse('atención'), atenderse('atención'),
    /// hijos_en_casa_entre(desde, hasta) (hijos menores en su casa con esa edad, en años cumplidos).
    /// </summary>
    public sealed class CharacterObject : IScriptObject
    {
        /// <summary>Método para arrendar: la validación revisa que el tipo de vivienda exista con su precio en toda comuna.</summary>
        public const string RentMethod = "arrendar";

        public const string ChooseGroceriesMethod = "elegir_compra";

        /// <summary>abrir_cuenta('banco.chile.nacional'): pide abrir su cuenta en ese banco (si no cumple, el banco dice que no y queda en el diario).</summary>
        public const string OpenAccountMethod = "abrir_cuenta";

        /// <summary>puede_abrir_cuenta('banco.chile.pacifico'): si ese banco le abriría la cuenta hoy.</summary>
        public const string CanOpenAccountMethod = "puede_abrir_cuenta";

        public const string ContractMethod = "contratar";

        public const string ServiceMethod = "servicio";

        public const string CancelServiceMethod = "cancelar_servicio";

        /// <summary>Método para endeudarse: la validación revisa que el tipo de deuda exista en todo país.</summary>
        public const string BorrowMethod = "endeudarse";

        /// <summary>Método que lee lo que se debe de un tipo de deuda.</summary>
        public const string DebtOfMethod = "deuda_de";

        /// <summary>Método que crea a alguien nuevo en la vida del personaje: conocer('amistad').</summary>
        public const string MeetMethod = "conocer";

        /// <summary>Método que cambia el lazo con quien se llegó: jugador.colega.vincular('amistad').</summary>
        public const string BondMethod = "vincular";

        /// <summary>Método que empieza un trabajo en un área de su carrera: trabajar_en('carrera.software.area.qa').</summary>
        public const string WorkInAreaMethod = "trabajar_en";

        /// <summary>Método que pregunta si cumple los requisitos de un área.</summary>
        public const string CanWorkInAreaMethod = "puede_trabajar_en";

        /// <summary>Método que asciende al siguiente cargo, o a uno de ellos: ascender('carrera.software.cargo.cto').</summary>
        public const string PromoteMethod = "ascender";

        /// <summary>Método que pregunta si puede ascender ahora a ese cargo.</summary>
        public const string CanPromoteToMethod = "puede_ascender_a";

        /// <summary>Método que dice qué trabajo busca: postular_en('carrera.software.area.qa') o postular_en('cualquier_trabajo').</summary>
        public const string PostulateMethod = "postular_en";

        /// <summary>Método que elige cómo buscar trabajo: buscar_trabajo('busqueda.forma.portales').</summary>
        public const string SearchJobMethod = "buscar_trabajo";

        /// <summary>Método que pregunta si puede buscar de esa forma en su país (y si tiene un contacto, cuando hace falta).</summary>
        public const string CanSearchWithMethod = "puede_buscar_con";

        /// <summary>Método que instala una app en el celular: la validación revisa que la app exista.</summary>
        public const string InstallAppMethod = "instalar_app";

        /// <summary>Método que desinstala una app del celular.</summary>
        public const string UninstallAppMethod = "desinstalar_app";

        /// <summary>Método que pregunta si tiene esa app en el celular.</summary>
        public const string HasAppMethod = "tiene_app";

        /// <summary>Vitrina: baja una app poniendo que nació antes (solo si le falta edad y la app no la revisa).</summary>
        public const string LieDownloadMethod = "bajar_app_mintiendo";

        /// <summary>Vitrina: pregunta si puede mentir la edad para bajar esa app.</summary>
        public const string CanLieMethod = "puede_mentir_edad";

        /// <summary>Método que hace llegar un correo a su bandeja: la validación revisa que el correo exista.</summary>
        public const string ReceiveMailMethod = "recibir_correo";

        /// <summary>Método que une ante la ley a la persona con su pareja: la validación revisa que algún país tenga esa unión.</summary>
        public const string UniteMethod = "unirse";

        /// <summary>Método para cambiarse de previsión de salud: la validación revisa que exista en el país.</summary>
        public const string JoinHealthMethod = "afiliarse";

        /// <summary>Método que pregunta si su previsión le deja atenderse ahí.</summary>
        public const string CanAttendMethod = "puede_atenderse";

        /// <summary>Método que paga una atención de salud: la validación revisa que exista en el país.</summary>
        public const string AttendMethod = "atenderse";

        /// <summary>
        /// anotar_ficha('diagnostico.hipertension') o anotar_ficha('diagnostico.hipertension', 'sin_tratamiento'):
        /// el médico del momento (la persona del evento) le anota un diagnóstico en su ficha médica (D8-1).
        /// La validación revisa que el diagnóstico exista.
        /// </summary>
        public const string NoteRecordMethod = "anotar_ficha";

        /// <summary>veces_este_mes('accion.deporte'): cuántas veces hizo esa acción este mes (con quien sea).</summary>
        public const string TimesThisMonthMethod = "veces_este_mes";

        /// <summary>Lo que vale jugador.semanas_desde_atencion si nunca se ha atendido.</summary>
        public const int NeverAttendedWeeks = 9999;

        /// <summary>El lugar de Salud donde se acaba de atender en este mismo momento, o null si esa atención no tiene lugar (la urgencia).</summary>
        private string? AttendedPlace(EventScope scope) => scope.AttendedService == null
            ? null
            : MistakesLife.Core.Health.HealthPlaceRules.Places(scope.Content, _character).FirstOrDefault(p => p.Service == scope.AttendedService)?.Id;

        private readonly Character _character;

        /// <summary>
        /// La persona desde la que se llegó a este personaje (en jugador.madre, el
        /// jugador), o null. Los sentimientos (carino, confianza, respeto, rencor)
        /// son lo que este personaje siente por ella.
        /// </summary>
        private readonly Character? _viewer;

        /// <summary>El personaje que muestra este objeto.</summary>
        internal Character Character => _character;

        public CharacterObject(Character character)
            : this(character, null)
        {
        }

        public CharacterObject(Character character, Character? viewer)
        {
            _character = character ?? throw new ArgumentNullException(nameof(character));
            _viewer = viewer;
        }

        public Value Get(string member, IScriptScope scope)
        {
            var date = ((EventScope)scope).World.Date;
            switch (member)
            {
                case "edad":
                    return Value.FromNumber(_character.AgeInYears(date));
                case "edad_semanas":
                    return Value.FromNumber(_character.AgeInWeeks(date));
                case "salud":
                    return Value.FromNumber(_character.Stats.Health);
                case "felicidad":
                    return Value.FromNumber(_character.Stats.Happiness);
                case "inteligencia":
                    return Value.FromNumber(_character.Stats.Smarts);
                case "energia":
                    return Value.FromNumber(_character.Stats.Energy);
                case "apariencia":
                    return Value.FromNumber(_character.Stats.Looks);
                case "vivo":
                    return Value.FromBool(_character.IsAlive);
                case "sexo":
                    return Value.FromText(_character.Sex == Sex.Female ? "femenino" : "masculino");
                case "genero":
                    return Value.FromText(Diversity.Key(_character.Gender));
                case "identidad":
                    return Value.FromText(Diversity.Key(_character.GenderIdentity));
                case "orientacion":
                    return Value.FromText(Diversity.Key(_character.Orientation));
                case "apertura":
                    return Value.FromNumber(_character.Personality.Openness);
                case "responsabilidad":
                    return Value.FromNumber(_character.Personality.Conscientiousness);
                case "extraversion":
                    return Value.FromNumber(_character.Personality.Extraversion);
                case "amabilidad":
                    return Value.FromNumber(_character.Personality.Agreeableness);
                case "neuroticismo":
                    return Value.FromNumber(_character.Personality.Neuroticism);
                case "pais":
                    return Value.FromText(_character.Residence?.CountryId ?? string.Empty);
                case "ciudad":
                    return Value.FromText(_character.Residence?.CityId ?? string.Empty);
                case "comuna":
                    return Value.FromText(_character.Residence?.CommuneId ?? string.Empty);
                case "nivel_hogar":
                    return Value.FromNumber(_character.HouseholdLevel);
                case "etapa":
                    return Value.FromText(_character.EducationStageId ?? string.Empty);
                case "en_clases":
                    return Value.FromBool(Education.SchoolRules.InClasses(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "curso":
                    return Value.FromNumber(_character.SchoolClass?.Level ?? 0);
                case "en_la_u":
                    return Value.FromBool(Education.UniversityRules.InSection(_character));
                case "en_la_pega":
                    return Value.FromBool(Work.WorkRules.InTeam(_character));
                case "con_licencia":
                    return Value.FromBool(MistakesLife.Core.Health.SickLeaveRules.OnLeave(_character, ((EventScope)scope).World.Date));
                case "causa_licencia":
                    return Value.FromText(MistakesLife.Core.Health.SickLeaveRules.Active(_character, ((EventScope)scope).World.Date)?.CauseId ?? string.Empty);
                case "licencia_rechazada":
                    return Value.FromBool(MistakesLife.Core.Health.SickLeaveRules.CanAppeal(_character));
                case "embarazo_paso":
                    return TextOrNull(MistakesLife.Core.Health.FertilityRules.Step(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "embarazo":
                    return Value.FromBool(_character.Pregnancy != null);
                case "mes_embarazo":
                    // D8-5c: en qué mes va el embarazo que ya se sabe (1 a 9), o 0.
                    return Value.FromNumber(MistakesLife.Core.Health.FertilityRules.PregnancyMonth(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "embarazo_buscado":
                    return Value.FromBool(_character.Pregnancy != null && _character.Pregnancy.Planned);
                case "lleva_embarazo":
                    return Value.FromBool(_character.Pregnancy != null && _character.Pregnancy.CarrierId == _character.Id);
                case "embarazo_decidido":
                    return TextOrNull(_character.Pregnancy?.Decision);
                case "meses_buscando":
                    return Value.FromNumber(MistakesLife.Core.Health.FertilityRules.MonthsTrying(((EventScope)scope).World, _character));
                case "dos_mamas":
                    // D8-5b-2: el jugador y su pareja son dos mujeres.
                    return Value.FromBool(MistakesLife.Core.Health.FertilityRules.TwoMothers(((EventScope)scope).World, _character));
                case "dos_papas":
                    return Value.FromBool(MistakesLife.Core.Health.FertilityRules.TwoFathers(((EventScope)scope).World, _character));
                case "embarazo_dos_mamas":
                    // El embarazo en curso es de dos mamás (con donante): el Registro Civil pregunta qué apellido va primero entre ellas.
                    return Value.FromBool(MistakesLife.Core.Health.FertilityRules.OtherParent(((EventScope)scope).World, _character) is Character otherMom && otherMom.Sex == _character.Sex);
                case "ovulos_congelados":
                    // D8-5b-2: si tiene óvulos congelados y sigue pagando la mantención.
                    return Value.FromBool(MistakesLife.Core.Health.FertilityTreatmentRules.FrozenAge(((EventScope)scope).Content, _character).HasValue);
                case "gestante_elegida":
                    // Con dos mamás: si ya eligieron quién lleva el embarazo.
                    return Value.FromBool(MistakesLife.Core.Health.FertilityRules.ChosenCarrier(((EventScope)scope).World, _character) != null);
                case "fertilidad_examinada":
                    // D8-5b: si ya se hicieron los exámenes de fertilidad con su médica.
                    return Value.FromBool(_character.HasFlag(MistakesLife.Core.Health.FertilityTreatmentRules.ExaminedFlag));
                case "hallazgo_fertilidad":
                    return TextOrNull(MistakesLife.Core.Health.FertilityTreatmentRules.Finding(_character));
                case "tratamiento":
                    return TextOrNull(_character.FertilityTreatment?.PathId);
                case "tratamiento_paso":
                    return Value.FromText(MistakesLife.Core.Health.FertilityTreatmentRules.Step(_character));
                case "intentos_tratamiento":
                    return Value.FromNumber(_character.FertilityTreatment?.Attempts ?? 0);
                case "pregunto_cuidarse":
                    // D8-5a: si con su pareja de hoy ya respondieron "¿Te cuidas?".
                    return Value.FromBool(MistakesLife.Core.Health.FertilityRules.AskedToCare(((EventScope)scope).World, _character));
                case "semanas_sin_condon":
                    int? sinceUnprotected = MistakesLife.Core.Health.FertilityRules.WeeksSinceUnprotected(((EventScope)scope).World, _character);
                    return sinceUnprotected.HasValue ? Value.FromNumber(sinceUnprotected.Value) : Value.Null;
                case "apellido_elegido":
                    // Verdadero si el orden de apellidos ya está elegido con el otro papá o mamá, o si no hay nada que elegir.
                    return Value.FromBool(MistakesLife.Core.Health.FertilityRules.OtherParent(((EventScope)scope).World, _character) == null
                        || MistakesLife.Core.Health.FertilityRules.SurnameOrder(((EventScope)scope).World, _character) != null);
                case "semanas_desde_perdida":
                    int? sinceLoss = MistakesLife.Core.Health.FertilityRules.WeeksSinceLoss(((EventScope)scope).World, _character);
                    return sinceLoss.HasValue ? Value.FromNumber(sinceLoss.Value) : Value.Null;
                case "invalidez_paso":
                    return Value.FromText(MistakesLife.Core.Health.DisabilityRules.Step(_character));
                case "remate_paso":
                    // D7b-3d: lo que espera de la cobranza o el juicio por el dividendo ('cobranza', 'receptor', 'aviso', 'remate' o '').
                    return Value.FromText(Economy.HomeForeclosureRules.Due(((EventScope)scope).World, _character) ?? string.Empty);
                case "casa_en_juicio":
                    // D7b-3d-2: el banco ya lo demandó por el dividendo y la casa aún no se remata (el aviso sobre la mesa).
                    return Value.FromBool(_character.Home?.Foreclosure is Economy.HomeForeclosure lawsuit && lawsuit.Sued && !lawsuit.Auctioned);
                case "prestamo_casa":
                    // D7b-3d-3: lo que le debe a quien le prestó para ponerse al día con el dividendo, en pesos de hoy.
                    return Value.FromNumber((double)Economy.HomeLoanRules.Owed(((EventScope)scope).World, _character));
                case "puede_pagar_atrasados_casa":
                    return Value.FromBool(Economy.HomeForeclosureRules.CanCatchUp(((EventScope)scope).Content, _character));
                case "atrasados_casa":
                    // Lo que tiene que pagar para ponerse al día con el dividendo, en pesos de hoy.
                    return Value.FromNumber((double)Economy.HomeForeclosureRules.ToCatchUp(((EventScope)scope).Content, _character));
                case "noche_paso":
                    // D8-E2: lo que espera de su última noche afuera ('vuelta', 'hurto', 'asalto', 'caida', 'choque' o '').
                    return Value.FromText(MistakesLife.Core.Night.NightRules.Step(_character));
                case "jefe_ve_fotos":
                    // D8-E2d-2: tiene jefe o jefa que ve en Instante lo que sube para "Todos".
                    return Value.FromBool(MistakesLife.Core.Night.NightRules.Bosses(((EventScope)scope).World, _character).Count > 0);
                case "noches_del_mes":
                    return Value.FromNumber(MistakesLife.Core.Night.NightRules.NightsInMonth(_character, ((EventScope)scope).World.Date));
                case "descuidado":
                    // D8-E2b: le falta el bloqueo de pantalla o tiene sus claves en el celular (lo que el banco llama culpa grave).
                    return Value.FromBool(MistakesLife.Core.Night.FraudRules.IsCareless(_character));
                case "tiene_canal":
                    // MiTubo parte 2: abrió su canal (paquete Creador de contenido).
                    return Value.FromBool(_character.MiTubo?.Studio != null);
                case "tiene_acciones":
                    return Value.FromBool(_character.Portfolio != null && _character.Portfolio.Holdings.Any());
                case "fraude_tenia_cuidado":
                    // Cuando le robaron tenía al menos uno de los dos cuidados (bloqueo o claves fuera): con abogado, el banco no prueba la culpa grave.
                    return Value.FromBool(_character.Fraud?.HadSomeCare ?? false);
                case "fraude_pendiente":
                    return Value.FromBool(MistakesLife.Core.Night.FraudRules.IsPending(_character));
                case "fraude_culpa_grave":
                    // Si al reclamar el banco alegaría culpa grave: le faltaban cuidados y le sacaron más que el umbral (35 UF).
                    return Value.FromBool(_character.Fraud != null && MistakesLife.Core.Night.FraudRules.IsCareless(_character)
                        && _character.Fraud.Bank > MistakesLife.Core.Night.FraudRules.ThresholdToday(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "fraude_total":
                    return Value.FromNumber((double)(_character.Fraud?.Total ?? 0));
                case "fraude_banco":
                    return Value.FromNumber((double)(_character.Fraud?.Bank ?? 0));
                case "fraude_credito":
                    return Value.FromNumber((double)(_character.Fraud?.Loan ?? 0));
                case "fraude_acciones":
                    return Value.FromNumber((double)(_character.Fraud?.Stocks ?? 0));
                case "fraude_familia":
                    return Value.FromNumber((double)(_character.Fraud?.Family ?? 0));
                case "fraude_devuelto":
                    return Value.FromNumber((double)(_character.Fraud?.Refunded ?? 0));
                case "seguro_celular":
                    return Value.FromBool(MistakesLife.Core.Night.FraudRules.HasPhoneInsurance(((EventScope)scope).Content, _character));
                case "seguro_celular_cubre":
                    // Tiene el seguro y denunció el robo a tiempo (sin denuncia, la compañía lo rechaza).
                    return Value.FromBool(MistakesLife.Core.Night.FraudRules.InsuranceCovers(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "seguro_banco":
                    return Value.FromBool(MistakesLife.Core.Night.FraudRules.HasBankInsurance(((EventScope)scope).Content, _character));
                case "invalidez":
                    {
                        MistakesLife.Core.Health.DisabilityDegree degree = MistakesLife.Core.Health.DisabilityRules.DegreeOf(_character);
                        return Value.FromText(degree == MistakesLife.Core.Health.DisabilityDegree.Total ? "total"
                            : degree == MistakesLife.Core.Health.DisabilityDegree.Partial ? "parcial" : string.Empty);
                    }

                case "invalidez_en_tramite":
                    return Value.FromBool(_character.Disability?.InProcess ?? false);
                case "pidio_otra_opinion":
                    return Value.FromBool(_character.Disability?.SecondOpinion ?? false);
                case "secuela":
                    return Value.FromText(_character.Disability?.SequelId ?? string.Empty);
                case "riesgo_caida_casa":
                    return Value.FromNumber(MistakesLife.Core.Health.DisabilityAidRules.HomeFallRisk(((EventScope)scope).Content, _character));
                case "traslado":
                    // Los tiempos libres que se lleva el viaje a la pega o al estudio desde su comuna (D7a).
                    return Value.FromNumber(Economy.ListingRules.CommuteAfternoons(((EventScope)scope).Content, _character));
                case "tiempo_libre":
                case "tardes_libres":
                    return Value.FromNumber(FreeTimeRules.Left(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "companeros":
                    return Value.FromNumber(Education.SchoolRules.Classmates(((EventScope)scope).World, _character).Count);
                case "prueba_anunciada":
                    return Value.FromBool(_character.SchoolRecord?.TestPending ?? false);
                case "ramos_con_preguntas":
                    return Value.FromNumber(Education.StudyRules.Sets(((EventScope)scope).World, ((EventScope)scope).Content, _character).Count);
                case "prueba_con_preguntas":
                    return Value.FromBool(_character.SchoolRecord is Education.SchoolRecord withTest && withTest.TestPending
                        && Education.StudyRules.Set(((EventScope)scope).World, ((EventScope)scope).Content, _character, withTest.TestSubjectId!) != null);
                case "tardes_de_estudio":
                    return Value.FromNumber(_character.SchoolRecord?.StudySessions ?? 0);
                case "copiando":
                    return Value.FromBool(_character.SchoolRecord is Education.SchoolRecord cheating && cheating.TestPending && cheating.TestCheating);
                case "pillado_copiando":
                    return Value.FromBool(_character.SchoolRecord is Education.SchoolRecord caught && caught.TestCaught && caught.TestMark.HasValue);
                case "entrega_pendiente":
                    return Value.FromText(_character.Studies == null ? string.Empty : Education.ProjectRules.Pending(((EventScope)scope).Content, _character.Studies)?.Id ?? string.Empty);
                case "numero_entrega":
                    {
                        Content.CourseDefinition? due = _character.Studies == null ? null : Education.ProjectRules.Pending(((EventScope)scope).Content, _character.Studies);
                        return Value.FromNumber(due == null ? 0 : Education.ProjectRules.Done(_character.Studies!, due.Id) + 1);
                    }
                case "entregas_del_ramo":
                    {
                        Content.CourseDefinition? due = _character.Studies == null ? null : Education.ProjectRules.Pending(((EventScope)scope).Content, _character.Studies);
                        return Value.FromNumber(due?.Deliveries ?? 0);
                    }
                case "semestre_carrera":
                    return Value.FromNumber(_character.Studies == null ? 0 : _character.Studies.CompletedSemesters + 1);
                case "electivo":
                    return Value.FromText(_character.Studies == null ? string.Empty : Education.ProjectRules.ElectiveArea(((EventScope)scope).Content, _character, _character.Studies.CareerId) ?? string.Empty);
                case "puntaje_paes":
                    return Value.FromNumber(_character.Residence != null && ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).Admission is Content.AdmissionDefinition admission
                        ? Education.AdmissionRules.ApplicationAverage(_character, admission) : 0);
                case "puntaje_nem":
                    return Value.FromNumber(_character.SchoolRecord?.AdmissionNem ?? 0);
                case "puntaje_ranking":
                    return Value.FromNumber(_character.SchoolRecord?.AdmissionRanking ?? 0);
                case "veces_paes":
                    return Value.FromNumber(_character.SchoolRecord?.AdmissionAttempts ?? 0);
                case "taller":
                    return Value.FromText(_character.SchoolRecord?.WorkshopId ?? string.Empty);
                case "cargo_centro":
                    return Value.FromText(_character.SchoolRecord?.CouncilRole ?? string.Empty);
                case "resultado_centro":
                    return Value.FromText(_character.SchoolRecord?.CouncilResult ?? string.Empty);
                case "en_campana":
                    return Value.FromBool(_character.SchoolRecord is Education.SchoolRecord campaign && campaign.CouncilRole != null && campaign.CouncilResult == null);
                case "faltas":
                    return Value.FromNumber(_character.SchoolRecord?.Absences ?? 0);
                case "asistencia":
                    return Value.FromNumber(_character.SchoolRecord is Education.SchoolRecord attending && _character.Residence != null
                        ? Math.Round(100 * Education.GradeRules.Attendance(((EventScope)scope).Content.GetCountry(_character.Residence.CountryId), date, attending))
                        : 100);
                case "recuperativa":
                    return Value.FromBool(_character.SchoolRecord is Education.SchoolRecord makeup && makeup.TestPending && makeup.TestMakeup);
                case "prueba_devuelta":
                    return Value.FromBool(_character.SchoolRecord is Education.SchoolRecord returned && returned.TestMark.HasValue && returned.TestReturnedWeek == date.TotalWeeks);
                case "nota_prueba":
                    return Value.FromNumber(_character.SchoolRecord?.TestMark is double testMark && Scale(scope) is Content.GradeScaleDefinition testScale
                        ? Education.GradeRules.OnSevenScale(testMark, testScale) : 0);
                case "prueba_aprobada":
                    return Value.FromBool(_character.SchoolRecord?.TestMark is double passMark && Scale(scope) is Content.GradeScaleDefinition passScale && passMark >= passScale.Pass);
                case "promedio":
                    return Value.FromNumber(Education.GradeRules.CurrentAverageOnSeven(_character, Scale(scope)));
                case "rojos":
                    return Value.FromNumber(Education.GradeRules.CurrentFailed(_character, Scale(scope)));
                case "repitio":
                    return Value.FromNumber(_character.SchoolRecord?.RepeatedYears ?? 0);
                case "estudia":
                    return TextOrNull(_character.Studies?.CareerId);
                case "nivel_estudio":
                    return TextOrNull(_character.Studies?.LevelId);
                case "institucion":
                    return TextOrNull(_character.Studies?.Institution);
                case "semestres_aprobados":
                    return Value.FromNumber(_character.Studies?.CompletedSemesters ?? 0);
                case "semestres_cursados":
                    return Value.FromNumber(_character.Studies?.SemestersTaken ?? 0);
                case "semestres_carrera":
                    return Value.FromNumber(_character.Studies?.RequiredSemesters ?? 0);
                case "titulado":
                    return Value.FromBool(_character.Degrees.Count > 0);
                case "madre":
                    return Relative(_character.MotherId, scope);
                case "padre":
                    return Relative(_character.FatherId, scope);
                case "pareja":
                    return Relative(_character.PartnerId, scope);
                case "union":
                    return LivingSpouse(scope) == null ? Value.Null : Value.FromText(_character.UnionTypeId!);
                case "conyuge":
                    Character? spouse = LivingSpouse(scope);
                    return spouse == null ? Value.Null : Value.FromObject(new CharacterObject(spouse, _character));
                case "separado":
                    // Unido ante la ley con alguien que ya no es su pareja (separado de hecho).
                    return Value.FromBool(LivingSpouse(scope) != null && _character.PartnerId != _character.SpouseId);
                case "puede_unirse_por_ley":
                    // Si la ley de su país tiene matrimonio o unión civil (uniones_civiles) y no está unido con nadie (JD2a).
                    return Value.FromBool(LivingSpouse(scope) == null && _character.Residence != null
                        && ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).CivilUnions.Count > 0);
                case "semanas_para_matrimonio":
                    // Semanas que faltan para su hora en el Registro Civil (0 o menos: ya es el día), o nada si no tiene hora.
                    return _character.WeddingDate.HasValue
                        ? Value.FromNumber(_character.WeddingDate.Value.TotalWeeks - ((EventScope)scope).World.Date.TotalWeeks)
                        : Value.Null;
                case "regimen_bienes":
                    return TextOrNull(_character.PropertyRegime);
                case "etapa_pareja":
                    return TextOrNull(CoupleStageKey(CoupleRules.Stage(_character)));
                case "semanas_en_etapa":
                    return Value.FromNumber(CoupleRules.WeeksInStage(((EventScope)scope).World, _character));
                case "vive_con_pareja":
                    return Value.FromBool(CoupleRules.LivesWithPartner(((EventScope)scope).World, _character));
                case "crianza":
                    return Value.FromText(UpbringingKey(_character.Upbringing));
                case "padres_juntos":
                    return Value.FromBool(BirthFamilyRules.ParentsTogether(((EventScope)scope).World, _character));
                case "vive_con_mama":
                    return Value.FromBool(BirthFamilyRules.LivesWithParent(((EventScope)scope).World, _character, _character.MotherId));
                case "vive_con_papa":
                    return Value.FromBool(BirthFamilyRules.LivesWithParent(((EventScope)scope).World, _character, _character.FatherId));
                case "hermanastro":
                    {
                        Character? step = BirthFamilyRules.StepSiblings(((EventScope)scope).World, _character).FirstOrDefault(c => c.IsAlive);
                        return step == null ? Value.Null : Value.FromObject(new CharacterObject(step, _character));
                    }
                case "hito_hermano":
                    {
                        // Idea 33: en qué punto está tu relación con este hermano ('compiten', 'se_toleran', 'aliados').
                        var world = ((EventScope)scope).World;
                        Character viewer = Viewer(member);
                        return viewer.Id == _character.Id || !SiblingRules.IsSibling(world, viewer, _character)
                            ? Value.Null
                            : Value.FromText(SiblingRules.Key(SiblingRules.Stage(world, viewer, _character)));
                    }
                case "vive_bajo_tu_techo":
                    // Si vive en la misma casa que quien lo mira (Life.HouseholdRules), como un hermano con quien compartes pieza.
                    return Value.FromBool(HouseholdRules.LivingWith(((EventScope)scope).World, Viewer(member)).Any(c => c.Id == _character.Id));
                case "comparte_pieza":
                    // Boceto 5: si duerme en la misma pieza que alguno de sus hermanos (Life.RoomRules).
                    return Value.FromBool(RoomRules.SharesRoom(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "comparte_pieza_contigo":
                    return Value.FromBool(RoomRules.SharesRoomWith(((EventScope)scope).World, ((EventScope)scope).Content, Viewer(member)).Any(c => c.Id == _character.Id));
                case "es_hermanastro":
                    return Value.FromBool(BirthFamilyRules.StepSiblings(((EventScope)scope).World, Viewer(member)).Any(s => s.Id == _character.Id));
                case "abuelos_vivos":
                    return Value.FromNumber(BirthFamilyRules.LivingGrandparents(((EventScope)scope).World, _character));
                case "en_viudez":
                    return Value.FromBool(CoupleRules.WeeksWidowed(((EventScope)scope).World, _character).HasValue);
                case "semanas_viudez":
                    return Value.FromNumber(CoupleRules.WeeksWidowed(((EventScope)scope).World, _character) ?? 0);
                case "te_puede_gustar":
                    return Value.FromBool(CoupleRules.CouldAsk(((EventScope)scope).World, Viewer(member), _character));
                case "hay_quimica":
                    return Value.FromBool(CoupleRules.Chemistry(((EventScope)scope).World, Viewer(member), _character));
                case "pueden_salir":
                    return Value.FromBool(CoupleRules.CanDate(((EventScope)scope).World, Viewer(member), _character));
                case "manda_en_tu_area":
                    return Value.FromBool(InterestingPeopleRules.ManagesYourArea(((EventScope)scope).Content, Viewer(member), _character));
                case "sabe_de_lo_tuyo":
                    return Value.FromBool(InterestingPeopleRules.KnowsYourTrade(((EventScope)scope).Content, Viewer(member), _character));
                case "gente_interesante_conocida":
                    return Value.FromNumber(InterestingPeopleRules.MetCount(_character));
                case "viudo":
                    return Value.FromBool(_character.SpouseId.HasValue && ((EventScope)scope).World.TryGetCharacter(_character.SpouseId.Value, out Character? late) && !late.IsAlive);
                case "adoptado":
                    return Value.FromBool(_character.Adopted);
                case "dinero":
                    return Value.FromNumber((double)_character.Money);
                case "trabaja":
                    return Value.FromBool(_character.Job != null);
                case "tiene_cuenta":
                    return Value.FromBool(_character.Account != null);
                case "banco":
                    return TextOrNull(_character.Account?.BankId);
                case "en_que_anda":
                    return TextOrNull(WorkStatusKey(_character.WorkStatus));
                case "cumple_esta_semana":
                    return Value.FromBool(_character.AgeInWeeks(((EventScope)scope).World.Date) % Time.GameDate.WeeksPerYear == 0);
                case "meses_en_trabajo":
                    return Value.FromNumber(_character.Job?.MonthsInJob ?? 0);
                case "contrato":
                    // Paso 1b: 'plazo_fijo' o 'indefinido' con contrato; nada a honorarios, informal o sin trabajo.
                    return _character.Job == null || _character.Job.Kind != Economy.JobKind.Employee ? Value.Null
                        : Value.FromText(_character.Job.IsFixedTerm ? "plazo_fijo" : "indefinido");
                case "meses_para_fin_contrato":
                    return Value.FromNumber(Work.ContractRules.MonthsLeft(_character.Job) ?? -1);
                case "ultimo_sueldo":
                    return Value.FromNumber((double)(_character.LastJob?.Salary ?? 0));
                case "meses_ultimo_trabajo":
                    return Value.FromNumber(_character.LastJob?.MonthsInJob ?? 0);
                case "tipo_ultimo_trabajo":
                    return _character.LastJob == null ? Value.Null : Value.FromText(JobKindKey(_character.LastJob.Kind));
                case "testamento_forma":
                    // Cómo vas a firmar el testamento que dejaste listo (idea 18): 'notaria', 'escribano', 'olografo' o nada.
                    return _character.WillDraft == null ? Value.Null : Value.FromText(_character.WillDraft.Form);
                case "tiene_testamento":
                    return Value.FromBool(_character.Will != null);
                case "recuerdo_heredado":
                    // El objeto de la familia que te quedó (herencia, idea 13): 'reloj', 'maquina_coser', 'radio' o nada.
                    return Economy.KeepsakeRules.Latest(_character) is Economy.InheritanceRecord kept ? Value.FromText(kept.Keepsake) : Value.Null;
                case "herencia_pendiente":
                    return Value.FromNumber((double)PayrollToday(_character.PendingInheritance, scope));
                case "tipo_trabajo":
                    return _character.Job == null ? Value.Null : Value.FromText(JobKindKey(_character.Job.Kind));
                case "sueldo":
                    return Value.FromNumber((double)(_character.Job?.Salary ?? 0));
                case "hijos_menores":
                    return Value.FromNumber(((EventScope)scope).World.ChildrenOf(_character.Id).Count(c => c.IsAlive && c.AgeInYears(date) < 18));
                case "hijos_en_casa":
                    return Value.FromNumber(CustodyRules.ChildrenAtHome(((EventScope)scope).World, _character));
                case "hijos_con_otro":
                    return Value.FromNumber(CustodyRules.ChildrenWithOtherParent(((EventScope)scope).World, _character));
                case "hijos_a_cargo":
                    return Value.FromNumber(CustodyRules.ChildrenInCare(((EventScope)scope).World, _character));
                case "hijos_por_acordar":
                    return Value.FromNumber(CustodyRules.ChildrenToAgree(((EventScope)scope).World, _character));
                case "coprogenitor":
                    Character? coParent = CustodyRules.CoParent(((EventScope)scope).World, _character);
                    return coParent == null ? Value.Null : Value.FromObject(new CharacterObject(coParent, _character));
                case "gastos":
                    return Value.FromNumber((double)_character.LastExpenses.Where(l => l.Amount > 0).Sum(l => l.Amount));
                case "meses_en_rojo":
                    return Value.FromNumber(_character.MonthsInRed);
                case "semanas_desde_chequeo":
                    return Value.FromNumber(_character.LastCheckup.HasValue
                        ? ((EventScope)scope).World.Date.WeeksSince(_character.LastCheckup.Value)
                        : NeverAttendedWeeks);
                case "familia_con_cancer":
                    return Value.FromBool(MistakesLife.Core.Health.CheckupRules.FamilyHadCancer(((EventScope)scope).World, _character));
                case "meses_salud_baja":
                    return Value.FromNumber(_character.WeakMonths);
                case "meses_sin_tratar":
                    return Value.FromNumber(_character.Untreated?.Months ?? 0);
                case "sin_tratar_grave":
                    return Value.FromBool(_character.Untreated?.Serious ?? false);
                case "meses_triste":
                    return Value.FromNumber(_character.SadMonths);
                case "vivienda":
                    return TextOrNull(_character.Lease?.TypeId);
                case "vivienda_forma":
                    return TextOrNull(_character.Lease == null ? null : Economy.HousingRules.FormOf(((EventScope)scope).Content, _character, _character.Lease.TypeId));
                case "arriendo":
                    return Value.FromNumber((double)(_character.Lease?.MonthlyRent ?? 0));
                case "meses_contrato":
                    return Value.FromNumber(_character.Lease?.MonthsLeft ?? 0);
                case "compra":
                    return TextOrNull(_character.GroceryBasketId);
                case "prevision":
                    return TextOrNull(Health(scope) is Content.HealthCareDefinition coverageRules ? Economy.HealthCareRules.Coverage(coverageRules, _character) : null);
                case "prevision_privada":
                    return Value.FromBool(Health(scope) is Content.HealthCareDefinition privateRules && Economy.HealthCareRules.PlanOf(privateRules, _character) != null);
                case "tramo_salud":
                    return TextOrNull(Health(scope) is Content.HealthCareDefinition tierRules
                        ? Economy.HealthCareRules.Tier(tierRules, _character, MinimumWage(scope), PriceIndex(scope))
                        : null);
                case "precio_plan_salud":
                    return Value.FromNumber((double)PlanPriceToday(scope));
                case "creditos_casa_aprobados":
                    return Value.FromNumber(Economy.MortgageRules.ApprovedBanks(((EventScope)scope).Content, _character).Count);
                case "bancos_casa_esperando":
                    return Value.FromNumber(_character.HomePurchase?.Requests.Count(r => r.Result == null) ?? 0);
                case "tramite_casa":
                    // D7b-2: la decisión de los papeles de la casa que espera esta semana ("promesa", "clausula_no", "tasacion_baja", "titulos").
                    return TextOrNull(Economy.PaperworkRules.Due(((EventScope)scope).World, _character));
                case "puede_firmar_escritura":
                    return Value.FromBool(Economy.SigningRules.CanSign(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "puede_correr_firma":
                    return Value.FromBool(Economy.SigningRules.CanPostpone(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "hecho_tu_empresa":
                    // Mercado 3d: lo que informó esta semana tu empresa, si es de la bolsa ('' si nada).
                    return Value.FromText(Economy.StockMarketRules.EmployerEventNow(((EventScope)scope).World, _character) ?? string.Empty);
                case "empresa_en_bolsa":
                    return Value.FromBool(Economy.StockMarketRules.EmployerQuote(((EventScope)scope).World, _character) != null);
                case "es_gerente_general":
                    // Mercado 4c: si es hoy gerente general de una empresa de la bolsa.
                    return Value.FromBool(Economy.ManagerSuccessionRules.IsGeneralManager(((EventScope)scope).World, _character));
                case "acciones_tu_empresa":
                    {
                        Economy.StockQuote? quote = Economy.StockMarketRules.EmployerQuote(((EventScope)scope).World, _character);
                        return Value.FromNumber(quote == null ? 0 : _character.Portfolio?.Holding(quote.InstrumentId)?.Units ?? 0);
                    }

                case "casa_propia":
                    // D7b-2a-3: vive en la casa que compró (no basta con tener las llaves).
                    return Value.FromBool(Economy.HomeKeysRules.LivesInOwnHome(_character));
                case "tiene_casa_propia":
                    return Value.FromBool(_character.Home != null);
                case "puede_avisar_arriendo":
                    return Value.FromBool(Economy.HomeKeysRules.CanGiveNotice(_character));
                case "puede_esperar_aviso":
                    // El día de las llaves: arrienda y todavía le faltan meses de aviso por cumplir.
                    return Value.FromBool(Economy.HomeKeysRules.CanWaitForNotice(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "visita_vecino":
                    // D7b-2a-4: la visita que viene es la vuelta al barrio a conversar con el vecino.
                    return Value.FromBool(Economy.HomeVisitRules.IsNeighborVisit(_character));
                case "puede_ofrecer_casa":
                    return Value.FromBool(Economy.HomeVisitRules.CanOffer(_character));
                case "puede_preguntar_vecino":
                    return Value.FromBool(Economy.HomeVisitRules.CanAskNeighbor(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "vecino_conto":
                    // Lo que te contó el vecino: "nada", "humedad", "ruido" o "deuda_gastos_comunes"; nada si no le preguntaste.
                    return TextOrNull(Economy.HomeVisitRules.Told(_character));
                case "dominio_casa":
                    // El certificado de dominio: "" sin pedir, "pedido", "ok" o "no_calza".
                    return Value.FromText(Economy.PaperworkRules.DeedResult(((EventScope)scope).World, _character));
                case "puede_revisar_dominio":
                    return Value.FromBool(Economy.PaperworkRules.CanCheckDeed(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "puede_firmar_promesa":
                    return Value.FromBool(Economy.PaperworkRules.CanSignPromise(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "puede_pedir_clausula":
                    return Value.FromBool(Economy.PaperworkRules.CanAskClause(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "puede_pedir_rebaja_casa":
                    return Value.FromBool(Economy.PaperworkRules.CanAskDiscount(((EventScope)scope).World, _character));
                case "puede_seguir_igual_casa":
                    return Value.FromBool(Economy.PaperworkRules.CanGoOnAnyway(((EventScope)scope).World, _character));
                case "casa_con_credito":
                    return Value.FromBool(Economy.PaperworkRules.WithLoan(_character));
                case "problema_titulos":
                    return TextOrNull(_character.HomePurchase?.Paperwork?.TitleProblem);
                case "hora_medica":
                    return Value.FromBool(MistakesLife.Core.Health.HealthPlaceRules.IsDue(((EventScope)scope).World, _character));
                case "lugar_hora":
                    return TextOrNull(_character.Appointment?.PlaceId);
                case "cita_flechazo":
                    return Value.FromBool(Devices.FlechazoRules.IsDue(((EventScope)scope).World, _character));
                case "lugar_cita_flechazo":
                    return TextOrNull(Devices.FlechazoRules.DuePlace(((EventScope)scope).World, _character));
                case "consultas_contigo":
                    return Value.FromNumber(MistakesLife.Core.Health.HealthPlaceRules.VisitsWith(Viewer("consultas_contigo"), _character.Id));
                case "diagnosticos_sin_tratar":
                    return Value.FromNumber(MistakesLife.Core.Health.MedicalRecordRules.Diagnoses(((EventScope)scope).Content, _character, ((EventScope)scope).World.Date)
                        .Count(d => d.Value != null && d.Value.State == MistakesLife.Core.Health.MedicalEntry.Untreated));
                case "riesgos_altos":
                    return Value.FromNumber(MistakesLife.Core.Health.MedicalRecordRules.Risks(((EventScope)scope).World, ((EventScope)scope).Content, _character)
                        .Count(r => r.Value == MistakesLife.Core.Health.MedicalRecordRules.High));
                case "semanas_desde_atencion":
                    return Value.FromNumber(_character.LastHealthCareDate.HasValue
                        ? ((EventScope)scope).World.Date.WeeksSince(_character.LastHealthCareDate.Value)
                        : NeverAttendedWeeks);
                case "cuentas_incluidas":
                    return Value.FromBool(_character.Lease != null
                        && (Economy.HousingRules.RulesFor(((EventScope)scope).Content, _character)?.Type(_character.Lease.TypeId)?.IncludesBills ?? false));
                case "declaracion_pendiente":
                    return Value.FromBool(_character.PendingTaxReturn != null);
                case "declaracion_saldo":
                    return Value.FromNumber((double)(_character.PendingTaxReturn?.Balance ?? 0));
                case "deuda":
                    return Value.FromNumber((double)_character.Debts.Sum(d => d.Balance));
                case "credito_consumo":
                    // Lo que debe del crédito de consumo que se pide en el banco (D6-2b), sin nombrar la deuda del país.
                    string? loanDebt = Economy.BankRules.BanksFor(((EventScope)scope).Content, _character)?.Loan?.Debt;
                    return Value.FromNumber(loanDebt == null ? 0 : (double)_character.Debts.Where(d => d.TypeId == loanDebt).Sum(d => d.Balance));
                case "cuentas_atrasadas":
                    // Las cuentas que no alcanzó a pagar sin línea de crédito (D6-2d), en dinero de hoy.
                    return Value.FromNumber((double)_character.UnpaidBills);
                case "tarjeta_nivel":
                    // Qué tarjeta de crédito tiene (D6-2c): 0 ninguna, 1 la más simple de su país, 2 la que sigue...
                    string? card = _character.Account?.Card;
                    Content.CreditCardsDefinition? cards = Economy.BankRules.BanksFor(((EventScope)scope).Content, _character)?.Cards;
                    Content.CreditCardDefinition? owned = card == null ? null : cards?.Card(card);
                    return Value.FromNumber(owned == null ? 0 : cards!.Cards.IndexOf(owned) + 1);
                case "ahorro":
                    // Lo que tiene ahorrado en el banco, en todas sus metas (D6-3c), en dinero de hoy.
                    return Value.FromNumber((double)(_character.Account?.Saved ?? 0));
                case "tiene_deposito":
                    // Si tiene un depósito a plazo corriendo (D6-3c): el certificado queda en la mesa.
                    return Value.FromBool(SavingsOfKind(scope, Content.SavingsProductDefinition.Deposit, running: true));
                case "tiene_libreta":
                    // Si tiene plata en una cuenta de ahorro (D6-3c): la libreta queda en la mesa.
                    return Value.FromBool(SavingsOfKind(scope, Content.SavingsProductDefinition.Account, running: false));
                case "puede_pedir_tarjeta":
                    // Si su banco le daría hoy alguna tarjeta de crédito y todavía no tiene una (D6-2c).
                    return Value.FromBool(_character.Account?.Card == null
                        && (Economy.CreditCardRules.Offers(((EventScope)scope).World, ((EventScope)scope).Content, _character)?.Any(o => o.Approved) ?? false));
                case "cuotas_deudas":
                    return Value.FromNumber((double)_character.LastDebtPayment);
                case "moroso":
                    return Value.FromBool(_character.Delinquent);
                case "gano_con_dato":
                    // Tanda 3 de cartas: compró o vendió con un dato de adentro y le fue bien (el dato que
                    // todavía recuerda la bolsa, del último año).
                    return Value.FromBool(((EventScope)scope).World.StockMarkets
                        .Any(m => m.Tips.Any(t => t.ToId == _character.Id && t.Inside && t.Gain > 0)));
                case "puede_repactar":
                    return Value.FromBool(Economy.DebtSystem.CanReschedule(_character, Debts(scope)));
                case "meses_cotizados":
                    return Value.FromNumber(_character.ContributedMonths);
                case "fondo_pension":
                    return Value.FromNumber((double)PayrollToday(_character.PensionFund, scope));
                case "en_duelo":
                    return Value.FromBool(GriefRules.CurrentPain(_character, ((EventScope)scope).World.Date) > 0);
                case "en_terapia":
                    // D8-4a: si va a la psicóloga ahora.
                    return Value.FromBool(MistakesLife.Core.Health.TherapyRules.Current(_character) != null);
                case "derivado_psicologa":
                    return Value.FromBool(MistakesLife.Core.Health.TherapyRules.Referred(_character));
                case "terapia_forma":
                    return Value.FromText(MistakesLife.Core.Health.TherapyRules.Current(_character)?.FormId ?? string.Empty);
                case "terapia_sesiones":
                    return Value.FromNumber(MistakesLife.Core.Health.TherapyRules.Current(_character)?.Sessions ?? 0);
                case "terapia_avance":
                    return Value.FromNumber(MistakesLife.Core.Health.TherapyRules.Current(_character)?.Progress ?? 0);
                case "pena":
                    return Value.FromNumber(GriefRules.CurrentPain(_character, ((EventScope)scope).World.Date));
                case "lazo":
                    return Value.FromText(GriefRules.Of(Viewer(member), _character.Id)?.Relation ?? string.Empty);
                case "peso_duelo":
                    return Value.FromNumber(GriefRules.Of(Viewer(member), _character.Id)?.Weight ?? 0);
                case "semanas_desde_muerte":
                    return Value.FromNumber(_character.DeathDate.HasValue ? ((EventScope)scope).World.Date.WeeksSince(_character.DeathDate.Value) : -1);
                case "seguro_desempleo_saldo":
                    return Value.FromNumber((double)PayrollToday(_character.UnemploymentFund, scope));
                case "cobrando_seguro_desempleo":
                    return Value.FromBool(_character.Job == null && _character.UnemploymentClaim is Economy.UnemploymentClaim claim
                        && claim.HasRight && !claim.Finished);
                case "pagos_seguro_desempleo":
                    return Value.FromNumber(_character.UnemploymentClaim?.Payments.Count ?? 0);
                case "ultimo_pago_seguro_desempleo":
                    return Value.FromNumber((double)(_character.UnemploymentClaim?.Payments.LastOrDefault()?.Amount ?? 0));
                case "pension_estimada":
                    return Value.FromNumber((double)PayrollToday(Economy.PensionSystem.EstimatedPension(_character, Pensions(scope)), scope));
                case "jubilado":
                    return Value.FromBool(_character.Pension.HasValue);
                case "pension":
                    return Value.FromNumber((double)_character.LastPensionPayment);
                case "pension_universal":
                    return Value.FromBool(_character.ReceivesUniversalPension);
                case "sueldo_liquido":
                    return Value.FromNumber(_character.Job == null ? 0 : (double)(_character.LastPayslip?.Net ?? 0));
                case "hijos":
                    return Value.FromNumber(((EventScope)scope).World.ChildrenOf(_character.Id).Count(c => c.IsAlive));
                case "carino":
                case "confianza":
                case "respeto":
                case "rencor":
                    return Value.FromNumber(Feeling(RelationshipRules.Feelings(((EventScope)scope).World, _character, Viewer(member)), member));
                case "en_tu_equipo":
                    return Value.FromBool(Work.WorkRules.Colleagues(((EventScope)scope).World, Viewer(member)).Any(c => c.Id == _character.Id));
                case "es_conocido":
                    return Value.FromBool(Viewer(member).RelationshipWith(_character.Id) is Relationship known
                        && ActionRules.IsAcquaintance(((EventScope)scope).World, Viewer(member), _character, known));
                case "quiere_amistad":
                    return Value.FromBool(Education.SchoolRules.ReadyForFriendship(((EventScope)scope).World, Viewer(member), _character));
                case "recomendado":
                    return Value.FromBool(Work.WorkRules.InTeam(Viewer(member)) && Viewer(member).Team!.RecommendedIds.Contains(_character.Id));
                case "vive_contigo":
                    return Value.FromBool(Economy.HousingRules.IsRoommate(((EventScope)scope).World, Viewer(member), _character.Id));
                case "tiene_negocio":
                    return Value.FromBool(_character.Venture != null);
                case "negocio_formal":
                    return Value.FromBool(_character.Venture?.Formal ?? false);
                case "meses_negocio":
                    return Value.FromNumber(_character.Venture?.MonthsOpen ?? 0);
                case "ganancia_negocio":
                    return Value.FromNumber((double)(_character.Venture?.LastShare ?? 0));
                case "ganado_negocio":
                    return Value.FromNumber((double)(_character.Venture?.TotalShare ?? 0));
                case "es_tu_socio":
                    return Value.FromBool(Viewer(member).Venture?.PartnerId == _character.Id);
                case "es_tu_pareja":
                    return Value.FromBool(Viewer(member).PartnerId == _character.Id);
                case "tiene_equipo":
                    return Value.FromBool(Work.WorkRules.InTeam(_character));
                case "comparte_arriendo":
                    return Value.FromBool(Economy.HousingRules.Roommates(((EventScope)scope).World, _character).Count > 0);
                case "espera_aviso_roomie":
                    return Value.FromBool(_character.Lease?.RoommateAdWeek != null);
                case "puede_ser_tu_roomie":
                    return Value.FromBool(Economy.RoommateRules.WhyApplicant(((EventScope)scope).World, ((EventScope)scope).Content, Viewer(member), _character) == Economy.RoommateRules.Refusal.None);
                case "llego_por_aviso":
                    return Value.FromBool(Viewer(member).Lease?.AdRoommateIds.Contains(_character.Id) ?? false);
                case "vecinos":
                    return Value.FromNumber(Economy.NeighborRules.Neighbors(((EventScope)scope).World, _character).Count);
                case "denuncias_comuna":
                    return Value.FromNumber(_character.Residence == null
                        ? 0
                        : Economy.ListingRules.Commune(((EventScope)scope).Content, _character, _character.Residence.CommuneId)?.Facts?.CrimeReportsPer100k ?? 0);
                case "roomies":
                    return Value.FromNumber(Economy.HousingRules.Roommates(((EventScope)scope).World, _character).Count);
                case "cabe_roomie":
                    return Value.FromBool(Economy.RoommateRules.HasRoom(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "vinculo":
                    string? bond = RelationshipRules.BondKey(_character.RelationshipWith(Viewer(member).Id)?.Bond ?? RelationshipBond.None);
                    return TextOrNull(bond);
                case "amigos":
                    return Value.FromNumber(RelationshipRules.WithBond(((EventScope)scope).World, _character, RelationshipBond.Friend).Count);
                case "amigo":
                    return Closest(RelationshipBond.Friend, scope);
                case "colega":
                    return Closest(RelationshipBond.Colleague, scope);
                case "rival":
                    return Closest(RelationshipBond.Rival, scope);
                case "ex":
                    return Closest(RelationshipBond.Ex, scope);
                case "area":
                    return TextOrNull(_character.Job?.Position?.AreaId);
                case "cargo":
                    return TextOrNull(_character.Job?.Position?.PositionId);
                case "cargo_anterior":
                    return _character.Job?.Position == null
                        ? Value.Null
                        : TextOrNull(((EventScope)scope).Content.GetCareerPosition(_character.Job.Position.PositionId).Previous?.Id);
                case "ultimo_cargo":
                    return TextOrNull((_character.Job?.Position ?? _character.LastPosition)?.PositionId);
                case "ultima_area":
                    return TextOrNull((_character.Job?.Position ?? _character.LastPosition)?.AreaId);
                case "meses_en_cargo":
                    return Value.FromNumber(_character.Job?.Position == null ? 0 : _character.Job.MonthsInPosition);
                case "desempeno":
                    return Value.FromNumber(_character.Job == null ? 0 : _character.Job.Performance);
                case "con_tareas":
                    return Value.FromBool(Work.WorkTaskRules.CareerWithTasks(((EventScope)scope).Content, _character.Job) != null);
                case "tarea_pendiente":
                    return TextOrNull(Work.WorkTaskRules.Pending(_character, ((EventScope)scope).World.Date.TotalWeeks)?.Id);
                case "tarea_postergada":
                    return Value.FromBool(Work.WorkTaskRules.Pending(_character, ((EventScope)scope).World.Date.TotalWeeks)?.Postponed ?? false);
                case "tarea_con_preguntas":
                    {
                        Work.WorkTask? pending = Work.WorkTaskRules.Pending(_character, ((EventScope)scope).World.Date.TotalWeeks);
                        return Value.FromBool(pending != null && ((EventScope)scope).Content.GetCareerTask(pending.Id).Units.Count > 0);
                    }
                case "tareas_del_mes":
                    return Value.FromNumber(_character.Job?.Tasks.Count ?? 0);
                case "oficio":
                    return TextOrNull(Work.OccupationRules.CareerOf(((EventScope)scope).Content, _character.Job)?.Id);
                case "meta":
                    return Value.FromNumber(_character.Job?.GoalPercent ?? 0);
                case "en_desafio":
                    return Value.FromBool(_character.Job?.Challenge != null);
                case "meses_bajo_meta":
                    return Value.FromNumber(_character.Job?.MonthsUnderGoal ?? 0);
                case "amonestaciones":
                    return Value.FromNumber(_character.Job?.Warnings ?? 0);
                case "dias_vacaciones":
                    return Value.FromNumber(Math.Floor(_character.Job?.VacationDays ?? 0));
                case "renuncio":
                    return Value.FromBool(_character.Job?.LeavingWeek != null);
                case "semanas_para_irse":
                    return Value.FromNumber(_character.Job?.LeavingWeek == null ? 0 : Math.Max(0, _character.Job.LeavingWeek.Value - ((EventScope)scope).World.Date.TotalWeeks));
                case "pago_vacaciones":
                    return Value.FromNumber((double)VacationPay((EventScope)scope));
                case "pago_variable":
                    return Value.FromNumber((double)((_character.Job?.VariablePay ?? 0) + (_character.Job?.Tips ?? 0)));
                case "puede_ascender":
                    return Value.FromBool(Promotions(scope).Count > 0);
                case "caminos_ascenso":
                    return Value.FromNumber(Promotions(scope).Count);
                case "empresa_tamano":
                    return TextOrNull(Economy.CompanyRules.SizeOf(((EventScope)scope).World, ((EventScope)scope).Content, _character)?.Id);
                case "empresa_mayor":
                    Content.CompanySizeDefinition? current = Economy.CompanyRules.SizeOf(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return current == null ? Value.Null : TextOrNull(Economy.CompanyRules.Definition(((EventScope)scope).Content, _character)?.Bigger(current.Id)?.Id);
                case "empresa_quebro":
                    return Value.FromBool(((EventScope)scope).World.CompanyById(_character.Job?.CompanyId)?.IsOpen == false);
                case "tope_de_empresa":
                    return Value.FromBool(Economy.CompanyRules.AtCompanyTop(((EventScope)scope).World, ((EventScope)scope).Content, _character));
                case "en_la_cima":
                    return Value.FromBool(_character.Job?.Position != null && ((EventScope)scope).Content.GetCareerPosition(_character.Job.Position.PositionId).IsTop);
                case "busqueda":
                    return TextOrNull(_character.JobSearch?.MethodId);
                case "busca_en":
                    return TextOrNull(_character.JobSearch?.Target);
                case "semanas_buscando":
                    return Value.FromNumber(_character.JobSearch?.Weeks ?? 0);
                case "postulaciones":
                    return Value.FromNumber(_character.JobSearch?.Applications ?? 0);
                case "entrevistas":
                    return Value.FromNumber(_character.JobSearch?.Interviews ?? 0);
                case "rechazos":
                    return Value.FromNumber(_character.JobSearch?.Rejections ?? 0);
                case "entrevista_por_llamada":
                    return Value.FromBool(Economy.JobCallRules.ByPhone(_character));
                case "llamada_entrante":
                    return Value.FromBool(Economy.JobCallRules.Ringing(_character));
                case "entrevista_pendiente":
                    return Value.FromBool(_character.JobSearch?.Stage == Economy.JobSearchStage.Interview);
                case "tiene_oferta":
                    return Value.FromBool(_character.JobSearch?.Stage == Economy.JobSearchStage.Offer);
                case "oferta_area":
                    return _character.JobSearch?.Stage == Economy.JobSearchStage.Offer && _character.JobSearch.TargetsArea
                        ? Value.FromText(_character.JobSearch.Target)
                        : Value.Null;
                case "oferta_negociada":
                    return Value.FromBool(_character.JobSearch?.Stage == Economy.JobSearchStage.Offer && _character.JobSearch.Negotiated);
                case "oferta_mejorada":
                    return Value.FromBool(_character.JobSearch?.Stage == Economy.JobSearchStage.Offer && Economy.JobSearchRules.Improved(_character.JobSearch));
                case "cita_entrevista":
                    return Value.FromBool(Economy.JobMeetingRules.HasMeeting(_character));
                case "dia_de_entrevista":
                    return Value.FromBool(Economy.JobMeetingRules.Due(((EventScope)scope).World, _character));
                case "oferta_en_persona":
                    return Value.FromBool(_character.JobSearch?.Stage == Economy.JobSearchStage.Offer && _character.JobSearch.OfferInPerson);
                case "oferta_por_correo":
                    return Value.FromBool(_character.JobSearch?.Stage == Economy.JobSearchStage.Offer && _character.JobSearch.OfferByMail);
                case "correo_en_camino":
                    return Value.FromBool(_character.JobSearch?.MailPending == true);
                case "contacto":
                    return Relative(_character.JobSearch?.ContactId, scope);
                case "tiene_celular":
                    return Value.FromBool(_character.Phone != null);
                case "tiene_correo":
                    return Value.FromBool(_character.Mail != null);
                case "pide_app":
                    return Value.FromBool(Devices.AppStoreRules.AskedApp(_character) != null);
                case "pide_app_falsa":
                    return Value.FromBool(Devices.AppStoreRules.FakeApp(_character) != null);
                case "pide_permisos_app":
                    return Value.FromBool(Devices.AppStoreRules.PermissionsApp(_character) != null);
                case "pide_permiso_app":
                    return Value.FromBool(Devices.AppStoreRules.PermissionApp(_character) != null);
                case "apps_edad_falsa":
                    return Value.FromBool(Devices.AppStoreRules.UnderageApps(((EventScope)scope).World, ((EventScope)scope).Content, _character).Count > 0);
                case "correos":
                    return Value.FromNumber(_character.Mail?.Messages.Count ?? 0);
                case "correos_sin_leer":
                    return Value.FromNumber(_character.Mail?.UnreadCount ?? 0);
                case "mensajes_sin_leer":
                    return Value.FromNumber(_character.Chats?.UnreadCount ?? 0);
                default:
                    throw new ScriptException($"jugador.{member} no existe.");
            }
        }

        /// <summary>Lleva un monto en dinero de los paquetes a precios de hoy del país donde vive.</summary>
        private decimal PayrollToday(decimal amount, IScriptScope scope)
        {
            string? country = _character.Residence?.CountryId;
            Economy.CountryEconomy? economy = country == null ? null : ((EventScope)scope).World.EconomyOf(country);
            return Economy.PayrollCalculator.ToToday(amount, economy?.PriceIndex ?? 1);
        }

        /// <summary>Las reglas de deudas del país donde vive, o null.</summary>
        private Content.DebtsDefinition? Debts(IScriptScope scope)
        {
            string? country = _character.Residence?.CountryId;
            return country == null ? null : ((EventScope)scope).Content.GetCountry(country).Economy?.Debts;
        }

        /// <summary>Las reglas de pensiones del país donde vive, o null.</summary>
        private Content.PensionsDefinition? Pensions(IScriptScope scope)
        {
            string? country = _character.Residence?.CountryId;
            return country == null ? null : ((EventScope)scope).Content.GetCountry(country).Economy?.Pensions;
        }

        /// <summary>El sistema de salud del país donde vive, o null.</summary>
        private Content.HealthCareDefinition? Health(IScriptScope scope) =>
            Economy.HealthCareRules.RulesFor(((EventScope)scope).Content, _character);

        private double PriceIndex(IScriptScope scope) =>
            _character.Residence == null ? 1 : ((EventScope)scope).World.EconomyOf(_character.Residence.CountryId)?.PriceIndex ?? 1;

        private decimal MinimumWage(IScriptScope scope) =>
            _character.Residence == null ? 0 : ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).Economy?.Salaries?.Minimum ?? 0;

        /// <summary>Lo que cuesta al mes su plan privado a su edad, a precios de hoy (0 si está en la pública).</summary>
        private decimal PlanPriceToday(IScriptScope scope)
        {
            Content.HealthCareDefinition? rules = Health(scope);
            Content.HealthPlanDefinition? plan = rules == null ? null : Economy.HealthCareRules.PlanOf(rules, _character);
            return plan == null
                ? 0
                : Economy.PayrollCalculator.ToToday(Economy.HealthCareRules.PlanPrice(rules!, plan, _character.AgeInYears(((EventScope)scope).World.Date)), PriceIndex(scope));
        }

        private static Value TextOrNull(string? text) => text == null ? Value.Null : Value.FromText(text);

        /// <summary>
        /// jugador.unirse('union.chile.matrimonio'): se casa (o firma la unión civil) con su
        /// pareja actual, en ambos sentidos. La unión debe existir en su país y no puede
        /// estar unido con otra persona (primero se divorcia).
        /// </summary>
        private void Unite(EventScope scope, string unionId)
        {
            scope.RequireWritable("jugador." + UniteMethod);
            if (_character.Residence == null || !scope.Content.GetCountry(_character.Residence.CountryId).CivilUnions.Contains(unionId))
            {
                throw new ScriptException($"jugador.unirse('{unionId}'): esa unión no existe en el país donde vive (uniones_civiles).");
            }

            if (!_character.PartnerId.HasValue || !scope.World.TryGetCharacter(_character.PartnerId.Value, out Character? partner))
            {
                throw new ScriptException("jugador.unirse(): no tiene pareja; revisa jugador.pareja != nada antes.");
            }

            if (LivingSpouse(scope) != null && _character.SpouseId != partner.Id)
            {
                throw new ScriptException("jugador.unirse(): ya está unido con otra persona; revisa jugador.union == nada antes.");
            }

            _character.SpouseId = partner.Id;
            _character.UnionTypeId = unionId;
            partner.SpouseId = _character.Id;
            partner.UnionTypeId = unionId;
            _character.WeddingDate = null;
            _character.ClearFlag(ProposalRules.EngagedFlag);

            // Al casarse (o unirse) se van a vivir juntos, si todavía no.
            if (CoupleRules.Stage(_character) != CoupleStage.LivingTogether)
            {
                CoupleRules.SetStage(scope.World, _character, CoupleStage.LivingTogether);
            }
        }

        /// <summary>jugador.terminar_union(): termina la unión ante la ley (la sentencia de divorcio, el aviso de término), para los dos.</summary>
        private void EndUnion(EventScope scope)
        {
            if (_character.SpouseId.HasValue && scope.World.TryGetCharacter(_character.SpouseId.Value, out Character? spouse) && spouse.SpouseId == _character.Id)
            {
                spouse.SpouseId = null;
                spouse.UnionTypeId = null;
            }

            _character.SpouseId = null;
            _character.UnionTypeId = null;
            PropertyRegimeRules.Clear(_character);
        }

        /// <summary>Con quién está unido ante la ley, si sigue vivo (si murió, ya no hay unión: quedó viudo).</summary>
        private Character? LivingSpouse(IScriptScope scope) =>
            _character.SpouseId.HasValue && _character.UnionTypeId != null
            && ((EventScope)scope).World.TryGetCharacter(_character.SpouseId.Value, out Character? spouse) && spouse.IsAlive
                ? spouse
                : null;

        private Value Relative(int? id, IScriptScope scope)
        {
            if (id.HasValue && ((EventScope)scope).World.TryGetCharacter(id.Value, out Character? relative))
            {
                return Value.FromObject(new CharacterObject(relative, _character));
            }

            return Value.Null;
        }

        private Value Closest(RelationshipBond bond, IScriptScope scope)
        {
            Character? other = RelationshipRules.Closest(((EventScope)scope).World, _character, bond);
            return other == null ? Value.Null : Value.FromObject(new CharacterObject(other, _character));
        }

        /// <summary>La persona por quien se preguntan los sentimientos; error si se llegó directo (jugador.carino).</summary>
        /// <summary>Lo que le pagarían por las vacaciones no tomadas (de su trabajo, o del último).</summary>
        private decimal VacationPay(EventScope scope)
        {
            Economy.Job? job = _character.Job ?? _character.LastJob;
            if (job == null || _character.Residence == null)
            {
                return 0;
            }

            return Work.VacationRules.PayFor(scope.Content.GetCountry(_character.Residence.CountryId).Economy?.Vacations, job);
        }

        private Character Viewer(string member)
        {
            return _viewer ?? throw new ScriptException(
                $"{member} solo se usa en otra persona a la que se llega desde alguien (es sobre lo que siente por él), por ejemplo jugador.madre.{member} o jugador.amigo.{member}.");
        }

        /// <summary>Con quién se cría, como texto del lenguaje de condiciones (jugador.crianza).</summary>
        public static string UpbringingKey(Upbringing upbringing)
        {
            switch (upbringing)
            {
                case Upbringing.WithGrandparents:
                    return "con_abuelos";
                case Upbringing.Relatives:
                    return "familia";
                case Upbringing.Residence:
                    return "residencia";
                default:
                    return "padres";
            }
        }

        /// <summary>Clave de la etapa con su pareja (jugador.etapa_pareja).</summary>
        public static string? CoupleStageKey(CoupleStage? stage)
        {
            switch (stage)
            {
                case CoupleStage.Dating:
                    return "saliendo";
                case CoupleStage.Steady:
                    return "pololeo";
                case CoupleStage.LivingTogether:
                    return "convive";
                default:
                    return null;
            }
        }

        private static string? WorkStatusKey(WorkStatus? status)
        {
            switch (status)
            {
                case WorkStatus.Working:
                    return "trabaja";
                case WorkStatus.Unemployed:
                    return "busca_pega";
                case WorkStatus.Studying:
                    return "estudia";
                case WorkStatus.Retired:
                    return "jubilado";
                case WorkStatus.Inactive:
                    return "nada";
                default:
                    return null;
            }
        }

        private static int Feeling(Relationship feelings, string member)
        {
            switch (member)
            {
                case "carino":
                    return feelings.Affection;
                case "confianza":
                    return feelings.Trust;
                case "respeto":
                    return feelings.Respect;
                default:
                    return feelings.Resentment;
            }
        }

        private static RelationshipBond ParseBond(string method, string key)
        {
            if (!RelationshipRules.TryParseBond(key, out RelationshipBond bond))
            {
                throw new ScriptException($"{method}('{key}'): el lazo debe ser 'amistad', 'colega' o 'rival'.");
            }

            return bond;
        }

        public void Set(string member, Value value, IScriptScope scope)
        {
            ((EventScope)scope).RequireWritable("jugador." + member);
            if (member == "dinero")
            {
                // Se guarda en unidades enteras de la moneda (sin centavos).
                // Queda en la cartola con la opción que lo causó (lo que eligió el jugador).
                EventScope events = (EventScope)scope;
                decimal target = Math.Round((decimal)value.AsNumber("jugador.dinero"), MidpointRounding.AwayFromZero);
                Seeds.SeedOrigin? origin = events.Origin;
                _character.Move(events.World.Date, origin?.OptionTextKey ?? origin?.EventId ?? "movimiento.otro", target - _character.Money, origin?.EventId ?? "");
                return;
            }

            int number = (int)Math.Round(value.AsNumber("jugador." + member), MidpointRounding.AwayFromZero);
            switch (member)
            {
                case "carino":
                case "confianza":
                case "respeto":
                case "rencor":
                    Relationship feelings = RelationshipRules.Edit(((EventScope)scope).World, _character, Viewer(member));
                    if (member == "carino")
                    {
                        feelings.Affection = number;
                    }
                    else if (member == "confianza")
                    {
                        feelings.Trust = number;
                    }
                    else if (member == "respeto")
                    {
                        feelings.Respect = number;
                    }
                    else
                    {
                        feelings.Resentment = number;
                    }

                    break;
                case "salud":
                    _character.Stats.Health = number;
                    break;
                case "desempeno":
                    if (_character.Job == null)
                    {
                        throw new ScriptException("jugador.desempeno solo se puede cambiar si trabaja (revisa jugador.trabaja).");
                    }

                    _character.Job.Performance = number;
                    break;
                case "amonestaciones":
                    if (_character.Job == null)
                    {
                        throw new ScriptException("jugador.amonestaciones solo se puede cambiar si trabaja (revisa jugador.trabaja).");
                    }

                    _character.Job.Warnings = Math.Max(0, number);
                    break;
                case "meses_bajo_meta":
                    if (_character.Job == null)
                    {
                        throw new ScriptException("jugador.meses_bajo_meta solo se puede cambiar si trabaja (revisa jugador.trabaja).");
                    }

                    _character.Job.MonthsUnderGoal = Math.Max(0, number);
                    break;
                case "felicidad":
                    _character.Stats.Happiness = number;
                    break;
                case "inteligencia":
                    _character.Stats.Smarts = number;
                    break;
                case "energia":
                    _character.Stats.Energy = number;
                    break;
                case "apariencia":
                    _character.Stats.Looks = number;
                    break;
                case "semestres_aprobados":
                    if (_character.Studies == null)
                    {
                        throw new ScriptException("jugador.semestres_aprobados solo se puede cambiar mientras estudia.");
                    }

                    _character.Studies.CompletedSemesters = number;
                    break;
                default:
                    throw new ScriptException($"jugador.{member} no se puede cambiar.");
            }
        }

        /// <summary>La escala de notas del país donde vive, o null.</summary>
        private Content.GradeScaleDefinition? Scale(IScriptScope scope) =>
            _character.Residence == null ? null : ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).GradeScale;

        public Value Call(string method, Value[] args, IScriptScope scope)
        {
            switch (method)
            {
                case "aliviar_duelo":
                    {
                        ((EventScope)scope).RequireWritable("persona.aliviar_duelo");
                        Grief? grief = GriefRules.Of(Viewer(method + "()"), _character.Id);
                        if (args.Length != 1 || args[0].Kind != ValueKind.Number)
                        {
                            throw new ScriptException("persona.aliviar_duelo necesita las semanas que se acorta el duelo.");
                        }

                        if (grief != null)
                        {
                            grief.ReliefWeeks = Math.Max(0, grief.ReliefWeeks + (int)args[0].AsNumber("aliviar_duelo"));
                        }

                        return Value.Null;
                    }
                case "preparar_prueba":
                    {
                        ((EventScope)scope).RequireWritable("jugador.preparar_prueba");
                        Education.SchoolRecord? record = _character.SchoolRecord;
                        if (record == null || !record.TestPending)
                        {
                            throw new ScriptException("jugador.preparar_prueba solo sirve con una prueba anunciada (revisa jugador.prueba_anunciada).");
                        }

                        if (args.Length != 1 || args[0].Kind != ValueKind.Number)
                        {
                            throw new ScriptException("jugador.preparar_prueba necesita un número de 0 a 3.");
                        }

                        record.TestPreparation = Math.Max(record.TestPreparation, Math.Max(0, Math.Min(Education.GradeRules.MaxPreparation, (int)args[0].AsNumber("preparar_prueba"))));
                        return Value.Null;
                    }
                case "copiar_en_prueba":
                    {
                        ((EventScope)scope).RequireWritable("jugador.copiar_en_prueba");
                        Education.SchoolRecord? record = _character.SchoolRecord;
                        if (record == null || !record.TestPending)
                        {
                            throw new ScriptException("jugador.copiar_en_prueba solo sirve con una prueba anunciada (revisa jugador.prueba_anunciada).");
                        }

                        record.TestCheating = true;
                        return Value.Null;
                    }
                case "hacer_tarea":
                    {
                        ((EventScope)scope).RequireWritable("jugador.hacer_tarea");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Text || !Work.WorkTaskRules.Approaches.Contains(args[0].AsText("hacer_tarea")))
                        {
                            throw new ScriptException("jugador.hacer_tarea necesita la forma: " + string.Join(", ", Work.WorkTaskRules.Approaches.Select(a => "'" + a + "'")) + ".");
                        }

                        if (Work.WorkTaskRules.Pending(_character, ((EventScope)scope).World.Date.TotalWeeks) == null)
                        {
                            throw new ScriptException("jugador.hacer_tarea solo sirve cuando toca una tarea (revisa jugador.tarea_pendiente).");
                        }

                        Work.WorkTaskRules.Do(((EventScope)scope).World, _character, args[0].AsText("hacer_tarea"));
                        return Value.Null;
                    }
                case "pedir_ascenso":
                    ((EventScope)scope).RequireWritable("jugador.pedir_ascenso");
                    return Value.FromBool(AskPromotion((EventScope)scope, args));
                case "entregar":
                    {
                        ((EventScope)scope).RequireWritable("jugador.entregar");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Number || args[0].AsNumber("entregar") < -1 || args[0].AsNumber("entregar") > 2)
                        {
                            throw new ScriptException("jugador.entregar necesita el esfuerzo, de -1 (a último minuto) a 2 (hacerlo todo tú).");
                        }

                        if (_character.Studies == null || Education.ProjectRules.Pending(((EventScope)scope).Content, _character.Studies) == null)
                        {
                            throw new ScriptException("jugador.entregar solo sirve cuando toca una entrega (revisa jugador.entrega_pendiente).");
                        }

                        Education.ProjectRules.Deliver(((EventScope)scope).World, ((EventScope)scope).Content, _character, (int)args[0].AsNumber("entregar"));
                        return Value.Null;
                    }
                case "elegir_electivo":
                    {
                        ((EventScope)scope).RequireWritable("jugador.elegir_electivo");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Text || _character.Studies == null)
                        {
                            throw new ScriptException("jugador.elegir_electivo necesita el área de su carrera ('carrera.software.area.datos') y que esté estudiando.");
                        }

                        try
                        {
                            Education.ProjectRules.ChooseElective(((EventScope)scope).Content, _character, args[0].AsText("jugador.elegir_electivo"));
                        }
                        catch (ArgumentException error)
                        {
                            throw new ScriptException("jugador.elegir_electivo: " + error.Message);
                        }

                        return Value.Null;
                    }
                case "rendir_paes":
                    {
                        ((EventScope)scope).RequireWritable("jugador.rendir_paes");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Number || args[0].AsNumber("rendir_paes") < 0
                            || args[0].AsNumber("rendir_paes") > Education.AdmissionRules.MaxPreparation)
                        {
                            throw new ScriptException("jugador.rendir_paes necesita cuánto se preparó, de 0 (nada) a 3 (preuniversitario completo).");
                        }

                        if (_character.Residence == null || ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).Admission == null)
                        {
                            throw new ScriptException("jugador.rendir_paes solo sirve en un país con \"admision\" (revisa jugador.pais).");
                        }

                        Education.AdmissionRules.Take(((EventScope)scope).World, ((EventScope)scope).Content, _character, (int)args[0].AsNumber("rendir_paes"));
                        return Value.Null;
                    }
                case "inscribir_taller":
                    {
                        ((EventScope)scope).RequireWritable("jugador.inscribir_taller");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Text)
                        {
                            throw new ScriptException("jugador.inscribir_taller necesita el taller ('actuacion', 'musica' o 'futbol').");
                        }

                        try
                        {
                            Education.WorkshopRules.Enroll(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsText("jugador.inscribir_taller"));
                        }
                        catch (ArgumentException error)
                        {
                            throw new ScriptException("jugador.inscribir_taller: " + error.Message);
                        }

                        return Value.Null;
                    }
                case "postular_centro":
                    {
                        ((EventScope)scope).RequireWritable("jugador.postular_centro");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Text)
                        {
                            throw new ScriptException("jugador.postular_centro necesita el cargo ('presidencia', 'tesoreria' o 'secretaria').");
                        }

                        try
                        {
                            Education.StudentCouncilRules.Run(((EventScope)scope).World, _character, args[0].AsText("jugador.postular_centro"));
                        }
                        catch (ArgumentException error)
                        {
                            throw new ScriptException("jugador.postular_centro: " + error.Message);
                        }

                        return Value.Null;
                    }
                case "faltar":
                    {
                        ((EventScope)scope).RequireWritable("jugador.faltar");
                        if (args.Length != 1 || args[0].Kind != ValueKind.Number || args[0].AsNumber("faltar") < 1 || args[0].AsNumber("faltar") > 5)
                        {
                            throw new ScriptException("jugador.faltar necesita cuántos días de clases (de 1 a 5).");
                        }

                        Education.GradeRules.Skip(_character, (int)args[0].AsNumber("faltar"));
                        return Value.Null;
                    }
                case "estudiar_semestre":
                    {
                        ((EventScope)scope).RequireWritable("jugador.estudiar_semestre");
                        RequireStudies(method);
                        if (args.Length != 1 || args[0].Kind != ValueKind.Number)
                        {
                            throw new ScriptException("jugador.estudiar_semestre necesita un número (por ejemplo 1 si estudia, -1 si no).");
                        }

                        CareerStudies studies = _character.Studies!;
                        int max = Education.UniversityRules.MaxPreparation;
                        studies.Preparation = Math.Max(-max, Math.Min(max, studies.Preparation + (int)args[0].AsNumber("estudiar_semestre")));
                        return Value.Null;
                    }
                case "titularse":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.titularse");
                    RequireStudies(method);
                    _character.Graduate();
                    return Value.Null;
                case "desertar":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.desertar");
                    RequireStudies(method);
                    _character.Studies = null;
                    return Value.Null;
                case "formar_pareja":
                    Gender? gender = null;
                    if (args.Length > 0)
                    {
                        string key = EventScope.SingleText("jugador." + method, args);
                        if (!Diversity.TryParseGender(key, out Gender parsed))
                        {
                            throw new ScriptException($"jugador.formar_pareja('{key}'): el género debe ser 'femenino', 'masculino' o 'no_binario'.");
                        }

                        gender = parsed;
                    }

                    ((EventScope)scope).RequireWritable("jugador.formar_pareja");
                    if (_character.PartnerId.HasValue)
                    {
                        throw new ScriptException("jugador.formar_pareja(): ya tiene pareja.");
                    }

                    FamilyFactory.CreatePartner(((EventScope)scope).World, ((EventScope)scope).Content, _character, gender);
                    return Value.Null;
                case "nueva_pareja":
                    {
                        // La pareja nueva de alguien que nadie juega (tu mamá o tu papá después de
                        // separarse o enviudar): el jugador forma pareja solo saliendo con alguien.
                        NoArguments(method, args);
                        EventScope events = (EventScope)scope;
                        events.RequireWritable("jugador.nueva_pareja");
                        if (_character.Id == events.World.PlayerId)
                        {
                            throw new ScriptException("nueva_pareja(): es para tu mamá o tu papá, no para el jugador.");
                        }

                        if (!_character.PartnerId.HasValue)
                        {
                            Character partner = FamilyFactory.CreatePartner(events.World, events.Content, _character);
                            // Puede traer hijos de antes: los hermanastros del jugador.
                            BirthFamilyRules.CreateStepChildren(events.World, events.Content, partner);
                        }

                        return Value.Null;
                    }
                case "salir_con":
                    {
                        NoArguments(method, args);
                        EventScope events = (EventScope)scope;
                        events.RequireWritable("jugador.salir_con");
                        if (events.Person == null)
                        {
                            throw new ScriptException("jugador.salir_con() necesita un evento o una acción con persona (con); revisa persona.pueden_salir.");
                        }

                        // Si mientras tanto alguno empezó con otra persona, ya no pasa nada.
                        if (CoupleRules.CanDate(events.World, _character, events.Person))
                        {
                            CoupleRules.StartDating(events.World, _character, events.Person);
                        }

                        return Value.Null;
                    }
                case "pololear":
                case "convivir":
                    {
                        NoArguments(method, args);
                        EventScope events = (EventScope)scope;
                        events.RequireWritable("jugador." + method);
                        CoupleStage? stage = CoupleRules.Stage(_character);
                        if (stage == null)
                        {
                            throw new ScriptException($"jugador.{method}(): no tiene pareja (revisa jugador.pareja != nada).");
                        }

                        CoupleStage next = method == "pololear" ? CoupleStage.Steady : CoupleStage.LivingTogether;
                        if (stage.Value < next)
                        {
                            CoupleRules.SetStage(events.World, _character, next);
                        }

                        return Value.Null;
                    }
                case "terminar_pareja":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.terminar_pareja");
                    if (!_character.PartnerId.HasValue)
                    {
                        throw new ScriptException("jugador.terminar_pareja(): no tiene pareja.");
                    }

                    FamilyFactory.EndPartnership(((EventScope)scope).World, _character);
                    return Value.Null;
                case UniteMethod:
                    Unite((EventScope)scope, EventScope.SingleText("jugador." + method, args));
                    return Value.Null;
                case "recibir_herencia":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.recibir_herencia");
                    _character.Move(((EventScope)scope).World.Date, "movimiento.herencia", PayrollToday(_character.PendingInheritance, scope));
                    _character.PendingInheritance = 0;
                    ((EventScope)scope).World.WriteJournal(_character.Id, Economy.InheritanceSettlement.ReceivedJournal);
                    return Value.Null;
                case "quedarse_con_hijos":
                case "hijos_con_el_otro":
                case "cuidado_compartido":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (method == "quedarse_con_hijos")
                    {
                        CustodyRules.KeepChildren(((EventScope)scope).World, _character);
                    }
                    else if (method == "hijos_con_el_otro")
                    {
                        CustodyRules.GiveChildren(((EventScope)scope).World, _character);
                    }
                    else
                    {
                        CustodyRules.ShareCustody(((EventScope)scope).World, _character);
                    }

                    return Value.Null;
                case "criarse_con":
                    {
                        string key = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador.criarse_con");
                        if (key != Content.BirthFamilyDefinition.Relatives && key != Content.BirthFamilyDefinition.Residence)
                        {
                            throw new ScriptException($"jugador.criarse_con('{key}'): debe ser 'familia' o 'residencia'.");
                        }

                        BirthFamilyRules.RaiseBy(_character, key);
                        return Value.Null;
                    }
                case "pedir_matrimonio":
                    // Se lo pide a su pareja: la respuesta queda en las marcas pareja.respuesta.* y pareja.razon.* (ver ProposalRules).
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.pedir_matrimonio");
                    if (!_character.PartnerId.HasValue)
                    {
                        throw new ScriptException("jugador.pedir_matrimonio(): no tiene pareja (revisa jugador.pareja != nada).");
                    }

                    ProposalRules.Ask(((EventScope)scope).World, _character);
                    return Value.Null;
                case "cerrar_pedida":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cerrar_pedida");
                    ProposalRules.Close(_character);
                    return Value.Null;
                case "pedir_hora_matrimonio":
                    // jugador.pedir_hora_matrimonio(8): le dan hora en el Registro Civil para esa cantidad de semanas más.
                    ((EventScope)scope).RequireWritable("jugador.pedir_hora_matrimonio");
                    double weeksAhead = args.Length == 1 ? args[0].AsNumber("jugador.pedir_hora_matrimonio") : 0;
                    if (weeksAhead < 1)
                    {
                        throw new ScriptException("jugador.pedir_hora_matrimonio(semanas) necesita cuántas semanas faltan (1 o más).");
                    }

                    _character.WeddingDate = ((EventScope)scope).World.Date.AddWeeks((int)weeksAhead);
                    return Value.Null;
                case "cancelar_matrimonio":
                    // Suspenden la hora: ya no están comprometidos.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cancelar_matrimonio");
                    _character.WeddingDate = null;
                    _character.ClearFlag(ProposalRules.EngagedFlag);
                    ProposalRules.ClosePlans(_character);
                    return Value.Null;
                case "elegir_bienes":
                    // jugador.elegir_bienes('separacion'): el régimen de bienes, desde hoy (justo después de unirse).
                    // Sin nada, el que anotaron en el formulario (marcas pareja.bienes.*).
                    string regime = args.Length == 0 ? PropertyRegimeRules.Chosen(_character) : EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.elegir_bienes");
                    if (Array.IndexOf(PropertyRegimeRules.All, regime) < 0)
                    {
                        throw new ScriptException($"jugador.elegir_bienes('{regime}'): debe ser uno de {string.Join(", ", PropertyRegimeRules.All)}.");
                    }

                    PropertyRegimeRules.Start(((EventScope)scope).World, _character, regime);
                    ProposalRules.ClosePlans(_character);
                    return Value.Null;
                case "repartir_bienes":
                    // Reparte lo que juntaron según el régimen de bienes; antes de terminar_union().
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.repartir_bienes");
                    Character? dividing = LivingSpouse(scope);
                    if (dividing != null)
                    {
                        PropertyRegimeRules.Settle(((EventScope)scope).World, _character, dividing);
                    }

                    return Value.Null;
                case "terminar_union":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.terminar_union");
                    EndUnion((EventScope)scope);
                    return Value.Null;
                case "buscar_hijo":
                    // Empiezan a buscar un hijo con tu pareja (D8-5a): la edad y la dificultad (1 de 6) pesan cada mes.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.buscar_hijo");
                    MistakesLife.Core.Health.FertilityRules.StartTrying(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "dejar_de_buscar_hijo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dejar_de_buscar_hijo");
                    MistakesLife.Core.Health.FertilityRules.StopTrying(_character);
                    return Value.Null;
                case "hablar_hijos":
                    // Hablar de tener hijos (idea J): jugador.hablar_hijos('ahora' | 'despues' | 'nunca'); tu pareja contesta lo que siente.
                    string wish = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.hablar_hijos");
                    MistakesLife.Core.Health.FertilityRules.Talk(((EventScope)scope).World, ((EventScope)scope).Content, _character, wish);
                    return Value.Null;
                case "noticia_embarazo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.noticia_embarazo");
                    if (_character.Pregnancy != null && !_character.Pregnancy.Told)
                    {
                        MistakesLife.Core.Health.FertilityRules.Tell(((EventScope)scope).World, _character);
                    }

                    return Value.Null;
                case "decidir_embarazo":
                    // Con un embarazo que no buscaban (idea I): 'tener', 'adopcion', 'interrumpir' (solo si la ley lo permite a pedido) o 'ella'.
                    string decision = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.decidir_embarazo");
                    if (_character.Pregnancy != null)
                    {
                        bool endAllowed = _character.Residence != null
                            && ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).TryGetLaw("ley.aborto", out Value abortion)
                            && abortion.AsText("ley.aborto") == "a_peticion";
                        MistakesLife.Core.Health.FertilityRules.Decide(((EventScope)scope).World, ((EventScope)scope).Content, _character, decision, endAllowed);
                    }

                    return Value.Null;
                case "perder_embarazo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.perder_embarazo");
                    MistakesLife.Core.Health.FertilityRules.Lose(((EventScope)scope).World, _character);
                    return Value.Null;
                case "dar_a_luz":
                    // Nace la guagua del embarazo (D8-5a); si la dieron en adopción, la cría otra familia.
                    // Con 'mama' o 'papa' eligen qué apellido va primero (la primera vez; después queda ese orden).
                    ((EventScope)scope).RequireWritable("jugador.dar_a_luz");
                    string? surnameOrder = args.Length == 0 ? null : EventScope.SingleText("jugador." + method, args);
                    if (_character.Pregnancy != null)
                    {
                        MistakesLife.Core.Health.FertilityRules.GiveBirth(((EventScope)scope).World, ((EventScope)scope).Content, _character, surnameOrder);
                    }

                    return Value.Null;
                case "examenes_fertilidad":
                    // D8-5b: los exámenes de los dos; la médica nombra lo que encontró (jugador.hallazgo_fertilidad).
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.examenes_fertilidad");
                    MistakesLife.Core.Health.FertilityTreatmentRules.Examine(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "congelar_ovulos":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.congelar_ovulos");
                    MistakesLife.Core.Health.FertilityTreatmentRules.FreezeEggs(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "elegir_gestante":
                    // Con dos mamás: jugador.elegir_gestante('yo' | 'pareja'), quién lleva el embarazo con donante.
                    string carrierWho = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.elegir_gestante");
                    if (MistakesLife.Core.Health.FertilityRules.TwoMothers(((EventScope)scope).World, _character))
                    {
                        // El momento se vive al cierre del período: si ya no son pareja, no hay nada que elegir.
                        MistakesLife.Core.Health.FertilityRules.ChooseCarrier(((EventScope)scope).World, _character, carrierWho);
                    }

                    return Value.Null;
                case "empezar_tratamiento":
                    string pathId = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.empezar_tratamiento");
                    if (MistakesLife.Core.Health.FertilityRules.TreatmentCarrier(((EventScope)scope).World, _character) == null)
                    {
                        // El momento se vive al cierre del período: si ya terminaron, no hay tratamiento que empezar.
                        return Value.Null;
                    }

                    MistakesLife.Core.Health.FertilityTreatmentRules.Start(((EventScope)scope).World, ((EventScope)scope).Content, _character, pathId);
                    return Value.Null;
                case "puede_tratamiento":
                    string askedPath = EventScope.SingleText("jugador." + method, args);
                    return Value.FromBool(MistakesLife.Core.Health.FertilityTreatmentRules.Paths(((EventScope)scope).World, ((EventScope)scope).Content, _character).Any(p => p.Id == askedPath));
                case "reintentar_tratamiento":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.reintentar_tratamiento");
                    if (_character.FertilityTreatment != null)
                    {
                        MistakesLife.Core.Health.FertilityTreatmentRules.Retry(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    }

                    return Value.Null;
                case "dejar_tratamiento":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dejar_tratamiento");
                    MistakesLife.Core.Health.FertilityTreatmentRules.Stop(((EventScope)scope).World, _character);
                    return Value.Null;
                case "cuidarse":
                    // D8-5a "¿Te cuidas?": 'condon', 'almacen' o 'natural' con su pareja de hoy.
                    string care = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.cuidarse");
                    if (MistakesLife.Core.Health.FertilityRules.Partner(((EventScope)scope).World, _character) == null)
                    {
                        // El momento se vive al cierre del período: si ya terminaron, no queda nada que cuidar.
                        return Value.Null;
                    }

                    MistakesLife.Core.Health.FertilityRules.Care(((EventScope)scope).World, ((EventScope)scope).Content, _character, care);
                    return Value.Null;
                case "tener_hijo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.tener_hijo");
                    Character child = FamilyFactory.CreateChild(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    ((EventScope)scope).World.WriteJournal(_character.Id, child.Sex == Sex.Female ? "diario.nace_hija" : "diario.nace_hijo");
                    return Value.Null;
                case "cambiar_genero":
                    string genderKey = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador.cambiar_genero");
                    if (!Diversity.TryParseGender(genderKey, out Gender newGender))
                    {
                        throw new ScriptException($"jugador.cambiar_genero('{genderKey}'): el género debe ser 'femenino', 'masculino' o 'no_binario'.");
                    }

                    _character.Gender = newGender;
                    return Value.Null;
                case "cambiar_nombre":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cambiar_nombre");
                    FamilyFactory.ChangeFirstName(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "adoptar":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.adoptar");
                    Character adopted = FamilyFactory.Adopt(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    ((EventScope)scope).World.WriteJournal(_character.Id, adopted.Sex == Sex.Female ? "diario.adopcion_hija" : "diario.adopcion_hijo");
                    return Value.Null;
                case "trabajar":
                    ((EventScope)scope).RequireWritable("jugador.trabajar");
                    StartJob((EventScope)scope, args);
                    return Value.Null;
                case "declarar":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.declarar");
                    if (_character.PendingTaxReturn == null)
                    {
                        throw new ScriptException("jugador.declarar(): no tiene una declaración pendiente (revisa jugador.declaracion_pendiente).");
                    }

                    Economy.TaxSystem.Accept(((EventScope)scope).World, _character);
                    return Value.Null;
                case "jubilarse":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.jubilarse");
                    if (_character.Pension.HasValue)
                    {
                        throw new ScriptException("jugador.jubilarse(): ya está jubilado (revisa jugador.jubilado).");
                    }

                    Economy.PensionSystem.Retire(_character, Pensions(scope));
                    return Value.Null;
                case "recibir_pension_universal":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.recibir_pension_universal");
                    _character.ReceivesUniversalPension = true;
                    return Value.Null;
                case RentMethod:
                    string housingType = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HousingRules.Sign(((EventScope)scope).World, ((EventScope)scope).Content, _character, housingType);
                    return Value.Null;
                case ContractMethod:
                    string option = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.ServiceRules.Contract(((EventScope)scope).Content, _character, option);
                    return Value.Null;
                case ServiceMethod:
                    string serviceId = EventScope.SingleText("jugador." + method, args);
                    return _character.Services.TryGetValue(serviceId, out string? contracted) ? Value.FromText(contracted) : Value.Null;
                case CancelServiceMethod:
                    string cancelled = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.ServiceRules.Cancel(_character, cancelled);
                    return Value.Null;
                case JoinHealthMethod:
                    string coverage = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HealthCareRules.Join(((EventScope)scope).Content, _character, coverage);
                    return Value.Null;
                case CanAttendMethod:
                    string usable = EventScope.SingleText("jugador." + method, args);
                    Content.HealthCareDefinition? usableRules = Health(scope);
                    Content.HealthCareServiceDefinition? usableService = usableRules?.Service(usable);
                    return Value.FromBool(usableRules != null && usableService != null && Economy.HealthCareRules.CanUse(usableRules, _character, usableService));
                case NoteRecordMethod:
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (args.Length < 1 || args.Length > 2 || args.Any(a => a.Kind != ValueKind.Text))
                    {
                        throw new ScriptException($"jugador.{method}: espera el diagnóstico y, si se quiere, el estado ('{MistakesLife.Core.Health.MedicalEntry.Treated}' o '{MistakesLife.Core.Health.MedicalEntry.Untreated}').");
                    }

                    MistakesLife.Core.Health.MedicalRecordRules.Note(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsText(method),
                        args.Length == 2 ? args[1].AsText(method) : MistakesLife.Core.Health.MedicalEntry.Treated, ((EventScope)scope).Person, AttendedPlace((EventScope)scope));
                    return Value.Null;
                case "empezar_terapia":
                    // D8-4a: elige la forma de ir a la psicóloga después de que su médica lo derivó.
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    string therapyForm = EventScope.SingleText("jugador." + method, args);
                    if (MistakesLife.Core.Health.TherapyRules.CanStart(((EventScope)scope).World, ((EventScope)scope).Content, _character, therapyForm))
                    {
                        MistakesLife.Core.Health.TherapyRules.Start(((EventScope)scope).World, ((EventScope)scope).Content, _character, therapyForm);
                    }

                    return Value.Null;
                case "dejar_terapia":
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (MistakesLife.Core.Health.TherapyRules.Current(_character) != null)
                    {
                        MistakesLife.Core.Health.TherapyRules.Quit(((EventScope)scope).World, _character);
                    }

                    return Value.Null;
                case "avanzar_terapia":
                    // D8-4a: lo que respondes en una sesión (el taller de preguntas) avanza o frena la terapia.
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (args.Length != 1 || args[0].Kind != ValueKind.Number)
                    {
                        throw new ScriptException($"jugador.{method}: espera cuánto avanza, por ejemplo {method}(4).");
                    }

                    if (MistakesLife.Core.Health.TherapyRules.Current(_character) is MistakesLife.Core.Health.Therapy therapyNow)
                    {
                        MistakesLife.Core.Health.TherapyRules.Advance(((EventScope)scope).World, _character, therapyNow, (int)args[0].AsNumber(method));
                    }

                    return Value.Null;
                case "retirar_remedio":
                    // D8-E1c: en la opción del Cesfam, la farmacia del consultorio entrega gratis el
                    // remedio de la receta, si lo tiene; si no, la receta se compra en la farmacia.
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (args.Length != 1 || args[0].Kind != ValueKind.Text || ((EventScope)scope).Content.Diagnosis(args[0].AsText(method)) == null)
                    {
                        throw new ScriptException($"jugador.{method}: espera el diagnóstico de la receta, por ejemplo {method}('diagnostico.lumbago').");
                    }

                    MistakesLife.Core.Health.MedicineRules.FromClinic(((EventScope)scope).Content, _character, args[0].AsText(method));
                    return Value.Null;
                case "dar_licencia":
                case "dar_licencia_mutual":
                    {
                        // dar_licencia_mutual (D8-2c): por un accidente del trabajo o de trayecto, la paga la mutual (Ley 16.744).
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (args.Length != 2 || args[0].Kind != ValueKind.Text || args[1].Kind != ValueKind.Number || args[1].AsNumber(method) < 1)
                        {
                            throw new ScriptException($"jugador.{method}: espera la causa (un diagnóstico de salud/) y los días, por ejemplo {method}('diagnostico.cancer', 90).");
                        }

                        string cause = args[0].AsText(method);
                        if (((EventScope)scope).Content.Diagnosis(cause) == null)
                        {
                            throw new ScriptException($"jugador.{method}('{cause}'): esa causa no es un diagnóstico de salud/.");
                        }

                        MistakesLife.Core.Health.SickLeaveRules.Give(((EventScope)scope).World, ((EventScope)scope).Content, _character, cause, (int)args[1].AsNumber(method),
                            workRelated: method == "dar_licencia_mutual");
                        return Value.Null;
                    }

                case "vender_acciones_tu_empresa":
                    ((EventScope)scope).RequireWritable("jugador.vender_acciones_tu_empresa");
                    Economy.StockMarketRules.SellEmployerShares(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "junta_palabra":
                    ((EventScope)scope).RequireWritable("jugador.junta_palabra");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Text || !Economy.StockMeetingRules.Questions.Contains(args[0].AsText(method)))
                    {
                        throw new ScriptException("jugador.junta_palabra: espera 'dividendo' o 'trabajadores', por ejemplo junta_palabra('dividendo').");
                    }

                    Economy.StockMeetingRules.Speak(((EventScope)scope).World, _character, args[0].AsText(method));
                    return Value.Null;
                case "entrevista_gerencia":
                    ((EventScope)scope).RequireWritable("jugador.entrevista_gerencia");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Text || !Economy.ManagerSuccessionRules.Answers.Contains(args[0].AsText(method)))
                    {
                        throw new ScriptException("jugador.entrevista_gerencia: espera 'resultados', 'plan', 'franqueza' o 'retirarse', por ejemplo entrevista_gerencia('plan').");
                    }

                    Economy.ManagerSuccessionRules.Answer(((EventScope)scope).World, _character, args[0].AsText(method));
                    return Value.Null;
                case "junta_saludar":
                    ((EventScope)scope).RequireWritable("jugador.junta_saludar");
                    Economy.StockMeetingRules.Greet(((EventScope)scope).World, _character);
                    return Value.Null;
                case "reaccionar_desplome":
                    ((EventScope)scope).RequireWritable("jugador.reaccionar_desplome");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Text
                        || (args[0].AsText(method) != Economy.StockMarketRules.CrashHold && args[0].AsText(method) != Economy.StockMarketRules.CrashSell && args[0].AsText(method) != Economy.StockMarketRules.CrashBuy))
                    {
                        throw new ScriptException("jugador.reaccionar_desplome: espera 'aguantar', 'vender' o 'comprar', por ejemplo reaccionar_desplome('aguantar').");
                    }

                    Economy.StockMarketRules.ReactToCrash(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsText(method));
                    return Value.Null;
                case "reclamar_licencia":
                    ((EventScope)scope).RequireWritable("jugador.reclamar_licencia");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Number)
                    {
                        throw new ScriptException("jugador.reclamar_licencia: espera 1 si va con informe del médico o 0 si no, por ejemplo reclamar_licencia(1).");
                    }

                    if (MistakesLife.Core.Health.SickLeaveRules.CanAppeal(_character))
                    {
                        MistakesLife.Core.Health.SickLeaveRules.Appeal(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsNumber(method) > 0);
                    }

                    return Value.Null;
                case "no_reclamar_licencia":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.no_reclamar_licencia");
                    if (MistakesLife.Core.Health.SickLeaveRules.CanAppeal(_character))
                    {
                        MistakesLife.Core.Health.SickLeaveRules.AcceptRejection(_character);
                    }

                    return Value.Null;
                case "firmar_promesa":
                case "pedir_rebaja_casa":
                case "seguir_con_tasacion":
                case "esperar_titulos":
                case "seguir_igual_casa":
                case "echarse_atras_casa":
                case "revisar_dominio":
                case "denunciar_falso_dueno":
                {
                    // Los papeles de la casa (D7b-2): lo que decides en la notaría o al leer al banco y al corredor.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Worlds.World world = ((EventScope)scope).World;
                    Content.ContentDatabase content = ((EventScope)scope).Content;
                    if (_character.HomePurchase?.Paperwork == null)
                    {
                        throw new ScriptException($"jugador.{method}(): no está haciendo los papeles de ninguna casa (momentos con \"fecha\": \"tramite_casa\").");
                    }

                    switch (method)
                    {
                        case "firmar_promesa":
                            Economy.PaperworkRules.SignPromise(world, content, _character);
                            break;
                        case "pedir_rebaja_casa":
                            Economy.PaperworkRules.AskDiscount(world, content, _character);
                            break;
                        case "seguir_con_tasacion":
                            Economy.PaperworkRules.AcceptAppraisal(world, content, _character);
                            break;
                        case "esperar_titulos":
                            Economy.PaperworkRules.WaitForTitles(world, content, _character);
                            break;
                        case "seguir_igual_casa":
                            Economy.PaperworkRules.GoOnAnyway(world, content, _character);
                            break;
                        case "revisar_dominio":
                            Economy.PaperworkRules.CheckDeed(world, content, _character);
                            break;
                        case "denunciar_falso_dueno":
                            Economy.PaperworkRules.ReportFakeSeller(world, content, _character);
                            break;
                        default:
                            Economy.PaperworkRules.Desist(world, content, _character);
                            break;
                    }

                    return Value.Null;
                }

                case "firmar_escritura":
                case "correr_firma":
                {
                    // El día de la firma de la escritura (D7b-2a-2): firmar o pedir que la corran.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Worlds.World world = ((EventScope)scope).World;
                    Content.ContentDatabase content = ((EventScope)scope).Content;
                    if (Economy.PaperworkRules.Due(world, _character) != Economy.SigningRules.SigningStep)
                    {
                        throw new ScriptException($"jugador.{method}(): hoy no firma la escritura (momentos con jugador.tramite_casa == 'firma').");
                    }

                    if (method == "firmar_escritura")
                    {
                        Economy.SigningRules.Sign(world, content, _character);
                    }
                    else
                    {
                        Economy.SigningRules.Postpone(world, content, _character);
                    }

                    return Value.Null;
                }

                case "mudarse_a_tu_casa":
                case "esperar_aviso_arriendo":
                {
                    // El día de las llaves (D7b-2a-3): mudarse ya o cuando se cumpla el aviso del arriendo.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Worlds.World world = ((EventScope)scope).World;
                    Content.ContentDatabase content = ((EventScope)scope).Content;
                    if (Economy.PaperworkRules.Due(world, _character) != Economy.HomeKeysRules.KeysStep)
                    {
                        throw new ScriptException($"jugador.{method}(): hoy no le entregan las llaves (momentos con jugador.tramite_casa == 'llaves').");
                    }

                    Economy.HomeKeysRules.TakeKeys(world, content, _character, moveNow: method == "mudarse_a_tu_casa");
                    return Value.Null;
                }

                case "avisar_arriendo":
                    // Le avisa al arrendador que se va porque compró casa (D7b-2a-3).
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.avisar_arriendo");
                    if (!Economy.HomeKeysRules.CanGiveNotice(_character))
                    {
                        throw new ScriptException("jugador.avisar_arriendo(): no arrienda, ya avisó o no ha firmado la promesa de su casa (revisa jugador.puede_avisar_arriendo).");
                    }

                    Economy.HomeKeysRules.GiveNotice(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;

                case "firmar_testamento":
                    // Firmas el testamento que dejaste listo (idea 18): pagas la notaría o el escribano y queda guardado.
                    ((EventScope)scope).RequireWritable("jugador.firmar_testamento");
                    Economy.WillRules.Sign(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "compartir_herencia":
                    // Le das a quien quedó fuera del testamento la mitad de la diferencia (boceto D): jugador.compartir_herencia(persona).
                    ((EventScope)scope).RequireWritable("jugador.compartir_herencia");
                    if (args.Length != 1 || !(args[0].AsObject(method) is CharacterObject other))
                    {
                        throw new ScriptException("jugador.compartir_herencia(p): p es una persona.");
                    }

                    Economy.WillRules.ShareWithLeftOut(((EventScope)scope).World, _character, other.Character);
                    return Value.Null;
                case "postergar_testamento":
                    // No lo firmas todavía: el borrador se descarta.
                    ((EventScope)scope).RequireWritable("jugador.postergar_testamento");
                    Economy.WillRules.Postpone(_character);
                    return Value.Null;
                case "decidir_casa_heredada":
                    // La casa heredada en comunidad (herencia F2c-3): 'conservar', 'vender' o 'vender_parte'.
                    ((EventScope)scope).RequireWritable("jugador.decidir_casa_heredada");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Text || Array.IndexOf(Economy.InheritedHomeRules.Choices, args[0].AsText(method)) < 0)
                    {
                        throw new ScriptException("jugador.decidir_casa_heredada(d): d es 'conservar', 'vender' o 'vender_parte'.");
                    }

                    Economy.InheritedHomeRules.Decide(((EventScope)scope).World, _character, args[0].AsText(method));
                    return Value.Null;
                case "pedir_clausula":
                    // La promesa (D7b-2): pedir que te devuelvan la garantía si el banco no presta ('devolucion') o más plazo ('plazo').
                    ((EventScope)scope).RequireWritable("jugador.pedir_clausula");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Text
                        || (args[0].AsText(method) != Economy.PaperworkRules.RefundClause && args[0].AsText(method) != Economy.PaperworkRules.LongTermClause))
                    {
                        throw new ScriptException($"jugador.pedir_clausula(c): c es '{Economy.PaperworkRules.RefundClause}' o '{Economy.PaperworkRules.LongTermClause}'.");
                    }

                    Economy.PaperworkRules.AskClause(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsText(method));
                    return Value.Null;

                case "pedir_invalidez":
                case "no_pedir_invalidez":
                case "otra_opinion_invalidez":
                case "no_reclamar_invalidez":
                case "media_jornada_invalidez":
                case "dejar_pega_invalidez":
                case "seguir_pega_invalidez":
                    {
                        // Los pasos de la pensión de invalidez (D8-3a): cada uno vale solo en su momento.
                        NoArguments(method, args);
                        var disabilityScope = (EventScope)scope;
                        disabilityScope.RequireWritable("jugador." + method);
                        string step = MistakesLife.Core.Health.DisabilityRules.Step(_character);
                        bool jobStep = method == "media_jornada_invalidez" || method == "dejar_pega_invalidez" || method == "seguir_pega_invalidez";
                        string expected = method == "no_reclamar_invalidez" ? MistakesLife.Core.Health.DisabilityRules.RejectionStep
                            : jobStep ? MistakesLife.Core.Health.DisabilityRules.JobStep : MistakesLife.Core.Health.DisabilityRules.ProposalStep;
                        if (step != expected)
                        {
                            return Value.Null;
                        }

                        switch (method)
                        {
                            case "pedir_invalidez":
                                MistakesLife.Core.Health.DisabilityRules.Apply(disabilityScope.World, _character);
                                break;
                            case "no_pedir_invalidez":
                                MistakesLife.Core.Health.DisabilityRules.Decline(_character);
                                break;
                            case "otra_opinion_invalidez":
                                MistakesLife.Core.Health.DisabilityRules.AskSecondOpinion(disabilityScope.World, disabilityScope.Content, _character);
                                break;
                            case "no_reclamar_invalidez":
                                MistakesLife.Core.Health.DisabilityRules.AcceptRejection(_character);
                                break;
                            case "media_jornada_invalidez":
                                MistakesLife.Core.Health.DisabilityRules.GoHalfTime(disabilityScope.World, _character);
                                break;
                            case "dejar_pega_invalidez":
                                MistakesLife.Core.Health.DisabilityRules.LeaveJob(disabilityScope.World, _character);
                                break;
                            default:
                                MistakesLife.Core.Health.DisabilityRules.KeepJob(_character);
                                break;
                        }

                        return Value.Null;
                    }

                case "declarar_invalidez":
                    {
                        string statement = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (System.Array.IndexOf(MistakesLife.Core.Health.Disability.Statements, statement) < 0)
                        {
                            throw new ScriptException($"jugador.{method}('{statement}'): usa {string.Join(", ", MistakesLife.Core.Health.Disability.Statements)}.");
                        }

                        if (MistakesLife.Core.Health.DisabilityRules.Step(_character) == MistakesLife.Core.Health.DisabilityRules.HearingStep)
                        {
                            MistakesLife.Core.Health.DisabilityRules.Testify(((EventScope)scope).World, _character, statement);
                        }

                        return Value.Null;
                    }

                case "reclamar_invalidez":
                    ((EventScope)scope).RequireWritable("jugador.reclamar_invalidez");
                    if (args.Length != 1 || args[0].Kind != ValueKind.Number)
                    {
                        throw new ScriptException("jugador.reclamar_invalidez: espera 1 si va con un examen nuevo o 0 si no, por ejemplo reclamar_invalidez(1).");
                    }

                    if (MistakesLife.Core.Health.DisabilityRules.Step(_character) == MistakesLife.Core.Health.DisabilityRules.RejectionStep)
                    {
                        MistakesLife.Core.Health.DisabilityRules.Appeal(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsNumber(method) > 0);
                    }

                    return Value.Null;
                case "aceptar_credito_casa":
                case "ver_respuesta_banco":
                    // La preaprobación del crédito de la casa (D7b-1c): seguir con el banco de menor tasa que la aprobó, o solo leerla.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (_character.HomePurchase == null)
                    {
                        throw new ScriptException($"jugador.{method}(): no está viendo ninguna casa (momentos con \"fecha\": \"preaprobacion_casa\").");
                    }

                    if (method == "aceptar_credito_casa")
                    {
                        Economy.MortgageRules.Accept(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    }
                    else
                    {
                        Economy.MortgageRules.MarkSeen(_character);
                    }

                    return Value.Null;
                case "elegir_casa":
                case "ofrecer_casa":
                case "pensar_casa":
                case "seguir_buscando_casa":
                case "preguntar_vecino":
                    // La visita a una casa en venta (D7b-1b): lo que decides después de verla.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (_character.HomePurchase == null)
                    {
                        throw new ScriptException($"jugador.{method}(): no está viendo ninguna casa (momentos con \"fecha\": \"visita_casa\").");
                    }

                    if (method == "elegir_casa")
                    {
                        Economy.HomeVisitRules.Choose(_character);
                    }
                    else if (method == "ofrecer_casa")
                    {
                        Economy.HomeVisitRules.Offer(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    }
                    else if (method == "pensar_casa")
                    {
                        Economy.HomeVisitRules.Think(_character);
                    }
                    else if (method == "preguntar_vecino")
                    {
                        Economy.HomeVisitRules.AskNeighbor(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    }
                    else
                    {
                        Economy.HomeVisitRules.KeepLooking(_character);
                    }

                    return Value.Null;
                case "terminar_cita_flechazo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.terminar_cita_flechazo");
                    if (!Devices.FlechazoRules.IsDue(((EventScope)scope).World, _character))
                    {
                        throw new ScriptException("jugador.terminar_cita_flechazo(): no tiene una cita de Flechazo esta semana (momentos con \"fecha\": \"cita_flechazo\").");
                    }

                    Devices.FlechazoRules.Meet(((EventScope)scope).World, _character);
                    return Value.Null;
                case "atender_hora":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.atender_hora");
                    if (_character.Appointment == null)
                    {
                        throw new ScriptException("jugador.atender_hora(): no tiene hora médica (revisa jugador.hora_medica).");
                    }

                    MistakesLife.Core.Health.HealthPlaceRules.Attend(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "riesgo_edad":
                    // Lo que da el dato oficial del país para su edad en un año, sin contar sus causas (B3). Con 'madre' o
                    // 'padre' de segundo valor, el de esa persona (0 si murió o no se sabe quién es).
                    return Value.FromNumber(AgeRisk((EventScope)scope, args));
                case "hacer_chequeo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    MistakesLife.Core.Health.CheckupRules.Do(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "dejar_pasar":
                    // Aguanta en vez de ir al médico (B3): el aviso queda puesto y cada mes puede pasarse o empeorar.
                    string ignored = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    MistakesLife.Core.Health.UntreatedRules.Ignore(((EventScope)scope).World, ((EventScope)scope).Content, _character, ignored);
                    return Value.Null;
                case "tratar_pendiente":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    MistakesLife.Core.Health.UntreatedRules.Treat(((EventScope)scope).World, ((EventScope)scope).Content, _character, null, AttendedPlace((EventScope)scope));
                    return Value.Null;
                case "riesgo_enfermedad":
                    // Enfermedades comunes (parte 1): por cuánto multiplican hoy su riesgo las causas que tiene.
                    string sickId = EventScope.SingleText("jugador." + method, args);
                    return Value.FromNumber(MistakesLife.Core.Health.MedicalRecordRules.RiskFactor(((EventScope)scope).World, ((EventScope)scope).Content, _character, sickId));
                case "en_horario":
                    // Cuántas veces por semana está esa actividad en su horario (D8-E2).
                    string routineId = EventScope.SingleText("jugador." + method, args);
                    return Value.FromNumber(_character.Routine?.Count(routineId) ?? 0);
                case "puede_volver":
                    {
                        string rideId = EventScope.SingleText("jugador." + method, args);
                        MistakesLife.Core.Content.NightRideDefinition? ride = MistakesLife.Core.Night.NightRules.Of(((EventScope)scope).Content, _character)?.Ride(rideId);
                        return Value.FromBool(ride != null && MistakesLife.Core.Night.NightRules.CanUse(_character, ride)
                            && _character.Money >= MistakesLife.Core.Night.NightRules.PriceToday(((EventScope)scope).World, _character, ride));
                    }

                case "salir_de_noche":
                    {
                        string how = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (how != "tarde" && how != "temprano")
                        {
                            throw new ScriptException($"jugador.{method}('{how}'): usa 'tarde' (hasta que cierran) o 'temprano'.");
                        }

                        MistakesLife.Core.Night.NightRules.GoOut(((EventScope)scope).World, _character, how == "tarde");
                        return Value.Null;
                    }

                case "volver_de_noche":
                    {
                        string rideId = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        try
                        {
                            MistakesLife.Core.Night.NightRules.ComeHome(((EventScope)scope).World, ((EventScope)scope).Content, _character, rideId);
                        }
                        catch (InvalidOperationException e)
                        {
                            throw new ScriptException($"jugador.{method}('{rideId}'): {e.Message}");
                        }

                        return Value.Null;
                    }

                case "pagar_atrasados_casa":
                    // D7b-3d (idea 5): paga lo atrasado del dividendo o todo lo que cobra el juicio; si no le alcanza, nada.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HomeForeclosureRules.CatchUp(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "devolver_prestamo_casa":
                    // D7b-3d-3 (idea 7): le devuelve todo a quien le prestó para la casa; si no le alcanza, nada.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HomeLoanRules.Repay(((EventScope)scope).World, _character);
                    return Value.Null;
                case "olvidar_prestamo_casa":
                    // D7b-3d-3 (idea 7): no le devuelve (o se lo perdonan): la deuda con esa persona se cierra.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HomeLoanRules.Forget(_character);
                    return Value.Null;
                case "remate_responder":
                    // D7b-3d: cierra el momento de la cobranza o el remate que esperaba.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HomeForeclosureRules.Answer(_character);
                    return Value.Null;
                case "subir_foto_noche":
                    {
                        // D8-E2d-2 (idea 38): sube la foto de la noche para 'todos' o solo para 'tuyos' y termina la noche.
                        string who = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (who != "todos" && who != "tuyos")
                        {
                            throw new ScriptException($"jugador.{method}('{who}'): usa 'todos' o 'tuyos' (solo tu gente).");
                        }

                        try
                        {
                            MistakesLife.Core.Night.NightRules.PostPhoto(((EventScope)scope).World, ((EventScope)scope).Content, _character, who == "todos");
                        }
                        catch (InvalidOperationException e)
                        {
                            throw new ScriptException($"jugador.{method}('{who}'): {e.Message}");
                        }

                        return Value.Null;
                    }

                case "avisar_robo":
                    {
                        // D8-E2d-3 (idea 45): a quién avisas que te robaron el celular antes de que el ladrón pida plata.
                        string who = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (who != "todos" && who != "mama" && who != "despues")
                        {
                            throw new ScriptException($"jugador.{method}('{who}'): usa 'todos', 'mama' o 'despues'.");
                        }

                        MistakesLife.Core.Night.FraudRules.Warn(((EventScope)scope).World, ((EventScope)scope).Content, _character, who);
                        return Value.Null;
                    }

                case "buscar_celular":
                    {
                        // D8-E2d-3 (idea 43): tu celular robado apareció a la venta; lo buscas con Carabineros o tú.
                        string how = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (how != "carabineros" && how != "solo")
                        {
                            throw new ScriptException($"jugador.{method}('{how}'): usa 'carabineros' o 'solo'.");
                        }

                        MistakesLife.Core.Night.FraudRules.LookForPhone(((EventScope)scope).World, ((EventScope)scope).Content, _character, how == "carabineros");
                        return Value.Null;
                    }

                case "rumor_en_la_pega":
                    // D8-E2d-3b (idea 71): el rumor de la cuenta falsa le baja el respeto de sus colegas.
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    MistakesLife.Core.Night.NightRules.Rumor(((EventScope)scope).World, _character);
                    return Value.Null;

                case "gastar_tiempo_libre":
                    {
                        // Un momento que se lleva tiempo libre de este mes (ir a Carabineros, a la PDI).
                        if (args.Length != 1)
                        {
                            throw new ScriptException($"jugador.{method}(n) necesita cuántos tiempos libres.");
                        }

                        int afternoons = (int)args[0].AsNumber("jugador." + method);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (afternoons < 1)
                        {
                            throw new ScriptException($"jugador.{method}({afternoons}): tiene que ser 1 o más.");
                        }

                        FreeTimeRules.Spend(((EventScope)scope).World, _character, afternoons, "momento");
                        return Value.Null;
                    }

                case "terminar_noche":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    MistakesLife.Core.Night.NightRules.Finish(_character);
                    return Value.Null;
                case "despues_del_robo":
                case "despues_del_seguro":
                case "reclamar_fraude":
                case "no_reclamar_fraude":
                case "aceptar_fraude":
                case "pagar_abogado":
                case "ganar_juicio_fraude":
                case "perder_juicio_fraude":
                case "cobrar_seguro_celular":
                    {
                        // D8-E2b: lo que pasa después de que te roban el celular, el reclamo y el juicio.
                        NoArguments(method, args);
                        var writable = (EventScope)scope;
                        writable.RequireWritable("jugador." + method);
                        try
                        {
                            switch (method)
                            {
                                case "despues_del_robo":
                                    MistakesLife.Core.Night.FraudRules.AfterTheft(writable.World, writable.Content, _character);
                                    break;
                                case "despues_del_seguro":
                                    MistakesLife.Core.Night.FraudRules.AfterInsurance(_character);
                                    break;
                                case "reclamar_fraude":
                                    MistakesLife.Core.Night.FraudRules.Claim(writable.World, writable.Content, _character);
                                    break;
                                case "no_reclamar_fraude":
                                    MistakesLife.Core.Night.FraudRules.Drop(_character);
                                    break;
                                case "aceptar_fraude":
                                    MistakesLife.Core.Night.FraudRules.Accept(_character);
                                    break;
                                case "pagar_abogado":
                                    MistakesLife.Core.Night.FraudRules.HireLawyer(writable.World, writable.Content, _character);
                                    break;
                                case "ganar_juicio_fraude":
                                    MistakesLife.Core.Night.FraudRules.Win(writable.World, writable.Content, _character);
                                    break;
                                case "perder_juicio_fraude":
                                    MistakesLife.Core.Night.FraudRules.Lose(writable.World, _character);
                                    break;
                                default:
                                    MistakesLife.Core.Night.FraudRules.ClaimPhoneInsurance(writable.World, writable.Content, _character);
                                    break;
                            }
                        }
                        catch (InvalidOperationException e)
                        {
                            throw new ScriptException($"jugador.{method}(): {e.Message}");
                        }

                        return Value.Null;
                    }

                case "cobrar_seguro_banco":
                    {
                        // El seguro del banco devuelve lo que te quitaron en un asalto (si lo tienes; si no, nada).
                        if (args.Length != 1)
                        {
                            throw new ScriptException("jugador.cobrar_seguro_banco(monto): falta lo que te quitaron.");
                        }

                        var writable = (EventScope)scope;
                        writable.RequireWritable("jugador." + method);
                        MistakesLife.Core.Night.FraudRules.ClaimBankInsurance(writable.World, writable.Content, _character,
                            Math.Round((decimal)args[0].AsNumber("jugador.cobrar_seguro_banco"), MidpointRounding.AwayFromZero));
                        return Value.Null;
                    }

                case "denunciar":
                case "no_denunciar":
                    {
                        string kind = EventScope.SingleText("jugador." + method, args);
                        ((EventScope)scope).RequireWritable("jugador." + method);
                        if (!kind.StartsWith("denuncia.", StringComparison.Ordinal))
                        {
                            throw new ScriptException($"jugador.{method}('{kind}'): lo que se denuncia empieza con 'denuncia.', por ejemplo 'denuncia.robo_celular'.");
                        }

                        MistakesLife.Core.Night.NightRules.Report(((EventScope)scope).World, _character, kind, method == "denunciar");
                        return Value.Null;
                    }

                case "semanas_desde_diagnostico":
                    string sinceId = EventScope.SingleText("jugador." + method, args);
                    return Value.FromNumber(MistakesLife.Core.Health.MedicalRecordRules.WeeksSince(_character, sinceId, ((EventScope)scope).World.Date) ?? NeverAttendedWeeks);
                case "riesgo":
                    string riskId = EventScope.SingleText("jugador." + method, args);
                    var risk = MistakesLife.Core.Health.MedicalRecordRules.Risks(((EventScope)scope).World, ((EventScope)scope).Content, _character)
                        .FirstOrDefault(r => r.Key.Id == riskId);
                    return risk.Key == null ? Value.Null : Value.FromText(risk.Value);
                case TimesThisMonthMethod:
                    string doneId = EventScope.SingleText("jugador." + method, args);
                    Life.FreeTime? doneMonth = Life.FreeTimeRules.ThisMonth(((EventScope)scope).World, _character);
                    return Value.FromNumber(doneMonth?.Done.Count(d => d == doneId || d.StartsWith(doneId + "#", StringComparison.Ordinal)) ?? 0);
                case AttendMethod:
                    string attention = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.HealthCareRules.Attend(((EventScope)scope).World, ((EventScope)scope).Content, _character, attention);
                    ((EventScope)scope).AttendedService = attention;
                    return Value.Null;
                case OpenAccountMethod:
                    string bankId = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.BankRules.Open(((EventScope)scope).World, ((EventScope)scope).Content, _character, bankId);
                    return Value.Null;
                case CanOpenAccountMethod:
                    string askedBank = EventScope.SingleText("jugador." + method, args);
                    Content.BanksDefinition? banks = Economy.BankRules.BanksFor(((EventScope)scope).Content, _character);
                    Content.BankDefinition? asked = banks?.Bank(askedBank);
                    return Value.FromBool(_character.Account == null && banks != null && asked != null
                        && Economy.BankRules.Check(((EventScope)scope).World, banks, asked, _character) == Economy.BankRules.Refusal.None);
                case ChooseGroceriesMethod:
                    string basket = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Economy.GroceryRules.Choose(((EventScope)scope).Content, _character, basket);
                    return Value.Null;
                case "renovar_arriendo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.renovar_arriendo");
                    Economy.HousingRules.Renew(_character, Economy.HousingRules.RulesFor(((EventScope)scope).Content, _character)
                        ?? throw new ScriptException("jugador.renovar_arriendo(): en su país no se arrienda."));
                    return Value.Null;
                case "dejar_arriendo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dejar_arriendo");
                    Economy.HousingRules.Leave(((EventScope)scope).World.Date, _character);
                    return Value.Null;
                case BorrowMethod:
                    ((EventScope)scope).RequireWritable("jugador." + BorrowMethod);
                    Borrow((EventScope)scope, args);
                    return Value.Null;
                case "pedir_tarjeta":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.pedir_tarjeta");
                    // Acepta la tarjeta que le ofrece su banco: la más simple que le da (revisa jugador.puede_pedir_tarjeta).
                    Economy.CardOffer? offered = Economy.CreditCardRules.Offers(((EventScope)scope).World, ((EventScope)scope).Content, _character)?.FirstOrDefault(o => o.Approved)
                        ?? throw new ScriptException("jugador.pedir_tarjeta(): su banco no le da ninguna tarjeta (revisa jugador.puede_pedir_tarjeta).");
                    Economy.CreditCardRules.Request(((EventScope)scope).World, ((EventScope)scope).Content, _character, offered.CardId);
                    return Value.Null;
                case "puede_cargar_tarjeta":
                    return Value.FromBool(Economy.CreditCardRules.CanCharge(((EventScope)scope).Content, _character, CardAmount((EventScope)scope, method, args)));
                case "cargar_tarjeta":
                    ((EventScope)scope).RequireWritable("jugador.cargar_tarjeta");
                    // Una compra con la tarjeta: si no pasa (sin tarjeta, sin cupo o bloqueada), se paga de la cuenta.
                    decimal bought = CardAmount((EventScope)scope, method, args);
                    if (!Economy.CreditCardRules.Charge(((EventScope)scope).World.Date, ((EventScope)scope).Content, _character, Economy.CreditCardRules.PurchaseMovement, bought))
                    {
                        _character.Move(((EventScope)scope).World.Date, Economy.CreditCardRules.PurchaseMovement, -bought);
                    }

                    return Value.Null;
                case "repactar":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.repactar");
                    Content.DebtsDefinition? debtRules = Debts(scope);
                    if (debtRules == null || Economy.DebtSystem.Reschedule(_character, debtRules) == 0)
                    {
                        throw new ScriptException("jugador.repactar(): no tiene deudas atrasadas que se puedan repactar (revisa jugador.puede_repactar).");
                    }

                    return Value.Null;
                case DebtOfMethod:
                    string debtType = EventScope.SingleText("jugador." + method, args);
                    return Value.FromNumber((double)_character.Debts.Where(d => d.TypeId == debtType).Sum(d => d.Balance));
                case "dejar_trabajo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dejar_trabajo");
                    _character.Job = null;
                    return Value.Null;
                case MeetMethod:
                    string meetKey = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    FamilyFactory.CreateAcquaintance(((EventScope)scope).World, ((EventScope)scope).Content, _character, ParseBond(method, meetKey));
                    return Value.Null;
                case BondMethod:
                    string bondKey = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    RelationshipRules.SetBond(((EventScope)scope).World, _character, Viewer(method + "()"), ParseBond(method, bondKey));
                    return Value.Null;
                case "alejarse":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.alejarse");
                    RelationshipRules.SetBond(((EventScope)scope).World, _character, Viewer(method + "()"), RelationshipBond.None);
                    return Value.Null;
                case WorkInAreaMethod:
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    WorkInArea((EventScope)scope, args);
                    return Value.Null;
                case CanWorkInAreaMethod:
                    return Value.FromBool(Economy.CareerLadder.CanEnter(((EventScope)scope).Content, _character, Area(scope, EventScope.SingleText("jugador." + method, args)), scope));
                case PromoteMethod:
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Promote((EventScope)scope, args);
                    return Value.Null;
                case CanPromoteToMethod:
                    string target = EventScope.SingleText("jugador." + method, args);
                    return Value.FromBool(Promotions(scope).Any(p => p.Id == target));
                case "cambiar_de_empresa":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cambiar_de_empresa");
                    ChangeCompany((EventScope)scope);
                    return Value.Null;
                case "bajar_cargo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.bajar_cargo");
                    Demote((EventScope)scope);
                    return Value.Null;
                case PostulateMethod:
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Postulate((EventScope)scope, args);
                    return Value.Null;
                case SearchJobMethod:
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (args.Length == 2)
                    {
                        // buscar_trabajo('forma', persona): esa persona es quien lo recomienda.
                        Character who = (args[1].Kind == ValueKind.Null ? null : (args[1].AsObject("jugador." + method) as CharacterObject)?.Character)
                            ?? throw new ScriptException($"jugador.{method}('forma', persona): quien recomienda debe ser una persona.");
                        SearchJob((EventScope)scope, EventScope.SingleText("jugador." + method, new[] { args[0] }), who);
                        return Value.Null;
                    }

                    SearchJob((EventScope)scope, EventScope.SingleText("jugador." + method, args), null);
                    return Value.Null;
                case CanSearchWithMethod:
                    return Value.FromBool(CanSearchWith((EventScope)scope, EventScope.SingleText("jugador." + method, args)));
                case "dar_entrevista":
                    if (args.Length != 1)
                    {
                        throw new ScriptException("jugador.dar_entrevista() necesita los puntos de cómo le fue: dar_entrevista(10).");
                    }

                    ((EventScope)scope).RequireWritable("jugador.dar_entrevista");
                    if (_character.JobSearch?.Stage != Economy.JobSearchStage.Interview)
                    {
                        throw new ScriptException("jugador.dar_entrevista(): no tiene una entrevista pendiente (revisa jugador.entrevista_pendiente).");
                    }

                    Economy.JobSearchRules.Interview(((EventScope)scope).World, ((EventScope)scope).Content, _character, args[0].AsNumber("jugador.dar_entrevista()"));
                    return Value.Null;
                case "contestar_llamada":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.contestar_llamada");
                    if (!Economy.JobCallRules.Ringing(_character))
                    {
                        throw new ScriptException("jugador.contestar_llamada(): no está sonando el celular (revisa jugador.llamada_entrante).");
                    }

                    Economy.JobCallRules.AnswerCall(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "cortar_llamada":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cortar_llamada");
                    if (!Economy.JobCallRules.Ringing(_character))
                    {
                        throw new ScriptException("jugador.cortar_llamada(): no está sonando el celular (revisa jugador.llamada_entrante).");
                    }

                    Economy.JobCallRules.HangUp(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "ir_entrevista":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.ir_entrevista");
                    if (!Economy.JobMeetingRules.Due(((EventScope)scope).World, _character))
                    {
                        throw new ScriptException("jugador.ir_entrevista(): no tiene una entrevista en persona esta semana (revisa jugador.dia_de_entrevista).");
                    }

                    Economy.JobMeetingRules.Attend(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "faltar_entrevista":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.faltar_entrevista");
                    if (!Economy.JobMeetingRules.HasMeeting(_character))
                    {
                        throw new ScriptException("jugador.faltar_entrevista(): no tiene una cita en la oficina (revisa jugador.cita_entrevista).");
                    }

                    Economy.JobMeetingRules.Miss(((EventScope)scope).World, _character);
                    return Value.Null;
                case "pensar_oferta":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.pensar_oferta");
                    if (_character.JobSearch?.Stage != Economy.JobSearchStage.Offer || !_character.JobSearch.OfferInPerson)
                    {
                        throw new ScriptException("jugador.pensar_oferta(): no tiene una oferta en persona (revisa jugador.oferta_en_persona).");
                    }

                    Economy.JobMeetingRules.ThinkItOver(_character);
                    return Value.Null;
                case "pedir_mas_por_correo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.pedir_mas_por_correo");
                    if (_character.JobSearch?.Stage != Economy.JobSearchStage.Offer || !_character.JobSearch.OfferByMail
                        || _character.JobSearch.MailPending || _character.JobSearch.Negotiated)
                    {
                        throw new ScriptException("jugador.pedir_mas_por_correo(): no tiene una carta oferta que responder (revisa jugador.oferta_por_correo y !jugador.oferta_negociada).");
                    }

                    Economy.JobMeetingRules.AskByMail(_character);
                    return Value.Null;
                case "nuevo_contrato":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.nuevo_contrato");
                    if (_character.Job == null)
                    {
                        throw new ScriptException("jugador.nuevo_contrato(): no trabaja (revisa jugador.trabaja).");
                    }

                    // Un contrato nuevo con el mismo empleador (la obra siguiente de la constructora):
                    // la antigüedad vuelve a cero, pero el equipo es el mismo.
                    _character.Job.MonthsInJob = 0;
                    if (_character.Team != null)
                    {
                        _character.Team.MonthsInJob = 0;
                    }

                    return Value.Null;
                case "pedir_aumento":
                    ((EventScope)scope).RequireWritable("jugador.pedir_aumento");
                    if (args.Length != 1 || _character.Job == null)
                    {
                        throw new ScriptException("jugador.pedir_aumento(porcentaje) necesita que trabaje y cuánto pide: pedir_aumento(10).");
                    }

                    Work.RaiseRules.Ask(((EventScope)scope).World, ((EventScope)scope).Content, _character, ((EventScope)scope).Person, args[0].AsNumber("jugador.pedir_aumento()"));
                    return Value.Null;
                case "abrir_negocio":
                    ((EventScope)scope).RequireWritable("jugador.abrir_negocio");
                    if (args.Length != 2 || ((EventScope)scope).Person == null || _character.Venture != null)
                    {
                        throw new ScriptException("jugador.abrir_negocio(aporte, 'formal' o 'informal') necesita un evento con persona (con) y que no tenga otro negocio (revisa jugador.tiene_negocio).");
                    }

                    string form = args[1].AsText("jugador.abrir_negocio()");
                    if (form != "formal" && form != "informal")
                    {
                        throw new ScriptException($"jugador.abrir_negocio(): la forma '{form}' no existe (formal o informal).");
                    }

                    Content.VenturesDefinition ventureRules = (_character.Residence == null ? null : ((EventScope)scope).Content.GetCountry(_character.Residence.CountryId).Economy?.Ventures)
                        ?? throw new ScriptException("jugador.abrir_negocio(): en su país no hay economia.negocios.");
                    Work.VentureRules.Open(((EventScope)scope).World, ventureRules, _character, ((EventScope)scope).Person!, form == "formal",
                        Math.Round((decimal)args[0].AsNumber("jugador.abrir_negocio()"), MidpointRounding.AwayFromZero), PriceIndex((EventScope)scope));
                    return Value.Null;
                case "cerrar_negocio":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cerrar_negocio");
                    Work.VentureRules.Close(((EventScope)scope).World, _character, failed: false);
                    return Value.Null;
                case "recomendar":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.recomendar");
                    if (!Work.WorkRules.InTeam(_character) || ((EventScope)scope).Person == null)
                    {
                        throw new ScriptException("jugador.recomendar() necesita un equipo en la pega y un evento con persona (con).");
                    }

                    Work.ReferralRules.Recommend(((EventScope)scope).World, ((EventScope)scope).Content, _character, ((EventScope)scope).Person!);
                    return Value.Null;
                case "publicar_aviso_roomie":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.publicar_aviso_roomie");
                    Economy.RoommateRules.PostAd(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "aceptar_roomie":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.aceptar_roomie");
                    if (((EventScope)scope).Person == null)
                    {
                        throw new ScriptException("jugador.aceptar_roomie() necesita un evento con persona (con: respondio_aviso).");
                    }

                    Economy.RoommateRules.AcceptApplicant(((EventScope)scope).World, ((EventScope)scope).Content, _character, ((EventScope)scope).Person!);
                    return Value.Null;
                case "compartir_arriendo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.compartir_arriendo");
                    if (_character.Lease == null || ((EventScope)scope).Person == null)
                    {
                        throw new ScriptException("jugador.compartir_arriendo() necesita un arriendo (revisa jugador.vivienda) y un evento con persona (con).");
                    }

                    Economy.RoommateRules.Add(((EventScope)scope).World, ((EventScope)scope).Content, _character, ((EventScope)scope).Person!);
                    return Value.Null;
                case "dejar_de_compartir":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dejar_de_compartir");
                    if (_character.Lease != null)
                    {
                        // Con persona, se va esa; sin persona, se van todos.
                        Character? leaving = ((EventScope)scope).Person;
                        if (leaving != null && _character.Lease.RoommateIds.Contains(leaving.Id))
                        {
                            _character.Lease.RemoveRoommate(leaving.Id);
                        }
                        else
                        {
                            _character.Lease.ClearRoommates();
                        }
                    }

                    return Value.Null;
                case "avisar_renuncia":
                    ((EventScope)scope).RequireWritable("jugador.avisar_renuncia");
                    if (args.Length != 1 || _character.Job == null)
                    {
                        throw new ScriptException("jugador.avisar_renuncia(semanas) necesita que trabaje y en cuántas semanas se va.");
                    }

                    _character.Job.LeavingWeek = ((EventScope)scope).World.Date.TotalWeeks + (int)Math.Round(args[0].AsNumber("jugador.avisar_renuncia()"), MidpointRounding.AwayFromZero);
                    return Value.Null;
                case "tomar_vacaciones":
                    ((EventScope)scope).RequireWritable("jugador.tomar_vacaciones");
                    double days = args.Length == 1 ? args[0].AsNumber("jugador.tomar_vacaciones()") : -1;
                    if (_character.Job == null || days <= 0 || days > _character.Job.VacationDays + 1e-9)
                    {
                        throw new ScriptException("jugador.tomar_vacaciones(días) necesita esos días ganados (revisa jugador.dias_vacaciones).");
                    }

                    _character.Job.VacationDays -= days;
                    return Value.Null;
                case "cobrar_vacaciones":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.cobrar_vacaciones");
                    Economy.Job? paidJob = _character.Job ?? _character.LastJob;
                    _character.Move(((EventScope)scope).World.Date, "movimiento.vacaciones", VacationPay((EventScope)scope));
                    if (paidJob != null)
                    {
                        paidJob.VacationDays = 0;
                    }

                    return Value.Null;
                case "desafio":
                    ((EventScope)scope).RequireWritable("jugador.desafio");
                    if (Work.OccupationRules.CareerOf(((EventScope)scope).Content, _character.Job) == null)
                    {
                        throw new ScriptException("jugador.desafio(): solo hay desafíos en un oficio (revisa jugador.oficio != nada).");
                    }

                    _character.Job!.Challenge = EventScope.SingleText("jugador.desafio", args);
                    return Value.Null;
                case "aceptar_oferta":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.aceptar_oferta");
                    AcceptOffer((EventScope)scope);
                    return Value.Null;
                case "negociar_oferta":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.negociar_oferta");
                    RequireOffer(method);
                    Economy.JobSearchRules.Negotiate(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "rechazar_oferta":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.rechazar_oferta");
                    RequireOffer(method);
                    Economy.JobSearchRules.Reject(_character);
                    return Value.Null;
                case "dejar_de_buscar":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dejar_de_buscar");
                    _character.JobSearch = null;
                    return Value.Null;
                case "dar_celular":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.dar_celular");
                    Devices.PhoneRules.GivePhone(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "perder_celular":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.perder_celular");
                    Devices.PhoneRules.LosePhone(_character);
                    return Value.Null;
                case InstallAppMethod:
                case UninstallAppMethod:
                    string appId = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (((EventScope)scope).Content.App(appId) == null)
                    {
                        throw new ScriptException($"jugador.{method}('{appId}'): esa app no existe.");
                    }

                    Devices.Phone phone = _character.Phone
                        ?? throw new ScriptException($"jugador.{method}('{appId}'): no tiene celular (revisa jugador.tiene_celular).");
                    if (method == InstallAppMethod)
                    {
                        phone.Install(appId);
                    }
                    else
                    {
                        phone.Uninstall(appId);
                    }

                    return Value.Null;
                case LieDownloadMethod:
                case CanLieMethod:
                {
                    string lieAppId = EventScope.SingleText("jugador." + method, args);
                    Content.AppDefinition lieApp = ((EventScope)scope).Content.App(lieAppId)
                        ?? throw new ScriptException($"jugador.{method}('{lieAppId}'): esa app no existe.");
                    bool canLie = Devices.AppStoreRules.CanLie(((EventScope)scope).World, ((EventScope)scope).Content, _character, lieApp);
                    if (method == CanLieMethod)
                    {
                        return Value.FromBool(canLie);
                    }

                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (!canLie)
                    {
                        throw new ScriptException($"jugador.{method}('{lieAppId}'): no le falta edad, no tiene celular o la app revisa la edad (revisa jugador.puede_mentir_edad).");
                    }

                    Devices.AppStoreRules.DownloadLying(((EventScope)scope).World, ((EventScope)scope).Content, _character, lieAppId);
                    return Value.Null;
                }

                case "bajar_app_pedida_mintiendo":
                case "dejar_app_pedida":
                {
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    string? askedId = Devices.AppStoreRules.AskedApp(_character);
                    Devices.AppStoreRules.ForgetAsked(_character);
                    if (method == "bajar_app_pedida_mintiendo" && askedId != null
                        && ((EventScope)scope).Content.App(askedId) is Content.AppDefinition askedApp
                        && Devices.AppStoreRules.CanLie(((EventScope)scope).World, ((EventScope)scope).Content, _character, askedApp))
                    {
                        Devices.AppStoreRules.DownloadLying(((EventScope)scope).World, ((EventScope)scope).Content, _character, askedId);
                    }

                    return Value.Null;
                }

                case "pedir_permiso_app":
                {
                    if (args.Length != 1)
                    {
                        throw new ScriptException("jugador.pedir_permiso_app() necesita un número: cuánto ayuda cómo lo pides (10 = 10 % más).");
                    }

                    int points = (int)args[0].AsNumber("jugador." + method);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Devices.AppStoreRules.ResolvePermission(((EventScope)scope).World, ((EventScope)scope).Content, _character, points);
                    return Value.Null;
                }

                case "app_falsa":
                case "permisos_app":
                {
                    string how = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (method == "app_falsa")
                    {
                        if (how != "clave" && how != "revisar" && how != "borrar")
                        {
                            throw new ScriptException($"jugador.app_falsa('{how}'): va 'clave', 'revisar' o 'borrar'.");
                        }

                        Devices.AppStoreRules.ResolveFake(((EventScope)scope).World, ((EventScope)scope).Content, _character, how);
                    }
                    else
                    {
                        if (how != "todo" && how != "fotos" && how != "nada")
                        {
                            throw new ScriptException($"jugador.permisos_app('{how}'): va 'todo', 'fotos' o 'nada'.");
                        }

                        Devices.AppStoreRules.AnswerAppPermissions(((EventScope)scope).Content, _character, how);
                    }

                    return Value.Null;
                }

                case "dejar_permiso_pedido":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Devices.AppStoreRules.ForgetPermission(_character);
                    return Value.Null;
                case "volver_a_bajar_red":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    Devices.AppStoreRules.Reinstall(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case "borrar_apps_edad_falsa":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.borrar_apps_edad_falsa");
                    Devices.AppStoreRules.RemoveUnderageApps(((EventScope)scope).World, ((EventScope)scope).Content, _character);
                    return Value.Null;
                case HasAppMethod:
                    return Value.FromBool(_character.Phone?.Has(EventScope.SingleText("jugador." + method, args)) ?? false);
                case "crear_correo":
                    NoArguments(method, args);
                    ((EventScope)scope).RequireWritable("jugador.crear_correo");
                    Devices.PhoneRules.CreateMail(((EventScope)scope).World, _character);
                    return Value.Null;
                case ReceiveMailMethod:
                    string mailId = EventScope.SingleText("jugador." + method, args);
                    ((EventScope)scope).RequireWritable("jugador." + method);
                    if (((EventScope)scope).Content.Mail(mailId) == null)
                    {
                        throw new ScriptException($"jugador.{method}('{mailId}'): ese correo no existe.");
                    }

                    Devices.PhoneRules.Receive(((EventScope)scope).World, _character, mailId);
                    return Value.Null;
                case "hijos_en_casa_entre":
                    return Value.FromNumber(ChildrenAtHomeBetween((EventScope)scope, args));
                case "alcanza":
                case "ponderado":
                    {
                        string levelId = EventScope.SingleText("jugador." + method, args);
                        if (!((EventScope)scope).Content.HasCareerLevel(levelId))
                        {
                            throw new ScriptException($"jugador.{method}('{levelId}'): ese nivel de carrera no existe.");
                        }

                        return method == "alcanza"
                            ? Value.FromBool(Education.AdmissionRules.Reaches(((EventScope)scope).Content, _character, levelId))
                            : Value.FromNumber(Education.AdmissionRules.Weighted(_character, ((EventScope)scope).Content.GetCareerLevel(levelId)));
                    }
                case "titulado_en":
                    string career = EventScope.SingleText("jugador." + method, args);
                    return Value.FromBool(_character.Degrees.Any(d => d == career || d.StartsWith(career + ".", StringComparison.Ordinal)));
            }

            string flag = EventScope.SingleText("jugador." + method, args);
            switch (method)
            {
                case "tiene":
                    return Value.FromBool(_character.HasFlag(flag));
                case "tiene_ayuda":
                    // Si tiene esa ayuda técnica de la invalidez (D8-3b parte 3): silla de ruedas, bastón...
                    return Value.FromBool(MistakesLife.Core.Health.DisabilityAidRules.Has(_character, flag));
                case "cursa":
                    // Si ese ramo está en la malla del semestre que cursa (D5a4).
                    return Value.FromBool(_character.Studies is CareerStudies taking
                        && Education.UniversityRules.Courses(((EventScope)scope).Content, taking, taking.CompletedSemesters + 1).Any(c => c.Id == flag));
                case "marcar":
                    ((EventScope)scope).RequireWritable("jugador.marcar");
                    _character.SetFlag(flag);
                    return Value.Null;
                case "desmarcar":
                    ((EventScope)scope).RequireWritable("jugador.desmarcar");
                    _character.ClearFlag(flag);
                    return Value.Null;
                default:
                    throw new ScriptException($"jugador.{method}() no existe.");
            }
        }

        private double AgeRisk(EventScope scope, Value[] args)
        {
            if (args.Length < 1 || args.Length > 2)
            {
                throw new ScriptException("jugador.riesgo_edad: espera un diagnóstico y, si se quiere, 'madre' o 'padre'.");
            }

            string id = args[0].AsText("jugador.riesgo_edad");
            Content.AgeRiskDefinition curve = scope.Content.Diagnosis(id)?.AgeRisk
                ?? throw new ScriptException($"jugador.riesgo_edad('{id}'): ese diagnóstico no trae riesgo_edad.");
            Character? who = _character;
            if (args.Length == 2)
            {
                string kin = args[1].AsText("jugador.riesgo_edad");
                int? parent = kin == "madre" ? _character.MotherId : kin == "padre" ? _character.FatherId
                    : throw new ScriptException($"jugador.riesgo_edad: '{kin}' no vale, es 'madre' o 'padre'.");
                who = parent.HasValue ? scope.World.GetCharacter(parent.Value) : null;
            }

            return who == null || !who.IsAlive ? 0
                : curve.YearlyAt(who.AgeInYears(scope.World.Date), (who.Residence ?? scope.World.Player.Residence)?.CountryId);
        }

        /// <summary>
        /// hijos_en_casa_entre(desde, hasta): cuántos de sus hijos menores que viven en su casa
        /// tienen entre esas edades (años cumplidos, las dos incluidas). Sirve para cobrar el
        /// jardín o el colegio que el jugador eligió solo por los hijos que tienen esa edad.
        /// </summary>
        private int ChildrenAtHomeBetween(EventScope scope, Value[] args)
        {
            if (args.Length != 2)
            {
                throw new ScriptException("jugador.hijos_en_casa_entre() necesita dos edades: hijos_en_casa_entre(4, 17).");
            }

            double from = args[0].AsNumber("jugador.hijos_en_casa_entre()");
            double to = args[1].AsNumber("jugador.hijos_en_casa_entre()");
            return CustodyRules.ChildrenAtHomeAged(scope.World, _character, scope.World.Date, (int)from, (int)to);
        }

        /// <summary>
        /// endeudarse('tipo', monto): pide prestado ese monto, escrito en dinero de
        /// los paquetes, con un tipo de deuda de su país.
        /// </summary>
        /// <summary>El monto de cargar_tarjeta(monto) y puede_cargar_tarjeta(monto), en dinero de los paquetes, pasado al de hoy.</summary>
        private decimal CardAmount(EventScope scope, string method, Value[] args)
        {
            if (args.Length != 1)
            {
                throw new ScriptException($"jugador.{method}() necesita el monto, en dinero de los paquetes: {method}(sueldo_tipico() * 0.6).");
            }

            double amount = args[0].AsNumber("jugador." + method + "()");
            if (amount <= 0)
            {
                throw new ScriptException($"jugador.{method}(): el monto debe ser mayor que 0.");
            }

            string? country = _character.Residence?.CountryId;
            double priceIndex = country == null ? 1 : scope.World.EconomyOf(country)?.PriceIndex ?? 1;
            return Economy.PayrollCalculator.ToToday((decimal)amount, priceIndex);
        }

        private void Borrow(EventScope scope, Value[] args)
        {
            if (args.Length != 2)
            {
                throw new ScriptException("jugador.endeudarse() necesita el tipo de deuda y el monto: endeudarse('deuda.chile.consumo', 1000000).");
            }

            string typeId = args[0].AsText("jugador.endeudarse()");
            double amount = args[1].AsNumber("jugador.endeudarse()");
            if (amount <= 0)
            {
                throw new ScriptException("jugador.endeudarse(): el monto debe ser mayor que 0.");
            }

            string? country = _character.Residence?.CountryId;
            Content.DebtTypeDefinition type = (country == null ? null : scope.Content.GetCountry(country).Economy?.Debts?.Type(typeId))
                ?? throw new ScriptException($"jugador.endeudarse('{typeId}'): esa deuda no existe en el país donde vive.");
            double priceIndex = scope.World.EconomyOf(country!)?.PriceIndex ?? 1;
            Economy.DebtSystem.Borrow(scope.World.Date, _character, type, Economy.PayrollCalculator.ToToday((decimal)amount, priceIndex), priceIndex);
        }

        /// <summary>Clave del tipo de trabajo en el lenguaje: 'dependiente', 'honorarios' o 'informal'.</summary>
        public static string JobKindKey(Economy.JobKind kind) =>
            kind == Economy.JobKind.Freelance ? "honorarios" : kind == Economy.JobKind.Informal ? "informal" : "dependiente";

        /// <summary>
        /// trabajar(sueldo) o trabajar(sueldo, 'honorarios' o 'informal'): empieza un trabajo con ese
        /// sueldo bruto mensual, escrito en dinero de los paquetes (por ejemplo
        /// sueldo_titulo() o sueldo_minimo() * 1.2). Reemplaza el trabajo anterior.
        /// </summary>
        private void StartJob(EventScope scope, Value[] args)
        {
            if (args.Length < 1 || args.Length > 2)
            {
                throw new ScriptException("jugador.trabajar() necesita el sueldo y, si quieres, el tipo: trabajar(sueldo_titulo(), 'honorarios').");
            }

            double salary = args[0].AsNumber("jugador.trabajar()");
            if (salary < 0)
            {
                throw new ScriptException("jugador.trabajar(): el sueldo no puede ser negativo.");
            }

            Economy.JobKind kind = args.Length == 2 ? ParseJobKind("jugador.trabajar()", args[1].AsText("jugador.trabajar()")) : Economy.JobKind.Employee;
            decimal baseSalary = Math.Round((decimal)salary, MidpointRounding.AwayFromZero);
            _character.Job = new Economy.Job(kind, baseSalary, PriceIndex(scope));
        }

        /// <summary>
        /// postular_en('área' o 'cualquier_trabajo'), o postular_en('área', 'honorarios'):
        /// dice qué trabajo va a buscar (y con qué contrato, en un área). Para un área
        /// tiene que cumplir sus requisitos. Si ya buscaba, cambia lo que busca y sigue
        /// con lo que llevaba.
        /// </summary>
        private void Postulate(EventScope scope, Value[] args)
        {
            if (args.Length < 1 || args.Length > 2)
            {
                throw new ScriptException("jugador.postular_en() necesita el área (o 'cualquier_trabajo') y, si quieres, el tipo: postular_en('carrera.psicologia.area.clinica', 'honorarios').");
            }

            string target = args[0].AsText("jugador.postular_en()");
            Economy.JobKind kind = args.Length == 2 ? ParseJobKind("jugador.postular_en()", args[1].AsText("jugador.postular_en()")) : Economy.JobKind.Employee;
            if (target != Economy.JobSearch.AnyJob)
            {
                Content.CareerAreaDefinition area = Area(scope, target);
                if (!Economy.CareerLadder.CanEnter(scope.Content, _character, area, scope))
                {
                    throw new ScriptException($"jugador.postular_en('{target}'): no cumple los requisitos de esa área (revisa jugador.puede_trabajar_en('{target}')).");
                }
            }

            if (_character.JobSearch == null)
            {
                _character.JobSearch = new Economy.JobSearch(target);
            }
            else
            {
                _character.JobSearch.Target = target;
            }

            _character.JobSearch.Kind = kind;
        }

        /// <summary>
        /// buscar_trabajo('forma'): empieza a buscar de esa forma (si no dijo qué busca,
        /// busca cualquier trabajo). Con una forma que necesita contacto, ese conocido
        /// queda como quien lo recomienda (jugador.contacto): el que más lo quiere, o el que
        /// se le pidió con buscar_trabajo('forma', persona).
        /// </summary>
        private void SearchJob(EventScope scope, string methodId, Character? recommender)
        {
            Content.JobSearchMethodDefinition method = Economy.JobSearchRules.Definition(scope.Content, _character)?.Method(methodId)
                ?? throw new ScriptException($"jugador.buscar_trabajo('{methodId}'): esa forma de buscar no existe en el país donde vive (revisa jugador.puede_buscar_con('{methodId}')).");
            if (recommender != null && !method.NeedsContact)
            {
                throw new ScriptException($"jugador.buscar_trabajo('{methodId}', persona): esa forma de buscar no es con un conocido que recomiende.");
            }

            int? contactId = null;
            if (method.NeedsContact)
            {
                Character contact = recommender ?? Contact(scope)
                    ?? throw new ScriptException($"jugador.buscar_trabajo('{methodId}'): no tiene un conocido que lo recomiende (revisa jugador.puede_buscar_con('{methodId}')).");
                contactId = contact.Id;
            }

            Economy.JobSearch search = _character.JobSearch ?? new Economy.JobSearch(Economy.JobSearch.AnyJob);
            search.MethodId = method.Id;
            search.ContactId = contactId;
            _character.JobSearch = search;
        }

        private bool CanSearchWith(EventScope scope, string methodId)
        {
            Content.JobSearchMethodDefinition? method = Economy.JobSearchRules.Definition(scope.Content, _character)?.Method(methodId);
            return method != null && (!method.NeedsContact || Contact(scope) != null);
        }

        private Character? Contact(EventScope scope)
        {
            Content.JobSearchDefinition? rules = Economy.JobSearchRules.Definition(scope.Content, _character);
            return rules == null ? null : Economy.JobSearchRules.FindContact(scope.World, _character, rules.ContactAffection);
        }

        private void RequireOffer(string method)
        {
            if (_character.JobSearch?.Stage != Economy.JobSearchStage.Offer)
            {
                throw new ScriptException($"jugador.{method}(): no tiene una oferta de trabajo (revisa jugador.tiene_oferta).");
            }
        }

        /// <summary>
        /// aceptar_oferta(): entra a trabajar con contrato. Si buscaba en un área de su
        /// carrera, en esa área (empresa, cargo y sueldo como trabajar_en); si no, con el
        /// sueldo de <see cref="Economy.JobSearchRules.GeneralSalary"/>. Lo que haya
        /// conseguido al negociar se suma al sueldo. Deja de buscar.
        /// </summary>
        private void AcceptOffer(EventScope scope)
        {
            RequireOffer("aceptar_oferta");
            Economy.JobSearch search = _character.JobSearch!;
            decimal raise = 1 + (decimal)search.Raise;
            int? interviewer = search.Meeting?.Attended == true ? search.Meeting.InterviewerId : (int?)null;
            if (search.TargetsArea)
            {
                Content.CareerAreaDefinition area = Area(scope, search.Target);
                Content.CareerDefinition career = scope.Content.GetCareer(area.CareerId);
                // D15-3f: la empresa de la entrevista en persona tiene el tamaño que se vio en la cita.
                string? sizeId = string.IsNullOrEmpty(search.Meeting?.SizeId) ? null : search.Meeting!.SizeId;
                Economy.Company? company = Economy.CompanyRules.Hire(scope.World, scope.Content, _character, career, sizeId, nameId: search.CompanyNameId);
                // D15-3d: si lo llamaron por un aviso del portal, entra al cargo y con el sueldo del aviso.
                Content.CareerPositionDefinition position = search.PositionId != null
                    ? scope.Content.GetCareerPosition(search.PositionId)
                    : Economy.CareerLadder.StartingPosition(scope.Content, _character, area);
                Place(scope, search.Kind, area, position, company, raise, search.PostingSalary);
                if (career.WorkFlag != null)
                {
                    _character.SetFlag(career.WorkFlag);
                }
            }
            else
            {
                Content.JobSearchDefinition rules = Economy.JobSearchRules.Definition(scope.Content, _character) ?? new Content.JobSearchDefinition();
                Content.SalaryDefinition? salaries = _character.Residence == null ? null : scope.Content.GetCountry(_character.Residence.CountryId).Economy?.Salaries;
                decimal salary = search.PostingSalary
                    ?? (salaries == null ? 0 : Economy.JobSearchRules.GeneralSalary(rules, salaries, _character, scope.DegreeSalaryOf(_character)));
                _character.Job = new Economy.Job(Economy.JobKind.Employee, Math.Round(salary * raise, MidpointRounding.AwayFromZero), PriceIndex(scope));
            }

            _character.JobSearch = null;
            _character.ClearFlag(Economy.JobSearchRules.SearchingFlag);
            _character.SetFlag(Economy.JobSearchRules.WorkingFlag);
            scope.World.WriteJournal(_character.Id, Economy.JobSearchRules.HiredJournal);

            // D15-3f: quien te entrevistó en la oficina es tu jefa o jefe desde el primer día.
            if (interviewer.HasValue && _character == scope.World.Player && Work.WorkRules.HasTeamJob(_character))
            {
                Randomness.GameRandom random = scope.World.Random.Fork("pega.equipo.entrevista." + _character.Id + "." + scope.World.Date.TotalWeeks);
                _character.Team = Work.WorkRules.Form(scope.World, scope.Content, _character, random, interviewer);
                scope.World.WriteJournal(_character.Id, "diario.pega.equipo_nuevo");
            }
        }

        private static Content.CareerAreaDefinition Area(IScriptScope scope, string areaId)
        {
            if (!((EventScope)scope).Content.TryGetCareerArea(areaId, out Content.CareerAreaDefinition? area))
            {
                throw new ScriptException($"El área de carrera '{areaId}' no existe.");
            }

            return area!;
        }

        /// <summary>Los ascensos posibles, solo a cargos que existen en su empresa.</summary>
        private System.Collections.Generic.IReadOnlyList<Content.CareerPositionDefinition> Promotions(IScriptScope scope)
        {
            if (_character.Job == null)
            {
                return Array.Empty<Content.CareerPositionDefinition>();
            }

            int? max = Economy.CompanyRules.MaxDepth(((EventScope)scope).World, ((EventScope)scope).Content, _character);
            return Economy.CareerLadder.EligiblePromotions(((EventScope)scope).Content, _character.Job, scope)
                .Where(p => !max.HasValue || p.Depth <= max.Value)
                .ToList();
        }

        private double PriceIndex(EventScope scope) =>
            _character.Residence == null ? 1 : scope.World.EconomyOf(_character.Residence.CountryId)?.PriceIndex ?? 1;

        /// <summary>
        /// trabajar_en('área') o trabajar_en('área', 'honorarios' o 'informal'): empieza un
        /// trabajo en esa área de su carrera, en el cargo que le da su experiencia
        /// (ver CareerLadder.StartingPosition) y con el sueldo de ese cargo.
        /// </summary>
        private void WorkInArea(EventScope scope, Value[] args)
        {
            if (args.Length < 1 || args.Length > 2)
            {
                throw new ScriptException("jugador.trabajar_en() necesita el área y, si quieres, el tipo: trabajar_en('carrera.software.area.qa', 'honorarios').");
            }

            Content.CareerAreaDefinition area = Area(scope, args[0].AsText("jugador.trabajar_en()"));
            if (!Economy.CareerLadder.CanEnter(scope.Content, _character, area, scope))
            {
                throw new ScriptException($"jugador.trabajar_en('{area.Id}'): no tiene un título de esa carrera o no cumple los requisitos del área (revisa jugador.puede_trabajar_en('{area.Id}')).");
            }

            Economy.JobKind kind = args.Length == 2 ? ParseJobKind("jugador.trabajar_en()", args[1].AsText("jugador.trabajar_en()")) : Economy.JobKind.Employee;
            // En la misma área (por ejemplo, para cambiar de contrato) sigue en su empresa.
            Economy.Company? company = _character.Job?.Position?.AreaId == area.Id && scope.World.CompanyById(_character.Job.CompanyId)?.IsOpen == true
                ? scope.World.CompanyById(_character.Job.CompanyId)
                : Economy.CompanyRules.Hire(scope.World, scope.Content, _character, scope.Content.GetCareer(area.CareerId));
            Content.CareerPositionDefinition position = Economy.CareerLadder.StartingPosition(scope.Content, _character, area);
            Place(scope, kind, area, position, company);
        }

        /// <summary>
        /// cambiar_de_empresa(): se va a una empresa más grande de su carrera si existe
        /// (si no, a otra del mismo tamaño), en la misma área y en su cargo, o en el más
        /// alto que exista allá. El sueldo es el de la nueva empresa.
        /// </summary>
        private void ChangeCompany(EventScope scope)
        {
            Economy.Job? job = _character.Job;
            Content.CompanySizeDefinition? size = Economy.CompanyRules.SizeOf(scope.World, scope.Content, _character);
            if (job?.Position == null || size == null)
            {
                throw new ScriptException("jugador.cambiar_de_empresa(): no trabaja en una empresa de su carrera (revisa jugador.empresa_tamano != nada).");
            }

            Content.CareerAreaDefinition area = scope.Content.GetCareerArea(job.Position.AreaId);
            string target = Economy.CompanyRules.Definition(scope.Content, _character)?.Bigger(size.Id)?.Id ?? size.Id;
            Economy.Company? company = Economy.CompanyRules.Hire(scope.World, scope.Content, _character, scope.Content.GetCareer(area.CareerId), target, job.CompanyId);
            Place(scope, job.Kind, area, scope.Content.GetCareerPosition(job.Position.PositionId), company);
        }

        /// <summary>Lo pone en el cargo de la empresa donde ya trabaja (ascensos y bajadas).</summary>
        private void Place(EventScope scope, Economy.JobKind kind, Content.CareerAreaDefinition area, Content.CareerPositionDefinition position) =>
            Place(scope, kind, area, position, scope.World.CompanyById(_character.Job?.CompanyId));

        /// <summary>
        /// Lo pone en ese cargo en esa empresa: si la empresa es chica y el cargo no existe
        /// ahí, en el más alto que exista; el sueldo es el del cargo por lo que paga la empresa.
        /// </summary>
        private void Place(EventScope scope, Economy.JobKind kind, Content.CareerAreaDefinition area, Content.CareerPositionDefinition position, Economy.Company? company) =>
            Place(scope, kind, area, position, company, 1);

        /// <summary>Igual, con el sueldo multiplicado por <paramref name="raise"/> (lo conseguido al negociar).</summary>
        private void Place(EventScope scope, Economy.JobKind kind, Content.CareerAreaDefinition area, Content.CareerPositionDefinition position, Economy.Company? company, decimal raise) =>
            Place(scope, kind, area, position, company, raise, null);

        /// <summary>Igual, con el sueldo del aviso del portal si lo hay (D15-3d): la empresa paga lo que publicó.</summary>
        private void Place(EventScope scope, Economy.JobKind kind, Content.CareerAreaDefinition area, Content.CareerPositionDefinition position, Economy.Company? company, decimal raise, decimal? postedSalary)
        {
            Content.CompanySizeDefinition? size = company == null ? null : scope.Content.GetCountry(company.CountryId).Economy?.Companies?.Size(company.SizeId);
            position = Economy.CompanyRules.Cap(position, size?.MaxPositionDepth);
            Content.CareerDefinition career = scope.Content.GetCareer(area.CareerId);
            decimal salary = postedSalary ?? Economy.CareerLadder.Salary(scope.SalaryBasisOf(_character, career), area, position);
            if (size != null && postedSalary == null)
            {
                // En un oficio el sueldo base ya es el piso (el mínimo o el convenio): una empresa
                // chica no paga menos, una grande puede pagar algo más.
                double relative = career.IsOccupation ? Math.Max(1, size.SalaryRelative) : size.SalaryRelative;
                salary = Math.Round(salary * (decimal)relative, MidpointRounding.AwayFromZero);
            }

            salary = Math.Round(salary * raise, MidpointRounding.AwayFromZero);

            Economy.Job? previous = _character.Job;
            Economy.Job job = Economy.CareerLadder.Place(_character, kind, salary, PriceIndex(scope), area, position);
            job.CompanyId = company?.Id;
            if (previous?.CompanyId != null && previous.CompanyId == job.CompanyId)
            {
                // Un ascenso o un cambio de cargo en la misma empresa no borra la antigüedad.
                job.MonthsInJob = previous.MonthsInJob;
                job.KeepContractOf(previous);
            }
        }

        /// <summary>ascender() sube al único cargo posible; ascender('cargo') elige uno cuando hay dos caminos.</summary>
        private void Promote(EventScope scope, Value[] args)
        {
            System.Collections.Generic.IReadOnlyList<Content.CareerPositionDefinition> options = Promotions(scope);
            Content.CareerPositionDefinition? target;
            if (args.Length == 0)
            {
                if (options.Count > 1)
                {
                    throw new ScriptException("jugador.ascender(): hay más de un camino; elige uno con ascender('cargo').");
                }

                target = options.FirstOrDefault();
            }
            else
            {
                string id = EventScope.SingleText("jugador.ascender", args);
                target = options.FirstOrDefault(p => p.Id == id);
            }

            if (target == null)
            {
                throw new ScriptException("jugador.ascender(): no puede ascender ahora (revisa jugador.puede_ascender o jugador.puede_ascender_a('cargo')).");
            }

            Economy.Job job = _character.Job!;
            Place(scope, job.Kind, scope.Content.GetCareerArea(job.Position!.AreaId), target);
            if (Work.WorkTaskRules.CareerWithTasks(scope.Content, _character.Job) != null)
            {
                // En el cargo nuevo hay que volver a mostrarse (D5b).
                _character.Job!.Performance = Work.WorkTaskRules.AfterPromotion;
            }
        }

        /// <summary>
        /// pedir_ascenso() o pedir_ascenso('cargo') (D5b): la jefa dice que sí según cómo te ve y
        /// cuánto te respeta (<see cref="Work.WorkTaskRules.AskPromotionChance"/>). Si dice que sí,
        /// asciende ahí mismo. Devuelve si le dijo que sí.
        /// </summary>
        private bool AskPromotion(EventScope scope, Value[] args)
        {
            System.Collections.Generic.IReadOnlyList<Content.CareerPositionDefinition> options = Promotions(scope);
            Content.CareerPositionDefinition? target = args.Length == 0
                ? (options.Count == 1 ? options[0] : null)
                : options.FirstOrDefault(p => p.Id == EventScope.SingleText("jugador.pedir_ascenso", args));
            if (target == null)
            {
                throw new ScriptException("jugador.pedir_ascenso(): no hay un cargo que se pueda pedir (revisa jugador.puede_ascender, y con dos caminos nombra el cargo).");
            }

            Character? boss = Work.WorkRules.Boss(scope.World, _character);
            int respect = boss == null ? Work.RaiseRules.NeutralRespect : RelationshipRules.Feelings(scope.World, boss, _character).Respect;
            double chance = Work.WorkTaskRules.AskPromotionChance(_character.Job!.Performance, target.MinPerformance, respect);
            bool yes = scope.World.Random.Fork("ascenso_pedido." + _character.Id + "." + scope.World.Date.TotalWeeks).NextDouble() < chance;
            if (yes)
            {
                Promote(scope, new[] { Value.FromText(target.Id) });
            }

            scope.World.WriteJournal(_character.Id, yes ? Work.WorkTaskRules.PromotionYesJournal : Work.WorkTaskRules.PromotionNoJournal);
            return yes;
        }

        private void Demote(EventScope scope)
        {
            Economy.Job? job = _character.Job;
            Content.CareerPositionDefinition? previous = job?.Position == null ? null : scope.Content.GetCareerPosition(job.Position.PositionId).Previous;
            if (previous == null)
            {
                throw new ScriptException("jugador.bajar_cargo(): no hay un cargo más abajo (revisa jugador.cargo_anterior != nada).");
            }

            Place(scope, job!.Kind, scope.Content.GetCareerArea(job.Position!.AreaId), previous);
        }

        private static Economy.JobKind ParseJobKind(string where, string key)
        {
            switch (key)
            {
                case "dependiente":
                    return Economy.JobKind.Employee;
                case "honorarios":
                    return Economy.JobKind.Freelance;
                case "informal":
                    return Economy.JobKind.Informal;
                default:
                    throw new ScriptException($"{where}: el tipo '{key}' no existe; usa 'dependiente', 'honorarios' o 'informal'.");
            }
        }

        private static void NoArguments(string method, Value[] args)
        {
            if (args.Length != 0)
            {
                throw new ScriptException($"jugador.{method}() no recibe valores.");
            }
        }

        private void RequireStudies(string method)
        {
            if (_character.Studies == null)
            {
                throw new ScriptException($"jugador.{method}(): no está estudiando.");
            }
        }

        public override string ToString() => _character.ToString();

        /// <summary>Si tiene una meta de ahorro con plata en un producto de ese tipo (y, si se pide, con el depósito corriendo).</summary>
        private bool SavingsOfKind(IScriptScope scope, string kind, bool running)
        {
            Content.SavingsDefinition? savings = Economy.SavingsRules.For(((EventScope)scope).Content, _character);
            return savings != null && (_character.Account?.Goals.Any(g => g.Balance > 0
                && (!running || g.Maturity.HasValue)
                && savings.Product(g.ProductId)?.Kind == kind) ?? false);
        }
    }
}

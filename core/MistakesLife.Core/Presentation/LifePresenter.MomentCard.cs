using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Night;
using MistakesLife.Core.Work;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La carta de un momento al centro de la pantalla (regla de Isaias del 11-12-2026: toda decisión
    /// como la carta A de la invitación del grupo, al estilo de BitLife). Todo lo que muestra sale de
    /// lo que de verdad hace cada opción y de tu estado: su precio, lo que ganas y pierdes, la que te
    /// conviene según tu forma de ser (la misma tendencia que usa el simulador) y el dado.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Bajo esta energía, la carta recomienda una respuesta que no te canse.</summary>
        public const int TiredEnergy = 30;

        /// <summary>
        /// Lo que una respuesta pide de tiempo libre: el paquete la deja elegir solo con
        /// <c>jugador.tiempo_libre &gt;= n</c> (o el nombre viejo, <c>tardes_libres</c>), y eso es lo que gasta.
        /// </summary>
        private static readonly Regex FreeTimeNeed = new Regex(@"jugador\.(?:tiempo_libre|tardes_libres)\s*>=\s*(\d+)", RegexOptions.CultureInvariant);

        /// <summary>La forma de hacer la tarea del mes que elige la opción (<c>jugador.hacer_tarea('rapido')</c>).</summary>
        private static readonly Regex TaskEffect = new Regex(@"^jugador\.hacer_tarea\('([a-z_]+)'\)$", RegexOptions.CultureInvariant);

        private static readonly Regex MoneyEffect = new Regex(@"^jugador\.dinero([+-])=(?:precio\((\d+)\)|(\d+))$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Lo que cada efecto común le cambia al jugador, para la carta: el comienzo del efecto (sin
        /// espacios), la clave del texto y si es algo que ganas. Las que dicen {0} llevan el nombre de
        /// la persona del momento.
        /// </summary>
        private static readonly (string Effect, string Key, bool Good)[] CardEffects =
        {
            ("jugador.felicidad+=", "ui.carta.efecto.animo", true),
            ("jugador.felicidad-=", "ui.carta.efecto.animo_menos", false),
            ("jugador.energia+=", "ui.carta.efecto.descansas", true),
            ("jugador.energia-=", "ui.carta.efecto.cansancio", false),
            ("jugador.salud+=", "ui.carta.efecto.salud", true),
            ("jugador.salud-=", "ui.carta.efecto.salud_menos", false),
            ("jugador.desempeno+=", "ui.carta.efecto.pega", true),
            ("jugador.desempeno-=", "ui.carta.efecto.pega_menos", false),
            ("jugador.inteligencia+=", "ui.carta.efecto.aprendes", true),
            ("persona.carino+=", "ui.carta.efecto.carino", true),
            ("persona.carino-=", "ui.carta.efecto.lo_nota", false),
            ("persona.confianza+=", "ui.carta.efecto.confianza", true),
            ("persona.confianza-=", "ui.carta.efecto.confianza_menos", false),
            ("persona.respeto+=", "ui.carta.efecto.respeto", true),
            ("persona.respeto-=", "ui.carta.efecto.respeto_menos", false),
            ("persona.rencor+=", "ui.carta.efecto.rencor", false),
        };

        /// <summary>
        /// La carta del momento que espera tu respuesta. Null si no hay ninguno. Las opciones van en el
        /// mismo orden que <see cref="EventView.Options"/> (se responde con su posición).
        /// </summary>
        public MomentCardView? MomentCard()
        {
            PendingEvent? pending = Session.Pending;
            return pending == null ? null : CardOf(pending, null);
        }

        /// <summary>
        /// La primera carta chica del mes (D15-7) dibujada como la carta al centro: sus respuestas con
        /// lo que ganas y pierdes, la franja de la que te conviene y el dado. <paramref name="answered"/>
        /// y <paramref name="total"/> dicen cuál vas ("2 de 4 decisiones"). Null si no quedan cartas.
        /// Se responde con <see cref="ChooseCard"/>(0, posición).
        /// </summary>
        public MomentCardView? MonthCard(int answered, int total)
        {
            IReadOnlyList<PendingEvent> cards = Session.Cards;
            return cards.Count == 0 ? null : CardOf(cards[0], DecisionCardCount(answered + 1, System.Math.Max(total, answered + cards.Count)));
        }

        /// <summary>La carta de un momento que espera respuesta: el de la semana o una carta chica del mes (con su cuenta).</summary>
        private MomentCardView CardOf(PendingEvent pending, string? monthCount)
        {
            World world = Session.World;
            Character player = world.Player;
            EventDefinition definition = Session.Content.GetEvent(pending.EventId);
            Character? person = EventSystem.PersonOf(world, pending);
            EventView view = EventOf(pending);

            var choices = new List<MomentChoiceView>();
            for (int i = 0; i < pending.AvailableOptions.Count; i++)
            {
                EventOptionDefinition option = definition.Options[pending.AvailableOptions[i]];
                MomentChoiceView choice = ChoiceOf(i, option, person, view.Options[i]);
                choice.NoticedBy = view.NoticedBy[i];
                choice.Urgent = option.Urgent;
                choice.Intuition = view.IntuitionOption == i;
                choice.Quiz = view.QuizOption == i;
                choices.Add(choice);
            }

            Recommend(world, pending, definition, choices);
            // En la tanda (P4g-2) la carta dice cuándo pasó el momento, no la fecha del cierre; una
            // carta chica, el mes en que llegó.
            string when = monthCount != null ? T("ui.mes." + pending.Date.Month)
                : view.BatchSize <= 1 ? Header().Date : view.HappenedEarlier ? HappenedIn(view) : view.When;
            var kicker = new List<string> { when, AgeLabel(player, world.Date) };
            if (view.IsKeyMoment)
            {
                kicker.Add(T("ui.momento_clave"));
            }

            string? seal = MomentSeals.Of(definition.Place);
            string appId = pending.EventId.StartsWith("evento.vitrina.", StringComparison.Ordinal) ? Devices.AppStoreRules.CardApp(player) ?? definition.App ?? string.Empty : definition.App ?? string.Empty;
            return new MomentCardView
            {
                Seal = seal != null ? T("ui.carta.sello." + seal) : string.Empty,
                SealIcon = seal != null ? MomentSeals.Icon(seal) : string.Empty,
                SealKind = seal ?? string.Empty,
                EventId = pending.EventId,
                Kicker = string.Join(" · ", kicker),
                Batch = monthCount ?? (view.BatchSize > 1 ? Text("ui.carta.tanda", view.BatchPosition, view.BatchSize) : string.Empty),
                Money = MoneyLabel(player.Money),
                Energy = Text("ui.carta.energia", player.Stats.Energy),
                FreeTime = FreeTime() is FreeTimeView free ? Text("ui.carta.tiempo_libre", free.Left) : string.Empty,
                AllowsRule = monthCount == null && view.AllowsRule,
                Photo = NightPhotoCard(world, definition, person),
                AppId = appId,
                AppBrand = appId.Length > 0 ? CardAppBrand(appId) : string.Empty,
                AppImitates = Session.Content.App(appId)?.Imitates ?? string.Empty,
                Choices = choices,
            };
        }

        /// <summary>
        /// El dado (idea robada de BitLife, pedida por Isaias el 11-12-2026): una respuesta al azar
        /// entre las que hay. Sale del azar de la partida sin gastarlo (un generador aparte para este
        /// momento), así que la misma vida da el mismo dado. Devuelve la posición, o -1 si no hay momento.
        /// </summary>
        public int RollDice() => RollDice(Session.Pending);

        /// <summary>El dado de la primera carta chica del mes (ver <see cref="MonthCard"/>).</summary>
        public int RollMonthCardDice() => RollDice(Session.Cards.Count == 0 ? null : Session.Cards[0]);

        private int RollDice(PendingEvent? pending)
        {
            if (pending == null || pending.AvailableOptions.Count == 0)
            {
                return -1;
            }

            _dice++;
            var random = Session.World.Random.Fork($"dado.{pending.EventId}.{Session.World.Date.TotalWeeks}.{_dice}");
            return random.NextInt(pending.AvailableOptions.Count);
        }

        /// <summary>
        /// La foto de la noche en 3D para su carta: el lugar de la foto (el bar) contigo y la persona del
        /// momento. Null si el momento no es el de la foto de la noche.
        /// </summary>
        private YearPhotoView? NightPhotoCard(World world, EventDefinition definition, Character? person)
        {
            Character player = world.Player;
            if (definition.Date != EventDefinition.NightDate || NightRules.Step(player) != NightRules.PhotoStep)
            {
                return null;
            }

            NightDefinition? night = NightRules.Of(Session.Content, player);
            InstantPhotoDefinition? photo = night?.Photo == null ? null : Session.Content.InstantPhoto(night.Photo);
            MomentSceneView? scene = photo?.Place == null ? null : SceneOf(photo.Place, person ?? ClosestFriend(), null);
            return scene == null ? null : PhotoOfScene(scene, world.Date.Year);
        }

        /// <summary>Cuántas veces se tiró el dado en esta partida abierta (cada tiro da otro número).</summary>
        private int _dice;

        /// <summary>Una respuesta de la carta, leída de los efectos de la opción.</summary>
        private MomentChoiceView ChoiceOf(int position, EventOptionDefinition option, Character? person, string fullText)
        {
            decimal price = 0;
            decimal income = 0;
            var gains = new List<string>();
            var losses = new List<string>();
            string name = person?.FirstName ?? string.Empty;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string risk = string.Empty;
            var pendingChips = new List<string>();
            foreach (string effect in option.Effects)
            {
                string e = effect.Replace(" ", string.Empty);
                Match task = TaskEffect.Match(e);
                if (task.Success)
                {
                    var taskGains = new List<string>();
                    var taskLosses = new List<string>();
                    risk = TaskChips(task.Groups[1].Value, taskGains, taskLosses);
                    gains.AddRange(taskGains);
                    losses.AddRange(taskLosses);
                    pendingChips.AddRange(taskGains);
                    pendingChips.AddRange(taskLosses);
                    continue;
                }

                Match money = MoneyEffect.Match(e);
                if (money.Success)
                {
                    decimal amount = decimal.Parse(money.Groups[2].Success ? money.Groups[2].Value : money.Groups[3].Value, CultureInfo.InvariantCulture);
                    if (money.Groups[2].Success)
                    {
                        amount = FraudRules.Today(Session.World, Session.World.Player, amount);
                    }

                    if (money.Groups[1].Value == "-")
                    {
                        price += amount;
                    }
                    else
                    {
                        income += amount;
                    }

                    continue;
                }

                // Ponerte al día con el dividendo (D7b-3d): el precio es lo que debes hoy, y lo bueno, que se acaba el cobro.
                if (e.StartsWith("jugador.devolver_prestamo_casa(", StringComparison.Ordinal))
                {
                    // D7b-3d-3: devolverle a quien te prestó para la casa cuesta lo que le debes.
                    price += Economy.HomeLoanRules.Owed(Session.World, Session.World.Player);
                    continue;
                }

                if (e.StartsWith("jugador.pagar_atrasados_casa(", StringComparison.Ordinal))
                {
                    price += Economy.HomeForeclosureRules.ToCatchUp(Session.Content, Session.World.Player);
                    if (seen.Add("ui.carta.efecto.al_dia_casa"))
                    {
                        gains.Add(T("ui.carta.efecto.al_dia_casa"));
                    }

                    continue;
                }

                foreach ((string start, string key, bool good) in CardEffects)
                {
                    bool needsName = start.StartsWith("persona.", StringComparison.Ordinal);
                    if (!e.StartsWith(start, StringComparison.Ordinal) || (needsName && name.Length == 0) || !seen.Add(key))
                    {
                        continue;
                    }

                    string text = needsName ? Text(key, name) : T(key);
                    (good ? gains : losses).Add(text);
                    break;
                }
            }

            if (income > 0)
            {
                gains.Insert(0, Text("ui.carta.efecto.recibes", MoneyLabel(income)));
            }

            // Lo que el paquete quiere avisar además (la vuelta de madrugada): "<opción>.ojo"; y lo
            // bueno que no sale de un efecto con número (más me gusta en Instante): "<opción>.bien".
            if (HasText(option.TextKey + ".bien"))
            {
                gains.Insert(0, WithPerson(T(option.TextKey + ".bien"), person));
            }

            if (HasText(option.TextKey + ".ojo"))
            {
                losses.Add(WithPerson(T(option.TextKey + ".ojo"), person));
            }

            // El tiempo libre que pide: el reloj rosa junto al precio y, en lo malo, cuánto se lleva.
            Match need = FreeTimeNeed.Match(option.Conditions ?? string.Empty);
            int freeTime = need.Success ? int.Parse(need.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
            if (freeTime > 0)
            {
                losses.Add(freeTime == 1 ? T("ui.carta.efecto.tiempo_libre.uno") : Text("ui.carta.efecto.tiempo_libre", freeTime));
            }

            string shortKey = option.TextKey + ".corta";
            string title = HasText(shortKey) ? WithPerson(T(shortKey), person) : fullText;
            return new MomentChoiceView(position, option.Icon ?? string.Empty, title, price > 0 ? MoneyLabel(price) : string.Empty, gains, losses)
            {
                Detail = title == fullText ? string.Empty : fullText,
                FreeTime = freeTime > 0 ? freeTime.ToString(CultureInfo.InvariantCulture) : string.Empty,
                Risk = risk,
                Pending = pendingChips,
            };
        }

        /// <summary>
        /// Lo que le cambia a cómo te ve tu jefa cada forma de hacer la tarea del mes, según las reglas
        /// de <see cref="WorkTaskRules"/> (así ninguna parece solo buena: dejarla descansa, pero se
        /// nota). Devuelve el riesgo si la forma puede salir mal (idea 16), o vacío.
        /// </summary>
        private string TaskChips(string approach, List<string> gains, List<string> losses)
        {
            WorkTask? pending = WorkTaskRules.Pending(Session.World.Player, Session.World.Date.TotalWeeks);
            switch (approach)
            {
                case WorkTaskRules.Calmly:
                    gains.Add(T("ui.carta.tarea.sale_bien"));
                    return string.Empty;
                case WorkTaskRules.Quickly:
                    gains.Add(T("ui.carta.tarea.si_sale_bien"));
                    losses.Add(T("ui.carta.tarea.si_sale_mal"));
                    return T("ui.carta.riesgo.errores");
                case WorkTaskRules.WithHelp:
                    gains.Add(T("ui.carta.tarea.sale_bien_ayuda"));
                    losses.Add(T("ui.carta.tarea.no_solo_tuyo"));
                    return string.Empty;
                case WorkTaskRules.Later:
                    losses.Add(T(pending != null && pending.Postponed ? "ui.carta.tarea.no_entregada" : "ui.carta.tarea.se_nota"));
                    return string.Empty;
                case WorkTaskRules.Knowing:
                    gains.Add(T("ui.carta.tarea.si_aciertas"));
                    losses.Add(T("ui.carta.tarea.si_fallas"));
                    return T("ui.carta.riesgo.preguntas");
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// La tarea del mes que espera respuesta, para preguntar después cómo salió
        /// (<see cref="TaskOutcome"/>); null si el momento no es de una tarea.
        /// </summary>
        public string? PendingTaskId() => WorkTaskRules.Pending(Session.World.Player, Session.World.Date.TotalWeeks)?.Id;

        /// <summary>
        /// Cómo salió la tarea ya respondida (idea 16: "Lo que pasó" dice si salió bien o con
        /// errores, que antes solo llegaba al diario). Null si no se hizo (la dejaste para la otra
        /// semana) o si no existe.
        /// </summary>
        public MomentOutcomeView? TaskOutcome(string taskId)
        {
            // Respondida justo al cerrar el mes, ya está entre las del mes pasado.
            WorkTask? task = Session.World.Player.Job is Economy.Job job
                ? job.Tasks.Concat(job.LastMonthTasks).FirstOrDefault(t => t.Id == taskId && (t.Done || t.Postponed))
                : null;
            if (task?.Result == null)
            {
                return task != null && task.Postponed ? new MomentOutcomeView(T("ui.carta.resultado.para_despues"), false, T("ui.carta.timbre.aplazada")) : null;
            }

            int result = task.Result.Value;
            if (result == WorkTaskRules.Late)
            {
                return new MomentOutcomeView(T("ui.carta.resultado.no_entregada"), false, T("ui.carta.timbre.no_entregada"));
            }

            bool good = result > 0;
            string key = result == WorkTaskRules.Help ? "ui.carta.resultado.con_ayuda" : good ? "ui.carta.resultado.bien" : "ui.carta.resultado.errores";
            return new MomentOutcomeView(T(key), good, T(good ? "ui.carta.timbre.entregada" : "ui.carta.timbre.con_errores"));
        }

        /// <summary>
        /// Marca la respuesta que te conviene (la pantalla la muestra solo con una franja, sin decir
        /// "el juego recomienda": Isaias, 11-12-2026). Con poca energía, la que no te cansa; si no, la
        /// que más va con tu forma de ser (la tendencia del paquete, la misma que usa el simulador para
        /// decidir por un personaje). Con una sola respuesta no marca ninguna.
        /// </summary>
        private void Recommend(World world, PendingEvent pending, EventDefinition definition, List<MomentChoiceView> choices)
        {
            if (choices.Count < 2)
            {
                return;
            }

            IReadOnlyList<double> weights = new AutoDecider(Session.Content).Weights(world, pending);
            bool tired = world.Player.Stats.Energy < TiredEnergy;
            int best = -1;
            for (int i = 0; i < choices.Count; i++)
            {
                bool costsEnergy = definition.Options[pending.AvailableOptions[i]].Effects.Any(e => e.Replace(" ", string.Empty).StartsWith("jugador.energia-=", StringComparison.Ordinal));
                if (tired && costsEnergy)
                {
                    continue;
                }

                if (best < 0 || weights[i] > weights[best])
                {
                    best = i;
                }
            }

            if (best < 0)
            {
                best = 0;
                for (int i = 1; i < choices.Count; i++)
                {
                    if (weights[i] > weights[best])
                    {
                        best = i;
                    }
                }
            }

            choices[best].Recommended = true;
        }
    }
}

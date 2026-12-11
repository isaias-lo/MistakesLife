using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Health;
using MistakesLife.Core.Night;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La invitación del grupo y Tus noches (D8-E2c-3, bocetos A y D aprobados por Isaias el
    /// 10-12-2026). Lo que muestran sale de lo que de verdad hace cada opción del momento y de lo que
    /// el juego ya guarda: las noches de cada mes, tu diario y tu ficha médica.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos meses de barras muestra Tus noches.</summary>
        public const int NightMonths = 6;

        /// <summary>Cuántas cosas que te dejaron las noches se muestran, de los últimos dos años.</summary>
        private const int NightMemoryCount = 6;

        private const string GoOutEffect = "jugador.salir_de_noche(";

        private static readonly Regex PriceEffect = new Regex(@"jugador\.dinero\s*-=\s*precio\((\d+)\)", RegexOptions.CultureInvariant);

        /// <summary>
        /// La invitación del grupo, si el momento pendiente es una (sus opciones salen de noche).
        /// Null si no.
        /// </summary>
        public NightInvitationView? NightInvitation()
        {
            PendingEvent? pending = Session.Pending;
            if (pending == null || !Session.Content.TryGetEvent(pending.EventId, out EventDefinition? definition)
                || !definition!.Options.Any(o => o.Effects.Any(e => e.Contains(GoOutEffect))))
            {
                return null;
            }

            World world = Session.World;
            Character player = world.Player;
            Character? from = EventSystem.PersonOf(world, pending);

            // El grupo: quien invita y hasta tres amigos más.
            var group = new List<Character>();
            if (from != null)
            {
                group.Add(from);
            }

            group.AddRange(Devices.ChatSystem.PeopleAs(world, player, "amigo", minAge: 0)
                .Where(c => c.IsAlive && c.Id != from?.Id).Take(4 - group.Count));
            string names = string.Join(", ", group.Select(c => c.FirstName));
            string groupName = names.Length == 0 ? T("ui.noche.grupo.solo") : Text("ui.noche.grupo.nombre", names);

            int nights = NightRules.NightsInMonth(player, world.Date);
            var options = new List<NightOutOptionView>();
            for (int i = 0; i < pending.AvailableOptions.Count; i++)
            {
                EventOptionDefinition option = definition.Options[pending.AvailableOptions[i]];
                options.Add(NightOutOption(i, option, from));
            }

            return new NightInvitationView
            {
                Group = groupName,
                FaceIds = group.Select(c => c.Id).ToList(),
                From = from?.FirstName ?? string.Empty,
                FromId = from?.Id,
                Message = Quoted(WithPerson(T(definition.TextKeyFor(world.TimesHappened(definition, pending.CharacterId, pending.PersonId))), from)),
                MonthNights = nights == 0 ? string.Empty : nights == 1 ? T("ui.noche.este_mes.una") : Text("ui.noche.este_mes", nights),
                Options = options,
            };
        }

        /// <summary>
        /// Lo que escribe en el grupo: lo que va entre comillas en el texto del momento ("Diego escribe:
        /// "¿Salimos?""), para que la burbuja no repita el titular. Sin comillas, el texto entero.
        /// </summary>
        private static string Quoted(string text)
        {
            // Cada frase entre comillas, juntas ("Hace mil que no salimos", escribe Diego. "Este viernes").
            string[] said = QuotedText.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value.Trim()).Where(t => t.Length > 0).ToArray();
            return said.Length == 0 ? text : string.Join(" ", said);
        }

        private static readonly Regex QuotedText = new Regex("[\"“«]([^\"”»]+)[\"”»]", RegexOptions.CultureInvariant);

        /// <summary>Una respuesta como caja: su dibujo y lo que gana o pierde, leído de sus efectos.</summary>
        private NightOutOptionView NightOutOption(int position, EventOptionDefinition option, Character? friend)
        {
            List<string> effects = option.Effects;
            bool late = effects.Any(e => e.Contains(GoOutEffect + "'tarde')"));
            bool early = !late && effects.Any(e => e.Contains(GoOutEffect));
            string icon = late ? "\U0001F389" : early ? "\U0001F68C" : "\U0001F6CB";

            decimal price = 0;
            foreach (string effect in effects)
            {
                Match match = PriceEffect.Match(effect);
                if (match.Success)
                {
                    price += FraudRules.Today(Session.World, Session.World.Player, decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
                }
            }

            var gains = new List<string>();
            var losses = new List<string>();
            string name = friend?.FirstName ?? string.Empty;
            foreach (string effect in effects)
            {
                string e = effect.Replace(" ", string.Empty);
                if (e.StartsWith("jugador.felicidad+=", StringComparison.Ordinal))
                {
                    gains.Add(T("ui.noche.efecto.animo"));
                }
                else if (e.StartsWith("jugador.energia+=", StringComparison.Ordinal))
                {
                    gains.Add(T("ui.noche.efecto.descansas"));
                }
                else if (e.StartsWith("jugador.energia-=", StringComparison.Ordinal))
                {
                    losses.Add(T("ui.noche.efecto.cansancio"));
                }
                else if (e.StartsWith("persona.carino+=", StringComparison.Ordinal) && name.Length > 0)
                {
                    gains.Add(Text("ui.noche.efecto.carino", name));
                }
                else if (e.StartsWith("persona.carino-=", StringComparison.Ordinal) && name.Length > 0)
                {
                    losses.Add(Text("ui.noche.efecto.lo_nota", name));
                }
            }

            if (late)
            {
                // Hasta que cierran: después hay que elegir cómo vuelves (el momento que sigue).
                losses.Add(T("ui.noche.efecto.vuelta"));
            }

            return new NightOutOptionView(position, icon, WithPerson(T(option.TextKey), friend), MoneyLabel(price), gains, losses);
        }

        /// <summary>
        /// Tus noches: las de los últimos seis meses, lo que te dejaron y lo que dijo tu médica. Null si
        /// en dos años no saliste ninguna noche ni te pasó nada de noche.
        /// </summary>
        public NightsView? Nights()
        {
            World world = Session.World;
            Character player = world.Player;
            IReadOnlyList<int> counts = NightRules.LastMonths(player, world.Date, NightMonths);
            int max = counts.Max();
            int lastKey = NightRules.MonthKey(world.Date);
            var months = new List<NightMonthView>();
            for (int i = 0; i < counts.Count; i++)
            {
                int month = ((lastKey - counts.Count + 1 + i) % 12) + 1;
                string name = T("ui.mes." + month);
                months.Add(new NightMonthView(name.Substring(0, 1).ToUpperInvariant(), counts[i], max > 0 && counts[i] == max));
            }

            // Lo que te dejaron: las líneas de tu diario de la noche (el robo, el seguro, el juicio), sin las salidas.
            string prefix = "diario." + (player.Residence?.CountryId.Replace("pais.", string.Empty) ?? string.Empty) + ".noche.";
            var memories = world.Journal
                .Where(j => j.CharacterId == player.Id && j.TextKey.StartsWith(prefix, StringComparison.Ordinal)
                    && !j.TextKey.EndsWith(".cierre", StringComparison.Ordinal) && world.Date.WeeksSince(j.Date) < 2 * Time.GameDate.WeeksPerYear)
                .Reverse()
                .Take(NightMemoryCount)
                .Select(j => NightMemory(j))
                .ToList();

            if (max == 0 && memories.Count == 0 && player.NightsByMonth.Count == 0)
            {
                return null;
            }

            int total = counts.Sum();
            var view = new NightsView
            {
                Months = months,
                Total = total == 1 ? T("ui.noche.tus_noches.total.una") : Text("ui.noche.tus_noches.total", total),
                Memories = memories,
            };

            // Tu médica, si en los últimos dos años dijo que salir tanto te pasó la cuenta.
            MedicalEntry? entry = player.MedicalRecord.LastOrDefault(e => e.Causes.Contains(NightsCause)
                && world.Date.WeeksSince(e.Date) < 2 * Time.GameDate.WeeksPerYear);
            if (entry != null)
            {
                Character? doctor = entry.DoctorId == null ? null : world.Characters.FirstOrDefault(c => c.Id == entry.DoctorId.Value);
                view.DoctorSays = T(NightsCause);
                view.Doctor = (doctor == null ? T("ui.consulta.medico_de_turno") : FullName(doctor)) + " · " + MonthLabel(entry.Date);
                view.DoctorId = doctor?.Id;
            }

            return view;
        }

        /// <summary>La causa de la consulta que viene de salir mucho de noche (salud/ficha.json de base).</summary>
        public const string NightsCause = "causa.noches_afuera";

        private NightMemoryView NightMemory(JournalEntry entry)
        {
            string kind = entry.TextKey.Substring(entry.TextKey.LastIndexOf('.') + 1);
            string icon;
            bool bad = true;
            if (kind.StartsWith("hurto", StringComparison.Ordinal))
            {
                icon = kind == "hurto" ? "\U0001F4F1" : "\U0001F4B5";
            }
            else if (kind.StartsWith("seguro", StringComparison.Ordinal))
            {
                icon = "\U0001F6E1";
                bad = kind != "seguro_cubre";
            }
            else if (kind == "fraude_suspendido" || kind == "fraude_ganado" || kind == "fraude_perdido")
            {
                icon = "⚖";
                bad = kind != "fraude_ganado";
            }
            else if (kind.StartsWith("fraude", StringComparison.Ordinal))
            {
                icon = "\U0001F3E6";
                bad = kind != "fraude_devuelto";
            }
            else if (kind == "caida")
            {
                icon = "\U0001F48A";
            }
            else
            {
                icon = string.Empty;
            }

            return new NightMemoryView(icon, T(entry.TextKey), MonthLabel(entry.Date), bad);
        }
    }
}

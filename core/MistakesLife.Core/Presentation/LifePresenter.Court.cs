using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Night;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El juicio con el banco después del fraude (D8-E2c-2, bocetos aprobados por Isaias el
    /// 10-12-2026): la citación que llega por correo, la audiencia en la sala del juzgado con
    /// quien juzga y "Tus pruebas" (idea 51) y la sentencia con su timbre (idea 52).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>El efecto con que una opción de la audiencia paga al abogado.</summary>
        private const string LawyerEffect = "jugador.pagar_abogado(";

        /// <summary>El efecto con que una opción de la audiencia acepta lo que dice el banco.</summary>
        private const string AcceptEffect = "jugador.aceptar_fraude(";

        /// <summary>El efecto con que la sentencia te da la razón.</summary>
        private const string WinEffect = "jugador.ganar_juicio_fraude(";

        /// <summary>El efecto con que la sentencia le da la razón al banco.</summary>
        private const string LoseEffect = "jugador.perder_juicio_fraude(";

        /// <summary>
        /// La audiencia, si el momento pendiente es la del juicio con el banco: quien juzga, tus
        /// pruebas y cómo te defiendes. Null si no.
        /// </summary>
        public CourtHearingView? FraudHearing()
        {
            if (!CourtMoment(out Character player, out FraudCase fraud, out IReadOnlyList<EventOptionDefinition> options)
                || !options.Any(o => o.Effects.Any(e => e.Contains(LawyerEffect) || e.Contains(AcceptEffect))))
            {
                return null;
            }

            FraudDefinition? definition = FraudRules.Of(Session.Content, player);
            Character? judge = Judge(fraud);
            var choices = new List<CourtOptionView>();
            for (int i = 0; i < options.Count; i++)
            {
                List<string> effects = options[i].Effects;
                bool lawyer = effects.Any(e => e.Contains(LawyerEffect));
                bool accept = effects.Any(e => e.Contains(AcceptEffect));
                string kind = lawyer ? "abogado" : accept ? "aceptar" : "solo";
                decimal price = lawyer && definition != null ? FraudRules.Today(Session.World, player, definition.Lawyer) : 0;
                choices.Add(new CourtOptionView(i, lawyer ? "\U0001F4BC" : accept ? "\U0001F91D" : string.Empty,
                    Text("ui.noche.juicio.opcion." + kind), T(options[i].TextKey), MoneyLabel(price)));
            }

            return new CourtHearingView
            {
                JudgeId = judge?.Id,
                Judge = judge == null ? Text("ui.noche.juicio.tribunal") : JudgeTitle(judge) + " " + judge.FirstName + " " + judge.LastName,
                JudgeSays = Text("ui.noche.juicio.pregunta"),
                Court = CourtHeading(player, fraud, null),
                AtStake = Text("ui.noche.juicio.se_juega", MoneyLabel(fraud.Bank - fraud.Refunded)),
                Evidence = Evidence(player, fraud),
                Options = choices,
            };
        }

        /// <summary>La sentencia, si el momento pendiente es la del juicio con el banco. Null si no.</summary>
        public CourtVerdictView? FraudVerdict()
        {
            if (!CourtMoment(out Character player, out FraudCase fraud, out IReadOnlyList<EventOptionDefinition> options))
            {
                return null;
            }

            int position = -1;
            bool won = false;
            for (int i = 0; i < options.Count && position < 0; i++)
            {
                if (options[i].Effects.Any(e => e.Contains(WinEffect) || e.Contains(LoseEffect)))
                {
                    position = i;
                    won = options[i].Effects.Any(e => e.Contains(WinEffect));
                }
            }

            if (position < 0)
            {
                return null;
            }

            decimal rest = fraud.Bank - fraud.Refunded;
            var lines = new List<CourtLineView>();
            if (won)
            {
                lines.Add(new CourtLineView(Text("ui.noche.sentencia.te_devuelve"), MoneyLabel(rest), true));
                if (fraud.Loan > 0)
                {
                    lines.Add(new CourtLineView(Text("ui.noche.sentencia.credito"), Text("ui.noche.sentencia.anulado"), true));
                }
            }
            else
            {
                if (fraud.Refunded > 0)
                {
                    lines.Add(new CourtLineView(Text("ui.noche.sentencia.devuelves"), MoneyText(-fraud.Refunded), false));
                }

                // Lo que de verdad queda del crédito a tu nombre (la parte que el banco anuló al reclamar ya no está).
                string? debtType = fraud.Loan > 0 ? Economy.BankRules.BanksFor(Session.Content, player)?.Loan?.Debt : null;
                decimal owed = debtType == null ? 0 : player.Debts.Where(d => d.TypeId == debtType).Sum(d => d.Balance);
                if (owed > 0)
                {
                    lines.Add(new CourtLineView(Text("ui.noche.sentencia.credito"), Text("ui.noche.sentencia.sigue", MoneyLabel(owed)), false));
                }
            }

            Character? judge = Judge(fraud);
            return new CourtVerdictView
            {
                Heading = CourtHeading(player, fraud, Session.World.Date),
                Reason = T(options[position].TextKey),
                Lines = lines,
                Won = won,
                Stamp = Text(won ? "ui.noche.reclamo.timbre.ganado" : "ui.noche.reclamo.timbre.perdido"),
                Signature = judge == null ? Text("ui.noche.juicio.tribunal") : judge.FirstName + " " + judge.LastName,
                SignatureRole = judge == null ? Text("ui.noche.juicio.tribunal") : JudgeTitle(judge),
                Position = position,
            };
        }

        /// <summary>
        /// La citación a la audiencia adjunta a un correo del juzgado (por su posición en el
        /// buzón); null si ese correo no la trae o ya no hay causa.
        /// </summary>
        public CourtSummonsView? MailCourtSummons(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count
                || Session.Content.Mail(player.Mail.Messages[index].MailId)?.Attachment != MailDefinition.CourtSummonsAttachment)
            {
                return null;
            }

            FraudDefinition? definition = FraudRules.Of(Session.Content, player);
            Courts.CourtCase? courtCase = definition == null ? null : CaseOf(player, definition);
            if (courtCase == null || !Session.Content.TryGetCourtCase(courtCase.TypeId, out CourtCaseDefinition? type))
            {
                return null;
            }

            // La audiencia llega cuando se cumple su plazo (las semanas de la suspensión y las suyas, como en
            // CourtSystem y causa_en): se dice el mes, nunca el día.
            int weeks = 0;
            foreach (CourtStageDefinition stage in type!.Stages)
            {
                weeks += stage.Weeks;
                if (stage.Id == "audiencia")
                {
                    break;
                }
            }

            string bank = player.Account == null ? string.Empty : T(player.Account.BankId);
            return new CourtSummonsView
            {
                Court = T(type.CourtKey),
                Rit = Text("ui.noche.juicio.rol", courtCase.Rit),
                Parties = Text("ui.noche.citacion.partes", bank, player.FirstName + " " + player.LastName),
                When = Text("ui.noche.citacion.cuando", MonthLabel(courtCase.Opened.AddWeeks(weeks))),
                Matter = Text(FraudRules.MatterKey),
                Stamp = Text("ui.noche.citacion.timbre"),
            };
        }

        /// <summary>
        /// D8-E2c-2: la escena del juzgado. Tú frente al estrado y, de pie para recibirte, quien juzga;
        /// detrás, el estrado con el escudo, la mesa del banco y la tuya.
        /// </summary>
        private MomentSceneView CourtScene(string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? judge = player.Fraud == null ? null : Judge(player.Fraud);
            string place = T(FraudRules.CourtPlace);
            string where = judge == null ? place : place + " · " + Text("ui.barrio.con", judge.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = judge == null ? null : Member(judge, JudgeTitle(judge), false);
            var outing = new OutingView(FraudRules.CourtPlace, FraudRules.CourtShape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, judge?.Id, caption);
        }

        /// <summary>Si el momento pendiente pasa en el juzgado por el fraude, con sus opciones disponibles.</summary>
        private bool CourtMoment(out Character player, out FraudCase fraud, out IReadOnlyList<EventOptionDefinition> options)
        {
            player = Session.World.Player;
            fraud = player.Fraud!;
            options = new List<EventOptionDefinition>();
            PendingEvent? pending = Session.Pending;
            if (pending == null || player.Fraud == null
                || !Session.Content.TryGetEvent(pending.EventId, out EventDefinition? definition) || definition!.Place != FraudRules.CourtPlace)
            {
                return false;
            }

            options = pending.AvailableOptions.Select(i => definition.Options[i]).ToList();
            return true;
        }

        /// <summary>Tus pruebas (idea 51): lo que hiciste esa noche y los cuidados que tenías.</summary>
        private List<CareChipView> Evidence(Character player, FraudCase fraud)
        {
            bool reported = player.PoliceReports.Any(r => r.Filed && r.Date >= fraud.Date.AddWeeks(-1) && r.Date <= fraud.Date.AddWeeks(1));
            return new List<CareChipView>
            {
                new CareChipView(Text("ui.noche.juicio.prueba.denuncia"), reported),
                new CareChipView(Text("ui.noche.juicio.prueba.bloqueo_a_tiempo"), fraud.BlockedInTime),
                new CareChipView(Text("ui.noche.cuidado.bloqueo"), fraud.HadLock),
                new CareChipView(Text("ui.noche.cuidado.claves"), fraud.HadKeys),
            };
        }

        /// <summary>Quien juzga la causa, si está vivo.</summary>
        private Character? Judge(FraudCase fraud) =>
            fraud.JudgeId is int id && Session.World.TryGetCharacter(id, out Character? judge) && judge!.IsAlive ? judge : null;

        /// <summary>"Jueza" o "Juez".</summary>
        private string JudgeTitle(Character judge) => Text("ui.noche.juicio.juez." + (judge.Sex == Sex.Female ? "f" : "m"));

        /// <summary>"Juzgado de Policía Local · Rol R-12-2027" y, con fecha, el mes.</summary>
        private string CourtHeading(Character player, FraudCase fraud, GameDate? date)
        {
            FraudDefinition? definition = FraudRules.Of(Session.Content, player);
            Courts.CourtCase? courtCase = definition == null ? null : CaseOf(player, definition);
            var parts = new List<string>();
            if (courtCase != null && Session.Content.TryGetCourtCase(courtCase.TypeId, out CourtCaseDefinition? type))
            {
                parts.Add(T(type!.CourtKey));
                parts.Add(Text("ui.noche.juicio.rol", courtCase.Rit));
            }

            if (date is GameDate when)
            {
                parts.Add(MonthLabel(when));
            }

            return string.Join(" · ", parts);
        }

        /// <summary>La causa del fraude del jugador (la última, abierta o cerrada).</summary>
        private Courts.CourtCase? CaseOf(Character player, FraudDefinition definition) =>
            Session.World.CourtCases.Where(c => c.OwnerId == player.Id && c.TypeId == definition.CourtCase).OrderByDescending(c => c.Id).FirstOrDefault();
    }
}

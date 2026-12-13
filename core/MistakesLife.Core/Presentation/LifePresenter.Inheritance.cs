using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ficha "Lo que heredaste" (herencia F2c-2, boceto A aprobado por Isaias el 06-12-2026). Sale de lo
    /// que anotó <see cref="InheritanceSettlement"/> el día que murió tu familiar: se abre desde el correo de
    /// la notaría y desde tu carpeta. Ver <see cref="InheritanceView"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas herencias te tocaron.</summary>
        public int InheritanceCount => Session.World.Player.Inheritances.Count;

        /// <summary>La ficha de una herencia (por su lugar en la lista), o null si no existe.</summary>
        public InheritanceView? InheritanceSheet(int index)
        {
            Character player = Session.World.Player;
            if (index < 0 || index >= player.Inheritances.Count)
            {
                return null;
            }

            InheritanceRecord record = player.Inheritances[index];
            World world = Session.World;
            Character? deceased = Find(record.DeceasedId);
            InheritanceDefinition? rules = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Inheritance;
            bool empty = record.YourShare <= 0 && record.Estate < 0;
            var view = new InheritanceView
            {
                Index = index,
                Title = T("ui.herencia.titulo"),
                When = PaperDate(record.Date),
                DeceasedId = record.DeceasedId,
                DeceasedName = deceased == null ? string.Empty : FullName(deceased),
                DeceasedLine = deceased == null ? string.Empty : DeceasedLine(player, deceased),
                Stamp = T("ui.herencia.timbre." + StampOf(player, record, empty)),
                StampBad = empty,
                HasWill = record.HadWill,
                ChoseYou = record.ChosenId == player.Id,
                TotalLabel = T("ui.herencia.dejo"),
                TotalAmount = MoneyLabel(record.Estate),
            };

            if (record.Will != null && deceased != null)
            {
                // El testamento que firmó en vida quien murió (idea 18, boceto D): su frase y cuándo lo escribió.
                view.WillTitle = T("ui.herencia.testamento." + (record.Will.Form.Length > 0 ? record.Will.Form : "notaria"));
                view.WillQuote = WillQuote(deceased, record.Will);
                view.WillWritten = WillWrittenLine(player, deceased, record.Will);
            }
            else if (record.HadWill)
            {
                view.WillTitle = T("ui.herencia.testamento");
                Character? chosen = Find(record.ChosenId);
                string? mine = chosen == null || deceased == null ? null : Kin(deceased, chosen);
                view.WillQuote = chosen == null
                    ? T("ui.herencia.testamento.ley")
                    : Text("ui.herencia.testamento.frase", mine == null ? chosen.FirstName : T("ui.herencia.mi." + mine) + " " + chosen.FirstName);
            }

            AddItem(view, "ui.herencia.bien.casa", record.Home, false);
            AddItem(view, "ui.herencia.bien.cuenta", record.Cash, false);
            AddItem(view, "ui.herencia.bien.pension", record.PensionFund, false);
            AddItem(view, "ui.herencia.bien.deudas", record.Debts, true);

            view.YourLabel = T(empty ? "ui.herencia.tu_parte.nada" : view.ChoseYou ? "ui.herencia.tu_parte.elegida" : "ui.herencia.tu_parte");
            view.YourAmount = "+ " + MoneyLabel(Math.Max(0, record.YourShare));
            view.YourNote = empty ? T("ui.herencia.nota.sin_bienes")
                : record.Pending && rules?.NeedsProceedings == true ? T("ui.herencia.nota.impuesto") : string.Empty;

            decimal total = record.Shares.Values.Where(v => v > 0).Sum();
            if (total > 0)
            {
                foreach (KeyValuePair<int, decimal> share in record.Shares.Where(s => s.Value > 0).OrderByDescending(s => s.Key == player.Id).ThenByDescending(s => s.Value))
                {
                    bool you = share.Key == player.Id;
                    view.Shares.Add((you ? T("ui.herencia.tu") : ShortKin(player, Find(share.Key)), (float)(share.Value / total), you));
                }

                List<string> others = record.Shares.Keys.Where(id => id != player.Id).Select(id => Find(id)).Where(c => c != null)
                    .Select(c => KinAndName(player, c!)).ToList();
                if (others.Count > 0)
                {
                    view.Others = Text("ui.herencia.otros", JoinNames(others));
                }
            }

            if (record.Keepsake.Length > 0)
            {
                view.KeepsakeId = record.Keepsake;
                view.KeepsakeLine = Text("ui.herencia.recuerdo." + record.Keepsake, deceased == null ? string.Empty : KinAndName(player, deceased));
            }

            if (record.HomeShare > 0)
            {
                view.HomeLabel = T("ui.herencia.casa");
                view.HomeAmount = MoneyLabel(record.HomeShare);
                view.HomePending = record.HomeChoice.Length == 0;
                view.HomeStatus = T("ui.herencia.casa." + (view.HomePending ? "por_decidir" : record.HomeChoice));
            }

            if (record.HeldUntilAdult)
            {
                bool stillHeld = player.HeldInheritance > 0 && player.AgeInYears(world.Date) < InheritanceSettlement.AdultAge;
                view.HeldNote = stillHeld
                    ? Text("ui.herencia.guardada", player.AgeInYears(record.Date), Guardian(player, record.DeceasedId))
                    : T("ui.herencia.entregada");
            }

            double nowIndex = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            if (record.YourShare > 0 && record.Date.Year != world.Date.Year && record.PriceIndex > 0)
            {
                view.TodayLine = Text("ui.herencia.hoy", MoneyLabel(record.YourShare * (decimal)(nowIndex / record.PriceIndex)));
            }

            return view;
        }

        /// <summary>
        /// La ficha que trae adjunta un correo (su <see cref="MailView.Index"/>): la última herencia anotada hasta el
        /// día del correo, o null si el correo no trae una ficha.
        /// </summary>
        public InheritanceView? MailInheritance(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count)
            {
                return null;
            }

            Devices.MailMessage message = player.Mail.Messages[index];
            if (Session.Content.Mail(message.MailId)?.Attachment != MailDefinition.InheritanceAttachment)
            {
                return null;
            }

            int found = player.Inheritances.FindLastIndex(r => r.Date <= message.Date);
            return found < 0 ? null : InheritanceSheet(found);
        }

        private void AddItem(InheritanceView view, string key, decimal amount, bool debt)
        {
            if (amount != 0)
            {
                view.Items.Add((T(key), (debt ? "− " : string.Empty) + MoneyLabel(amount), debt));
            }
        }

        private static string StampOf(Character player, InheritanceRecord record, bool empty)
        {
            if (empty)
            {
                return "sin_bienes";
            }

            if (record.HeldUntilAdult)
            {
                return player.HeldInheritance > 0 ? "guardada" : "entregada";
            }

            if (record.Pending)
            {
                return player.PendingInheritance > 0 ? "en_tramite" : "inscrita";
            }

            return "repartida";
        }

        /// <summary>"Tu abuela · murió en Puente Alto a los 79".</summary>
        private string DeceasedLine(Character player, Character deceased)
        {
            string? kin = Kin(player, deceased);
            int age = deceased.DeathDate is Time.GameDate died ? deceased.AgeInYears(died) : deceased.AgeInYears(Session.World.Date);
            string where = deceased.Residence == null ? string.Empty : T(deceased.Residence.CommuneId);
            string life = where.Length == 0 ? Text("ui.herencia.murio", age) : Text("ui.herencia.murio_en", where, age);
            return kin == null ? life : Capitalize(T("ui.herencia.tu." + kin)) + " · " + life;
        }

        /// <summary>Quién administra lo tuyo hasta los 18: tu mamá o tu papá vivos que no son quien murió, o quien te cría.</summary>
        private string Guardian(Character player, int deceasedId)
        {
            foreach (int? id in new[] { player.MotherId, player.FatherId })
            {
                if (id.HasValue && id.Value != deceasedId && Find(id) is Character parent && parent.IsAlive)
                {
                    return T("ui.herencia.tu." + Kin(player, parent));
                }
            }

            return T("ui.herencia.quien_te_cria");
        }

        private string KinAndName(Character player, Character other)
        {
            string? kin = Kin(player, other);
            return kin == null ? FullName(other) : T("ui.herencia.tu." + kin) + " " + other.FirstName;
        }

        private string ShortKin(Character player, Character? other)
        {
            if (other == null)
            {
                return string.Empty;
            }

            string? kin = Kin(player, other);
            return kin == null ? other.FirstName : Capitalize(T("ui.herencia.tu." + kin));
        }

        private string JoinNames(IReadOnlyList<string> names) =>
            names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + T("ui.herencia.y") + names[names.Count - 1];

        private static string Capitalize(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        /// <summary>
        /// Qué es <paramref name="other"/> para <paramref name="who"/>, como sufijo de las claves "ui.herencia.tu.*" y
        /// "ui.herencia.mi.*" (mama, abuela, tio, nieta...), o null si no es familia cercana.
        /// </summary>
        private string? Kin(Character who, Character other)
        {
            bool female = other.Gender == Gender.Female;
            if (who.IsChildOf(other.Id))
            {
                return female ? "mama" : "papa";
            }

            if (who.PartnerId == other.Id || who.LatePartnerId == other.Id)
            {
                return "pareja";
            }

            if (other.IsChildOf(who.Id))
            {
                return female ? "hija" : "hijo";
            }

            int?[] parents = { who.MotherId, who.FatherId };
            if (parents.Any(p => p.HasValue && (other.MotherId == p || other.FatherId == p)))
            {
                return female ? "hermana" : "hermano";
            }

            foreach (Character? parent in parents.Select(Find))
            {
                if (parent != null && parent.IsChildOf(other.Id))
                {
                    return female ? "abuela" : "abuelo";
                }

                if (parent != null && new[] { parent.MotherId, parent.FatherId }.Any(g => g.HasValue && (other.MotherId == g || other.FatherId == g)) && other.Id != parent.Id)
                {
                    return female ? "tia" : "tio";
                }
            }

            // La pareja de tu mamá o de tu papá (padrastro o madrastra), solo para la herencia: en "mi" no se usa.
            if (who.Id == Session.World.Player.Id)
            {
                if (Find(who.MotherId) is Character mom && (mom.PartnerId == other.Id || mom.LatePartnerId == other.Id))
                {
                    return "pareja_mama";
                }

                if (Find(who.FatherId) is Character dad && (dad.PartnerId == other.Id || dad.LatePartnerId == other.Id))
                {
                    return "pareja_papa";
                }
            }

            foreach (int? parentId in new[] { other.MotherId, other.FatherId })
            {
                if (Find(parentId) is Character parent && parent.IsChildOf(who.Id))
                {
                    return female ? "nieta" : "nieto";
                }
            }

            return null;
        }
    }
}

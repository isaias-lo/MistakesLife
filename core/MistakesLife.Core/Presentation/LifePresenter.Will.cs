using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu testamento (idea 18, bocetos A-D aprobados por Isaias el 12-12-2026, con las ideas 23 y 26): el papel en tu
    /// carpeta (<see cref="MyWill"/>), las cartas para elegir a quién (<see cref="WillChoices"/>), cómo firmarlo
    /// (<see cref="WillForms"/>) y dejarlo listo (<see cref="PrepareWill"/>). Todo sale de <see cref="WillRules"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Tu testamento hoy, o null si tu país no lo tiene o todavía no tienes 18.</summary>
        public WillView? MyWill()
        {
            World world = Session.World;
            Character player = world.Player;
            InheritanceDefinition? rules = InheritanceRules(player);
            if (rules?.Will == null || player.AgeInYears(world.Date) < WillRules.MinAge)
            {
                return null;
            }

            Will? will = player.Will;
            Will? draft = player.WillDraft;
            var view = new WillView
            {
                Title = T("ui.testamento.titulo"),
                When = PaperDate(world.Date),
                Signed = will != null,
                Stamp = T("ui.testamento.timbre." + (will != null ? "firmado" : draft != null ? "por_firmar" : "sin")),
                Lead = T(will != null ? "ui.testamento.si_mueres.tuyo" : "ui.testamento.si_mueres.ley"),
                TotalLabel = T("ui.testamento.dejarias"),
                SharesTitle = T("ui.testamento.quien_hoy"),
                PartsTitle = T("ui.testamento.partes"),
                PartsNote = T(rules.Betterment > 0 ? "ui.testamento.partes.nota_mejoras" : "ui.testamento.partes.nota"),
            };

            double index = PriceIndexOf(player);
            decimal cash = player.Money + (player.Account?.Goals.Sum(g => g.Balance) ?? 0);
            decimal home = InheritanceSettlement.HomeShare(world, Session.Content, player, rules) + PayrollCalculator.ToToday(player.InheritedHomeShare, index);
            decimal fund = PayrollCalculator.ToToday(player.PensionFund, index);
            decimal estate = WillRules.EstateToday(world, Session.Content, player);
            AddWillItem(view, "ui.testamento.bien.cuenta", cash, false);
            AddWillItem(view, "ui.testamento.bien.casa", home, false);
            AddWillItem(view, "ui.testamento.bien.pension", fund, false);
            AddWillItem(view, "ui.testamento.bien.deudas", cash + home + fund - estate, true);
            view.TotalAmount = MoneyLabel(Math.Max(0, estate));

            WillDistribution split = will == null
                ? WillRules.Preview(world, Session.Content, player, null, string.Empty, null)
                : WillRules.Preview(world, Session.Content, player, will.FreeToId, will.FreeToFoundation, will.BettermentToId);
            AddShares(view.Shares, split, will?.FreeToId, will?.FreeToFoundation, will?.BettermentToId);

            float free = (float)rules.FreePortion;
            float better = (float)rules.Betterment;
            view.Parts.Add((T("ui.testamento.parte.ley"), 1f - free - better, false));
            if (better > 0)
            {
                view.Parts.Add((T("ui.testamento.parte.mejoras"), better, true));
            }

            view.Parts.Add((T("ui.testamento.parte.libre"), free, true));

            if (will != null)
            {
                view.Quote = WillQuote(player, will);
                view.Note = Text("ui.testamento.firmado_el", T(WillRules.FormKey(will.Form)).ToLowerInvariant(), T("ui.mes." + will.Date.Month), will.Date.Year, will.AgeAtSigning);
            }
            else if (draft != null)
            {
                view.Note = T("ui.testamento.firmas." + draft.Form);
            }
            else if (WillRules.CanStart(world, Session.Content, player))
            {
                view.Action = T("ui.testamento.hacer");
            }

            return view;
        }

        /// <summary>
        /// Las cartas para elegir (boceto B). Paso 1: a quién va tu parte libre (cualquiera, idea 23). Paso 2 (solo donde
        /// hay mejoras): a qué hijo, nieto o tu pareja. Cada carta dice cuánto recibiría hoy en total (idea 26).
        /// </summary>
        public WillChoiceView WillChoices(int step, int? freeToId, string foundation)
        {
            World world = Session.World;
            Character player = world.Player;
            InheritanceDefinition? rules = InheritanceRules(player);
            bool hasBetterment = rules != null && rules.Betterment > 0;
            var view = new WillChoiceView
            {
                Step = step,
                StepLabel = hasBetterment ? Text("ui.testamento.paso", step, 2) : string.Empty,
                Question = T(step == 2 ? "ui.testamento.pregunta.mejoras" : "ui.testamento.pregunta.libre"),
                SkipLabel = step == 2 ? T("ui.testamento.sin_mejoras") : string.Empty,
            };
            if (rules == null)
            {
                return view;
            }

            decimal estate = Math.Max(0, WillRules.EstateToday(world, Session.Content, player));
            double portion = step == 2 ? rules.Betterment : rules.FreePortion;
            view.Lead = Text(step == 2 ? "ui.testamento.lead.mejoras" : "ui.testamento.lead.libre", MoneyLabel(Math.Round(estate * (decimal)portion, MidpointRounding.AwayFromZero)));
            WillDistribution byLaw = WillRules.Preview(world, Session.Content, player, step == 2 ? freeToId : null, step == 2 ? foundation : string.Empty, null);

            int best = int.MinValue;
            foreach (WillCandidate candidate in WillRules.Candidates(world, Session.Content, player))
            {
                if (step == 2 && !candidate.CanBetterment)
                {
                    continue;
                }

                WillDistribution with = step == 2
                    ? WillRules.Preview(world, Session.Content, player, freeToId, foundation, candidate.PersonId)
                    : WillRules.Preview(world, Session.Content, player, candidate.PersonId, candidate.Foundation, null);
                var card = new WillCardView { PersonId = candidate.PersonId, Foundation = candidate.Foundation, IsHeir = candidate.IsHeir, TotalLabel = T("ui.testamento.recibiria") };
                if (candidate.PersonId is int id && Find(id) is Character person)
                {
                    card.Name = person.FirstName;
                    string? kin = Kin(player, person);
                    string who = kin != null ? Capitalize(T("ui.herencia.tu." + kin))
                        : BondWith(player, person) == RelationshipBond.Friend ? T("ui.testamento.amistad") : T("ui.testamento.conocido");
                    card.Line = who + " · " + Text("ui.testamento.anos", person.AgeInYears(world.Date));
                    card.PickLabel = Text("ui.testamento.para", person.FirstName);
                    card.TotalAmount = MoneyLabel(with.Of(id));
                    decimal legal = byLaw.Of(id);
                    card.TotalNote = legal > 0 ? Text("ui.testamento.nota.con_ley", Percent(legal, estate)) : T("ui.testamento.nota.sin_ley");
                    AddFacts(card, player, person, candidate.IsHeir);
                    int liking = InheritanceSettlement.Liking(world, player, person);
                    if (liking > best)
                    {
                        best = liking;
                        view.Recommended = view.Cards.Count;
                    }
                }
                else
                {
                    card.Name = T(candidate.Foundation);
                    card.Line = T("ui.testamento.fundacion");
                    card.PickLabel = T("ui.testamento.para_fundacion");
                    card.TotalAmount = MoneyLabel(with.ToFoundation);
                    card.TotalNote = T("ui.testamento.nota.fundacion");
                    card.Facts.Add((T(candidate.Foundation + ".ayuda"), true));
                }

                view.Cards.Add(card);
            }

            return view;
        }

        /// <summary>Cómo puedes firmar tu testamento en tu país (boceto C), con lo que cuesta hoy.</summary>
        public IReadOnlyList<WillFormView> WillForms()
        {
            Character player = Session.World.Player;
            WillDefinition? rules = WillRules.Rules(Session.Content, player);
            var forms = new List<WillFormView>();
            foreach (WillFormDefinition form in rules?.Forms ?? new List<WillFormDefinition>())
            {
                decimal cost = WillRules.CostToday(Session.World, Session.Content, player, form.Id);
                forms.Add(new WillFormView
                {
                    Id = form.Id,
                    Label = T(WillRules.FormKey(form.Id)),
                    Cost = cost > 0 ? MoneyLabel(cost) : T("ui.testamento.gratis"),
                    Note = T(WillRules.FormKey(form.Id) + ".nota"),
                    Affordable = player.Money >= cost,
                });
            }

            return forms;
        }

        /// <summary>Deja listo tu testamento para firmarlo la semana que viene. Devuelve false si no se pudo.</summary>
        public bool PrepareWill(string form, int? freeToId, string foundation, int? bettermentToId) =>
            WillRules.Prepare(Session.World, Session.Content, Session.World.Player, form, freeToId, foundation, bettermentToId);

        /// <summary>
        /// La frase del testamento, a mano (boceto D): "“Dejo mi cuarta libre a mi hija Sofía, que me acompañó.”" Se
        /// escribe desde quien lo firmó (<paramref name="writer"/>).
        /// </summary>
        private string WillQuote(Character writer, Will will)
        {
            string reason = will.Reason.Length > 0 ? will.Reason : "quiero";
            if (will.FreeToId is int id && Find(id) is Character person)
            {
                string? kin = Kin(writer, person);
                string name = kin == null ? person.FirstName : T("ui.herencia.mi." + kin) + " " + person.FirstName;
                return Text("ui.testamento.frase." + reason, T("ui.testamento.mi_parte_libre"), name);
            }

            if (will.FreeToFoundation.Length > 0)
            {
                return Text("ui.testamento.frase.ayudar", T("ui.testamento.mi_parte_libre"), T(will.FreeToFoundation).ToLowerInvariant());
            }

            if (will.BettermentToId is int better && Find(better) is Character chosen)
            {
                string? kin = Kin(writer, chosen);
                string name = kin == null ? chosen.FirstName : T("ui.herencia.mi." + kin) + " " + chosen.FirstName;
                return Text("ui.testamento.frase." + reason, T("ui.testamento.mis_mejoras"), name);
            }

            return T("ui.herencia.testamento.ley");
        }

        /// <summary>"Lo escribió tu papá hace 29 años, cuando tenía 52." (boceto D), o vacío.</summary>
        private string WillWrittenLine(Character player, Character? deceased, Will will)
        {
            if (deceased == null)
            {
                return string.Empty;
            }

            string? kin = Kin(player, deceased);
            string who = kin == null ? deceased.FirstName : T("ui.herencia.tu." + kin);
            int years = Math.Max(0, Session.World.Date.Year - will.Date.Year);
            return Text(years == 0 ? "ui.testamento.escribio_este_ano" : "ui.testamento.escribio", who, years, will.AgeAtSigning);
        }

        private void AddShares(List<WillShareView> list, WillDistribution split, int? freeTo, string? foundation, int? betterTo)
        {
            Character player = Session.World.Player;
            decimal total = split.People.Values.Where(v => v > 0).Sum() + split.ToFoundation;
            if (total <= 0)
            {
                return;
            }

            foreach (KeyValuePair<int, decimal> share in split.People.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ThenBy(s => s.Key))
            {
                if (!(Find(share.Key) is Character person))
                {
                    continue;
                }

                string? kin = Kin(player, person);
                list.Add(new WillShareView
                {
                    PersonId = person.Id,
                    Name = kin == null ? person.FirstName : person.FirstName + ", " + T("ui.herencia.tu." + kin),
                    Note = ShareNote(player, person),
                    Percent = Percent(share.Value, total),
                    Amount = MoneyLabel(share.Value),
                    Chosen = person.Id == freeTo || person.Id == betterTo,
                });
            }

            if (split.ToFoundation > 0 && !string.IsNullOrEmpty(foundation))
            {
                list.Add(new WillShareView
                {
                    Name = T(foundation!),
                    Note = T("ui.testamento.fundacion"),
                    Percent = Percent(split.ToFoundation, total),
                    Amount = MoneyLabel(split.ToFoundation),
                    Chosen = true,
                });
            }
        }

        /// <summary>Una línea verdadera sobre esa persona para el reparto: cómo está la relación hoy.</summary>
        private string ShareNote(Character player, Character person)
        {
            Relationship feelings = Life.RelationshipRules.Feelings(Session.World, player, person);
            if (feelings.Resentment >= 30)
            {
                return T("ui.testamento.hecho.rencor");
            }

            return feelings.Affection - feelings.Resentment >= WillRules.CloseLiking ? T("ui.testamento.hecho.cercano") : T("ui.testamento.hecho.distante");
        }

        /// <summary>Lo que es verdad de su vida hoy, para la carta (boceto B): solo datos del juego.</summary>
        private void AddFacts(WillCardView card, Character player, Character person, bool heir)
        {
            Relationship feelings = Life.RelationshipRules.Feelings(Session.World, player, person);
            if (feelings.Affection - feelings.Resentment >= WillRules.CloseLiking)
            {
                card.Facts.Add((T("ui.testamento.hecho.cercano"), true));
            }
            else if (feelings.Resentment >= 30)
            {
                card.Facts.Add((T("ui.testamento.hecho.rencor"), false));
            }
            else
            {
                card.Facts.Add((T("ui.testamento.hecho.distante"), false));
            }

            if (person.Home != null)
            {
                card.Facts.Add((T("ui.testamento.hecho.casa_propia"), false));
            }
            else if (person.Lease != null)
            {
                card.Facts.Add((T("ui.testamento.hecho.arrienda"), true));
            }

            if (person.Money < player.Money / 2)
            {
                card.Facts.Add((T("ui.testamento.hecho.menos_plata"), true));
            }

            card.Facts.Add((T(heir ? "ui.testamento.hecho.hereda" : "ui.testamento.hecho.no_hereda"), !heir));
        }

        private RelationshipBond BondWith(Character player, Character person) =>
            Life.RelationshipRules.Feelings(Session.World, player, person).Bond;

        private void AddWillItem(WillView view, string key, decimal amount, bool debt)
        {
            if (amount > 0)
            {
                view.Items.Add((T(key), (debt ? "− " : string.Empty) + MoneyLabel(amount), debt));
            }
        }

        private static string Percent(decimal part, decimal total) =>
            total <= 0 ? "0 %" : Math.Round(part * 100 / total, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) + " %";

        private InheritanceDefinition? InheritanceRules(Character player) =>
            player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Inheritance;

        private double PriceIndexOf(Character player) =>
            player.Residence == null ? 1 : Session.World.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
    }
}

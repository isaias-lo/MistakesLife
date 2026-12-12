using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu tiempo libre" (12-12-2026, pedido de Isaias): cuánto te queda, de dónde sale, en qué
    /// se fue y cómo ganar más pagando cosas reales cada mes. El número rosa con el reloj de la
    /// pantalla principal abre esto.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Los grupos de "A qué se fue", en el orden en que se muestran, con su dibujo.</summary>
        private static readonly (string Group, string Icon)[] SpentGroups =
        {
            ("gente", "👥"), ("estudios", "📚"), ("trabajo", "💼"), ("salud", "🩺"), ("casa", "🏠"), ("dinero", "💰"), ("otros", "✳️"),
        };

        /// <summary>La pantalla "Tu tiempo libre", o null si todavía no tiene (antes del colegio).</summary>
        public FreeTimePlanView? FreeTimePlan()
        {
            World world = Session.World;
            Character player = world.Player;
            FreeTimeView? counter = FreeTime();
            if (counter == null)
            {
                return null;
            }

            FreeTimeBreakdown breakdown = FreeTimeRules.Breakdown(world, Session.Content, player);
            List<FreeTimeLineView> takes = breakdown.Takes.Select(Line).ToList();
            List<FreeTimeLineView> gives = breakdown.Gives.Select(Line).ToList();
            var plan = new FreeTimePlanView(counter.Left, counter.Total, T("ui.mes." + world.Date.Month), breakdown.Base,
                breakdown.Min, breakdown.Max, takes, gives, Spent(world, player, counter.Total - counter.Left), Offers(world, player));

            plan.Headline = Text("ui.tiempo_libre.te_quedan", counter.Left, counter.Total);
            plan.BaseLabel = Text("ui.tiempo_libre.base", breakdown.Base);
            plan.Why = takes.Count == 0 ? T("ui.tiempo_libre.por_que.nada")
                : takes.Count == 1 ? Text("ui.tiempo_libre.por_que.uno", takes[0].Label)
                : Text("ui.tiempo_libre.por_que.dos", takes[0].Label, Lower(takes[1].Label));
            plan.LimitNote = breakdown.Raw > breakdown.Max ? Text("ui.tiempo_libre.tope", breakdown.Max)
                : breakdown.Raw < breakdown.Min ? Text("ui.tiempo_libre.minimo", breakdown.Min)
                : string.Empty;
            plan.SpentEmpty = T("ui.tiempo_libre.sin_usar");
            plan.OffersEmpty = plan.Offers.Count == 0 ? T("ui.tiempo_libre.sin_ofertas") : string.Empty;
            plan.Explain = T("ui.tiempo_libre.que_es");
            return plan;
        }

        private FreeTimeLineView Line(FreeTimeLine line) =>
            new FreeTimeLineView(line.Icon, line.ServiceId != null ? ServiceShort(line.ServiceId, line.Key) : T(line.Key),
                HasText(line.Key + ".detalle") ? T(line.Key + ".detalle") : string.Empty, line.Amount, line.ServiceId);

        /// <summary>El nombre del servicio con lo que tienes: "Ayuda en la casa · Media jornada".</summary>
        private string ServiceShort(string serviceId, string optionId) =>
            HasText(serviceId) && HasText(optionId + ".corto") ? T(serviceId) + " · " + T(optionId + ".corto") : T(optionId);

        private static string Lower(string text) =>
            text.Length == 0 ? text : char.ToLower(text[0], CultureInfo.InvariantCulture) + text.Substring(1);

        /// <summary>En qué se fue este mes, por grupo; lo que no se reconoce va a "otros" para que la suma calce.</summary>
        private IReadOnlyList<FreeTimeSpentView> Spent(World world, Character player, int used)
        {
            FreeTime? month = FreeTimeRules.ThisMonth(world, player);
            var amounts = new Dictionary<string, int>();
            var items = new Dictionary<string, List<string>>();
            int counted = 0;
            foreach (string key in month?.Done ?? new List<string>())
            {
                (string group, int amount, string label) = SpentItem(world, key);
                amounts[group] = (amounts.TryGetValue(group, out int a) ? a : 0) + amount;
                if (!items.TryGetValue(group, out List<string>? list))
                {
                    items[group] = list = new List<string>();
                }

                list.Add(label);
                counted += amount;
            }

            if (used > counted)
            {
                amounts["otros"] = (amounts.TryGetValue("otros", out int other) ? other : 0) + (used - counted);
            }

            return SpentGroups.Where(g => amounts.ContainsKey(g.Group) && amounts[g.Group] > 0)
                .Select(g => new FreeTimeSpentView(g.Group, g.Icon, T("ui.tiempo_libre.grupo." + g.Group), amounts[g.Group],
                    items.TryGetValue(g.Group, out List<string>? list)
                        ? list.GroupBy(x => x).Select(x => x.Count() > 1 ? x.Key + " ×" + x.Count() : x.Key).ToList()
                        : new List<string>()))
                .ToList();
        }

        /// <summary>A qué grupo va lo que hizo (con la clave que anotó al gastar), cuánto usó y cómo se llama.</summary>
        private (string Group, int Amount, string Label) SpentItem(World world, string key)
        {
            string id = key;
            Character? person = null;
            int hash = key.IndexOf('#');
            if (hash > 0)
            {
                id = key.Substring(0, hash);
                if (int.TryParse(key.Substring(hash + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int personId)
                    && world.TryGetCharacter(personId, out Character? found))
                {
                    person = found;
                }
            }

            ActionDefinition? action = Session.Content.Action(id);
            if (action != null)
            {
                return (action.Group, action.Afternoons, WithPerson(T(action.Id), person));
            }

            if (id.StartsWith("estudio", System.StringComparison.Ordinal))
            {
                return ("estudios", Education.StudyRules.Afternoons, T("ui.tiempo_libre.hecho.estudiar"));
            }

            if (id.StartsWith("vivienda.visita:", System.StringComparison.Ordinal) || id == HomeVisitRules.VisitKey)
            {
                return ("casa", 1, T("ui.tiempo_libre.hecho.ver_casa"));
            }

            if (id == HomeVisitRules.NeighborKey)
            {
                return ("casa", 1, T("ui.tiempo_libre.hecho.vecino"));
            }

            if (id == Health.HealthPlaceRules.BookKey)
            {
                return ("salud", 1, T("ui.tiempo_libre.hecho.medico"));
            }

            if (id.StartsWith("invalidez.", System.StringComparison.Ordinal) || id.StartsWith("licencia.", System.StringComparison.Ordinal))
            {
                return ("salud", 1, T("ui.tiempo_libre.hecho.tramite_salud"));
            }

            return ("otros", 1, T("ui.tiempo_libre.hecho.otro"));
        }

        /// <summary>Los gastos de tu presupuesto que devuelven tiempo, con lo que devuelve cada opción.</summary>
        private IReadOnlyList<FreeTimeOfferView> Offers(World world, Character player)
        {
            BudgetView? budget = Budget();
            if (budget == null)
            {
                return new List<FreeTimeOfferView>();
            }

            var offers = new List<FreeTimeOfferView>();
            int month = world.Date.Month;
            foreach (BudgetItemView item in budget.Groups.SelectMany(g => g.Items).Where(i => i.Options.Count > 0))
            {
                ServiceDefinition? service = ServiceRules.ServicesFor(Session.Content, player).FirstOrDefault(s => s.Id == item.Id);
                if (service == null)
                {
                    continue;
                }

                Dictionary<string, int> gains = service.Options.ToDictionary(o => o.Id, o => o.Contribution(FreeTimeRules.GainKey, month));
                if (gains.Values.Any(g => g > 0))
                {
                    offers.Add(new FreeTimeOfferView(item, gains));
                }
            }

            return offers;
        }
    }
}

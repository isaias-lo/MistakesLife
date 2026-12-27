using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tiempo libre en una ventanita (D16c-B2): dos planes con alguien de tu gente y, debajo, todo lo demás en íconos por
    /// grupo. Qué actividad va en qué grupo y con qué emoji lo dicen los paquetes (<see cref="ActionDefinition.Leisure"/>).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos planes con cara se proponen.</summary>
        public const int MaxPlans = 2;

        /// <summary>Entre cuántas personas cercanas se buscan los planes.</summary>
        private const int PlanCandidates = 8;

        /// <summary>Tu tiempo libre hoy; null si todavía no lo administras (muy chico).</summary>
        public LeisureView? Leisure()
        {
            FreeTimeView? free = FreeTime();
            if (free == null)
            {
                return null;
            }

            IReadOnlyList<LeisureActivityView> all = LeisureActivities();
            var groups = LeisureDefinition.Groups
                .Select(g => new LeisureGroupView(g, T("ui.ocio.grupo." + g), all.Where(a => Session.Content.Action(a.Id)!.Leisure!.Group == g).ToList()))
                .Where(g => g.Activities.Count > 0)
                .ToList();
            return new LeisureView(free, Plans(all), groups);
        }

        /// <summary>Todo lo de Tiempo libre que se puede hacer hoy, en el orden de los paquetes; lo que no alcanza, al final.</summary>
        private IReadOnlyList<LeisureActivityView> LeisureActivities()
        {
            World world = Session.World;
            Character player = world.Player;
            if (FreeTime() == null || Session.Pending != null)
            {
                return new List<LeisureActivityView>();
            }

            Dictionary<string, MapPlaceDefinition> places = VisiblePlaces(player).ToDictionary(p => p.Id);
            return ActionRules.Available(world, Session.Content, player, null)
                .Select(o => o.Definition)
                .Where(a => a.Leisure != null && (a.Place == null || places.ContainsKey(a.Place)))
                .Distinct()
                .Select(a => LeisureActivity(world, player, a))
                .OrderByDescending(a => a.CanAfford)
                .ToList();
        }

        private LeisureActivityView LeisureActivity(World world, Character player, ActionDefinition action)
        {
            bool canAfford = ActionRules.CanAfford(world, Session.Content, player, action);
            string price = PriceLabel(world, player, action);
            return new LeisureActivityView(action.Id, action.Leisure!.Icon, T(action.ShortKey), price, action.Afternoons, canAfford)
            {
                Blocked = canAfford ? null : NotEnough(world, player, action),
                Title = T(action.Id),
                Why = T(action.WhyKey),
                Gives = action.Effects.Select(e => Change(e.Key, e.Value, null)).ToList(),
                Outing = action.Place == null ? null : new OutingOfferView(action.Place, action.Id, T(action.Place), T(action.Id), price, action.Afternoons, canAfford,
                    action.Icon, OutingPhoto(action.Id, null)!),
            };
        }

        /// <summary>
        /// Hasta dos planes, con personas y actividades distintas: gana el mejor motivo (hace mucho que no salen, le
        /// gusta esa actividad) y, a igual motivo, la persona más cercana. Solo lo que te alcanza hoy.
        /// </summary>
        private IReadOnlyList<LeisurePlanView> Plans(IReadOnlyList<LeisureActivityView> activities)
        {
            Character player = Session.World.Player;
            Dictionary<int, PersonRowView> close = People().Close.Where(p => p.IsAlive).OrderByDescending(p => p.Id == player.PartnerId).ThenByDescending(p => p.Closeness)
                .Take(PlanCandidates).ToDictionary(p => p.Id);
            var options = new List<(CompanionView Person, LeisureActivityView Activity, int Rank)>();
            int order = 0;
            foreach (LeisureActivityView activity in activities.Where(a => a.CanAfford && a.Outing != null))
            {
                CompanionsView companions = Companions(activity.Id);
                foreach (CompanionView person in companions.Suggested.Concat(companions.Tabs.SelectMany(t => t.People)).Where(p => close.ContainsKey(p.Id)).GroupBy(p => p.Id).Select(g => g.First()))
                {
                    if (person.Reason != null)
                    {
                        options.Add((person, activity, person.Closeness + (person.Id == player.PartnerId ? 20 : 0)));
                    }
                }

                order++;
            }

            // El orden de las actividades cambia con el mes, para que no salga siempre el mismo plan.
            int shift = order == 0 ? 0 : (Session.World.Date.Month - 1) % order;
            List<string> ids = activities.Where(a => a.CanAfford && a.Outing != null).Select(a => a.Id).ToList();
            var plans = new List<LeisurePlanView>();
            foreach ((CompanionView person, LeisureActivityView activity, int _) in options.OrderByDescending(o => o.Rank).ThenBy(o => o.Person.Id)
                .ThenBy(o => (ids.IndexOf(o.Activity.Id) - shift + order) % order))
            {
                if (plans.Count < MaxPlans && plans.All(p => p.PersonId != person.Id && p.Activity.Id != activity.Id))
                {
                    plans.Add(new LeisurePlanView(person.Id, Text("ui.ocio.plan", activity.Label, person.Name.Split(' ')[0]), person.Reason!, activity));
                }
            }

            return plans;
        }

        // ─── Piezas ───

        /// <summary>La plata a precios de hoy, "Gratis" o "Lo paga tu casa" (antes de los 18 paga tu casa).</summary>
        private string PriceLabel(World world, Character player, ActionDefinition action)
        {
            decimal price = ActionRules.ListPrice(world, player, action);
            if (price <= 0)
            {
                return T("ui.barrio.costo.gratis");
            }

            return ActionRules.Price(world, player, action) > 0 ? MoneyLabel(price) : T("ui.barrio.costo.tu_casa");
        }

        /// <summary>"1 DE 2" si se puede más de una vez al mes; null si es una vez.</summary>
        private string? TimesLabel(World world, Character player, ActionDefinition action, Character? person)
        {
            if (action.PerMonth <= 1)
            {
                return null;
            }

            // Sin hacerla todavía, dice cuántas veces se puede; después, cuántas llevas ("1 DE 2").
            int done = ActionRules.TimesDoneThisMonth(world, player, action, person);
            string most = action.PerMonth.ToString(CultureInfo.InvariantCulture);
            return done == 0 ? Text("ui.vida.veces_mes", most) : Text("ui.vida.veces", done.ToString(CultureInfo.InvariantCulture), most);
        }

        private string NotEnough(World world, Character player, ActionDefinition action) =>
            FreeTimeRules.Left(world, Session.Content, player) < action.Afternoons ? T("ui.barrio.no_alcanza.tardes") : T("ui.barrio.no_alcanza.plata");
    }
}

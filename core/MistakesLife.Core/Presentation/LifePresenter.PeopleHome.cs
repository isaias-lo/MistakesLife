using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu gente en una sola pantalla (D16c; Isaias, 27-12-2026: "que todo se haga un resumen en una pantalla y
    /// que después presionas y tienes más interacciones"): caras arriba, quién te necesita, adónde salir y tu
    /// familia; al tocar a alguien, su ventanita con todo lo que pueden hacer juntos.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas caras caben en la fila de arriba.</summary>
        public const int MaxFaces = 5;

        /// <summary>Cuántas de esas caras, como mucho, son de gente con algo nuevo (para que también salga el resto).</summary>
        private const int MaxNewsFaces = 3;

        /// <summary>Cuántas salidas se muestran a la vez.</summary>
        public const int MaxOutings = 3;

        /// <summary>Cuántas cosas para hacer lleva la tarjeta de quien te necesita.</summary>
        private const int NeedActions = 2;

        /// <summary>Tu gente hoy, en una pantalla.</summary>
        public PeopleHomeView PeopleHome()
        {
            World world = Session.World;
            Character player = world.Player;
            PeopleView people = People();
            List<PersonRowView> close = people.Close.Where(p => p.IsAlive).ToList();
            Dictionary<int, int> far = FarAway(player, close);
            return new PeopleHomeView(FreeTime(), Faces(player, close, people.Acquaintances, far), Need(player, close, far),
                Outings(world, player), close.Where(p => IsOwnFamily(player, p.Id)).ToList(), close.Count + people.Acquaintances.Count);
        }

        /// <summary>
        /// Los cercanos que llevan <see cref="LongTimeWeeks"/> semanas o más sin hacer nada contigo, con cuántas.
        /// No cuenta a quien vive contigo ni a quien nunca hizo nada contigo (el juego no sabe desde cuándo).
        /// </summary>
        private Dictionary<int, int> FarAway(Character player, IEnumerable<PersonRowView> close)
        {
            var atHome = new HashSet<int>(Home(player).Members.Select(m => m.Id));
            IReadOnlyDictionary<int, Events.EventRecord> moments = MomentsByPerson();
            var far = new Dictionary<int, int>();
            foreach (PersonRowView row in close.Where(r => !atHome.Contains(r.Id)))
            {
                int? weeks = WeeksSinceTogether(player, Session.World.GetCharacter(row.Id), moments);
                if (weeks >= LongTimeWeeks)
                {
                    far[row.Id] = weeks.Value;
                }
            }

            return far;
        }

        // ─── Las caras de arriba ───

        private IReadOnlyList<PeopleFaceView> Faces(Character player, IReadOnlyList<PersonRowView> close, IReadOnlyList<PersonRowView> acquaintances, IReadOnlyDictionary<int, int> far)
        {
            Dictionary<int, PersonRowView> all = close.Concat(acquaintances).GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
            var news = new List<PeopleFaceView>();
            foreach (Devices.Chat chat in (player.Chats?.Chats ?? new List<Devices.Chat>()).Where(c => c.Unread > 0 || c.AwaitingReply != null).OrderByDescending(c => c.LastDate))
            {
                if (all.TryGetValue(chat.OtherId, out PersonRowView? writer) && news.Count < MaxNewsFaces)
                {
                    news.Add(new PeopleFaceView(writer.Id, FirstName(writer), T(chat.Unread > 0 ? "ui.gente.cara.escribio" : "ui.gente.cara.espera"), PeopleFaceView.News));
                }
            }

            var used = new HashSet<int>(news.Select(f => f.Id));
            List<PeopleFaceView> away = far.Where(p => !used.Contains(p.Key)).OrderByDescending(p => p.Value).ThenBy(p => p.Key)
                .Select(p => new PeopleFaceView(p.Key, FirstName(all[p.Key]), LongTime(p.Value), PeopleFaceView.Far)).ToList();
            used.UnionWith(away.Select(f => f.Id));

            // Tu pareja y tus amistades antes que la familia, que ya sale abajo; después, tus conocidos más cercanos.
            List<PeopleFaceView> calm = close.Where(p => !used.Contains(p.Id))
                .OrderByDescending(p => p.Id == player.PartnerId).ThenBy(p => IsOwnFamily(player, p.Id)).ThenByDescending(p => p.Closeness)
                .Concat(acquaintances.Where(p => !used.Contains(p.Id)))
                .Select(p => new PeopleFaceView(p.Id, FirstName(p), p.Relation, PeopleFaceView.Calm)).ToList();

            // Siempre queda lugar para una persona alejada; el resto se llena con tranquilos y, si faltan, con más alejados.
            int calmPlaces = System.Math.Max(0, MaxFaces - news.Count - System.Math.Min(1, away.Count));
            List<PeopleFaceView> shownCalm = calm.Take(calmPlaces).ToList();
            return news.Concat(shownCalm).Concat(away.Take(MaxFaces - news.Count - shownCalm.Count)).ToList();
        }

        /// <summary>"5 meses", "1 año", "3 años".</summary>
        private string LongTime(int weeks)
        {
            int years = weeks / Time.GameDate.WeeksPerYear;
            return years == 0 ? Text("ui.gente.cara.meses", ((weeks * 12) + (Time.GameDate.WeeksPerYear / 2)) / Time.GameDate.WeeksPerYear)
                : years == 1 ? T("ui.gente.cara.un_ano")
                : Text("ui.gente.cara.anos", years);
        }

        private static string FirstName(PersonRowView person) => person.Name.Split(' ')[0];

        /// <summary>Si es tu familia de sangre o adoptiva, tu pareja, o la pareja o los hijos de tus papás.</summary>
        private bool IsOwnFamily(Character player, int personId) =>
            player.PartnerId == personId || FamilyIds(player).Contains(personId)
            || BirthFamilyRules.StepSiblings(Session.World, player).Any(s => s.Id == personId);

        // ─── Quién te necesita ───

        /// <summary>
        /// Primero quien lleva más tiempo sin saber de ti (la familia y la pareja pesan el doble), después
        /// quien está molesto contigo y, si todo va bien, tu persona más cercana. Solo alguien con quien
        /// alcances a hacer algo ahora: la tarjeta siempre se puede resolver ahí mismo.
        /// </summary>
        private PersonNeedView? Need(Character player, IReadOnlyList<PersonRowView> close, IReadOnlyDictionary<int, int> far)
        {
            foreach (PersonRowView row in close.Where(p => far.ContainsKey(p.Id)).OrderByDescending(p => far[p.Id] * (IsOwnFamily(player, p.Id) ? 2 : 1)).ThenBy(p => p.Id))
            {
                IReadOnlyList<DoableActionView> actions = QuickActions(row.Id);
                if (actions.Count > 0)
                {
                    return new PersonNeedView(row.Id, Text("ui.gente.necesita.lejos", CallName(player, row), LongTime(far[row.Id])), NeedDetail(player, row), true, actions);
                }
            }

            foreach (bool upset in new[] { true, false })
            {
                foreach (PersonRowView row in close.OrderByDescending(p => p.Closeness).ThenBy(p => p.Id))
                {
                    PersonMoodView mood = PersonMood(row.Id)!;
                    if (upset != (mood.Kind == MoodUpset))
                    {
                        continue;
                    }

                    IReadOnlyList<DoableActionView> actions = QuickActions(row.Id);
                    if (actions.Count > 0)
                    {
                        return new PersonNeedView(row.Id, Text(upset ? "ui.gente.necesita.molesto" : "ui.gente.necesita.cerca", CallName(player, row), mood.Word.ToLowerInvariant()),
                            NeedDetail(player, row), upset, actions);
                    }
                }
            }

            return null;
        }

        /// <summary>"Tu papá" si es de tu familia de sangre; si no, su nombre.</summary>
        private string CallName(Character player, PersonRowView row) =>
            FamilyIds(player).Contains(row.Id) ? Text("ui.gente.tu", row.Relation.ToLowerInvariant()) : FirstName(row);

        private string NeedDetail(Character player, PersonRowView row) =>
            (FamilyIds(player).Contains(row.Id) ? FirstName(row) : row.Relation) + " · " + PersonMood(row.Id)!.Reason;

        /// <summary>Hasta dos cosas que alcanzas a hacer ahora con esa persona: una sin gastar plata y una salida.</summary>
        private IReadOnlyList<DoableActionView> QuickActions(int personId)
        {
            List<DoableActionView> can = TogetherActions(personId).Where(a => a.CanAfford && a.Gives.Any(g => g.IsGood)).ToList();
            var quick = new List<DoableActionView>();
            quick.AddRange(can.Where(a => a.Price == null && Session.Content.Action(a.Id)!.Place == null).Take(1));
            quick.AddRange(can.Where(a => Session.Content.Action(a.Id)!.Place != null).Take(1));
            return quick.Concat(can.Where(a => !quick.Contains(a))).Take(NeedActions).ToList();
        }

        // ─── Salir con alguien ───

        /// <summary>
        /// Un lugar por tarjeta: primero lo propio de tu país que hay ahora (la fonda en septiembre), después los
        /// de siempre, que se van turnando con el mes para que no sean siempre los mismos.
        /// </summary>
        private IReadOnlyList<OutingOfferView> Outings(World world, Character player)
        {
            var offers = new List<(OutingOfferView Offer, bool Local)>();
            foreach (MapPlaceView place in Neighborhood()?.Places ?? new List<MapPlaceView>())
            {
                PlaceActivityView? activity = PlaceActivities(place.Id).Where(a => a.WithSomeone && a.Companions > 0).OrderByDescending(a => a.CanAfford).FirstOrDefault();
                if (place.Opens != null || activity == null || Session.Content.Action(activity.Id)!.Place != place.Id)
                {
                    continue;
                }

                ActionDefinition action = Session.Content.Action(activity.Id)!;
                offers.Add((new OutingOfferView(place.Id, activity.Id, place.Name, activity.Title, PriceLabel(world, player, action), activity.FreeTimeCost, activity.CanAfford,
                    action.Icon, OutingPhoto(activity.Id, null)!), place.CountryNote != null));
            }

            List<OutingOfferView> usual = offers.Where(o => !o.Local).Select(o => o.Offer).ToList();
            int first = usual.Count == 0 ? 0 : (world.Date.Month - 1) % usual.Count;
            return offers.Where(o => o.Local).Select(o => o.Offer).Concat(usual.Skip(first)).Concat(usual.Take(first))
                .OrderByDescending(o => o.CanAfford).Take(MaxOutings).ToList();
        }

        /// <summary>La foto 3D de esa salida, contigo y con esa persona (null: sin nadie); null si no se hace en un lugar del barrio.</summary>
        public YearPhotoView? OutingPhoto(string actionId, int? personId) =>
            Outing(actionId, personId) is OutingView outing ? new YearPhotoView(outing, outing.Title) : null;

        // ─── La ventanita de una persona ───

        /// <summary>La ventanita de esa persona; null si no existe o eres tú.</summary>
        public PersonSheetView? PersonSheet(int personId)
        {
            PersonCardView? card = PersonCard(personId);
            if (card == null)
            {
                return null;
            }

            YearPhotoView? photo = null;
            if (card.Lived.Count > 0 && Session.World.TryGetCharacter(personId, out Character? person)
                && MomentsByPerson().TryGetValue(personId, out Events.EventRecord? moment)
                && Session.Content.TryGetEvent(moment.EventId, out EventDefinition? definition) && definition!.Place != null
                && SceneOf(definition.Place, person, null) is MomentSceneView scene)
            {
                photo = PhotoOfScene(scene, moment.Date.Year);
            }

            return new PersonSheetView(card, PersonMood(personId), card.Lived.FirstOrDefault(), photo, card.Person.IsAlive ? TogetherActions(personId) : new List<DoableActionView>());
        }

        /// <summary>
        /// Todo lo que pueden hacer juntos ahora: lo de su ficha y las salidas del barrio con esa persona.
        /// Primero lo que te alcanza; lo demás, al final con su motivo.
        /// </summary>
        private IReadOnlyList<DoableActionView> TogetherActions(int personId)
        {
            World world = Session.World;
            Character player = world.Player;
            if (Session.Pending != null)
            {
                return new List<DoableActionView>();
            }

            var openPlaces = new HashSet<string>(VisiblePlaces(player).Select(p => p.Id));
            return ActionRules.Available(world, Session.Content, player, null)
                .Where(o => o.Person?.Id == personId && (o.Definition.Place == null || openPlaces.Contains(o.Definition.Place)))
                .Select(o => Together(world, player, o))
                .OrderByDescending(a => a.CanAfford)
                .ToList();
        }

        private DoableActionView Together(World world, Character player, ActionOption option)
        {
            ActionDefinition action = option.Definition;
            bool canAfford = ActionRules.CanAfford(world, Session.Content, player, action);
            return new DoableActionView(action.Id, option.Person?.Id, WithPerson(T(action.Id), option.Person), WithPerson(T(action.WhyKey), option.Person),
                action.Effects.Select(e => Change(e.Key, e.Value, option.Person)).ToList(),
                action.Afternoons == 1 ? T("ui.tardes.costo_una") : Text("ui.tardes.costo", action.Afternoons), canAfford)
            {
                FreeTimeCost = action.Afternoons,
                Price = ActionRules.ListPrice(world, player, action) > 0 ? PriceLabel(world, player, action) : null,
                Blocked = canAfford ? null : NotEnough(world, player, action),
                Icon = action.Icon,
            };
        }
    }
}

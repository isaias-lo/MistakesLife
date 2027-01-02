using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Education;
using MistakesLife.Core.Events;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Desde los 18: "Tus 17 años". Ver <see cref="ChildhoodView"/>.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos momentos tiene a lo más la infancia: pocos, para que cada uno pese.</summary>
        public const int MaxChildhoodSteps = 6;

        private const string BirthJournal = "diario.nacimiento";

        /// <summary>Cuánto suma que un momento esté lejos de los ya elegidos (hasta estos años), para que no salgan todos juntos.</summary>
        private const int ChildhoodSpread = 4;

        /// <summary>Cuántas personas se muestran en un momento.</summary>
        private const int ChildhoodFaces = 2;

        /// <summary>
        /// Lo que el simulador vivió por ti antes de que tomaras tu vida, o null si la vives desde que naces.
        /// Solo cuenta lo que pasó de verdad en la simulación: tu nacimiento, la decisión que más tardó en
        /// volver, algo del otro signo que volvió y los años que más te marcaron.
        /// </summary>
        public ChildhoodView? Childhood()
        {
            World world = Session.World;
            if (!world.TookOverDate.HasValue)
            {
                return null;
            }

            Character player = world.Player;
            GameDate end = world.TookOverDate.Value;
            var steps = new SortedDictionary<int, ChildhoodStepView> { [player.BirthDate.TotalWeeks] = BirthStep(world, player) };
            AddReturns(steps, world, player, end);
            AddMilestones(steps, world, player, end);
            return new ChildhoodView(steps.Values.ToList(), Carnet(world, player), player.IsAlive);
        }

        /// <summary>Lo que viene al tomar tu vida, para la ficha de Nueva vida: "En marzo de 4° medio, con la PAES en noviembre".</summary>
        public string TakeOverMoment() => T("ui.nacer.empieza_18." + (Session.World.Player.Residence?.CountryId ?? string.Empty));

        // ─── Los momentos ───

        /// <summary>"Naciste en Puente Alto", con quienes te esperaban.</summary>
        private ChildhoodStepView BirthStep(World world, Character player)
        {
            Character? mother = Find(world, player.MotherId);
            Character? father = Find(world, player.FatherId);

            // Si tus papás se separaron después, al nacer estaban los dos: lo dice tu diario.
            bool separated = world.Journal.Any(e => e.CharacterId == player.Id && e.TextKey == ParentsSplitJournal);
            string who;
            var people = new List<Character?>();
            if (player.Upbringing == Upbringing.Residence)
            {
                who = "residencia";
            }
            else if (player.Upbringing == Upbringing.Relatives)
            {
                who = "abuela";
                people.Add(Find(world, player.LivesWithId));
            }
            else if (mother != null && father != null && (separated || !player.LivesWithId.HasValue))
            {
                who = "ambos";
                people.Add(mother);
                people.Add(father);
            }
            else if (father != null && player.LivesWithId == father.Id)
            {
                who = "solo_papa";
                people.Add(father);
            }
            else
            {
                who = "solo_mama";
                people.Add(mother);
            }

            List<Character> older = world.Characters.Where(c => c.Id != player.Id && c.BirthDate < player.BirthDate
                && ((player.MotherId.HasValue && c.MotherId == player.MotherId) || (player.FatherId.HasValue && c.FatherId == player.FatherId))).ToList();
            string line = Text("ui.infancia.nacer." + who, T("ui.mes." + player.BirthDate.Month));
            if (older.Count > 0)
            {
                line += " " + (older.Count > 1 ? Text("ui.infancia.nacer.hermanos", older.Count)
                    : T(older[0].Sex == Sex.Female ? "ui.infancia.nacer.una_hermana" : "ui.infancia.nacer.un_hermano"));
            }

            Residence? residence = player.Residence;
            string title = residence == null ? T("ui.vida_linea.naciste") : Text("ui.infancia.naciste", T(residence.CommuneId));
            return Step(world, ChildhoodStepView.Birth, player.BirthDate, title, line, string.Empty, people,
                HomePhoto(people.FirstOrDefault(p => p != null), player.BirthDate));
        }

        /// <summary>
        /// Lo que hiciste y volvió: la decisión que más tardó en volver sale dos veces (cuando la tomaste y
        /// cuando volvió), y una de otro signo, solo cuando volvió.
        /// </summary>
        private void AddReturns(SortedDictionary<int, ChildhoodStepView> steps, World world, Character player, GameDate end)
        {
            var returned = world.Seeds.All
                .Where(s => s.OwnerId == player.Id && s.AwakenedDate.HasValue && s.Origin != null
                    && s.PlantedDate >= player.BirthDate && s.AwakenedDate.Value <= end)
                .Select(s => (Seed: s, Event: ReturnOf(world, s, end)))
                .Where(x => x.Event != null)
                .OrderByDescending(x => x.Event!.Date.TotalWeeks - x.Seed.PlantedDate.TotalWeeks)
                .ThenBy(x => x.Seed.Id)
                .ToList();
            if (returned.Count == 0)
            {
                return;
            }

            (Seed seed, EventRecord? back) = returned[0];
            if (KeptStep(world, seed) is ChildhoodStepView kept)
            {
                steps[seed.PlantedDate.TotalWeeks] = kept;
            }

            steps[back!.Date.TotalWeeks] = BackStep(world, player, seed, back);

            foreach ((Seed other, EventRecord? otherBack) in returned.Skip(1))
            {
                if (other.Polarity != seed.Polarity && !steps.ContainsKey(otherBack!.Date.TotalWeeks))
                {
                    steps[otherBack.Date.TotalWeeks] = BackStep(world, player, other, otherBack);
                    break;
                }
            }
        }

        /// <summary>El momento en que volvió una semilla: el primero de sus eventos que se vivió después de despertar.</summary>
        private static EventRecord? ReturnOf(World world, Seed seed, GameDate end) =>
            world.EventHistory.FirstOrDefault(r => r.CharacterId == seed.OwnerId && r.Date >= seed.AwakenedDate!.Value && r.Date <= end
                && seed.PossibleEvents.Contains(r.EventId));

        /// <summary>"Prestaste tu autito", con su timbre "Esto se guardó". Null si la semilla ya no sabe de dónde viene.</summary>
        private ChildhoodStepView? KeptStep(World world, Seed seed)
        {
            SeedOriginView? origin = OriginOf(seed);
            if (origin == null)
            {
                return null;
            }

            ChildhoodMemoryDefinition? told = Session.Content.ChildhoodMemoryFor(seed.TypeId);
            List<Character?> people = told?.With != null ? PeopleOf(world, told.With, seed.PlantedDate) : new List<Character?> { Find(world, seed.Origin!.PersonId) };
            string title = told == null ? origin.Choice ?? origin.Moment : T(told.TitleKey);
            string line = told == null ? (origin.Choice == null ? string.Empty : origin.Moment) : told.LineKey == null ? string.Empty : T(told.LineKey);
            return Step(world, ChildhoodStepView.Kept, seed.PlantedDate, title, line, T("ui.infancia.guardado"), people,
                PhotoAt(seed.Origin!.PlaceKey, told?.AtHome ?? false, people, seed.PlantedDate), told?.ObjectId);
        }

        /// <summary>"El niño del autito te reconoció", con su timbre "Volvió algo bueno" y "11 años después".</summary>
        private ChildhoodStepView BackStep(World world, Character player, Seed seed, EventRecord back)
        {
            string kind = seed.Polarity == SeedPolarity.Negative ? ChildhoodStepView.Error
                : seed.Polarity == SeedPolarity.Positive ? ChildhoodStepView.Good : ChildhoodStepView.Back;
            Session.Content.TryGetEvent(back.EventId, out EventDefinition? definition);
            ChildhoodMemoryDefinition? told = Session.Content.ChildhoodMemoryFor(seed.TypeId);
            Character? person = Find(world, back.PersonId);
            List<Character?> people = told?.BackWith != null ? PeopleOf(world, told.BackWith, back.Date) : new List<Character?> { person };
            string moment = definition == null ? string.Empty : WithTest(WithPerson(T(definition.ResolvedTextKey), person == null ? null : PersonName(definition, person)));
            string title = told?.BackTitleKey == null ? T("ui.infancia.volvio." + kind) : T(told.BackTitleKey);
            string line = told?.BackTitleKey == null ? moment : told.BackLineKey == null ? string.Empty : T(told.BackLineKey);

            int years = Math.Max(0, player.AgeInYears(back.Date) - player.AgeInYears(seed.PlantedDate));
            ChildhoodStepView step = Step(world, kind, back.Date, title, line, T("ui.infancia.volvio." + kind), people,
                PhotoAt(definition?.Place, told?.AtHome ?? false, people, back.Date), told?.BackObjectId);
            step.Later = years == 0 ? string.Empty : years == 1 ? T("ui.infancia.un_ano_despues") : Text("ui.infancia.anos_despues", years);
            return step;
        }

        /// <summary>
        /// Los años que más te marcaron, hasta completar los momentos: primero lo que más pesa y, a igual
        /// peso, lo que queda más lejos de lo ya elegido. Uno por año.
        /// </summary>
        private void AddMilestones(SortedDictionary<int, ChildhoodStepView> steps, World world, Character player, GameDate end)
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<(JournalEntry Entry, int Weight, Character? Person)>();
            for (int year = player.BirthDate.Year; year <= end.Year; year++)
            {
                ChapterTitleDefinition? title = BestTitle(year, used, out JournalEntry? best, out Character? person);
                if (title == null || best == null || best.Date > end || best.TextKey == BirthJournal)
                {
                    continue;
                }

                used.Add(T(title.TitleKey));
                candidates.Add((best, title.Weight, person));
            }

            while (steps.Count < MaxChildhoodSteps && candidates.Count > 0)
            {
                List<int> ages = steps.Values.Select(s => s.Age).ToList();
                var next = candidates
                    .OrderByDescending(c => (c.Weight * 2) + Math.Min(ChildhoodSpread, ages.Min(a => Math.Abs(a - player.AgeInYears(c.Entry.Date)))))
                    .ThenBy(c => c.Entry.Date.TotalWeeks)
                    .First();
                candidates.Remove(next);
                if (!ages.Contains(player.AgeInYears(next.Entry.Date)) && !steps.ContainsKey(next.Entry.Date.TotalWeeks))
                {
                    ChildhoodStepView step = MilestoneStep(world, next.Entry, next.Person);
                    if (steps.Values.All(s => s.Title != step.Title))
                    {
                        steps[next.Entry.Date.TotalWeeks] = step;
                    }
                }
            }
        }

        private ChildhoodStepView MilestoneStep(World world, JournalEntry entry, Character? person)
        {
            ChildhoodMemoryDefinition? told = Session.Content.ChildhoodMemoryFor(entry.TextKey);
            List<Character?> people = told?.With != null ? PeopleOf(world, told.With, entry.Date) : new List<Character?> { person };
            string? name = people.FirstOrDefault(p => p != null)?.FirstName;
            string title;
            string line;
            if (told != null && (name != null || !T(told.TitleKey).Contains(PersonMark)))
            {
                title = WithPerson(T(told.TitleKey), name);
                line = told.LineKey == null ? string.Empty : WithPerson(T(told.LineKey), name);
            }
            else
            {
                // Sin texto propio se cuenta como quedó en tu diario: la primera frase arriba y el resto abajo.
                string diary = WithPerson(T(entry.TextKey), name);
                int cut = diary.IndexOf(". ", StringComparison.Ordinal);
                title = cut < 0 ? diary.TrimEnd('.') : diary.Substring(0, cut);
                line = cut < 0 ? string.Empty : diary.Substring(cut + 2);
            }

            // Si esa línea nació de algo que hiciste y que después volvió, también lleva su timbre.
            bool kept = world.Seeds.All.Any(s => s.OwnerId == world.PlayerId && s.PlantedDate == entry.Date && s.Origin != null && s.AwakenedDate.HasValue);
            return Step(world, kept ? ChildhoodStepView.Kept : ChildhoodStepView.Milestone, entry.Date, title, line,
                kept ? T("ui.infancia.guardado") : string.Empty, people, PhotoAt(PhotoOf(entry, person).PlaceKey, told?.AtHome ?? false, people, entry.Date), told?.ObjectId);
        }

        private ChildhoodStepView Step(World world, string kind, GameDate date, string title, string line, string stamp, IEnumerable<Character?> people, YearPhotoView? photo, string? objectId = null)
        {
            Character player = world.Player;
            int age = Math.Max(0, player.AgeInYears(date));
            string word = age == 0 ? T("ui.infancia.al_nacer") : age == 1 ? T("ui.infancia.ano") : T("ui.infancia.anos");
            if (kind != ChildhoodStepView.Birth && age == 0)
            {
                word = T("ui.infancia.anos");
            }

            Dictionary<int, PersonRowView> rows = PeopleRows();
            int yearsAgo = Math.Max(0, world.Date.Year - date.Year);
            List<HomeMemberView> faces = people.Where(p => p != null && p.Id != player.Id).Select(p => p!).Distinct().Take(ChildhoodFaces)
                .Select(p => MemberYearsAgo(p, false, yearsAgo, RelationInChildhood(player, p, rows))).ToList();
            HomeMemberView you = MemberYearsAgo(player, true, yearsAgo, string.Empty);
            // Tu cara dice cómo fue: contenta si volvió algo bueno, con pena si volvió un error.
            you.Expression = kind == ChildhoodStepView.Good ? "sonrisa" : kind == ChildhoodStepView.Error ? "pena" : string.Empty;
            return new ChildhoodStepView(kind, age, word, title, line, stamp, you, faces, photo) { ObjectId = objectId };
        }

        /// <summary>Qué es tuyo: tu mamá y tu papá siempre se dicen así, aunque ya no estén.</summary>
        private string RelationInChildhood(Character player, Character person, Dictionary<int, PersonRowView> rows) =>
            person.Id == player.MotherId ? T("ui.relacion.madre")
            : person.Id == player.FatherId ? T("ui.relacion.padre")
            : rows.TryGetValue(person.Id, out PersonRowView? row) ? row.Relation : string.Empty;

        private static Character? Find(World world, int? id) =>
            id.HasValue && world.TryGetCharacter(id.Value, out Character? found) ? found : null;

        /// <summary>Las personas de un recuerdo que las nombra por lo que son: tu mamá, tu papá, los dos o quien nació ese año.</summary>
        private static List<Character?> PeopleOf(World world, string with, GameDate date)
        {
            Character player = world.Player;
            return with switch
            {
                ChildhoodMemoryDefinition.Mother => new List<Character?> { Find(world, player.MotherId) },
                ChildhoodMemoryDefinition.Father => new List<Character?> { Find(world, player.FatherId) },
                ChildhoodMemoryDefinition.Parents => new List<Character?> { Find(world, player.MotherId), Find(world, player.FatherId) },
                _ => new List<Character?>
                {
                    world.Characters.Where(c => c.Id != player.Id && c.BirthDate > player.BirthDate && Math.Abs(c.BirthDate.TotalWeeks - date.TotalWeeks) <= GameDate.WeeksPerYear
                            && ((player.MotherId.HasValue && c.MotherId == player.MotherId) || (player.FatherId.HasValue && c.FatherId == player.FatherId)))
                        .OrderBy(c => Math.Abs(c.BirthDate.TotalWeeks - date.TotalWeeks)).FirstOrDefault(),
                },
            };
        }

        /// <summary>La foto del lugar donde pasó; si no se sabe el lugar y el recuerdo es de la casa, tu casa.</summary>
        private YearPhotoView? PhotoAt(string? placeKey, bool atHome, IEnumerable<Character?> people, GameDate date)
        {
            Character? person = people.FirstOrDefault(p => p != null);
            MomentSceneView? scene = placeKey == null ? null : SceneOf(placeKey, person, null);
            return scene != null ? PhotoOfScene(scene, date.Year) : atHome ? HomePhoto(person, date) : null;
        }

        private YearPhotoView? HomePhoto(Character? person, GameDate date) =>
            PhotoOfScene(new MomentSceneView(MomentSceneView.Home, null, null, person?.Id, T("lugar.casa")), date.Year);

        // ─── El carnet ───

        private ChildhoodCarnetView Carnet(World world, Character player)
        {
            string country = player.Residence?.CountryId ?? string.Empty;
            var stats = new List<ChildhoodStatView>
            {
                new ChildhoodStatView(T("ui.barra.corta.felicidad"), player.Stats.Happiness),
                new ChildhoodStatView(T("ui.barra.corta.salud"), player.Stats.Health),
                new ChildhoodStatView(T("ui.barra.corta.inteligencia"), player.Stats.Smarts),
                new ChildhoodStatView(T("ui.barra.corta.apariencia"), player.Stats.Looks),
            };

            // Tu promedio de la enseñanza media que ya cursaste (o el del último año, si recién empieza).
            List<double> marks = player.SchoolRecord?.YearAverages ?? new List<double>();
            int done = player.SchoolClass == null ? 1 : Math.Max(1, player.SchoolClass.Level - 1);
            int first = Math.Max(0, marks.Count - done);
            GradeScaleDefinition? scale = country.Length == 0 ? null : Session.Content.GetCountry(country).GradeScale;
            List<ChildhoodYearView> years = marks.Select((mark, i) => new ChildhoodYearView(MarkText(mark), BarHeight(mark, scale), i >= first)).ToList();

            HomeMemberView you = Member(player, string.Empty, true);
            string age = Text("ui.edad.anos", player.AgeInYears(world.Date));
            (string home, Character? homeFace) = LivingWith(world, player);
            return new ChildhoodCarnetView(
                T("ui.infancia.llegas." + country),
                you,
                player.Residence == null ? age : age + ", " + T(player.Residence.CommuneId),
                home,
                stats,
                T("ui.infancia.promedio." + country),
                marks.Count == 0 ? string.Empty : MarkText(Math.Round(marks.Skip(first).Average(), 1)),
                years,
                T("ui.infancia.proximo." + country),
                T("ui.infancia.decides"))
            {
                HomeFace = homeFace == null ? null : Member(homeFace, string.Empty, false),
            };
        }

        /// <summary>El alto de la barra de un año: desde la nota para aprobar hasta la nota máxima del país.</summary>
        private static float BarHeight(double mark, GradeScaleDefinition? scale)
        {
            const float Lowest = 0.08f;
            if (scale == null || scale.Max <= scale.Pass)
            {
                return Lowest;
            }

            return (float)Math.Max(Lowest, Math.Min(1.0, (mark - scale.Pass) / (scale.Max - scale.Pass)));
        }

        /// <summary>Con quién vives hoy, por su nombre si tienes un solo hermano, y de quién es la cara que lo acompaña.</summary>
        private (string Words, Character? Face) LivingWith(World world, Character player)
        {
            Character? mother = Find(world, player.MotherId);
            mother = mother != null && mother.IsAlive ? mother : null;
            Character? father = Find(world, player.FatherId);
            father = father != null && father.IsAlive ? father : null;
            List<Character> siblings = world.Characters.Where(c => c.Id != player.Id && c.IsAlive
                && ((player.MotherId.HasValue && c.MotherId == player.MotherId) || (player.FatherId.HasValue && c.FatherId == player.FatherId))).ToList();
            string also = siblings.Count == 0 ? string.Empty
                : siblings.Count == 1 ? siblings[0].FirstName
                : Text("ui.infancia.tus_hermanos", siblings.Count);

            string who;
            Character? face = null;
            if (player.Upbringing == Upbringing.Residence)
            {
                who = T("ui.infancia.vive.residencia");
            }
            else if (player.Upbringing == Upbringing.Relatives)
            {
                who = T("ui.infancia.vive.abuela");
                face = Find(world, player.LivesWithId);
            }
            else if (mother != null && father != null && mother.PartnerId == father.Id)
            {
                who = T(also.Length == 0 ? "ui.infancia.vive.ambos" : "ui.infancia.vive.ambos_y");
                face = mother;
            }
            else if (father != null && (player.LivesWithId == father.Id || mother == null))
            {
                who = T("ui.infancia.vive.papa");
                face = father;
            }
            else if (mother != null)
            {
                who = T("ui.infancia.vive.mama");
                face = mother;
            }
            else
            {
                who = T("ui.infancia.vive.familia");
            }

            return (also.Length == 0 ? who : Text("ui.infancia.y", who, also), face);
        }
    }
}

using System.Collections.Generic;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Las caras que reaccionan (D15-5g, idea 14 aprobada por Isaias el 05-12-2026): la foto carnet
    /// de cada persona de tu gente cambia de gesto según cómo está contigo, con la palabra y el
    /// motivo al lado. Todo sale de la relación y de lo que vivieron: nada inventado.
    /// </summary>
    public sealed partial class LifePresenter
    {
        public const string MoodHappy = "contento";
        public const string MoodCalm = "tranquilo";
        public const string MoodDistant = "distante";
        public const string MoodUpset = "molesto";

        /// <summary>Cómo está esa persona contigo; null si no es alguien vivo de tu vida.</summary>
        public PersonMoodView? PersonMood(int personId)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? person = Find(personId);
            if (person == null || !person.IsAlive || person.Id == player.Id)
            {
                return null;
            }

            Relationship feelings = RelationshipRules.Feelings(world, person, player);
            string kind = MoodKind(feelings);
            string word = T("ui.cara." + kind + (person.Gender == Gender.Female ? "_f" : string.Empty));
            var view = new PersonMoodView(kind, word, MoodReason(player, person), ExpressionOf(kind));
            if (player.FeelingsLastMonth.TryGetValue(person.Id, out int before))
            {
                // La flecha (idea 28): un cambio chico no cuenta, como la moral de un jugador que no se mueve por un día.
                int change = StatusSystem.FeelingScore(feelings) - before;
                view.Trend = change >= TrendStep ? 1 : change <= -TrendStep ? -1 : 0;
                view.TrendWord = T("ui.cara.va." + (view.Trend > 0 ? "mejora" : view.Trend < 0 ? "empeora" : "igual"));
            }

            return view;
        }

        /// <summary>Cuántos puntos tiene que cambiar el cariño (menos el rencor) en un mes para que la flecha suba o baje.</summary>
        public const int TrendStep = 3;

        /// <summary>
        /// El ánimo con el jugador, con los mismos cortes que la palabra de Tu gente: el rencor que
        /// se nota manda (molesto); si no, el cariño (contento, tranquilo o distante).
        /// </summary>
        public static string MoodKind(Relationship towardPlayer)
        {
            if (towardPlayer.Resentment >= VisibleResentment)
            {
                return MoodUpset;
            }

            int affection = towardPlayer.Affection;
            return affection >= 55 ? MoodHappy : affection >= 35 ? MoodCalm : MoodDistant;
        }

        /// <summary>El gesto de la foto (las llaves de forma de la cara hecha en Blender).</summary>
        public static string ExpressionOf(string kind) =>
            kind == MoodHappy ? "sonrisa" : kind == MoodUpset ? "enojo" : kind == MoodDistant ? "pena" : string.Empty;

        /// <summary>Con cuánta energía o salud se te nota el cansancio en la cara.</summary>
        public const int TiredFace = 30;

        /// <summary>
        /// Tu propia cara reacciona a cómo estás (idea 8 de la pantalla principal nueva, 26-12-2026): con poca
        /// energía o poca salud sale "cansancio"; si no, "pena" con la felicidad baja y "sonrisa" con la alta.
        /// Vacío si andas normal.
        /// </summary>
        public string PlayerExpression()
        {
            Stats stats = Session.World.Player.Stats;
            if (stats.Energy < TiredFace || stats.Health < TiredFace || Sick() != null)
            {
                return "cansancio";
            }

            return stats.Happiness < LifeBarView.MiddleFrom ? "pena" : stats.Happiness >= LifeBarView.GoodFrom ? "sonrisa" : string.Empty;
        }

        /// <summary>
        /// El motivo: lo último que vivieron en un momento ("No fuiste a su cumpleaños (marzo)"); si
        /// no hubo, la última vez que hicieron algo juntos; si nunca, que todavía no.
        /// </summary>
        private string MoodReason(Character player, Character person)
        {
            if (MomentsByPerson().TryGetValue(person.Id, out Events.EventRecord? moment) && Memory(moment, person) is string memory)
            {
                return Text("ui.cara.motivo.momento", memory, MonthLabel(moment.Date));
            }

            int? together = player.RelationshipWith(person.Id)?.LastTogetherWeek;
            return together.HasValue
                ? Text("ui.cara.motivo.juntos", MonthLabel(new GameDate(together.Value)))
                : T("ui.cara.motivo.nunca");
        }

        private IReadOnlyDictionary<int, Events.EventRecord>? _moments;
        private int _momentsWeek = -1;
        private int _momentsCount = -1;

        /// <summary>El último momento vivido con cada persona; se vuelve a armar solo si pasó el tiempo.</summary>
        private IReadOnlyDictionary<int, Events.EventRecord> MomentsByPerson()
        {
            World world = Session.World;
            if (_moments == null || _momentsWeek != world.Date.TotalWeeks || _momentsCount != world.EventHistory.Count)
            {
                _moments = LastMomentWith(world, world.Player);
                _momentsWeek = world.Date.TotalWeeks;
                _momentsCount = world.EventHistory.Count;
            }

            return _moments;
        }
    }
}

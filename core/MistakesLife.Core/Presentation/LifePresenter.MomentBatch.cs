using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La tanda de momentos del período (P4g-2, aprobado por Isaias el 11-12-2026): al apretar mes o año
    /// pasa el período completo y los momentos salen juntos. Antes de vivirlos, la hoja "Tu año en N
    /// momentos" (boceto 1A, idea 1) con el clave timbrado primero (idea 5); cada momento dice "2 de 4"
    /// y cuándo pasó (idea 6); al terminar, la cartola timbrada del cierre (idea 8).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// La hoja de la tanda: solo cuando salieron 2 o más momentos juntos y todavía no se vive ninguno.
        /// Null en cualquier otro caso (un momento solo se vive directo, como siempre).
        /// </summary>
        public MomentBatchView? MomentBatch()
        {
            int size = Session.MomentsInBatch;
            if (size < 2 || Session.MomentsWaiting != size || Session.Pending == null)
            {
                return null;
            }

            var moments = Session.World.PendingEvents
                .Where(p => p.CharacterId == Session.World.PlayerId)
                .Select(BatchMoment)
                .ToList();
            bool year = IsYearBatch;
            int habits = RecentHabits(Session.PeriodWeeks).Count;
            string? habitNote = habits == 0 ? null
                : Text(year ? "ui.tanda.costumbre.ano" : "ui.tanda.costumbre.mes", habits);
            return new MomentBatchView(
                Text(year ? "ui.tanda.paso_ano" : "ui.tanda.paso_mes"),
                Text(year ? "ui.tanda.titulo.ano" : "ui.tanda.titulo.mes", moments.Count),
                moments,
                Text("ui.tanda.clave"),
                habitNote,
                Text("ui.tanda.vivirlos"));
        }

        /// <summary>
        /// La cartola del cierre de la tanda: cuando ya se vivieron todos los momentos que salieron
        /// juntos (2 o más). Null mientras quede alguno o si el período trajo uno solo.
        /// </summary>
        public BatchClosingView? BatchClosing()
        {
            if (!Session.BatchOver)
            {
                return null;
            }

            var decided = new List<BatchLineView>();
            foreach (BatchChoice choice in Session.ChosenInBatch)
            {
                if (!Session.Content.TryGetEvent(choice.EventId, out EventDefinition? definition) || definition == null
                    || choice.OptionIndex >= definition.Options.Count)
                {
                    continue;
                }

                Character? person = choice.PersonId.HasValue && Session.World.TryGetCharacter(choice.PersonId.Value, out Character? found) ? found : null;
                string? name = person == null ? null : PersonName(definition, person);
                decided.Add(new BatchLineView(MonthOf(choice.Date), WithTest(WithPerson(T(definition.Options[choice.OptionIndex].TextKey), name))));
            }

            var expired = new List<BatchLineView>();
            foreach (PendingEvent pending in Session.ExpiredMoments)
            {
                if (pending.CharacterId != Session.World.PlayerId
                    || !Session.Content.TryGetEvent(pending.EventId, out EventDefinition? definition) || definition == null)
                {
                    continue;
                }

                Character? person = EventSystem.PersonOf(Session.World, pending);
                string? name = person == null ? null : PersonName(definition, person);
                expired.Add(new BatchLineView(MonthOf(pending.Date), WithPerson(T(definition.TextKeyFor(0)), name)));
            }

            bool year = IsYearBatch;
            return new BatchClosingView(
                Text(year ? "ui.tanda.cierre.titulo.ano" : "ui.tanda.cierre.titulo.mes", T("ui.mes." + PeriodStart.Month)),
                Text("ui.tanda.cierre.decidiste"),
                decided,
                Text("ui.tanda.cierre.no_corria"),
                expired,
                Text("ui.tanda.cierre.se_cayo"),
                Text("ui.tanda.cierre.costumbre"),
                RecentHabits(Session.PeriodWeeks).Count,
                Text(year ? "ui.tanda.cierre.costumbre_nota.ano" : "ui.tanda.cierre.costumbre_nota.mes"),
                Text("ui.tanda.cierre.timbre"));
        }

        /// <summary>"2 de 4": en qué lugar de la tanda va el momento que se vive.</summary>
        public string BatchCount(int position, int size) => Text("ui.tanda.de", position, size);

        /// <summary>"Pasó en junio · semana 3": cuándo pasó un momento que se vive después.</summary>
        public string HappenedIn(EventView moment) => Text("ui.tanda.paso_en", moment.When);

        /// <summary>Si la tanda es de un año (o más); si no, de un mes.</summary>
        private bool IsYearBatch => Session.PeriodWeeks >= GameDate.WeeksPerYear - 1;

        /// <summary>La primera semana del último período con momentos juntos.</summary>
        private GameDate PeriodStart => new GameDate(System.Math.Max(0, Session.World.Date.TotalWeeks - Session.PeriodWeeks));

        private string MonthOf(GameDate date) => T("ui.mes." + date.Month);

        private BatchMomentView BatchMoment(PendingEvent pending)
        {
            EventView view = EventOf(pending);
            EventDefinition definition = Session.Content.GetEvent(pending.EventId);
            return new BatchMomentView(MonthOf(pending.Date), view.Place, view.Person, view.PersonId, view.Text, definition.KeyDay);
        }
    }
}

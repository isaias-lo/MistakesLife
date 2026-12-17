using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Qué te detiene el tiempo" y "Momentos difíciles" (Configuración > Tu vida, boceto CF4 aprobado por Isaias el
    /// 06-12-2026). Lo apagado no desaparece: lo decide tu costumbre y llega igual al diario. Los momentos clave
    /// detienen siempre.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Las siete partes de la vida, cada una con si te detiene y cuántas veces lo hizo en el último año.</summary>
        public IReadOnlyList<StopTopicView> StopTopics()
        {
            World world = Session.World;
            int since = world.Date.TotalWeeks - GameDate.WeeksPerYear;
            var counts = MomentTopics.All.ToDictionary(t => t, t => 0);
            foreach (EventRecord record in world.EventHistory)
            {
                if (record.CharacterId != world.PlayerId || record.ByHabit || !record.ChosenOption.HasValue
                    || record.Date.TotalWeeks < since || !Session.Content.TryGetEvent(record.EventId, out EventDefinition? definition))
                {
                    continue;
                }

                string? topic = MomentTopics.Of(definition!);
                if (topic != null)
                {
                    counts[topic]++;
                }
            }

            return MomentTopics.All
                .Select(t => new StopTopicView(t, T("ui.config.tema." + t), !world.QuietTopics.Contains(t), counts[t]))
                .ToList();
        }

        /// <summary>
        /// La línea de ayuda real del país donde vives ("En Chile: *4141, gratis y a toda hora"), o null si el
        /// paquete del país no tiene una. Va en "Momentos difíciles" y en el aviso antes de un momento difícil.
        /// </summary>
        public string? HelpLine()
        {
            string? country = Session.World.Player.Residence?.CountryId;
            string key = "ui.ayuda.linea." + (country ?? string.Empty);
            return country != null && HasText(key) ? T(key) : null;
        }
    }
}

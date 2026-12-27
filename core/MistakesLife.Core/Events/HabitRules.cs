using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// La costumbre (P4a, Vida ágil): qué decisiones detienen el tiempo y cómo decide la costumbre las
    /// demás. Nunca al azar puro (ley del proyecto): primero lo que el jugador eligió él mismo la última
    /// vez que le pasó lo mismo; si nunca le pasó, según sus rasgos (la tendencia de cada opción).
    /// </summary>
    public static class HabitRules
    {
        /// <summary>
        /// Si este evento detiene el tiempo en Vida ágil: los días clave, lo que pasa una sola vez en la
        /// vida, el error que vuelve (una semilla), lo que el jugador pidió y lo que el paquete marca
        /// como "importante". El resto es rutina y lo decide la costumbre.
        /// </summary>
        public static bool StopsInAgile(EventDefinition definition, bool fromSeed) =>
            definition.KeyDay || definition.Unique || fromSeed || definition.OnRequest != null || definition.FollowsAnother || definition.Important;

        /// <summary>
        /// Si este evento, que llega solo en la semana, lo decide la costumbre del jugador. No lo decide si el
        /// jugador dijo "Decido yo desde ahora" en ese momento (idea 39) ni si pasa con alguien que marcó con
        /// estrella (idea 45).
        /// </summary>
        public static bool DecidedByHabit(World world, EventDefinition definition, Character subject, Seed? seed, int? personId = null)
        {
            // Desde los 18: mientras el simulador vive tu infancia, todo lo tuyo lo decide la costumbre (tus rasgos),
            // también los días clave y el error que vuelve. Nunca al azar puro.
            if (world.LivingChildhood && subject.Id == world.PlayerId)
            {
                return true;
            }

            if (subject.Id != world.PlayerId || world.DecideYourself.Contains(definition.Id)
                || (personId.HasValue && world.PausePeople.Contains(personId.Value)) || StopsAlways(definition, seed != null))
            {
                return false;
            }

            // "Qué te detiene el tiempo" (Configuración): lo apagado lo decide la costumbre en las dos formas de vivir.
            string? topic = MomentTopics.Of(definition);
            if (topic != null && world.QuietTopics.Contains(topic))
            {
                return true;
            }

            return world.Pace == LifePace.Agile && !definition.Important;
        }

        /// <summary>
        /// Los momentos clave, que detienen el tiempo siempre, en cualquier forma de vivir y aunque su parte de la
        /// vida esté apagada: los días clave, lo que pasa una sola vez, el error que vuelve y lo que pediste tú.
        /// </summary>
        public static bool StopsAlways(EventDefinition definition, bool fromSeed) =>
            definition.KeyDay || definition.Unique || fromSeed || definition.OnRequest != null || definition.FollowsAnother;

        /// <summary>
        /// La opción que toma la costumbre: la que el jugador eligió él mismo la última vez en este
        /// evento (si sigue disponible); si no, según sus rasgos.
        /// </summary>
        public static int Choose(World world, ContentDatabase content, PendingEvent pending)
        {
            EventRecord? last = world.EventHistory.LastOrDefault(r =>
                r.CharacterId == pending.CharacterId && r.EventId == pending.EventId && !r.ByHabit && r.ChosenOption.HasValue);
            if (last != null && pending.AvailableOptions.Contains(last.ChosenOption!.Value))
            {
                return last.ChosenOption.Value;
            }

            var random = world.Random.Fork($"costumbre.{pending.EventId}.{world.Date.TotalWeeks}");
            return new AutoDecider(content).Choose(world, pending, random);
        }
    }
}

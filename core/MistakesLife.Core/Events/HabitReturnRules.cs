using System.Linq;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// La costumbre que vuelve (idea 42 de Vida ágil): cuándo lo que repites se vuelve huella. Cuenta las
    /// veces que el personaje eligió esa opción de ese momento con esa misma persona (o sin nadie), las
    /// que eligió él y las de su costumbre: lo que haces siempre es tu costumbre, la decida quien la decida.
    /// Por eso vale igual en Vida intensa y en Vida ágil (mismo mundo, mismas leyes).
    /// </summary>
    public static class HabitReturnRules
    {
        /// <summary>Cuántas veces eligió esa opción con esa persona (contando la que se acaba de anotar).</summary>
        public static int Times(World world, string eventId, int characterId, int option, int? personId) =>
            world.EventHistory.Count(r => r.CharacterId == characterId && r.EventId == eventId && r.ChosenOption == option && r.PersonId == personId);

        /// <summary>Si con esta vez justo llega a las veces que la vuelven costumbre (pasa una sola vez).</summary>
        public static bool JustReached(World world, string eventId, int characterId, int option, int? personId, int times) =>
            Times(world, eventId, characterId, option, personId) == times;
    }
}

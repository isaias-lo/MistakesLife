using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Night;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu barrio de noche en Dónde vives (D8-E2d-4, idea 46): los robos y asaltos volviendo de noche
    /// desde tu última mudanza, leídos del diario.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Desde cuántas veces aparece el bloque (boceto F: "si te asaltan dos veces").</summary>
        public const int NightNeighborhoodMinimum = 2;

        /// <summary>Lo que te pasó volviendo que cuenta para tu barrio: que te roben o te asalten (no caerte).</summary>
        private static readonly string[] NeighborhoodKinds = { NightRules.Theft, NightRules.Theft + "_billetera", NightRules.Robbery };

        /// <summary>
        /// Tu barrio de noche, o null si desde que vives aquí te robaron o asaltaron menos de
        /// <see cref="NightNeighborhoodMinimum"/> veces volviendo de noche (o si tu país no tiene noche).
        /// </summary>
        public NightNeighborhoodView? NightNeighborhood()
        {
            World world = Session.World;
            Character player = world.Player;
            NightDefinition? night = NightRules.Of(Session.Content, player);
            if (night == null)
            {
                return null;
            }

            // Desde tu última mudanza (arriendo o casa propia): lo de antes pasó en otro barrio.
            int since = world.Journal.Where(j => j.CharacterId == player.Id
                    && (j.TextKey == ListingRules.MovedJournal || j.TextKey == HomeKeysRules.MovedJournal))
                .Select(j => j.Date.TotalWeeks).DefaultIfEmpty(int.MinValue).Max();
            List<JournalEntry> incidents = world.Journal.Where(j => j.CharacterId == player.Id && j.Date.TotalWeeks >= since
                    && IsNightStop(j.TextKey) && NeighborhoodKinds.Contains(KindOf(j.TextKey)))
                .ToList();
            if (incidents.Count < NightNeighborhoodMinimum)
            {
                return null;
            }

            JournalEntry last = incidents[incidents.Count - 1];
            string? place = NightPlaceOf(last.TextKey);
            string commune = player.Residence == null ? string.Empty : T(player.Residence.CommuneId);
            string where = commune.Length > 0 || place == null ? commune : T(place);
            string summary = Text("ui.noche.barrio.resumen", incidents.Count, WhenLabel(world.Date.TotalWeeks - last.Date.TotalWeeks).ToLowerInvariant());
            List<string> chips = incidents
                .Select(j => T("ui.noche.barrio.tipo." + KindOf(j.TextKey)) + " · " + Text("ui.edad.anos", Math.Max(0, player.AgeInYears(j.Date))))
                .ToList();

            var tips = new List<string>();

            // Volver de otra forma: la que tiene menos riesgo de robo entre las que se pagan (sin esperar en
            // la calle), con su precio de hoy, si es más segura que tu costumbre.
            NightRideDefinition? habit = NightRules.Habit(night, player);
            NightRideDefinition? safer = night.Rides.Where(r => r.Price > 0 && NightRules.CanUse(player, r))
                .OrderBy(RobberyRisk).FirstOrDefault();
            bool better = safer != null && (habit == null || RobberyRisk(safer) < RobberyRisk(habit));
            if (better)
            {
                tips.Add(Text("ui.noche.barrio.consejo.vuelta", T(safer!.Id), MoneyLabel(NightRules.PriceToday(world, player, safer))));
            }

            tips.Add(T(player.Home != null || player.Lease != null ? "ui.noche.barrio.consejo.mudarte" : "ui.noche.barrio.consejo.independizarte"));

            MomentSceneView? scene = place == null ? null : SceneOf(place, null, null);
            YearPhotoView? photo = scene == null ? null : PhotoOfScene(scene, world.Date.Year);
            return new NightNeighborhoodView(T("ui.noche.barrio.etiqueta"), where, summary, chips,
                T("ui.noche.barrio.que_hacer"), tips, photo, better ? safer!.Id : string.Empty,
                better ? Text("ui.noche.barrio.boton.vuelta", T(safer!.Id)) : string.Empty);
        }

        /// <summary>
        /// Deja esa forma de volver como tu costumbre de noche (desde tu barrio de noche): la usan las
        /// noches de tu horario y sale marcada al elegir cómo vuelves. No cobra nada ahora: cada vuelta
        /// se paga esa noche. Falso si la forma no existe en tu país o no la puedes usar.
        /// </summary>
        public bool ChooseNightRide(string rideId)
        {
            Character player = Session.World.Player;
            NightDefinition? night = NightRules.Of(Session.Content, player);
            NightRideDefinition? ride = night?.Ride(rideId);
            if (ride == null || !NightRules.CanUse(player, ride))
            {
                return false;
            }

            player.NightRide = ride.Id;
            return true;
        }

        /// <summary>Lo que arriesgas que te roben volviendo así (hurto más asalto, de country.json).</summary>
        private static double RobberyRisk(NightRideDefinition ride) =>
            (ride.Risks.TryGetValue(NightRules.Theft, out double theft) ? theft : 0)
            + (ride.Risks.TryGetValue(NightRules.Robbery, out double robbery) ? robbery : 0);

        /// <summary>
        /// Dónde pasa el momento de la noche que escribe esa línea del diario (su "lugar"), o null si
        /// ningún momento de la noche la escribe.
        /// </summary>
        private string? NightPlaceOf(string journalKey)
        {
            string effect = "diario('" + journalKey + "')";
            EventDefinition? found = Session.Content.Events.FirstOrDefault(e => e.Date == EventDefinition.NightDate && e.Place != null
                && (e.Effects.Contains(effect) || e.Options.Any(o => o.Effects.Contains(effect))));
            return found?.Place;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Night
{
    /// <summary>
    /// Reglas de la noche (D8-E2, aprobadas por Isaias el 06-12-2026): salir, volver a la casa y lo
    /// que puede pasar de vuelta. Salir hasta que cierran deja pendiente el momento "¿Cómo vuelves?"
    /// (<see cref="RideStep"/>); al elegir, se cobra la vuelta y se tira el azar de la partida con el
    /// riesgo real de esa forma de volver (<c>noche</c> de country.json). Lo que pasó queda como paso
    /// (<see cref="Incidents"/>) para vivirlo como momento la semana siguiente. Las noches del horario
    /// (<see cref="NightDefinition.Activity"/>) se vuelven con la costumbre del jugador, sin momento.
    /// </summary>
    public static class NightRules
    {
        /// <summary>Paso: tiene que elegir cómo vuelve.</summary>
        public const string RideStep = "vuelta";

        /// <summary>
        /// Paso: llegó bien a la casa y tiene la foto de la noche para subir a Instante (D8-E2d-2).
        /// Si le robaron el celular no hay foto.
        /// </summary>
        public const string PhotoStep = "foto";

        /// <summary>
        /// Cuánto respeto le pierde su jefe o jefa al ver la foto del carrete para "Todos".
        /// **Estimación** (SOURCES.md): 34 % de los empleadores reprendió o despidió a alguien por lo
        /// que subió (CareerBuilder y The Harris Poll, 2018); aquí solo baja un poco el respeto.
        /// </summary>
        public const int BossRespectLoss = 3;

        /// <summary>
        /// Cuánto respeto le pierde cada colega cuando corre el rumor de la cuenta falsa con sus fotos y no
        /// lo aclara (idea 71, D8-E2d-3b). Estimación, en SOURCES.md.
        /// </summary>
        public const int RumorRespectLoss = 4;

        public const string Theft = "hurto";
        public const string Robbery = "asalto";
        public const string Fall = "caida";
        public const string Crash = "choque";

        /// <summary>Lo que puede pasar de vuelta, en el orden en que se prueba.</summary>
        public static readonly IReadOnlyList<string> Incidents = new[] { Crash, Robbery, Theft, Fall };

        /// <summary>Movimiento de la cuenta al pagar la vuelta.</summary>
        public const string RideMovement = "movimiento.vuelta_noche";

        public static readonly string[] TextKeys = { RideMovement };

        public static NightDefinition? Of(ContentDatabase content, Character character)
        {
            if (character.Residence == null)
            {
                return null;
            }

            return content.Countries.FirstOrDefault(c => c.Id == character.Residence.CountryId)?.Night;
        }

        /// <summary>Lo que espera de su última noche (vacío si nada).</summary>
        public static string Step(Character character) => character.NightStep;

        /// <summary>Si un momento de la noche espera al jugador.</summary>
        public static bool IsDue(Character character) => character.NightStep.Length > 0;

        /// <summary>Clave del mes en <see cref="Character.NightsByMonth"/>.</summary>
        public static int MonthKey(GameDate date) => (date.Year * 12) + date.Month - 1;

        /// <summary>Noches que salió en el mes de esa fecha.</summary>
        public static int NightsInMonth(Character character, GameDate date) =>
            character.NightsByMonth.TryGetValue(MonthKey(date), out int nights) ? nights : 0;

        /// <summary>Noches de los últimos <paramref name="months"/> meses, del más antiguo al de esa fecha.</summary>
        public static IReadOnlyList<int> LastMonths(Character character, GameDate date, int months)
        {
            int last = MonthKey(date);
            return Enumerable.Range(last - months + 1, months)
                .Select(k => character.NightsByMonth.TryGetValue(k, out int n) ? n : 0)
                .ToList();
        }

        /// <summary>Suma noches afuera al mes de esa fecha. Solo guarda los últimos dos años.</summary>
        public static void AddNights(Character character, GameDate date, int nights)
        {
            if (nights <= 0)
            {
                return;
            }

            int key = MonthKey(date);
            character.NightsByMonth[key] = NightsInMonth(character, date) + nights;
            foreach (int old in character.NightsByMonth.Keys.Where(k => k <= key - 24).ToList())
            {
                character.NightsByMonth.Remove(old);
            }
        }

        /// <summary>
        /// Sale de noche: suma la noche, y si se queda hasta que cierran deja pendiente elegir cómo
        /// vuelve (el momento de la semana siguiente).
        /// </summary>
        public static void GoOut(World world, Character character, bool untilClosing)
        {
            AddNights(character, world.Date, 1);
            if (untilClosing)
            {
                character.NightStep = RideStep;
            }
        }

        /// <summary>Su forma de volver de siempre (la última que eligió, o la del país).</summary>
        public static NightRideDefinition? Habit(NightDefinition night, Character character)
        {
            NightRideDefinition? ride = night.Ride(character.NightRide);
            return ride != null && CanUse(character, ride) ? ride : night.Ride(night.DefaultRide);
        }

        /// <summary>Si puede volver así (algunas formas piden una marca, como tener auto).</summary>
        public static bool CanUse(Character character, NightRideDefinition ride) =>
            ride.RequiredFlag == null || character.HasFlag(ride.RequiredFlag);

        /// <summary>Lo que cuesta hoy volver así.</summary>
        public static decimal PriceToday(World world, Character character, NightRideDefinition ride)
        {
            CountryEconomy? economy = character.Residence == null ? null : world.EconomyOf(character.Residence.CountryId);
            return economy == null ? ride.Price : Math.Round(PayrollCalculator.ToToday(ride.Price, economy.PriceIndex));
        }

        /// <summary>
        /// Vuelve a la casa así: paga la vuelta, queda como su costumbre y se tira el azar de la noche.
        /// Lo que pasó queda como su paso (o nada). Devuelve lo que pasó (vacío si llegó bien).
        /// </summary>
        public static string ComeHome(World world, ContentDatabase content, Character character, string rideId)
        {
            NightDefinition night = Of(content, character)
                ?? throw new InvalidOperationException($"{character.Id} vive en un país sin noche (campo noche de country.json).");
            NightRideDefinition ride = night.Ride(rideId)
                ?? throw new InvalidOperationException($"La vuelta '{rideId}' no existe en la noche de su país.");
            if (!CanUse(character, ride))
            {
                throw new InvalidOperationException($"No puede volver con '{rideId}': le falta la marca '{ride.RequiredFlag}'.");
            }

            decimal price = PriceToday(world, character, ride);
            if (price > 0)
            {
                character.Move(world.Date, RideMovement, -price, ride.Id);
            }

            character.NightRide = ride.Id;
            GameRandom random = world.Random.Fork("noche." + character.Id + "." + world.Date.TotalWeeks);
            string incident = Roll(random, ride, night.LateFactor);
            character.NightStep = incident.Length == 0 && HasPhoto(world, content, character, night) ? PhotoStep : incident;
            return incident;
        }

        /// <summary>
        /// Las noches de su horario de esta semana, vueltas con su costumbre. Si le pasa algo, queda
        /// como su paso (solo si no espera otro momento de la noche).
        /// </summary>
        public static void RoutineNights(World world, ContentDatabase content, Character character, int nights)
        {
            NightDefinition? night = Of(content, character);
            if (night == null || nights <= 0)
            {
                return;
            }

            AddNights(character, world.Date, nights);
            NightRideDefinition? ride = Habit(night, character);
            if (ride == null || IsDue(character))
            {
                return;
            }

            GameRandom random = world.Random.Fork("noche.horario." + character.Id + "." + world.Date.TotalWeeks);
            for (int i = 0; i < nights; i++)
            {
                string incident = Roll(random, ride, 1);
                if (incident.Length > 0)
                {
                    character.NightStep = incident;
                    return;
                }
            }
        }

        /// <summary>Tira el azar de una noche: lo primero que pasa de <see cref="Incidents"/>, o vacío.</summary>
        public static string Roll(GameRandom random, NightRideDefinition ride, double factor)
        {
            foreach (string incident in Incidents)
            {
                if (ride.Risks.TryGetValue(incident, out double chance) && random.Chance(Math.Min(1, chance * factor)))
                {
                    return incident;
                }
            }

            return string.Empty;
        }

        /// <summary>Si al llegar bien tiene la foto de la noche para subir: el país la tiene y usa Instante.</summary>
        private static bool HasPhoto(World world, ContentDatabase content, Character character, NightDefinition night) =>
            night.Photo != null && content.InstantPhoto(night.Photo) != null && character.Phone != null
            && character.Phone.Has(Devices.InstanteSystem.AppId) && character.AgeInYears(world.Date) >= Devices.InstanteSystem.MinAge;

        /// <summary>
        /// Sube la foto de la noche a Instante, para "Todos" o solo para su gente, y termina la noche.
        /// Si es para "Todos" y pesa en una entrevista, su jefe o jefa la ve y le pierde un poco de
        /// respeto (<see cref="BossRespectLoss"/>). Devuelve quienes la vieron siendo su jefe.
        /// </summary>
        public static IReadOnlyList<Character> PostPhoto(World world, ContentDatabase content, Character character, bool isPublic)
        {
            NightDefinition night = Of(content, character) ?? throw new InvalidOperationException($"{character.Id} vive en un país sin noche.");
            InstantPhotoDefinition photo = (night.Photo == null ? null : content.InstantPhoto(night.Photo))
                ?? throw new InvalidOperationException("La noche de su país no tiene foto (campo foto en noche).");
            Devices.InstanteSystem.Post(world, character, photo.Id, isPublic);
            Finish(character);
            if (!isPublic || !photo.WeighsOnHiring)
            {
                return Array.Empty<Character>();
            }

            IReadOnlyList<Character> bosses = Bosses(world, character);
            foreach (Character boss in bosses)
            {
                RelationshipRules.Edit(world, boss, character).Respect -= BossRespectLoss;
            }

            return bosses;
        }

        /// <summary>Su jefe o jefa, si la ve en Instante (le llega lo que sube para "Todos").</summary>
        public static IReadOnlyList<Character> Bosses(World world, Character character) =>
            Devices.ChatSystem.PeopleAs(world, character, "jefe", Devices.InstanteSystem.MinAge);

        /// <summary>Terminó el momento de la noche: ya no espera nada.</summary>
        /// <summary>
        /// Idea 71: corre en la pega el rumor de la cuenta falsa con sus fotos y no lo aclara; cada colega le
        /// tiene un poco menos de respeto. Devuelve a quienes les llegó.
        /// </summary>
        public static IReadOnlyList<Character> Rumor(World world, Character character)
        {
            List<Character> colleagues = Devices.ChatSystem.PeopleAs(world, character, "colega", 0).ToList();
            foreach (Character colleague in colleagues)
            {
                RelationshipRules.Edit(world, colleague, character).Respect -= RumorRespectLoss;
            }

            return colleagues;
        }

        public static void Finish(Character character) => character.NightStep = string.Empty;

        /// <summary>
        /// Anota una denuncia que puso o dejó pasar. Queda abierta para el módulo de justicia
        /// (pedido de Isaias del 06-12-2026): aquí no tiene consecuencias propias.
        /// </summary>
        public static PoliceReport Report(World world, Character character, string kind, bool filed)
        {
            var report = new PoliceReport(kind, world.Date, filed);
            character.PoliceReports.Add(report);
            return report;
        }
    }
}

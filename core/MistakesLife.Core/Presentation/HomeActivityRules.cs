using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Qué hace cada persona de tu casa cuando la miras (D16b, idea 1 "La casa se mueve sola"). Sale de su
    /// vida, no de un dado: el jugador hace lo que puso en su horario, quien busca pega mira avisos en el
    /// celular, quien va al colegio hace tareas, quien jubiló lee. Cambia una vez al mes, para que la casa
    /// no se vea siempre igual, y no gasta azar de la partida: el mismo mes da siempre lo mismo. Es solo lo
    /// que se ve: no cambia nada de la vida de nadie.
    /// </summary>
    public static class HomeActivityRules
    {
        /// <summary>Desde esta edad se hacen tareas; antes se juega.</summary>
        public const int SchoolAge = 6;

        /// <summary>Hasta esta edad se juega en el suelo.</summary>
        public const int PlayUntil = 12;

        public const int AdultAge = 18;

        /// <summary>Cuántas personas caben en el sillón.</summary>
        public const int SofaSeats = 2;

        /// <summary>Cuántas personas caben estudiando.</summary>
        public const int StudySeats = 2;

        /// <summary>Las actividades del horario que se hacen en la casa, y cómo se ven.</summary>
        private static readonly IReadOnlyDictionary<string, HomeActivity> FromRoutine = new Dictionary<string, HomeActivity>
        {
            ["actividad.estudiar"] = HomeActivity.Study,
            ["actividad.leer"] = HomeActivity.Read,
            ["actividad.ayudar_casa"] = HomeActivity.Cook,
            ["actividad.once_mama"] = HomeActivity.Talk,
            ["actividad.celular"] = HomeActivity.Phone,
            ["actividad.tele"] = HomeActivity.WatchTv,
            ["actividad.pareja"] = HomeActivity.Talk,
            ["actividad.hijos"] = HomeActivity.Talk,
        };

        /// <summary>
        /// Lo que hace cada persona este mes, en el orden de <paramref name="people"/>. Solo se usa lo que la
        /// casa tiene: sin tele nadie ve tele, y nadie se sienta donde ya no cabe. Con
        /// <paramref name="playerRests"/> el jugador está en cama y no hace nada de su horario.
        /// </summary>
        public static IReadOnlyList<HomeActivity> For(World world, IReadOnlyList<Character> people, bool hasTv, bool hasSofa, bool hasKitchen, bool playerRests = false)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (people == null)
            {
                throw new ArgumentNullException(nameof(people));
            }

            int month = (world.Date.Year * 12) + world.Date.Month;
            var wanted = people.Select(p => playerRests && p.Id == world.PlayerId ? new List<HomeActivity> { HomeActivity.Rest } : Wishes(world, p, month)).ToList();

            // Alguien cocina: les toca por turnos a los adultos de la casa, uno cada mes. El jugador no
            // entra al turno (lo suyo lo dice su horario), salvo que viva solo y no tenga nada en él.
            if (hasKitchen)
            {
                List<int> cooks = Enumerable.Range(0, people.Count)
                    .Where(i => people[i].Id != world.PlayerId && people[i].AgeInYears(world.Date) >= AdultAge).ToList();
                bool playerCooks = Enumerable.Range(0, people.Count).Any(i => people[i].Id == world.PlayerId && wanted[i][0] == HomeActivity.Cook);
                if (cooks.Count > 0 && !playerCooks)
                {
                    wanted[cooks[month % cooks.Count]].Insert(0, HomeActivity.Cook);
                }
            }

            var room = new Dictionary<HomeActivity, int>
            {
                [HomeActivity.Cook] = hasKitchen ? 1 : 0,
                [HomeActivity.WatchTv] = hasTv && hasSofa ? SofaSeats : 0,
                [HomeActivity.Read] = 1,
                [HomeActivity.Study] = StudySeats,
                // Para conversar hace falta alguien más.
                [HomeActivity.Talk] = people.Count > 1 ? people.Count : 0,
            };

            var result = new List<HomeActivity>();
            foreach (List<HomeActivity> wishes in wanted)
            {
                HomeActivity chosen = HomeActivity.Around;
                foreach (HomeActivity wish in wishes)
                {
                    if (!room.TryGetValue(wish, out int left))
                    {
                        chosen = wish;
                        break;
                    }

                    if (left > 0)
                    {
                        room[wish] = left - 1;
                        chosen = wish;
                        break;
                    }
                }

                result.Add(chosen);
            }

            return result;
        }

        /// <summary>Lo que esa persona haría, de lo que más le toca este mes a lo que menos.</summary>
        private static List<HomeActivity> Wishes(World world, Character person, int month)
        {
            int age = person.AgeInYears(world.Date);
            if (age < SchoolAge)
            {
                return new List<HomeActivity> { HomeActivity.Play };
            }

            if (person.Id == world.PlayerId)
            {
                // Lo que puso en su horario, por turnos según cuántas veces a la semana lo hace.
                List<HomeActivity> own = (person.Routine?.Slots ?? Array.Empty<string?>())
                    .Where(slot => slot != null && FromRoutine.ContainsKey(slot))
                    .Select(slot => FromRoutine[slot!])
                    .ToList();
                List<HomeActivity> wishes = Turned(own, month);
                wishes.Add(age >= AdultAge ? HomeActivity.Cook : HomeActivity.Talk);
                return wishes;
            }

            if (age < AdultAge)
            {
                return Turned(age <= PlayUntil
                    ? new[] { HomeActivity.Study, HomeActivity.Play }
                    : new[] { HomeActivity.Study, HomeActivity.Phone, HomeActivity.WatchTv }, month + person.Id);
            }

            if (person.Studies != null || person.WorkStatus == WorkStatus.Studying)
            {
                return Turned(new[] { HomeActivity.Study, HomeActivity.Phone }, month + person.Id);
            }

            if (person.Job == null && person.WorkStatus == WorkStatus.Unemployed)
            {
                // Mira avisos de trabajo.
                return new List<HomeActivity> { HomeActivity.Phone };
            }

            if (person.Job == null && person.WorkStatus == WorkStatus.Retired)
            {
                return Turned(new[] { HomeActivity.Read, HomeActivity.WatchTv, HomeActivity.Talk }, month + person.Id);
            }

            return Turned(new[] { HomeActivity.WatchTv, HomeActivity.Talk, HomeActivity.Phone, HomeActivity.Read }, month + person.Id);
        }

        /// <summary>La misma lista, partiendo por la que toca en este turno.</summary>
        private static List<HomeActivity> Turned(IReadOnlyList<HomeActivity> all, int turn) =>
            Enumerable.Range(0, all.Count).Select(i => all[(turn + i) % all.Count]).ToList();
    }
}

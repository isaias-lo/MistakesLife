using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Dónde atenderse (D8-1b): los lugares de salud del país (el Cesfam, una consulta particular),
    /// sus médicos, que son personas del mundo con nombre, y las horas médicas. Pedir una hora gasta
    /// una tarde libre; el día de la hora llega el momento de la consulta con ese médico, y ahí se paga
    /// lo que cobra con tu previsión. Quien te atiende varias veces es tu médico de cabecera.
    /// </summary>
    public static class HealthPlaceRules
    {
        /// <summary>Lo que se anota en las tardes del mes al pedir una hora.</summary>
        public const string BookKey = "accion.salud.pedir_hora";

        /// <summary>Edad del médico más joven y del mayor que te puede tocar.</summary>
        public const int MinDoctorAge = 28;

        public const int MaxDoctorAge = 66;

        /// <summary>Desde qué edad se piden horas uno mismo (antes, te llevan tus papás).</summary>
        public const int MinAge = 18;

        /// <summary>Con cuántas consultas con la misma persona es tu médico de cabecera.</summary>
        public const int FamilyDoctorVisits = 3;

        /// <summary>Cuántas semanas después del día de la hora se pierde si la consulta no llegó.</summary>
        public const int MissedWeeks = 3;

        /// <summary>La marca de quien ocupa un puesto de médico en un lugar, para esa persona que se juega.</summary>
        public static string Flag(Character player, string placeId, int slot) =>
            "medico_de." + player.Id.ToString(CultureInfo.InvariantCulture) + "." + placeId + "." + slot.ToString(CultureInfo.InvariantCulture);

        /// <summary>Si esa persona es médico de alguien (no busca otra pega).</summary>
        public static bool IsDoctor(Character person) => person.Flags.Any(f => f.StartsWith("medico_de.", StringComparison.Ordinal));

        /// <summary>Los lugares de salud de su país, en el orden del paquete.</summary>
        public static IReadOnlyList<HealthPlaceDefinition> Places(ContentDatabase content, Character character) =>
            character.Residence == null
                ? Array.Empty<HealthPlaceDefinition>()
                : content.HealthPlaces.Where(p => p.CountryId == character.Residence.CountryId).ToList();

        /// <summary>Si puede atenderse ahí con su previsión (al Cesfam solo va quien está en la pública).</summary>
        public static bool CanUse(ContentDatabase content, Character character, HealthPlaceDefinition place)
        {
            HealthCareDefinition? rules = HealthCareRules.RulesFor(content, character);
            HealthCareServiceDefinition? service = rules?.Service(place.Service);
            return rules != null && service != null && HealthCareRules.CanUse(rules, character, service);
        }

        /// <summary>El médico vivo de ese puesto, o null si todavía no lo conoce (o murió).</summary>
        public static Character? DoctorAt(World world, Character player, string placeId, int slot)
        {
            string flag = Flag(player, placeId, slot);
            return world.Characters.FirstOrDefault(c => c.IsAlive && c.HasFlag(flag));
        }

        /// <summary>
        /// Entra al lugar: conoce a sus médicos (los que faltan nacen ahora, de su ciudad, con nombre).
        /// Solo para quien se juega.
        /// </summary>
        public static IReadOnlyList<Character> Enter(World world, ContentDatabase content, Character player, string placeId)
        {
            HealthPlaceDefinition place = Place(content, player, placeId);
            var doctors = new List<Character>();
            for (int slot = 0; slot < place.Doctors.Count; slot++)
            {
                doctors.Add(DoctorAt(world, player, placeId, slot) ?? NewDoctor(world, content, player, place, slot));
            }

            return doctors;
        }

        /// <summary>
        /// Lo que paga por una consulta con el médico de ese puesto, en dinero de los paquetes: con plan
        /// privado, su precio menos lo que cubre el plan; en la pública con ingresos, el bono de su nivel;
        /// sin ingresos, el precio entero (la red pública es gratis).
        /// </summary>
        public static decimal Copay(World world, ContentDatabase content, Character character, HealthPlaceDefinition place, int slot)
        {
            HealthCareDefinition rules = HealthCareRules.RulesFor(content, character)
                ?? throw new InvalidOperationException("Su país no tiene sistema de salud (economia.salud).");
            HealthCareServiceDefinition service = rules.Service(place.Service)
                ?? throw new InvalidOperationException($"El país no tiene la atención {place.Service}.");
            HealthDoctorDefinition doctor = place.Doctors[slot];
            var priced = new HealthCareServiceDefinition
            {
                Id = service.Id,
                Price = doctor.Price ?? service.Price,
                PublicCopay = doctor.PublicCopay ?? service.PublicCopay,
                PublicOnly = service.PublicOnly,
            };
            double index = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal minimum = content.GetCountry(character.Residence.CountryId).Economy?.Salaries?.Minimum ?? 0;
            return HealthCareRules.Copay(rules, character, priced, minimum, index);
        }

        /// <summary>
        /// Pide una hora con ese médico: gasta una tarde libre de este mes y la consulta queda para
        /// dentro de las semanas de espera del lugar. Es un error si ya tiene una hora, si no le quedan
        /// tardes o si su previsión no le deja atenderse ahí.
        /// </summary>
        public static void Book(World world, ContentDatabase content, Character player, string placeId, int doctorId)
        {
            HealthPlaceDefinition place = Place(content, player, placeId);
            if (player.Appointment != null)
            {
                throw new InvalidOperationException("Ya tiene una hora médica pedida.");
            }

            if (!CanUse(content, player, place))
            {
                throw new InvalidOperationException($"Su previsión no le deja atenderse en {placeId}.");
            }

            int slot = SlotOf(world, player, place, doctorId);
            if (slot < 0)
            {
                throw new InvalidOperationException($"#{doctorId} no atiende en {placeId}.");
            }

            if (FreeTimeRules.Left(world, content, player) < 1)
            {
                throw new InvalidOperationException("No le quedan tardes libres este mes para pedir hora.");
            }

            FreeTimeRules.Spend(world, player, 1, BookKey);
            player.Appointment = new MedicalVisit(world.Date.AddWeeks(place.WaitWeeks), placeId, doctorId);
        }

        /// <summary>Si su hora médica es esta semana (o ya pasó y todavía no se atiende).</summary>
        public static bool IsDue(World world, Character character) =>
            character.Appointment != null && character.Appointment.Date.TotalWeeks <= world.Date.TotalWeeks;

        /// <summary>
        /// Se atiende en su hora: paga lo que cobra ese médico con su previsión (queda en la cartola
        /// del mes) y la consulta queda anotada. Si el médico ya no está, la hora se pierde sin pagar.
        /// </summary>
        public static void Attend(World world, ContentDatabase content, Character player)
        {
            MedicalVisit visit = player.Appointment ?? throw new InvalidOperationException("No tiene hora médica.");
            player.Appointment = null;
            HealthPlaceDefinition place = Place(content, player, visit.PlaceId);
            int slot = SlotOf(world, player, place, visit.DoctorId);
            if (slot < 0)
            {
                return;
            }

            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal paid = PayrollCalculator.ToToday(Copay(world, content, player, place, slot), index);
            player.LastHealthCareDate = world.Date;
            if (paid > 0)
            {
                player.Move(world.Date, place.Service, -paid);
                player.LastExpenses = player.LastExpenses.Concat(new[] { new PayslipLine(place.Service, paid) }).ToList();
            }

            player.MedicalVisits.Add(new MedicalVisit(world.Date, visit.PlaceId, visit.DoctorId));
            // Si arrastraba algo sin tratar, esta persona le pone nombre.
            UntreatedRules.Treat(world, content, player, world.GetCharacter(visit.DoctorId), visit.PlaceId);
        }

        /// <summary>Cuántas veces lo ha atendido esa persona.</summary>
        public static int VisitsWith(Character player, int doctorId) => player.MedicalVisits.Count(v => v.DoctorId == doctorId);

        /// <summary>
        /// Sus médicos para los momentos y Mensajito: primero el de su hora de esta semana; si no
        /// tiene, los que ya lo atendieron, el de más consultas primero.
        /// </summary>
        public static IReadOnlyList<Character> Doctors(World world, Character player)
        {
            var ids = new List<int>();
            if (IsDue(world, player))
            {
                ids.Add(player.Appointment!.DoctorId);
            }
            else
            {
                ids.AddRange(player.MedicalVisits.GroupBy(v => v.DoctorId).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key));
            }

            var people = new List<Character>();
            foreach (int id in ids)
            {
                if (world.TryGetCharacter(id, out Character? doctor) && doctor.IsAlive)
                {
                    people.Add(doctor);
                }
            }

            return people;
        }

        private static HealthPlaceDefinition Place(ContentDatabase content, Character player, string placeId) =>
            Places(content, player).FirstOrDefault(p => p.Id == placeId)
                ?? throw new InvalidOperationException($"En su país no existe el lugar de salud {placeId}.");

        private static int SlotOf(World world, Character player, HealthPlaceDefinition place, int doctorId)
        {
            for (int slot = 0; slot < place.Doctors.Count; slot++)
            {
                if (DoctorAt(world, player, place.Id, slot)?.Id == doctorId)
                {
                    return slot;
                }
            }

            return -1;
        }

        private static Character NewDoctor(World world, ContentDatabase content, Character player, HealthPlaceDefinition place, int slot)
        {
            CountryDefinition country = content.GetCountry(player.Residence!.CountryId);
            GameRandom random = world.Random.Fork($"salud.medico.{player.Id}.{place.Id}.{slot}.{world.Date.TotalWeeks}");
            Sex sex = WorldFactory.RandomSex(random);
            int age = random.NextInt(MinDoctorAge, MaxDoctorAge + 1);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character doctor = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            doctor.Residence = player.Residence;
            Diversity.AssignAtBirth(doctor, country, random);
            doctor.SetFlag(Flag(player, place.Id, slot));
            world.AddCharacter(doctor);
            RelationshipRules.SetBond(world, player, doctor, RelationshipBond.None);
            return doctor;
        }
    }
}

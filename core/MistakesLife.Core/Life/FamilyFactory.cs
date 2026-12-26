using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Crea a las personas nuevas que llegan a la vida de un personaje: su pareja,
    /// sus hijos, sus amigos, colegas y rivales. Los nombres salen del paquete de su país. Todo el azar sale
    /// del generador de la partida, así que la misma vida da la misma familia.
    /// </summary>
    public static class FamilyFactory
    {
        /// <summary>Edad mínima de una pareja creada por el juego.</summary>
        public const int MinPartnerAge = 18;

        /// <summary>Edad máxima del niño o niña que llega en adopción (en Chile, casi siempre pequeños).</summary>
        public const int MaxAdoptedChildAge = 5;

        /// <summary>Edad máxima con que una persona no jugada adopta.</summary>
        public const int MaxAdoptionAge = 50;

        /// <summary>
        /// Crea una pareja para <paramref name="person"/>, de edad parecida y del
        /// mismo lugar, y los une. El género de la pareja sale de la orientación
        /// de la persona (ver <see cref="Diversity.PartnerGender"/>), salvo que un
        /// evento lo pida con <paramref name="gender"/>. La pareja es cis y su
        /// orientación calza con la persona.
        /// </summary>
        public static Character CreatePartner(World world, ContentDatabase content, Character person, Gender? gender = null)
        {
            Check(world, content, person);
            if (person.PartnerId.HasValue)
            {
                throw new InvalidOperationException($"{person} ya tiene pareja.");
            }

            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = RandomFor(world, person, "pareja");
            Gender partnerGender = gender ?? Diversity.PartnerGender(person, random);
            Sex sex = partnerGender == Gender.Female ? Sex.Female
                : partnerGender == Gender.Male ? Sex.Male
                : WorldFactory.RandomSex(random.Fork("pareja.sexo"));
            int age = Math.Max(MinPartnerAge, person.AgeInYears(world.Date) + random.NextInt(-4, 5));
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));

            Character partner = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            partner.Residence = person.Residence;
            partner.HouseholdLevel = person.HouseholdLevel;
            partner.Gender = partnerGender;
            partner.GenderIdentity = partnerGender;
            Diversity.AssignToPartner(partner, person, country, random);
            world.AddCharacter(partner);

            person.PartnerId = partner.Id;
            partner.PartnerId = person.Id;
            return partner;
        }

        /// <summary>
        /// Termina la pareja de <paramref name="person"/>. La otra persona sigue en
        /// el mundo. Si se separan (<paramref name="breakUp"/>), quedan como ex y
        /// guardan lo que sentían; si termina porque uno murió, no.
        /// </summary>
        public static void EndPartnership(World world, Character person, bool breakUp = true)
        {
            if (!person.PartnerId.HasValue)
            {
                throw new InvalidOperationException($"{person} no tiene pareja.");
            }

            if (breakUp && world.TryGetCharacter(person.PartnerId.Value, out Character? partner) && partner.PartnerId == person.Id)
            {
                // Lo que sentían como pareja se guarda antes de separarse: queda como ex.
                RelationshipRules.Edit(world, person, partner);
                RelationshipRules.Edit(world, partner, person);
                partner.PartnerId = null;
                person.PartnerId = null;
                CoupleRules.Clear(person);
                CoupleRules.Clear(partner);
                RelationshipRules.SetBond(world, person, partner, RelationshipBond.Ex);
                return;
            }

            if (world.TryGetCharacter(person.PartnerId.Value, out Character? other) && other.PartnerId == person.Id)
            {
                other.PartnerId = null;
                CoupleRules.Clear(other);
                // Si terminó porque uno murió, el otro enviudó (aunque no estuvieran casados).
                if (!person.IsAlive)
                {
                    other.LatePartnerId = person.Id;
                }
                else if (!other.IsAlive)
                {
                    person.LatePartnerId = other.Id;
                }
            }

            person.PartnerId = null;
            CoupleRules.Clear(person);
        }

        /// <summary>Diferencia máxima de edad (en años) con alguien que se conoce en el colegio.</summary>
        public const int MaxSchoolAgeGap = 1;

        /// <summary>Diferencia máxima de edad (en años) con alguien que se conoce de adulto.</summary>
        public const int MaxAdultAgeGap = 8;

        /// <summary>
        /// Llega a la vida de <paramref name="person"/> alguien nuevo: un amigo, un
        /// colega o un rival, del mismo lugar y de edad parecida (casi la misma en
        /// el colegio; hasta <see cref="MaxAdultAgeGap"/> años de diferencia de
        /// adulto). Queda con ese lazo en ambos sentidos. Si va a un curso, el amigo
        /// o rival es un compañero de su curso con quien todavía no tenía lazo.
        /// </summary>
        public static Character CreateAcquaintance(World world, ContentDatabase content, Character person, RelationshipBond bond)
        {
            Check(world, content, person);
            if (bond != RelationshipBond.Friend && bond != RelationshipBond.Colleague && bond != RelationshipBond.Rival)
            {
                throw new ArgumentOutOfRangeException(nameof(bond), bond, "Solo se conoce a un amigo, un colega o un rival.");
            }

            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = RandomFor(world, person, "conocido");

            // En el colegio, a quien conoces es a alguien de tu curso, no a un desconocido.
            if (bond != RelationshipBond.Colleague && Education.SchoolRules.UnboundClassmate(world, person, random) is Character mate)
            {
                RelationshipRules.SetBond(world, person, mate, bond);
                RelationshipRules.AtLeastAsClose(world, person, mate, bond);
                RelationshipRules.AtLeastAsClose(world, mate, person, bond);
                return mate;
            }

            Sex sex = WorldFactory.RandomSex(random);
            int personAge = person.AgeInYears(world.Date);
            int gap = personAge < 18 ? MaxSchoolAgeGap : MaxAdultAgeGap;
            int age = Math.Max(0, personAge + random.NextInt(-gap, gap + 1));
            if (personAge >= 18)
            {
                age = Math.Max(18, age);
            }

            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character other = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            other.Residence = person.Residence;
            other.HouseholdLevel = Math.Max(0, Math.Min(100, person.HouseholdLevel + random.NextInt(-15, 16)));
            Diversity.AssignAtBirth(other, country, random);
            world.AddCharacter(other);

            RelationshipRules.SetBond(world, person, other, bond);
            return other;
        }

        /// <summary>
        /// Alguien que no conoces y que te escribe por tu aviso de "busco roomie" (D7a-2b): mayor de
        /// edad y de edad parecida, que vive en tu ciudad, con su propia personalidad, en lo que anda
        /// la gente de su edad en el país (trabaja, estudia, busca pega) y, con la parte real de
        /// adultos morosos, en DICOM. Queda como conocido, sin lazo.
        /// </summary>
        public static Character CreateRoommateApplicant(World world, ContentDatabase content, Character person, int index)
        {
            Check(world, content, person);
            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = world.Random.Fork($"familia.roomie_aviso.{person.Id}.{world.Date.TotalWeeks}.{index}");
            Sex sex = WorldFactory.RandomSex(random);
            int age = Math.Max(18, person.AgeInYears(world.Date) + random.NextInt(-MaxAdultAgeGap, MaxAdultAgeGap + 1));
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character other = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            other.Residence = person.Residence;
            other.HouseholdLevel = Math.Max(0, Math.Min(100, person.HouseholdLevel + random.NextInt(-15, 16)));
            Diversity.AssignAtBirth(other, country, random);
            other.Delinquent = random.Chance(country.Economy?.Housing?.Terms?.DelinquencyRate ?? 0);
            world.AddCharacter(other);
            if (country.PeopleWork != null)
            {
                PeopleWorkSystem.Look(world, content, country.PeopleWork, other, age, random);
            }

            RelationshipRules.SetBond(world, person, other, RelationshipBond.None);
            return other;
        }

        /// <summary>
        /// Alguien que postula a arrendar tu casa (D7b-3b): un adulto de la edad de quienes arriendan
        /// (edad_postulantes), de tu ciudad, con su propia personalidad, en lo que anda la gente de su edad
        /// en el país y, con la parte real de adultos morosos, con deudas morosas. Queda como conocido.
        /// </summary>
        public static Character CreateTenantApplicant(World world, ContentDatabase content, Character person, int index)
        {
            Check(world, content, person);
            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = world.Random.Fork($"familia.arrendatario.{person.Id}.{world.Date.TotalWeeks}.{index}");
            System.Collections.Generic.List<int> ages = country.Economy?.Housing?.Purchase?.Rental?.ApplicantAges ?? new System.Collections.Generic.List<int> { 24, 60 };
            int min = ages.Count > 0 ? Math.Max(18, ages[0]) : 24;
            int max = ages.Count > 1 ? Math.Max(min, ages[1]) : 60;
            Sex sex = WorldFactory.RandomSex(random);
            int age = random.NextInt(min, max + 1);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character other = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            other.Residence = person.Residence;
            other.HouseholdLevel = Math.Max(0, Math.Min(100, person.HouseholdLevel + random.NextInt(-15, 16)));
            Diversity.AssignAtBirth(other, country, random);
            other.Delinquent = random.Chance(country.Economy?.Housing?.Terms?.DelinquencyRate ?? 0);
            world.AddCharacter(other);
            if (country.PeopleWork != null)
            {
                PeopleWorkSystem.Look(world, content, country.PeopleWork, other, age, random);
            }

            RelationshipRules.SetBond(world, person, other, RelationshipBond.None);
            return other;
        }

        /// <summary>
        /// Alguien que trabaja en un trámite de <paramref name="person"/> (D7b-3d): quien llama de cobranza del
        /// banco o el receptor judicial. Un adulto de su país, de una edad entre <paramref name="ages"/>, que
        /// queda como conocido, sin lazo. <paramref name="purpose"/> separa el azar de cada uno.
        /// </summary>
        public static Character CreateOfficial(World world, ContentDatabase content, Character person, string purpose, System.Collections.Generic.IReadOnlyList<int> ages)
        {
            Check(world, content, person);
            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = world.Random.Fork($"familia.funcionario.{purpose}.{person.Id}.{world.Date.TotalWeeks}");
            int min = ages.Count > 0 ? Math.Max(18, ages[0]) : 25;
            int max = ages.Count > 1 ? Math.Max(min, ages[1]) : 60;
            Sex sex = WorldFactory.RandomSex(random);
            int age = random.NextInt(min, max + 1);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character other = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            other.Residence = person.Residence;
            other.HouseholdLevel = Math.Max(0, Math.Min(100, 50 + random.NextInt(-15, 16)));
            Diversity.AssignAtBirth(other, country, random);
            world.AddCharacter(other);
            RelationshipRules.SetBond(world, person, other, RelationshipBond.None);
            return other;
        }

        /// <summary>
        /// Alguien que vive al lado de <paramref name="person"/> (D7a-5c): un adulto de cualquier edad,
        /// de su misma comuna y con un hogar del nivel de esa comuna, en lo que anda la gente de su
        /// edad en el país. Queda como conocido, sin lazo.
        /// </summary>
        public static Character CreateNeighbor(World world, ContentDatabase content, Character person, CommuneDefinition? commune, int index)
        {
            Check(world, content, person);
            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = world.Random.Fork($"familia.vecino.{person.Id}.{world.Date.TotalWeeks}.{index}");
            Sex sex = WorldFactory.RandomSex(random);
            int age = random.NextInt(Economy.NeighborRules.MinAge, Economy.NeighborRules.MaxAge + 1);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character other = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            other.Residence = person.Residence;
            int min = commune?.HouseholdLevelMin ?? 0;
            int max = Math.Max(min, commune?.HouseholdLevelMax ?? 100);
            other.HouseholdLevel = Math.Max(0, Math.Min(100, random.NextInt(min, max + 1)));
            Diversity.AssignAtBirth(other, country, random);
            world.AddCharacter(other);
            if (country.PeopleWork != null)
            {
                PeopleWorkSystem.Look(world, content, country.PeopleWork, other, age, random);
            }

            RelationshipRules.SetBond(world, person, other, RelationshipBond.None);
            return other;
        }

        /// <summary>Diferencia máxima de edad (en años) con alguien nuevo que se conoce de adulto en un lugar de su horario.</summary>
        public const int MaxStrangerAgeGap = 6;

        /// <summary>
        /// Alguien nuevo que <paramref name="person"/> conoce en un lugar real de su horario (un
        /// carrete, el gimnasio, la pega) y que le podría gustar (D4d1): de un género que calza con su
        /// orientación, de edad parecida (menor de edad con menor de edad) y sin pareja. Queda como
        /// conocido (sin lazo), con lo que sienten dos desconocidos; de ahí avanza el jugador.
        /// </summary>
        public static Character CreateStranger(World world, ContentDatabase content, Character person)
        {
            Check(world, content, person);
            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = RandomFor(world, person, "alguien_nuevo");
            Gender gender = Diversity.PartnerGender(person, random);
            Sex sex = gender == Gender.Female ? Sex.Female
                : gender == Gender.Male ? Sex.Male
                : WorldFactory.RandomSex(random.Fork("alguien_nuevo.sexo"));
            int personAge = person.AgeInYears(world.Date);
            int age = personAge < 18
                ? Math.Max(CoupleRules.MinAge, Math.Min(17, personAge + random.NextInt(-1, 2)))
                : Math.Max(18, personAge + random.NextInt(-MaxStrangerAgeGap, MaxStrangerAgeGap + 1));
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character other = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            other.Residence = person.Residence;
            other.HouseholdLevel = Math.Max(0, Math.Min(100, person.HouseholdLevel + random.NextInt(-15, 16)));
            other.Gender = gender;
            other.GenderIdentity = gender;
            Diversity.AssignToPartner(other, person, country, random);
            world.AddCharacter(other);

            RelationshipRules.SetBond(world, person, other, RelationshipBond.None);
            return other;
        }

        /// <summary>
        /// Nace un hijo de <paramref name="parent"/> y de su pareja (si tiene).
        /// Lleva el primer apellido del padre y luego el de la madre; con un solo
        /// padre o madre, sus dos apellidos. Su personalidad es mitad herencia y
        /// mitad propia (ver <see cref="Personality.Inherit"/>).
        /// </summary>
        public static Character CreateChild(World world, ContentDatabase content, Character parent) => CreateChild(world, content, parent, null);

        /// <summary>
        /// Igual, pero con la otra mamá o papá dada (D8-5a: si se separaron durante el embarazo, la guagua es de
        /// quien la esperaba, no de la pareja nueva). Sin <paramref name="otherParent"/>, es la pareja viva.
        /// </summary>
        public static Character CreateChild(World world, ContentDatabase content, Character parent, Character? otherParent, bool motherFirst = false)
        {
            Check(world, content, parent);
            Character? other = otherParent;
            if (other == null && parent.PartnerId.HasValue && world.TryGetCharacter(parent.PartnerId.Value, out Character? partner) && partner.IsAlive)
            {
                other = partner;
            }

            Character? mother = parent.Sex == Sex.Female ? parent : other?.Sex == Sex.Female ? other : null;
            Character? father = parent.Sex == Sex.Male ? parent : other?.Sex == Sex.Male ? other : null;
            // Dos del mismo sexo (D8-5b-2, dos mamás con donante): quien la tuvo es la mamá y la otra, su segunda mamá.
            Character? second = other != null && other.Sex == parent.Sex ? other : null;

            CountryDefinition country = content.GetCountry(parent.Residence!.CountryId);
            GameRandom random = RandomFor(world, parent, "hijo");
            Sex sex = WorldFactory.RandomSex(random);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = second != null
                ? (motherFirst ? WorldFactory.Surnames(country, FirstSurname(parent), FirstSurname(second)) : WorldFactory.Surnames(country, FirstSurname(second), FirstSurname(parent)))
                : ChildSurnames(country, father, mother, parent, motherFirst);
            Personality personality = Personality.Inherit(parent.Personality, other?.Personality, random);

            Character child = WorldFactory.NewPerson(world, random, firstName, lastName, sex, world.Date, personality);
            child.MotherId = mother?.Id;
            child.FatherId = father?.Id;
            child.SecondParentId = second?.Id;
            child.Residence = parent.Residence;
            child.HouseholdLevel = parent.HouseholdLevel;
            Diversity.AssignAtBirth(child, country, random);
            world.AddCharacter(child);
            return child;
        }

        /// <summary>
        /// Llega por adopción un niño o niña (de 0 a <see cref="MaxAdoptedChildAge"/>
        /// años) a la familia de <paramref name="parent"/> y su pareja, si tiene.
        /// Sus padres biológicos no están en el mundo y su personalidad es propia.
        /// Lleva el primer apellido de quien adopta y luego el de su pareja.
        /// </summary>
        public static Character Adopt(World world, ContentDatabase content, Character parent)
        {
            Check(world, content, parent);
            Character? other = null;
            if (parent.PartnerId.HasValue && world.TryGetCharacter(parent.PartnerId.Value, out Character? partner) && partner.IsAlive)
            {
                other = partner;
            }

            CountryDefinition country = content.GetCountry(parent.Residence!.CountryId);
            GameRandom random = RandomFor(world, parent, "adopcion");
            Sex sex = WorldFactory.RandomSex(random);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = other == null ? parent.LastName : WorldFactory.Surnames(country, FirstSurname(parent), FirstSurname(other));
            GameDate birth = WorldFactory.BirthDateForAge(world.Date, random.NextInt(0, MaxAdoptedChildAge + 1), random);

            Character child = WorldFactory.NewPerson(world, random, firstName, lastName, sex, birth);
            child.Adopted = true;
            foreach (Character adoptive in other == null ? new[] { parent } : new[] { parent, other })
            {
                AddParent(child, adoptive);
            }

            child.Residence = parent.Residence;
            child.HouseholdLevel = parent.HouseholdLevel;
            Diversity.AssignAtBirth(child, country, random);
            world.AddCharacter(child);
            return child;
        }

        /// <summary>Pone a la persona como madre o padre según su género; si ese lugar ya está, como segunda madre o padre.</summary>
        private static void AddParent(Character child, Character parent)
        {
            if (parent.Gender == Gender.Female && !child.MotherId.HasValue)
            {
                child.MotherId = parent.Id;
            }
            else if (parent.Gender == Gender.Male && !child.FatherId.HasValue)
            {
                child.FatherId = parent.Id;
            }
            else if (parent.Gender == Gender.NonBinary && !child.MotherId.HasValue && !child.FatherId.HasValue)
            {
                child.FatherId = parent.Id;
            }
            else
            {
                child.SecondParentId = parent.Id;
            }
        }

        /// <summary>
        /// Elige un nombre de pila nuevo del país, acorde al género con que vive
        /// (para no binario, de cualquiera de las dos listas). Se usa, por
        /// ejemplo, al cambiar el nombre registral.
        /// </summary>
        public static void ChangeFirstName(World world, ContentDatabase content, Character person)
        {
            Check(world, content, person);
            CountryDefinition country = content.GetCountry(person.Residence!.CountryId);
            GameRandom random = RandomFor(world, person, "nombre");
            bool female = person.Gender == Gender.Female || (person.Gender == Gender.NonBinary && random.Chance(0.5));
            IReadOnlyList<string> names = (female ? country.Names.Female : country.Names.Male).Where(n => n != person.FirstName).ToList();
            person.ChangeFirstName(random.Pick(names));
        }

        private static string ChildSurnames(CountryDefinition country, Character? father, Character? mother, Character parent, bool motherFirst)
        {
            if (father != null && mother != null)
            {
                // Con los dos, el orden lo eligen ellos (Ley 21.334 en Chile; CCyC art. 64 en Argentina).
                return motherFirst
                    ? WorldFactory.Surnames(country, FirstSurname(mother), FirstSurname(father))
                    : WorldFactory.Surnames(country, FirstSurname(father), FirstSurname(mother));
            }

            // Un solo padre o madre conocido: el hijo lleva sus apellidos.
            return parent.LastName;
        }

        private static string FirstSurname(Character person) => person.LastName.Split(' ')[0];

        private static void Check(World world, ContentDatabase content, Character person)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (person == null)
            {
                throw new ArgumentNullException(nameof(person));
            }

            if (person.Residence == null)
            {
                throw new InvalidOperationException($"{person} no vive en ningún país: no se puede crear su familia.");
            }
        }

        /// <summary>Azar propio para cada persona nueva: depende de la partida, la fecha y quién es.</summary>
        private static GameRandom RandomFor(World world, Character person, string what) =>
            world.Random.Fork($"familia.{what}.{person.Id}.{world.Date.TotalWeeks}.{world.Characters.Count}");
    }
}

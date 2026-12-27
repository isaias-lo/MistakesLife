using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// El nombre de la guagua, entre los dos (D8-5c-2, boceto K e idea 85): el jugador propone o tira el dado, su
    /// pareja dice si le gusta y propone el suyo. Si no se ponen de acuerdo, alguien cede, y eso se recuerda.
    /// Mientras no la inscriban, la guagua lleva el nombre con que nació.
    /// </summary>
    public static class ChildNameRules
    {
        /// <summary>La marca (en la guagua) de que ya la inscribieron con su nombre.</summary>
        public const string RegisteredFlag = "nombre.inscrito";

        /// <summary>Diario: el nombre les gustó a los dos, le puso el que quería su pareja, le puso el suyo igual, o lo eligió sin pareja.</summary>
        public const string AgreedJournal = "diario.nombre_hijo.acuerdo";
        public const string YieldedJournal = "diario.nombre_hijo.cediste";
        public const string InsistedJournal = "diario.nombre_hijo.insististe";
        public const string AloneJournal = "diario.nombre_hijo.a_solas";

        /// <summary>Las líneas del diario que anota el núcleo al inscribir (los mensajes de tu gente las escuchan).</summary>
        public static readonly string[] JournalKeys = { AgreedJournal, YieldedJournal, InsistedJournal, AloneJournal };

        // Lo que cambia con su pareja (estimaciones de equilibrio, no datos).
        private const int AgreedAffection = 2;
        private const int YieldedAffection = 4;
        private const int InsistedAffection = -4;
        private const int InsistedResentment = 6;

        /// <summary>La guagua del jugador que falta inscribir (en sus primeras semanas), o null.</summary>
        public static Character? Newborn(World world, Character player) =>
            world.ChildrenOf(player.Id)
                .Where(c => c.IsAlive && !c.Adopted && !c.HasFlag(RegisteredFlag) && c.AgeInWeeks(world.Date) <= FertilityRules.NamingWeeks)
                .OrderBy(c => c.Id)
                .FirstOrDefault();

        /// <summary>Con quién se elige: su otra mamá o papá, si hoy es la pareja del jugador; si no, null (elige solo).</summary>
        public static Character? Partner(World world, Character player, Character child)
        {
            Character? partner = FertilityRules.Partner(world, player);
            return partner != null && world.ChildrenOf(partner.Id).Any(c => c.Id == child.Id) ? partner : null;
        }

        /// <summary>El nombre que propone su pareja: siempre el mismo para esa guagua.</summary>
        public static string PartnerProposal(ContentDatabase content, Character partner, Character child)
        {
            IReadOnlyList<string> names = Names(content, child);
            return names[Pick("nombre.propone." + partner.Id + "." + child.Id, names.Count)];
        }

        /// <summary>
        /// Los nombres para elegir, en un orden propio de esa guagua (el dado los va mostrando): los del país donde
        /// nació, sin los de sus hermanos vivos ni el que propone su pareja.
        /// </summary>
        public static IReadOnlyList<string> Suggestions(World world, ContentDatabase content, Character player, Character child)
        {
            Character? partner = Partner(world, player, child);
            var taken = new HashSet<string>(world.ChildrenOf(player.Id).Where(c => c.IsAlive && c.Id != child.Id).Select(c => c.FirstName), StringComparer.OrdinalIgnoreCase);
            if (partner != null)
            {
                taken.Add(PartnerProposal(content, partner, child));
            }

            return Names(content, child).Where(n => !taken.Contains(n))
                .OrderBy(n => GameRandom.StableHash("nombre.dado." + child.Id + "." + n))
                .ToList();
        }

        /// <summary>
        /// Si a su pareja le gusta ese nombre: el suyo siempre; los demás, según el nombre y lo amable que es (de
        /// 4 a 7 de cada 10, estimación). Siempre contesta lo mismo por el mismo nombre.
        /// </summary>
        public static bool PartnerLikes(ContentDatabase content, Character partner, Character child, string name)
        {
            string clean = Clean(name);
            if (string.Equals(clean, PartnerProposal(content, partner, child), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int chance = 40 + (partner.Personality.Agreeableness * 3 / 10);
            return Pick("nombre.voto." + partner.Id + "." + child.Id + "." + clean.ToLowerInvariant(), 100) < chance;
        }

        /// <summary>
        /// Inscribe a la guagua con ese nombre y anota cómo lo eligieron. Ponerle el que quería su pareja, o uno que
        /// les gusta a los dos, los une; ponerle el propio cuando al otro no le gusta deja rencor.
        /// </summary>
        public static string Register(World world, ContentDatabase content, Character player, Character child, string name)
        {
            if (Newborn(world, player) == null || child.HasFlag(RegisteredFlag))
            {
                throw new InvalidOperationException("Esa guagua ya está inscrita, o ya pasó el tiempo para elegir su nombre.");
            }

            string clean = Clean(name);
            FertilityRules.NameChild(world, player, child, clean);
            child.SetFlag(RegisteredFlag);

            Character? partner = Partner(world, player, child);
            string journal = AloneJournal;
            if (partner != null)
            {
                Relationship theirs = RelationshipRules.Edit(world, partner, player);
                if (string.Equals(clean, PartnerProposal(content, partner, child), StringComparison.OrdinalIgnoreCase))
                {
                    journal = YieldedJournal;
                    theirs.Affection += YieldedAffection;
                }
                else if (PartnerLikes(content, partner, child, clean))
                {
                    journal = AgreedJournal;
                    theirs.Affection += AgreedAffection;
                }
                else
                {
                    journal = InsistedJournal;
                    theirs.Affection += InsistedAffection;
                    theirs.Resentment += InsistedResentment;
                }
            }

            world.WriteJournal(player.Id, journal);
            return journal;
        }

        /// <summary>El nombre sin espacios de más.</summary>
        public static string Clean(string name) =>
            string.Join(" ", (name ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));

        private static IReadOnlyList<string> Names(ContentDatabase content, Character child)
        {
            CountryDefinition country = content.GetCountry(child.Residence!.CountryId);
            return child.Sex == Sex.Female ? country.Names.Female : country.Names.Male;
        }

        /// <summary>
        /// Un número fijo para ese propósito, sin gastar ni leer el azar de la partida: mirar la pantalla o tirar el
        /// dado muchas veces no cambia la vida.
        /// </summary>
        private static int Pick(string purpose, int count) => new GameRandom(GameRandom.StableHash(purpose)).NextInt(0, count);
    }
}

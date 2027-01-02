using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// El chequeo una vez al año (B3, idea 27): no evita enfermarse, pero encuentra a tiempo lo grave y le pone nombre a lo
    /// que venías dejando pasar.
    /// </summary>
    public static class CheckupRules
    {
        /// <summary>La marca de quien tuvo cáncer (la misma del diagnóstico).</summary>
        public const string CancerFlag = "tuvo_cancer";

        /// <summary>Se hace el chequeo hoy.</summary>
        public static void Do(World world, ContentDatabase content, Character character)
        {
            character.LastCheckup = world.Date;
            character.LastHealthCareDate = world.Date;
            UntreatedRules.Treat(world, content, character, null, null);
        }

        /// <summary>Si su mamá o su papá tuvo cáncer: pesa en su propio riesgo. Vale también si ya murió.</summary>
        public static bool FamilyHadCancer(World world, Character character) =>
            HadCancer(world, character.MotherId) || HadCancer(world, character.FatherId);

        private static bool HadCancer(World world, int? parentId) =>
            parentId.HasValue && world.GetCharacter(parentId.Value).HasFlag(CancerFlag);
    }
}

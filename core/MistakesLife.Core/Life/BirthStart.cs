using MistakesLife.Core.Content;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Cómo empieza la familia de quien nace, decidido antes de crear a sus papás (ver
    /// <see cref="BirthFamilyRules.Choose"/>).
    /// </summary>
    public sealed class BirthStart
    {
        public BirthStart(string home, bool fatherKnown, bool withGrandparents, int olderSiblings)
        {
            Home = home;
            FatherKnown = fatherKnown;
            WithGrandparents = withGrandparents;
            OlderSiblings = olderSiblings;
        }

        /// <summary>Con quién nace: una de <see cref="BirthFamilyDefinition.HomeKeys"/>.</summary>
        public string Home { get; }

        /// <summary>Si su papá lo reconoce (existe en el mundo).</summary>
        public bool FatherKnown { get; }

        /// <summary>Si vive con su mamá o su papá en la casa de sus abuelos.</summary>
        public bool WithGrandparents { get; }

        /// <summary>Cuántos hermanos mayores debería tener (puede tener menos si su mamá era muy joven).</summary>
        public int OlderSiblings { get; }
    }
}

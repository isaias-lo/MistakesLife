namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Con quién se cría una persona de niña (campo "familia_al_nacer" del país). Con cuál de
    /// sus papás vive, si están separados, va aparte en <see cref="Character.LivesWithId"/>.
    /// Ver <see cref="Life.BirthFamilyRules"/>.
    /// </summary>
    public enum Upbringing
    {
        /// <summary>Con su mamá, su papá o los dos, en su propia casa.</summary>
        Parents,

        /// <summary>Con su mamá, su papá o los dos, en la casa de sus abuelos (allegados).</summary>
        WithGrandparents,

        /// <summary>
        /// Sin sus papás: lo cría su familia (abuela, tía) como familia de acogida. Quien lo
        /// cría está en <see cref="Character.LivesWithId"/>.
        /// </summary>
        Relatives,

        /// <summary>
        /// Sin sus papás ni su familia: vive en una residencia del Estado (en Chile, de Mejor
        /// Niñez; en Argentina, un hogar convivencial).
        /// </summary>
        Residence,
    }
}

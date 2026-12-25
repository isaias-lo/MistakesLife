using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Tus hermanos (rol "hermano" de los momentos y de Mensajito) y el punto de la relación con cada uno
    /// (idea 33, "de rivales a aliados", aprobada por Isaias el 21-12-2026). No se guarda nada aparte: el punto
    /// sale de lo que sienten los dos, así que lo que viven juntos lo va moviendo. Los cortes son una decisión de
    /// diseño (estimación, sin fuente) y miran lo que tu hermano siente por ti, que es lo que mueven los momentos
    /// (<c>persona.carino</c>, <c>persona.rencor</c>): con rencor de <see cref="CompeteResentment"/> o más compiten;
    /// con cariño de <see cref="AlliesAffection"/> y confianza de <see cref="AlliesTrust"/> o más, y casi sin
    /// rencor, son aliados; si no, se toleran. Dos hermanos empiezan tolerándose (cariño 60), igual
    /// que unos hermanastros recién conocidos (cariño 30).
    /// </summary>
    public static class SiblingRules
    {
        public const int CompeteResentment = 30;
        public const int AlliesAffection = 70;
        public const int AlliesTrust = 60;
        public const int AlliesMaxResentment = 15;

        /// <summary>
        /// Tus hermanos vivos: los hijos de tu mamá o de tu papá (hermanos y medio hermanos) y tus hermanastros
        /// (hijos de la pareja de tu mamá o tu papá), del mayor al menor.
        /// </summary>
        public static IReadOnlyList<Character> All(World world, Character player)
        {
            var parents = new[] { player.MotherId, player.FatherId, player.SecondParentId }.Where(id => id.HasValue).Select(id => id!.Value);
            return parents.SelectMany(id => world.ChildrenOf(id))
                .Concat(BirthFamilyRules.StepSiblings(world, player))
                .Where(c => c.Id != player.Id && c.IsAlive)
                .GroupBy(c => c.Id)
                .Select(g => g.First())
                .OrderBy(c => c.BirthDate.TotalWeeks)
                .ToList();
        }

        /// <summary>Si <paramref name="other"/> es uno de tus hermanos (ver <see cref="All"/>).</summary>
        public static bool IsSibling(World world, Character player, Character other) =>
            All(world, player).Any(s => s.Id == other.Id);

        /// <summary>En qué punto están (ver la explicación de la clase).</summary>
        public static SiblingStage Stage(World world, Character player, Character sibling)
        {
            Relationship theirs = RelationshipRules.Feelings(world, sibling, player);
            if (theirs.Resentment >= CompeteResentment)
            {
                return SiblingStage.Compete;
            }

            return theirs.Affection >= AlliesAffection && theirs.Trust >= AlliesTrust && theirs.Resentment <= AlliesMaxResentment
                ? SiblingStage.Allies
                : SiblingStage.Tolerate;
        }

        /// <summary>Clave del punto en el lenguaje: 'compiten', 'se_toleran' o 'aliados'.</summary>
        public static string Key(SiblingStage stage) =>
            stage == SiblingStage.Compete ? "compiten" : stage == SiblingStage.Allies ? "aliados" : "se_toleran";
    }
}

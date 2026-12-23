using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El árbol de tu familia (pantallas de tu familia, idea 1), por generaciones: tus abuelos,
    /// tus papás y sus parejas, tú con tu pareja y tus hermanos, y tus hijos.
    /// </summary>
    public sealed class FamilyTreeView
    {
        public FamilyTreeView(IReadOnlyList<FamilyNodeView> grandparents, IReadOnlyList<FamilyNodeView> parents,
            IReadOnlyList<FamilyNodeView> yours, IReadOnlyList<FamilyNodeView> children, string livingWith)
        {
            Grandparents = grandparents;
            Parents = parents;
            Yours = yours;
            Children = children;
            LivingWith = livingWith;
        }

        public IReadOnlyList<FamilyNodeView> Grandparents { get; }

        public IReadOnlyList<FamilyNodeView> Parents { get; }

        /// <summary>Tú (primero), tu pareja, tus hermanos y tus hermanastros.</summary>
        public IReadOnlyList<FamilyNodeView> Yours { get; }

        public IReadOnlyList<FamilyNodeView> Children { get; }

        /// <summary>Con quién vives, en una frase ("Vives con tu mamá, Rodrigo y Sofía").</summary>
        public string LivingWith { get; }
    }
}

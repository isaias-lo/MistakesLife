using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Vitrina, la tienda de apps del celular (parte 2, 13-12-2026): "Para ti" con lo que tu vida te
    /// pide bajar y todas las apps con su ficha. Aquí todo es gratis: lo que se paga con plata real
    /// está fuera de la vida, en la Tienda del menú.
    /// </summary>
    public sealed class VitrinaView
    {
        public VitrinaView(int age, IReadOnlyList<VitrinaAppView> forYou, IReadOnlyList<VitrinaAppView> all, IReadOnlyList<string> lieGood, IReadOnlyList<string> lieBad)
        {
            Age = age;
            ForYou = forYou;
            All = all;
            LieGood = lieGood;
            LieBad = lieBad;
        }

        /// <summary>Tu edad (Vitrina la compara con la que pide cada app).</summary>
        public int Age { get; }

        /// <summary>"Para ti": lo que te pidió tu banco, tu búsqueda o tu gente.</summary>
        public IReadOnlyList<VitrinaAppView> ForYou { get; }

        /// <summary>Todas las apps de la tienda: primero las que puedes bajar, luego las tuyas y al final las que te faltan.</summary>
        public IReadOnlyList<VitrinaAppView> All { get; }

        /// <summary>Lo bueno de mentir la edad (para la carta).</summary>
        public IReadOnlyList<string> LieGood { get; }

        /// <summary>Lo malo de mentir la edad: los riesgos reales (para la carta).</summary>
        public IReadOnlyList<string> LieBad { get; }
    }
}

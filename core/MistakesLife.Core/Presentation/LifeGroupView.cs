using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un grupo fijo de "Tu vida" (opción A aprobada por Isaias el 14-12-2026): Cuerpo y mente, Tu casa y tus cosas,
    /// Pega y negocios, Tiempo libre o Papeles y ley, con sus módulos. Cada módulo nuevo del juego entra en uno de
    /// estos grupos: la pantalla no crece, solo crece el número de cosas del grupo.
    /// </summary>
    public sealed class LifeGroupView
    {
        public LifeGroupView(string id, string title, IReadOnlyList<LifeModuleView> modules)
        {
            Id = id;
            Title = title;
            Modules = modules;
        }

        /// <summary>"cuerpo", "casa", "pega", "tiempo" o "papeles".</summary>
        public string Id { get; }

        public string Title { get; }

        public IReadOnlyList<LifeModuleView> Modules { get; }

        /// <summary>Cuántas cosas esperan en todo el grupo.</summary>
        public int Badge => Modules.Sum(m => m.Badge);

        /// <summary>La línea del grupo: la del primer módulo que espera algo, o la del primero abierto.</summary>
        public string Line => (Modules.FirstOrDefault(m => m.Badge > 0) ?? Modules.FirstOrDefault(m => m.IsOpen) ?? Modules.FirstOrDefault())?.Line ?? string.Empty;

        /// <summary>Cuántos módulos tiene el grupo (abiertos y con candado).</summary>
        public int Count => Modules.Count;
    }
}

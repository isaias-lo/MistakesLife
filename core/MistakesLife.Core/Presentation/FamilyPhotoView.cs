using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La foto familiar de un año en el álbum (idea 3) o en "Hace 6 años" (idea 31).</summary>
    public sealed class FamilyPhotoView
    {
        public FamilyPhotoView(int age, string caption, IReadOnlyList<FamilyNodeView> people, IReadOnlyList<FamilyChangeView> changes,
            IReadOnlyList<FamilyMomentView> between, bool changed)
        {
            Age = age;
            Caption = caption;
            People = people;
            Changes = changes;
            Between = between;
            Changed = changed;
        }

        /// <summary>Los años que cumplías.</summary>
        public int Age { get; }

        /// <summary>"A los 6 · marzo · Puente Alto".</summary>
        public string Caption { get; }

        /// <summary>Quiénes salen, tú incluido, del mayor al menor (para armar la foto en 3D).</summary>
        public IReadOnlyList<FamilyNodeView> People { get; }

        /// <summary>Quién llegó y quién ya no sale, contra la foto anterior.</summary>
        public IReadOnlyList<FamilyChangeView> Changes { get; }

        /// <summary>Lo que pasó en tu familia desde la foto anterior (líneas de tu diario, con tu edad).</summary>
        public IReadOnlyList<FamilyMomentView> Between { get; }

        /// <summary>Si alguien llegó o se fue desde la foto anterior (el álbum muestra estas y la última).</summary>
        public bool Changed { get; }

        /// <summary>
        /// Las figuras 3D de la foto, en el mismo orden que <see cref="People"/>, con la edad que tenía cada uno ese
        /// año (Unity las para en el living, "salida.casa").
        /// </summary>
        public IReadOnlyList<HomeMemberView> Figures { get; set; } = new List<HomeMemberView>();

        /// <summary>Una clave por foto: la misma gente con las mismas edades no se vuelve a sacar.</summary>
        public string Key => string.Join("|", Figures.Select(f => f.Id.ToString(CultureInfo.InvariantCulture) + ":" + f.AgeInYears.ToString(CultureInfo.InvariantCulture)));
    }
}

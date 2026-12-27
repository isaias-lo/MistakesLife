using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La tarjeta de Estudios (D16c, parte 2): el ramo que conviene estudiar ahora, por qué, cuánto lo dominas y
    /// con quién puedes estudiarlo, para empezar a un toque.
    /// </summary>
    public sealed class StudyFocusView
    {
        public StudyFocusView(string subjectId, string name, string title, string when, bool isTest, int mastery, string masteryLabel, LifeBarLevel level, IReadOnlyList<StudyPartnerView> partners, int freeTimeCost, string? blocked)
        {
            SubjectId = subjectId;
            Name = name;
            Title = title;
            When = when;
            IsTest = isTest;
            Mastery = mastery;
            MasteryLabel = masteryLabel;
            Level = level;
            Partners = partners;
            FreeTimeCost = freeTimeCost;
            Blocked = blocked;
        }

        public string SubjectId { get; }

        /// <summary>"Matemática".</summary>
        public string Name { get; }

        /// <summary>"Prueba: Estadística y probabilidad"; sin prueba, solo lo que están pasando.</summary>
        public string Title { get; }

        /// <summary>"Este mes" o "En abril" si viene una prueba; "Ahora en clases" si no.</summary>
        public string When { get; }

        /// <summary>Si viene una prueba (o una recuperativa) de este ramo.</summary>
        public bool IsTest { get; }

        /// <summary>Cuánto lo dominas, de 0 a 100.</summary>
        public int Mastery { get; }

        /// <summary>"72% · Vas bien".</summary>
        public string MasteryLabel { get; }

        public LifeBarLevel Level { get; }

        /// <summary>Con quién estudiar, como mucho cuatro: tu gente del curso, tu profe y, al final, sin nadie.</summary>
        public IReadOnlyList<StudyPartnerView> Partners { get; }

        /// <summary>Cuántos tiempos libres cuesta.</summary>
        public int FreeTimeCost { get; }

        /// <summary>Por qué no se puede estudiar ahora (vacaciones, sin tiempo libre); null si se puede.</summary>
        public string? Blocked { get; }
    }
}

using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un momento de "Tus 17 años" (rediseño aprobado por Isaias el 27-12-2026): se ve solo, a pantalla
    /// completa, con su edad en grande, qué pasó, con quién y qué volvió.
    /// </summary>
    public sealed class ChildhoodStepView
    {
        /// <summary>Naciste.</summary>
        public const string Birth = "nacer";

        /// <summary>Algo que marcó ese año.</summary>
        public const string Milestone = "hito";

        /// <summary>Una decisión que el mundo guardó y que después volvió.</summary>
        public const string Kept = "guardado";

        /// <summary>Volvió algo bueno.</summary>
        public const string Good = "bueno";

        /// <summary>Volvió un error.</summary>
        public const string Error = "error";

        /// <summary>Volvió algo que no fue ni bueno ni malo.</summary>
        public const string Back = "vuelve";

        public ChildhoodStepView(string kind, int age, string ageWord, string title, string line, string stamp, HomeMemberView you, IReadOnlyList<HomeMemberView> people, YearPhotoView? photo)
        {
            Kind = kind;
            Age = age;
            AgeWord = ageWord;
            Title = title;
            Line = line;
            Stamp = stamp;
            You = you;
            People = people;
            Photo = photo;
        }

        public string Kind { get; }

        /// <summary>La edad que tenías (0 al nacer).</summary>
        public int Age { get; }

        /// <summary>Lo que va al lado del número: "al nacer", "año" o "años".</summary>
        public string AgeWord { get; }

        /// <summary>Qué pasó, en pocas palabras: "Prestaste tu autito".</summary>
        public string Title { get; }

        /// <summary>Una frase más, o vacío si el título lo dice todo.</summary>
        public string Line { get; }

        /// <summary>El timbre ("Esto se guardó", "Volvió un error"), o vacío.</summary>
        public string Stamp { get; }

        /// <summary>Cuánto tardó en volver ("11 años después"), o vacío.</summary>
        public string Later { get; internal set; } = string.Empty;

        /// <summary>Tú con la edad de ese momento: la foto cuando el lugar no tiene un modelo.</summary>
        public HomeMemberView You { get; }

        /// <summary>Con quién fue (hasta dos), con la edad que tenían y lo que son tuyo.</summary>
        public IReadOnlyList<HomeMemberView> People { get; }

        /// <summary>El lugar en 3D, o null si no se sabe o no tiene un modelo entero (la sala de clases).</summary>
        public YearPhotoView? Photo { get; }

        /// <summary>El objeto 3D que va contigo si no hay foto del lugar, o null.</summary>
        public string? ObjectId { get; set; }
    }
}

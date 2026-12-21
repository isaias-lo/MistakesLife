namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una psicóloga para elegir (D8-4b, boceto C): una persona con cara, dónde atiende, su estilo, la
    /// nota de sus pacientes (idea 76) y lo que cuesta, a precios de hoy.
    /// </summary>
    public sealed class TherapistChoiceView
    {
        public TherapistChoiceView(string formId, int personId, string name, string tag, string style, int stars, string price,
            bool canChoose, string why, bool current, bool recommended)
        {
            FormId = formId;
            PersonId = personId;
            Name = name;
            Tag = tag;
            Style = style;
            Stars = stars;
            Price = price;
            CanChoose = canChoose;
            Why = why;
            Current = current;
            Recommended = recommended;
        }

        /// <summary>La forma: "terapia.ges", "terapia.bono" o "terapia.particular".</summary>
        public string FormId { get; }

        /// <summary>La psicóloga (para su foto carnet).</summary>
        public int PersonId { get; }

        public string Name { get; }

        /// <summary>"Cesfam · GES".</summary>
        public string Tag { get; }

        /// <summary>"Escucha mucho y habla poco..."</summary>
        public string Style { get; }

        /// <summary>De 3 a 5: la nota que le ponen sus pacientes.</summary>
        public int Stars { get; }

        /// <summary>"$2.440 al mes" o "$20.610 la sesión · $82.440 al mes".</summary>
        public string Price { get; }

        public bool CanChoose { get; }

        /// <summary>Por qué no se puede, si no se puede: "Solo con Fonasa B, C o D" o "No te alcanza este mes".</summary>
        public string Why { get; }

        /// <summary>Si es tu psicóloga de ahora.</summary>
        public bool Current { get; }

        /// <summary>La que conviene (franja amarilla, sin palabras): la más barata que puedes usar.</summary>
        public bool Recommended { get; }
    }
}

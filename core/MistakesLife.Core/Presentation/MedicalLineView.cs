namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una línea de la ficha médica, ya traducida (D8-1): un diagnóstico, un remedio o un riesgo.
    /// La marca va con palabra (y flecha en los riesgos), nunca solo con el color.
    /// </summary>
    public sealed class MedicalLineView
    {
        /// <summary>Lo malo (diagnóstico sin tratar, riesgo alto): rojo.</summary>
        public const string ToneBad = "malo";

        /// <summary>Lo bueno (riesgo bajo): verde.</summary>
        public const string ToneGood = "bueno";

        /// <summary>Ni bueno ni malo (un remedio, un diagnóstico en tratamiento).</summary>
        public const string ToneNeutral = "neutro";

        public MedicalLineView(string id, string title, string mark, string detail, string tone)
        {
            Id = id;
            Title = title;
            Mark = mark;
            Detail = detail;
            Tone = tone;
        }

        /// <summary>Id del diagnóstico, remedio o riesgo.</summary>
        public string Id { get; }

        /// <summary>"Hipertensión", "Losartán 50 mg", "Alimentación".</summary>
        public string Title { get; }

        /// <summary>La marca a la derecha: "En tratamiento", "1 al día", "▲ Alto".</summary>
        public string Mark { get; }

        /// <summary>La línea de abajo: desde cuándo y quién lo dijo, o qué hábito lo explica.</summary>
        public string Detail { get; }

        /// <summary><see cref="ToneBad"/>, <see cref="ToneGood"/> o <see cref="ToneNeutral"/>.</summary>
        public string Tone { get; }
    }
}

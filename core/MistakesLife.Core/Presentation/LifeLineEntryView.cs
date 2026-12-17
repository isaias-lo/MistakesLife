namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un hito de la línea de tu vida (D15-5d, idea 15): la edad, lo que pasó y, si es algo de tu
    /// pasado que volvió, su palabra ("Vuelve un error"). Tocarlo abre el capítulo de ese año.
    /// </summary>
    public sealed class LifeLineEntryView
    {
        public LifeLineEntryView(int year, int age, string ageLabel, string text, string kind, string tag, string detail, YearPhotoView? photo = null)
        {
            Photo = photo;
            Year = year;
            Age = age;
            AgeLabel = ageLabel;
            Text = text;
            Kind = kind;
            Tag = tag;
            Detail = detail;
        }

        /// <summary>El año del juego, para abrir su capítulo con <see cref="LifePresenter.Chapter"/>.</summary>
        public int Year { get; }

        /// <summary>La edad en años cumplidos.</summary>
        public int Age { get; }

        /// <summary>La edad escrita ("17" o "17 años"), para la columna de la izquierda.</summary>
        public string AgeLabel { get; }

        /// <summary>Lo que pasó ("Entré a la universidad").</summary>
        public string Text { get; }

        /// <summary>Qué hito es: <see cref="LifePresenter.LineMilestone"/>, <see cref="LifePresenter.LineError"/> o <see cref="LifePresenter.LineGood"/>.</summary>
        public string Kind { get; }

        /// <summary>La palabra del hito ("Vuelve un error"), o vacío en un hito normal.</summary>
        public string Tag { get; }

        /// <summary>La foto de ese año (idea 26), solo en los hitos de cada año; null si ese año no pasó nada con lugar.</summary>
        public YearPhotoView? Photo { get; }

        /// <summary>La app donde pasó, para su sello (idea 14 de los logos); null si no pasó en una app.</summary>
        public AppMarkView? App { get; set; }

        /// <summary>De dónde viene, si volvió algo ("Elegiste: «Copiar en la prueba» · a los 15"), o vacío.</summary>
        public string Detail { get; }
    }
}

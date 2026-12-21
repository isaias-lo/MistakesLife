namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una reseña de tu gente en la ficha de una app de Vitrina (parte 3, idea 2 aprobada por Isaias
    /// el 12-12-2026): su cara, quién es, sus estrellas y lo que dice, según cómo es esa persona.
    /// </summary>
    public sealed class VitrinaReviewView
    {
        public VitrinaReviewView(HomeMemberView person, int stars, string text)
        {
            Person = person;
            Stars = stars;
            Text = text;
        }

        /// <summary>La persona (su cara y quién es para ti, en <see cref="HomeMemberView.Relation"/>).</summary>
        public HomeMemberView Person { get; }

        /// <summary>De 1 a 5.</summary>
        public int Stars { get; }

        /// <summary>Lo que dice, ya traducido.</summary>
        public string Text { get; }
    }
}

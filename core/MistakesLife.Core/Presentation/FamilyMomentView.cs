namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que pasó en tu familia entre dos fotos del álbum: una línea de tu diario con tu edad.</summary>
    public sealed class FamilyMomentView
    {
        public FamilyMomentView(int age, string text)
        {
            Age = age;
            Text = text;
        }

        /// <summary>Los años que tenías.</summary>
        public int Age { get; }

        public string Text { get; }
    }
}

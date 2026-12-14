namespace MistakesLife.Core.Presentation
{
    /// <summary>Un requisito en la ficha de una app de Vitrina: "Tener 13 años" con su ✓ o su candado.</summary>
    public sealed class VitrinaRequirementView
    {
        public VitrinaRequirementView(string text, bool met)
        {
            Text = text;
            Met = met;
        }

        /// <summary>El requisito, ya traducido ("Tener 13 años · tienes 12").</summary>
        public string Text { get; }

        /// <summary>Si ya lo cumples.</summary>
        public bool Met { get; }
    }
}

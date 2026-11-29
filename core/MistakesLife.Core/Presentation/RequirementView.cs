namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que te piden para arrendar y si lo cumples (D7a-3).</summary>
    public sealed class RequirementView
    {
        public RequirementView(string label, bool met)
        {
            Label = label;
            Met = met;
        }

        /// <summary>"Ganar 3 veces el arriendo: $1.350.000 (ganas $850.000)".</summary>
        public string Label { get; }

        /// <summary>Si lo cumples.</summary>
        public bool Met { get; }
    }
}

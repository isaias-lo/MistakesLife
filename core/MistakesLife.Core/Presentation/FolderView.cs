using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu carpeta de papeles (D15-5c): cuántos hay, sus pestañas y los papeles de la pestaña elegida.</summary>
    public sealed class FolderView
    {
        public FolderView(string owner, string title, string countLabel, IReadOnlyList<string> groups, IReadOnlyList<string> groupLabels, IReadOnlyList<PaperView> papers, string empty)
        {
            Owner = owner;
            Title = title;
            CountLabel = countLabel;
            Groups = groups;
            GroupLabels = groupLabels;
            Papers = papers;
            Empty = empty;
        }

        /// <summary>De quién es ("Papeles de Camila Rojas Soto").</summary>
        public string Owner { get; }

        /// <summary>"Tu carpeta".</summary>
        public string Title { get; }

        /// <summary>"5 papeles".</summary>
        public string CountLabel { get; }

        /// <summary>Las pestañas: null (todo) y luego "trabajo", "estudios", "casa", "salud".</summary>
        public IReadOnlyList<string> Groups { get; }

        /// <summary>El nombre de cada pestaña ("Todo", "Trabajo"...).</summary>
        public IReadOnlyList<string> GroupLabels { get; }

        /// <summary>Los papeles de la pestaña elegida, del más nuevo al más viejo.</summary>
        public IReadOnlyList<PaperView> Papers { get; }

        /// <summary>Lo que dice la carpeta sin papeles en esa pestaña.</summary>
        public string Empty { get; }

        /// <summary>"1 papel vence pronto" o vacío (idea 29).</summary>
        public string ExpiringLabel { get; set; } = string.Empty;
    }
}

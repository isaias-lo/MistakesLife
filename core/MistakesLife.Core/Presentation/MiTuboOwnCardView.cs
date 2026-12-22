namespace MistakesLife.Core.Presentation
{
    /// <summary>Un video de tu canal, para la lista de tus videos y el ¡Subido!.</summary>
    public sealed class MiTuboOwnCardView
    {
        public MiTuboOwnCardView(string title, string categoryId, string categoryIcon, string views, int likes, int comments, string when, bool scheduled, string form, int part, int thumbnail, bool bigText, HomeMemberView? with, bool star)
        {
            Title = title;
            CategoryId = categoryId;
            CategoryIcon = categoryIcon;
            Views = views;
            Likes = likes;
            Comments = comments;
            When = when;
            Scheduled = scheduled;
            Form = form;
            Part = part;
            Thumbnail = thumbnail;
            BigText = bigText;
            With = with;
            Star = star;
        }

        /// <summary>Su título (el que elegiste).</summary>
        public string Title { get; }

        /// <summary>Id de su categoría (para su pieza en 3D).</summary>
        public string CategoryId { get; }

        /// <summary>El emoji de su categoría.</summary>
        public string CategoryIcon { get; }

        /// <summary>Sus vistas, en texto.</summary>
        public string Views { get; }

        /// <summary>Sus me gusta.</summary>
        public int Likes { get; }

        /// <summary>Sus comentarios.</summary>
        public int Comments { get; }

        /// <summary>Hace cuánto salió, o cuándo sale.</summary>
        public string When { get; }

        /// <summary>Si todavía no sale.</summary>
        public bool Scheduled { get; }

        /// <summary>corto, largo o serie.</summary>
        public string Form { get; }

        /// <summary>En una serie, qué parte es.</summary>
        public int Part { get; }

        /// <summary>La miniatura (0 a 2).</summary>
        public int Thumbnail { get; }

        /// <summary>Si lleva letras grandes.</summary>
        public bool BigText { get; }

        /// <summary>Quien sale contigo.</summary>
        public HomeMemberView? With { get; }

        /// <summary>Si su combinación quedó con ★.</summary>
        public bool Star { get; }

        /// <summary>Su posición en tu canal (para abrir "Tu video").</summary>
        public int Index { get; set; }

        /// <summary>Cuántos avisos nuevos tiene (globo sobre la tarjeta).</summary>
        public int NewNews { get; set; }
    }
}

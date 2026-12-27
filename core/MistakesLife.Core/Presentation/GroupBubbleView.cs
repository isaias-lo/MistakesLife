namespace MistakesLife.Core.Presentation
{
    /// <summary>Un mensaje del grupo de la familia listo para dibujar.</summary>
    public sealed class GroupBubbleView
    {
        public GroupBubbleView(int authorId, string name, string relation, string text, bool fromPlayer, string day)
        {
            AuthorId = authorId;
            Name = name;
            Relation = relation;
            Text = text;
            FromPlayer = fromPlayer;
            Day = day;
        }

        public int AuthorId { get; }

        /// <summary>El nombre de quien escribió; vacío si fue el jugador.</summary>
        public string Name { get; }

        /// <summary>"tu mamá", "pareja de tu mamá"... o vacío.</summary>
        public string Relation { get; }

        public string Text { get; }

        public bool FromPlayer { get; }

        public string Day { get; }

        /// <summary>Si es una cadena reenviada muchas veces.</summary>
        public bool Forwarded { get; set; }

        /// <summary>Si es una encuesta, sus votos.</summary>
        public GroupPollView? Poll { get; set; }

        /// <summary>Si trae una foto, quiénes salen (para armarla en 3D como la foto familiar).</summary>
        public FamilyPhotoView? Photo { get; set; }

        /// <summary>"Leído por 4 · falta tu voto" (idea 37), solo en el mensaje que espera respuesta; si no, vacío.</summary>
        public string ReadLabel { get; set; } = string.Empty;
    }
}

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una línea dentro de un aviso agrupado (D15-6e, idea 31): de quién viene y qué dice, como
    /// en las notificaciones agrupadas de un celular ("Mamá · ¿Llegaste bien?").
    /// </summary>
    public sealed class NoticeLineView
    {
        public NoticeLineView(string from, string text, int? personId = null)
        {
            From = from;
            Text = text;
            PersonId = personId;
        }

        /// <summary>De quién viene ("Mamá", "Banco Pacífico", "Sueldo").</summary>
        public string From { get; }

        /// <summary>Lo que dice, corto.</summary>
        public string Text { get; }

        /// <summary>Quién es, para su foto carnet (el resumen de tu costumbre, idea 44); null si no es una persona.</summary>
        public int? PersonId { get; }
    }
}

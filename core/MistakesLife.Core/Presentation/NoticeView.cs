namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un aviso que baja arriba de la pantalla (D15-5b, idea 13 aprobada por Isaias), como en un
    /// celular de verdad: de qué app es, de quién y qué dice. Tocarlo abre la app en eso.
    /// </summary>
    public sealed class NoticeView
    {
        public NoticeView(string appId, string appName, string from, string text, int count, int target)
        {
            AppId = appId;
            AppName = appName;
            From = from;
            Text = text;
            Count = count;
            Target = target;
        }

        /// <summary>La app ("app.correo", "app.mensajito", "app.banco"...): Unity elige su color con esto.</summary>
        public string AppId { get; }

        /// <summary>El nombre de la app, escrito siempre (el color nunca va solo).</summary>
        public string AppName { get; }

        /// <summary>De quién viene ("Banco Pacífico", "Javiera").</summary>
        public string From { get; }

        /// <summary>Lo que dice, corto.</summary>
        public string Text { get; }

        /// <summary>Cuántas cosas nuevas junta este aviso (por ejemplo, 3 mensajes): 1 si es una sola.</summary>
        public int Count { get; }

        /// <summary>Lo que abre al tocarlo: la persona del chat (su id); -1 si abre la app sin más.</summary>
        public int Target { get; }
    }
}

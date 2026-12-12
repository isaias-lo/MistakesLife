using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un aviso que baja arriba de la pantalla (D15-5b, idea 13 aprobada por Isaias), como en un
    /// celular de verdad: de qué app es, de quién y qué dice. Tocarlo abre la app en eso.
    /// </summary>
    public sealed class NoticeView
    {
        public NoticeView(string appId, string appName, string from, string text, int count, int target)
            : this(appId, appName, from, text, count, target, string.Empty, new NoticeLineView[0], string.Empty)
        {
        }

        public NoticeView(string appId, string appName, string from, string text, int count, int target,
            string countLabel, IReadOnlyList<NoticeLineView> lines, string more)
        {
            AppId = appId;
            AppName = appName;
            From = from;
            Text = text;
            Count = count;
            Target = target;
            CountLabel = countLabel;
            Lines = lines;
            More = more;
        }

        /// <summary>La app ("app.correo", "app.mensajito", "app.banco"...): Unity elige su color con esto.</summary>
        public string AppId { get; }

        /// <summary>
        /// La marca de la app, para su logo (idea 13 de los logos, 07-12-2026): el banco de tu cuenta
        /// ("banco.chile.tapp"), el portal o la app de casas del país; vacío si la app es igual en
        /// todos los países. Igual que <see cref="AppView.Brand"/>.
        /// </summary>
        public string Brand { get; set; } = string.Empty;

        /// <summary>El nombre de la app, escrito siempre (el color nunca va solo).</summary>
        public string AppName { get; }

        /// <summary>De quién viene ("Banco Pacífico", "Javiera").</summary>
        public string From { get; }

        /// <summary>Lo que dice, corto.</summary>
        public string Text { get; }

        /// <summary>Cuántas cosas nuevas junta este aviso (por ejemplo, 3 mensajes): 1 si es una sola.</summary>
        public int Count { get; }

        /// <summary>
        /// Avisos agrupados (D15-6e, idea 31): cuántas cosas junta, en palabras ("3 mensajes");
        /// vacío si es una sola. Va junto al nombre de la app: "Mensajito · 3 mensajes".
        /// </summary>
        public string CountLabel { get; }

        /// <summary>
        /// Las líneas del grupo, una por persona o por movimiento (como mucho
        /// <see cref="LifePresenter.NoticeLines"/>). Vacía si el aviso es de una sola cosa: entonces
        /// valen <see cref="From"/> y <see cref="Text"/>.
        /// </summary>
        public IReadOnlyList<NoticeLineView> Lines { get; }

        /// <summary>Lo que queda fuera del grupo ("y 2 más"); vacío si caben todas.</summary>
        public string More { get; }

        /// <summary>Si el aviso junta varias cosas de la misma app y se dibuja como grupo.</summary>
        public bool IsGroup => Lines.Count > 1;

        /// <summary>Lo que abre al tocarlo: la persona del chat (su id); -1 si abre la app sin más.</summary>
        public int Target { get; }
    }
}

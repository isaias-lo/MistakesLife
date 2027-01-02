using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una respuesta corta de Mensajito con lo que cambia (rediseño de las apps, opción A del
    /// 27-12-2026): "Voy" · "▲ Mamá". Sin cambios, <see cref="Effects"/> va vacía.
    /// </summary>
    public sealed class ChatReplyOptionView
    {
        public ChatReplyOptionView(string text, IReadOnlyList<GroupEffectView> effects)
        {
            Text = text;
            Effects = effects;
        }

        public string Text { get; }

        /// <summary>"▲ Mamá", "▼ tu energía": la flecha va siempre con palabras.</summary>
        public IReadOnlyList<GroupEffectView> Effects { get; }
    }
}

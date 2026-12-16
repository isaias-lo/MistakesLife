using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que pasó al publicar: ¡Subido! con lo que esperas, tu racha y lo que descubriste, o por qué no se pudo.</summary>
    public sealed class MiTuboPublishedView
    {
        public MiTuboPublishedView(bool done, string refusal, MiTuboOwnCardView? video, string expected, string when, string streak, IReadOnlyList<MiTuboFoundView> found)
        {
            Done = done;
            Refusal = refusal;
            Video = video;
            Expected = expected;
            When = when;
            Streak = streak;
            Found = found;
        }

        /// <summary>Si se publicó.</summary>
        public bool Done { get; }

        /// <summary>Por qué no (vacío si se publicó).</summary>
        public string Refusal { get; }

        /// <summary>El video (o la primera parte).</summary>
        public MiTuboOwnCardView? Video { get; }

        /// <summary>Las vistas que esperas el primer mes.</summary>
        public string Expected { get; }

        /// <summary>Cuándo sale.</summary>
        public string When { get; }

        /// <summary>Tu racha.</summary>
        public string Streak { get; }

        /// <summary>Lo que descubriste ahora.</summary>
        public IReadOnlyList<MiTuboFoundView> Found { get; }
    }
}

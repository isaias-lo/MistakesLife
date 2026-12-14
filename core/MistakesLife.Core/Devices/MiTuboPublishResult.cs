using System.Collections.Generic;

namespace MistakesLife.Core.Devices
{
    /// <summary>Lo que pasó al publicar en MiTubo: si se pudo, el video y lo que descubriste con él.</summary>
    public sealed class MiTuboPublishResult
    {
        public MiTuboPublishResult(MiTuboStudioRules.Refusal refusal, MiTuboOwnVideo? video, IReadOnlyList<string> found)
        {
            Refusal = refusal;
            Video = video;
            Found = found;
        }

        /// <summary>Por qué no se pudo (<see cref="MiTuboStudioRules.Refusal.None"/> si se publicó).</summary>
        public MiTuboStudioRules.Refusal Refusal { get; }

        /// <summary>El video publicado (en una serie, la primera parte), o null.</summary>
        public MiTuboOwnVideo? Video { get; }

        /// <summary>Lo que descubriste con este video (<see cref="MiTuboStudioRules.FoundShorts"/>, ...).</summary>
        public IReadOnlyList<string> Found { get; }
    }
}

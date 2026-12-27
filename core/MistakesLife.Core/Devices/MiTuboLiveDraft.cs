namespace MistakesLife.Core.Devices
{
    /// <summary>Lo que el jugador prepara antes de empezar un directo de MiTubo. Lo revisa <see cref="MiTuboLiveRules.Check"/>.</summary>
    public sealed class MiTuboLiveDraft
    {
        /// <summary>De qué es el directo (una categoría abierta).</summary>
        public string CategoryId { get; set; } = string.Empty;

        /// <summary>La meta que se ve en pantalla: <see cref="MiTuboLiveRules.GoalSubscribers"/> o <see cref="MiTuboLiveRules.GoalMicrophone"/>.</summary>
        public string Goal { get; set; } = MiTuboLiveRules.GoalSubscribers;

        /// <summary>Quién de tu gente te ayuda a moderar, o null.</summary>
        public int? ModeratorId { get; set; }

        /// <summary>Avisar a tus suscriptores.</summary>
        public bool Notify { get; set; } = true;

        /// <summary>Chat lento: menos pesados, pero también menos ambiente.</summary>
        public bool SlowChat { get; set; }
    }
}

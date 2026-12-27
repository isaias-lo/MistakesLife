using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El directo de MiTubo en curso, o su resumen si ya terminó (<see cref="Finished"/>).</summary>
    public sealed class MiTuboLiveView
    {
        public string Title { get; internal set; } = string.Empty;

        public string CategoryId { get; internal set; } = string.Empty;

        /// <summary>Cuánta gente mira ahora.</summary>
        public string Viewers { get; internal set; } = string.Empty;

        /// <summary>"42 min" o "1 h 12".</summary>
        public string Time { get; internal set; } = string.Empty;

        /// <summary>Si todavía no llega la primera línea.</summary>
        public bool JustStarted { get; internal set; }

        /// <summary>Si ya pasó el último rato: lo que sigue es terminar.</summary>
        public bool LastStep { get; internal set; }

        /// <summary>La meta que se ve en pantalla ("Micrófono nuevo").</summary>
        public string Goal { get; internal set; } = string.Empty;

        /// <summary>"$12.000 de $79.990", o cuántos suscriptores pide.</summary>
        public string GoalProgress { get; internal set; } = string.Empty;

        /// <summary>De 0 a 1.</summary>
        public float GoalShare { get; internal set; }

        /// <summary>El chat, de lo más viejo a lo más nuevo.</summary>
        public IReadOnlyList<MiTuboLiveLineView> Lines { get; internal set; } = Array.Empty<MiTuboLiveLineView>();

        /// <summary>La encuesta que lanzó, con sus porcentajes (vacía si no).</summary>
        public IReadOnlyList<MiTuboShareView> Poll { get; internal set; } = Array.Empty<MiTuboShareView>();

        /// <summary>Lo que puede hacer en vivo; cerrado si ya lo hizo o todavía no se puede.</summary>
        public IReadOnlyList<MiTuboChoiceView> Actions { get; internal set; } = Array.Empty<MiTuboChoiceView>();

        /// <summary>Lo que hay que resolver (pregunta), o vacío.</summary>
        public string AskTitle { get; internal set; } = string.Empty;

        /// <summary>La línea que trajo el problema.</summary>
        public MiTuboLiveLineView? AskLine { get; internal set; }

        /// <summary>Cómo se puede resolver.</summary>
        public IReadOnlyList<MiTuboReplyOptionView> Answers { get; internal set; } = Array.Empty<MiTuboReplyOptionView>();

        /// <summary>Quién modera, o null.</summary>
        public MiTuboCompanionView? Moderator { get; internal set; }

        public HomeMemberView? Player { get; internal set; }

        /// <summary>El adulto que sale contigo si tienes menos de 16, o null.</summary>
        public HomeMemberView? Adult { get; internal set; }

        /// <summary>Si ya terminó: lo que sigue es el resumen.</summary>
        public bool Finished { get; internal set; }

        /// <summary>Lo más que hubo mirando a la vez.</summary>
        public string Peak { get; internal set; } = string.Empty;

        /// <summary>"+12".</summary>
        public string NewSubscribers { get; internal set; } = string.Empty;

        /// <summary>La idea que ganó la encuesta, o vacío.</summary>
        public string PollWinner { get; internal set; } = string.Empty;

        /// <summary>El recibo de aportes: lo que dieron, lo que se queda la app y lo tuyo (vacíos si no hubo).</summary>
        public string Raised { get; internal set; } = string.Empty;

        public string AppShare { get; internal set; } = string.Empty;

        public string Yours { get; internal set; } = string.Empty;

        /// <summary>Por qué no hay aportes, si todavía no puede recibirlos.</summary>
        public string NoSupport { get; internal set; } = string.Empty;

        public bool GoalMet { get; internal set; }

        /// <summary>Quiénes de tu gente estuvieron.</summary>
        public IReadOnlyList<MiTuboContactView> Present { get; internal set; } = Array.Empty<MiTuboContactView>();

        /// <summary>Hasta tres momentos del chat para recordar.</summary>
        public IReadOnlyList<MiTuboLiveLineView> Best { get; internal set; } = Array.Empty<MiTuboLiveLineView>();

        /// <summary>El precio del micrófono si ya se puede ofrecer (vacío si no toca).</summary>
        public string Microphone { get; internal set; } = string.Empty;

        /// <summary>Si le alcanza para comprarlo.</summary>
        public bool CanBuyMicrophone { get; internal set; }
    }
}

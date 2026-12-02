using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La entrevista en persona en la oficina (D15-3f), lista para mostrar sobre la escena de la sala
    /// de reuniones: quién te entrevista, cuándo, lo que se van diciendo (todo escrito), la pregunta
    /// que va con sus respuestas y, al final, la oferta si te la hacen ahí mismo.
    /// </summary>
    public sealed class MeetingView
    {
        public MeetingView(MeetingStage stage, string company, string interviewerName, string interviewerRole, int? interviewerId,
            string when, string position, IReadOnlyList<CallLineView> lines, CallQuestionView? question, CallOfferView? offer)
        {
            Stage = stage;
            Company = company;
            InterviewerName = interviewerName;
            InterviewerRole = interviewerRole;
            InterviewerId = interviewerId;
            When = when;
            Position = position;
            Lines = lines;
            Question = question;
            Offer = offer;
        }

        public MeetingStage Stage { get; }

        /// <summary>El nombre de la empresa (en mayúsculas en la placa de la pared).</summary>
        public string Company { get; }

        /// <summary>"Paula Contreras".</summary>
        public string InterviewerName { get; }

        /// <summary>"Sería tu jefa".</summary>
        public string InterviewerRole { get; }

        /// <summary>Quien te entrevista, para su foto carnet; null si ya no está.</summary>
        public int? InterviewerId { get; }

        /// <summary>"Jueves 10:00".</summary>
        public string When { get; }

        /// <summary>"Entrevista · Analista programador".</summary>
        public string Position { get; }

        /// <summary>Lo que se ha dicho en la sala, en orden.</summary>
        public IReadOnlyList<CallLineView> Lines { get; }

        /// <summary>La pregunta que va (con sus respuestas), o null si no están en las preguntas.</summary>
        public CallQuestionView? Question { get; }

        /// <summary>La oferta en persona, o null.</summary>
        public CallOfferView? Offer { get; }
    }
}

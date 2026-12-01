using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La llamada de una empresa para la pantalla (D15-3e): quién llama, por qué aviso, en qué
    /// parte va y lo que se han dicho. Todo va escrito: no hay voz ni timbre.
    /// </summary>
    public sealed class PhoneCallView
    {
        public PhoneCallView(PhoneCallStage stage, string callerName, string callerInitials, string role, string about, string applied,
            string when, string clock, bool returned, IReadOnlyList<CallLineView> transcript, CallQuestionView? question, CallOfferView? offer)
        {
            Stage = stage;
            CallerName = callerName;
            CallerInitials = callerInitials;
            Role = role;
            About = about;
            Applied = applied;
            When = when;
            Clock = clock;
            Returned = returned;
            Transcript = transcript;
            Question = question;
            Offer = offer;
        }

        public PhoneCallStage Stage { get; }

        public string CallerName { get; }

        /// <summary>Las iniciales para su foto.</summary>
        public string CallerInitials { get; }

        /// <summary>"Selección · Bits del Maipo".</summary>
        public string Role { get; }

        /// <summary>"Llamada · Junior · Desarrollo".</summary>
        public string About { get; }

        /// <summary>"Postulaste a este aviso hace una semana".</summary>
        public string Applied { get; }

        /// <summary>El día y la hora ("Martes 14:20").</summary>
        public string When { get; }

        /// <summary>Cuánto lleva la llamada ("En llamada · 3:40").</summary>
        public string Clock { get; }

        /// <summary>Si es una llamada que tú devolviste.</summary>
        public bool Returned { get; }

        /// <summary>La conversación hasta ahora, la primera línea primero.</summary>
        public IReadOnlyList<CallLineView> Transcript { get; }

        /// <summary>La pregunta que va, mientras hablan; si no, null.</summary>
        public CallQuestionView? Question { get; }

        /// <summary>La oferta, si te ofrecen la pega; si no, null.</summary>
        public CallOfferView? Offer { get; }
    }
}

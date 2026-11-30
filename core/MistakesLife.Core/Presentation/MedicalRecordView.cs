using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ficha médica del jugador como papel (boceto B de D8-1): diagnósticos, remedios, alergias
    /// y riesgos por hábitos. La misma vista sirve para el documento adjunto de un correo, como
    /// estaba la ficha el día que llegó (sin riesgos: esos son de hoy).
    /// </summary>
    public sealed class MedicalRecordView
    {
        public MedicalRecordView(string title, string subtitle, IReadOnlyList<MedicalLineView> diagnoses, string emptyLine,
            IReadOnlyList<MedicalLineView> medicines, MedicalLineView allergies, IReadOnlyList<MedicalLineView> risks)
        {
            Title = title;
            Subtitle = subtitle;
            Diagnoses = diagnoses;
            EmptyLine = emptyLine;
            Medicines = medicines;
            Allergies = allergies;
            Risks = risks;
        }

        /// <summary>"Ficha médica".</summary>
        public string Title { get; }

        /// <summary>La previsión y el día de la ficha: "Fonasa · al 23 de mayo".</summary>
        public string Subtitle { get; }

        /// <summary>Los diagnósticos, del más antiguo al más nuevo.</summary>
        public IReadOnlyList<MedicalLineView> Diagnoses { get; }

        /// <summary>Lo que se muestra si no tiene diagnósticos ("Sin diagnósticos").</summary>
        public string EmptyLine { get; }

        /// <summary>Los remedios de los diagnósticos que se trata.</summary>
        public IReadOnlyList<MedicalLineView> Medicines { get; }

        /// <summary>Sus alergias ("Ninguna conocida": el juego todavía no tiene alergias).</summary>
        public MedicalLineView Allergies { get; }

        /// <summary>Los riesgos por hábitos de hoy (vacío en un documento de un correo).</summary>
        public IReadOnlyList<MedicalLineView> Risks { get; }
    }
}

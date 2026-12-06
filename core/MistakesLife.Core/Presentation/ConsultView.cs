using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu última consulta (enfermedades comunes, parte 1, boceto B aprobado por Isaias el
    /// 06-12-2026): el nombre de lo que tienes, quién te lo dijo, el reposo, el remedio y por qué
    /// te pasó, con las causas de tu vida que vio la médica.
    /// </summary>
    public sealed class ConsultView
    {
        public ConsultView(string diagnosisId, string title, string doctor, string when, string rest, string medicine,
            IReadOnlyList<ConsultCauseView> causes, string advice)
        {
            DiagnosisId = diagnosisId;
            Title = title;
            Doctor = doctor;
            When = when;
            Rest = rest;
            Medicine = medicine;
            Causes = causes;
            Advice = advice;
        }

        /// <summary>El diagnóstico (<c>diagnostico.lumbago</c>).</summary>
        public string DiagnosisId { get; }

        /// <summary>"Lumbago".</summary>
        public string Title { get; }

        /// <summary>"Dra. Paula Rojas" o, si no fue con alguien con nombre, el lugar ("Cesfam").</summary>
        public string Doctor { get; }

        /// <summary>"Marzo · semana 2".</summary>
        public string When { get; }

        /// <summary>"Reposo: 2 semanas · licencia médica", o vacío si no te dio reposo.</summary>
        public string Rest { get; }

        /// <summary>"Metformina 850 mg · 2 al día", o vacío.</summary>
        public string Medicine { get; }

        /// <summary>Lo que te dijo de tu vida: primero lo que subió el riesgo y después lo que estaba bien.</summary>
        public IReadOnlyList<ConsultCauseView> Causes { get; }

        /// <summary>Lo que te recomienda, o vacío si no viste ninguna causa.</summary>
        public string Advice { get; }
    }
}

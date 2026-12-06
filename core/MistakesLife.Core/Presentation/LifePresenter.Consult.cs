using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Health;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La consulta de las enfermedades comunes (parte 1, bocetos aprobados por Isaias el
    /// 06-12-2026): el nombre de lo que tienes y por qué te pasó lo dice la médica, no el momento.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas semanas se sigue viendo tu última consulta en Salud.</summary>
        public const int ConsultWeeks = 8;

        /// <summary>
        /// Tu última consulta por una enfermedad con causas (las de esta parte, la hipertensión, la
        /// diabetes), si fue hace menos de <see cref="ConsultWeeks"/> semanas; si no, null.
        /// </summary>
        public ConsultView? LastConsult()
        {
            Character player = Session.World.Player;
            GameDate today = Session.World.Date;
            MedicalEntry? entry = player.MedicalRecord
                .Where(e => Session.Content.Diagnosis(e.DiagnosisId)?.Causes.Count > 0)
                .LastOrDefault();
            if (entry == null || today.WeeksSince(entry.Date) >= ConsultWeeks)
            {
                return null;
            }

            return Consult(player, entry);
        }

        private ConsultView Consult(Character player, MedicalEntry entry)
        {
            DiagnosisDefinition diagnosis = Session.Content.Diagnosis(entry.DiagnosisId)!;
            Character? doctor = entry.DoctorId == null ? null : Session.World.Characters.FirstOrDefault(c => c.Id == entry.DoctorId.Value);
            string doctorLine = doctor == null ? T("ui.consulta.medico_de_turno") : FullName(doctor);

            // El reposo es la licencia que te dieron por eso ese día, en semanas (nunca días).
            SickLeave? leave = player.SickLeaves.LastOrDefault(l => l.CauseId == diagnosis.Id && l.Start.TotalWeeks >= entry.Date.TotalWeeks
                && l.Start.TotalWeeks <= entry.Date.TotalWeeks + 1);
            string rest = string.Empty;
            if (leave != null)
            {
                int weeks = Math.Max(1, (int)Math.Ceiling(leave.Days / 7.0));
                rest = weeks == 1 ? T("ui.consulta.reposo.una") : Text("ui.consulta.reposo", weeks);
            }

            string medicine = diagnosis.Medicine == null || entry.State != MedicalEntry.Treated
                ? string.Empty
                : T(diagnosis.Medicine) + " · " + T(diagnosis.Medicine + ".dosis");

            // Primero lo que subió el riesgo, después lo que estaba bien.
            var causes = diagnosis.Causes.Where(c => entry.Causes.Contains(c.Id)).Select(c => new ConsultCauseView(T(c.Id), true))
                .Concat(diagnosis.Causes.Where(c => !entry.Causes.Contains(c.Id)).Select(c => new ConsultCauseView(T(c.Id + ".bien"), false)))
                .ToList();
            string advice = entry.Causes.Count > 0 ? T("ui.consulta.consejo") : T("ui.consulta.sin_causas");
            return new ConsultView(diagnosis.Id, T(diagnosis.Id), doctorLine, DateLabel(entry.Date), rest, medicine, causes, advice);
        }
    }
}

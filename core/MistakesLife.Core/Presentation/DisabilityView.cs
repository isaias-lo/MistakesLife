using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El expediente "Tu invalidez" (D8-3b, boceto F), ya traducido, o el dictamen que llega adjunto
    /// en un correo (boceto D). Trae las ideas del tablero que eligió Isaias el 05-12-2026: los pasos
    /// del trámite (1), la regla del porcentaje (5), antes y ahora (6) y quién te paga (7). Ningún
    /// plazo se cuenta en días: todo va en meses (regla de Isaias del 05-12-2026).
    /// </summary>
    public sealed class DisabilityView
    {
        public DisabilityView(string title, string subtitle, string stamp, string stampTone, IReadOnlyList<DisabilityStepView> steps,
            string stepNote, int lossPercent, int partialFrom, int totalFrom, string scaleLabel, string scaleNote,
            IReadOnlyList<(string Label, string Amount)> compare, string compareNote, string compareTone,
            IReadOnlyList<DisabilityStepView> payers, IReadOnlyList<MedicalLineView> lines, string summary,
            IReadOnlyList<DisabilityStepView> folder, string folderNote, string recordTitle, IReadOnlyList<string> record, string recordNote)
        {
            Title = title;
            Subtitle = subtitle;
            Stamp = stamp;
            StampTone = stampTone;
            Steps = steps;
            StepNote = stepNote;
            LossPercent = lossPercent;
            PartialFrom = partialFrom;
            TotalFrom = totalFrom;
            ScaleLabel = scaleLabel;
            ScaleNote = scaleNote;
            Compare = compare;
            CompareNote = compareNote;
            CompareTone = compareTone;
            Payers = payers;
            Lines = lines;
            Summary = summary;
            Folder = folder;
            FolderNote = folderNote;
            RecordTitle = recordTitle;
            Record = record;
            RecordNote = recordNote;
        }

        /// <summary>"Tu invalidez" o "Dictamen de invalidez".</summary>
        public string Title { get; }

        /// <summary>"Comisión Médica Regional · N° 4.812".</summary>
        public string Subtitle { get; }

        /// <summary>El timbre: "En trámite", "Invalidez total", "Rechazada", "Reclamada".</summary>
        public string Stamp { get; }

        /// <summary>El tono del timbre (<see cref="MedicalLineView.ToneGood"/>, malo o neutro).</summary>
        public string StampTone { get; }

        /// <summary>Los pasos del trámite: pedida, comisión, dictamen y, si reclamaste, el reclamo. Vacío en el papel del correo.</summary>
        public IReadOnlyList<DisabilityStepView> Steps { get; }

        /// <summary>Qué viene ahora: "La comisión te cita en junio". Vacío si ya terminó.</summary>
        public string StepNote { get; }

        /// <summary>La pérdida de capacidad de trabajo del dictamen, de 0 a 100; -1 si no hay dictamen o no se sabe.</summary>
        public int LossPercent { get; }

        /// <summary>Desde qué porcentaje es invalidez parcial (50 en Chile).</summary>
        public int PartialFrom { get; }

        /// <summary>Desde qué porcentaje es invalidez total (dos tercios en Chile).</summary>
        public int TotalFrom { get; }

        /// <summary>"71 % · invalidez total", en palabras, para leer junto a la regla.</summary>
        public string ScaleLabel { get; }

        /// <summary>"Menos de 50 %: rechazada. De 50 % a menos de dos tercios: parcial. Dos tercios o más: total."</summary>
        public string ScaleNote { get; }

        /// <summary>Antes y ahora: "Tu sueldo" y "Tu pensión" con sus montos al mes. Vacío sin pensión.</summary>
        public IReadOnlyList<(string Label, string Amount)> Compare { get; }

        /// <summary>"$285.000 menos al mes · $3.420.000 menos al año".</summary>
        public string CompareNote { get; }

        /// <summary>El tono de la diferencia (malo si es menos plata).</summary>
        public string CompareTone { get; }

        /// <summary>Quién te paga en cada etapa: tu sueldo, la licencia, la pensión y la vejez. Vacío sin pensión.</summary>
        public IReadOnlyList<DisabilityStepView> Payers { get; }

        /// <summary>Lo demás del expediente: la causa, tu secuela, el grado, tu pega y el reclamo.</summary>
        public IReadOnlyList<MedicalLineView> Lines { get; }

        /// <summary>
        /// La carpeta que llevas a la comisión (idea 3, D8-3b parte 2): tu carnet, el informe de tu
        /// médica, tus licencias por la misma causa y los exámenes (que pide la comisión si hacen
        /// falta). Vacía en el papel del correo.
        /// </summary>
        public IReadOnlyList<DisabilityStepView> Folder { get; }

        /// <summary>"Los papeles ayudan, pero no deciden solos: la comisión te examina."</summary>
        public string FolderNote { get; }

        /// <summary>"Acta · Comisión Médica Regional", o vacío si todavía no vas a la comisión.</summary>
        public string RecordTitle { get; }

        /// <summary>Lo que quedó escrito en el acta (idea 4): lo que contaste, con letra de máquina.</summary>
        public IReadOnlyList<string> Record { get; }

        /// <summary>"Tres médicos · presidió la Dra. Fuentes".</summary>
        public string RecordNote { get; }

        /// <summary>La línea corta para la fila de Salud: "Invalidez total · tu AFP te paga la pensión".</summary>
        public string Summary { get; }
    }
}

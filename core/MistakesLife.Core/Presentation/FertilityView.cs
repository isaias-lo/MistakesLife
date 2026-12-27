using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu embarazo" o "Buscar un hijo" en Salud (D8-5c, bocetos B, C y E aprobados por Isaias el 21-12-2026, ideas 81
    /// y 83). Solo existe si hay un embarazo que ya se sabe, si buscan un hijo o si tiene óvulos congelados.
    /// </summary>
    public sealed class FertilityView
    {
        public string Title { get; set; } = string.Empty;

        /// <summary>La línea de la fila en la entrada de Salud.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Si es la página del embarazo; si no, la de buscar un hijo.</summary>
        public bool Pregnant { get; set; }

        /// <summary>Las dos personas, primero quien lleva (o llevaría) el embarazo.</summary>
        public IReadOnlyList<FertilityPersonView> Couple { get; set; } = new List<FertilityPersonView>();

        /// <summary>En qué mes va, de 1 a 9 (0 si no hay embarazo).</summary>
        public int Month { get; set; }

        public IReadOnlyList<PregnancyMonthView> Months { get; set; } = new List<PregnancyMonthView>();

        /// <summary>La ecografía de este mes ("Ecografias/mes_5"), o vacío (el primer mes, o si van a darla en adopción).</summary>
        public string Scan { get; set; } = string.Empty;

        public string ScanCaption { get; set; } = string.Empty;

        /// <summary>La pieza que preparan, en 3D ("salida.pieza_bebe_2"), o vacío.</summary>
        public string RoomModel { get; set; } = string.Empty;

        public string RoomCaption { get; set; } = string.Empty;

        /// <summary>Quién habla ("La matrona, en el control del mes 5" o "Lo que dijo su médica") y lo que dice.</summary>
        public string NoteTitle { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        /// <summary>El tratamiento en curso: el camino, sus líneas y cuándo es el próximo intento. Vacío si no hay.</summary>
        public string TreatmentTitle { get; set; } = string.Empty;

        public IReadOnlyList<string> TreatmentLines { get; set; } = new List<string>();

        public string TreatmentStamp { get; set; } = string.Empty;

        /// <summary>Los caminos para comparar; vacío si todavía no toca elegir.</summary>
        public IReadOnlyList<FertilityPathView> Paths { get; set; } = new List<FertilityPathView>();

        /// <summary>Si pueden pedir hora para los exámenes desde aquí.</summary>
        public bool CanAskExams { get; set; }

        /// <summary>Por qué el botón de los exámenes está apagado, si lo está.</summary>
        public string AskExamsNote { get; set; } = string.Empty;

        /// <summary>Los óvulos congelados: "Guardados a los 32 años", o vacío.</summary>
        public string Frozen { get; set; } = string.Empty;
    }
}

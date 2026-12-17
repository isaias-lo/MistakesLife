using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ficha "Lo que heredaste" (herencia F2c-2, boceto A aprobado por Isaias el 06-12-2026): un papel con
    /// quién murió, el sobre del testamento si lo hubo (idea 12), cada bien y deuda que dejó, tu parte en
    /// amarillo, el reparto entre todos los herederos (idea 14), cuánto vale hoy lo que heredaste (idea 16) y,
    /// si eras menor, quién lo administra hasta tus 18.
    /// </summary>
    public sealed class InheritanceView
    {
        /// <summary>Qué herencia es (su lugar en la lista de herencias del jugador).</summary>
        public int Index { get; set; }

        /// <summary>"Lo que heredaste".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>El mes y tu edad de entonces ("marzo · 15 años").</summary>
        public string When { get; set; } = string.Empty;

        /// <summary>Quién murió, para su foto carnet (en blanco y negro: ya no está).</summary>
        public int DeceasedId { get; set; }

        /// <summary>"Tu abuela Rosa Jara".</summary>
        public string DeceasedName { get; set; } = string.Empty;

        /// <summary>"1984-2063 · murió en Puente Alto a los 79".</summary>
        public string DeceasedLine { get; set; } = string.Empty;

        /// <summary>El timbre del papel ("Posesión efectiva inscrita", "Guardada hasta tus 18", "Sin bienes").</summary>
        public string Stamp { get; set; } = string.Empty;

        /// <summary>Si el timbre es malo (las deudas se comieron todo).</summary>
        public bool StampBad { get; set; }

        /// <summary>Si dejó testamento.</summary>
        public bool HasWill { get; set; }

        /// <summary>La línea del sobre del testamento ("Testamento · ante notario"), vacía sin testamento.</summary>
        public string WillTitle { get; set; } = string.Empty;

        /// <summary>Lo que dice el testamento, a mano y corto ("Dejo la parte libre a mi nieta Antonia.").</summary>
        public string WillQuote { get; set; } = string.Empty;

        /// <summary>"Lo escribió tu papá hace 29 años, cuando tenía 52." (si firmó su testamento en el juego), o vacío.</summary>
        public string WillWritten { get; set; } = string.Empty;

        /// <summary>Si te eligió a ti en el testamento.</summary>
        public bool ChoseYou { get; set; }

        /// <summary>Los bienes y las deudas que dejó: el nombre, el monto y si resta (deuda).</summary>
        public List<(string Label, string Amount, bool Debt)> Items { get; set; } = new List<(string, string, bool)>();

        /// <summary>"Lo que dejó".</summary>
        public string TotalLabel { get; set; } = string.Empty;

        /// <summary>Lo que quedó para repartir (bienes menos deudas).</summary>
        public string TotalAmount { get; set; } = string.Empty;

        /// <summary>"Tu parte", "Tu parte y la que te eligió" o "No te tocó nada".</summary>
        public string YourLabel { get; set; } = string.Empty;

        /// <summary>Lo que te tocó ("+ $14.235.000").</summary>
        public string YourAmount { get; set; } = string.Empty;

        /// <summary>Una nota bajo tu parte: el impuesto o por qué no heredaste nada. Puede estar vacía.</summary>
        public string YourNote { get; set; } = string.Empty;

        /// <summary>El reparto entre todos (idea 14): nombre corto, parte de 0 a 1 y si eres tú. Vacía en herencias viejas.</summary>
        public List<(string Label, float Share, bool You)> Shares { get; set; } = new List<(string, float, bool)>();

        /// <summary>"Quién más hereda" en una frase. Puede estar vacía.</summary>
        public string Others { get; set; } = string.Empty;

        /// <summary>Si eras menor: quién lo administra y cuándo pasa a tu cuenta. Vacía si no.</summary>
        public string HeldNote { get; set; } = string.Empty;

        /// <summary>El recuerdo que te quedó (idea 13): "reloj", "maquina_coser" o "radio"; vacío si ninguno.</summary>
        public string KeepsakeId { get; set; } = string.Empty;

        /// <summary>"La máquina de coser de tu abuela Rosa ahora está en tu pieza." Vacía si no te quedó nada.</summary>
        public string KeepsakeLine { get; set; } = string.Empty;

        /// <summary>"Tu parte de la casa" (F2c-3): vacía si no heredaste parte de una casa con más herederos.</summary>
        public string HomeLabel { get; set; } = string.Empty;

        /// <summary>Cuánto vale tu parte de la casa.</summary>
        public string HomeAmount { get; set; } = string.Empty;

        /// <summary>Qué pasó con la casa: "Por decidir en la notaría", "No la vendiste", "Se vendió", "Vendiste tu parte".</summary>
        public string HomeStatus { get; set; } = string.Empty;

        /// <summary>Si la casa todavía está por decidir.</summary>
        public bool HomePending { get; set; }

        /// <summary>Cuánto vale hoy lo que heredaste (idea 16). Vacía si fue este año o no heredaste nada.</summary>
        public string TodayLine { get; set; } = string.Empty;
    }
}

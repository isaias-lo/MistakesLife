namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu arriendo en Dónde vives (D7a-3): qué arriendas, tu contrato, tu parte y el viaje a la pega.</summary>
    public sealed class LeaseView
    {
        public LeaseView(string title, string typeId, string contractLabel, string shareLabel, string commuteLabel, string leaveNote)
        {
            Title = title;
            TypeId = typeId;
            ContractLabel = contractLabel;
            ShareLabel = shareLabel;
            CommuteLabel = commuteLabel;
            LeaveNote = leaveNote;
        }

        /// <summary>"Depto de 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>"vivienda.depto_dos_dormitorios".</summary>
        public string TypeId { get; }

        /// <summary>"Quedan 7 meses de contrato" o "Sigue mes a mes".</summary>
        public string ContractLabel { get; }

        /// <summary>"Tu parte del arriendo: $260.000 (con 1 roomie)".</summary>
        public string ShareLabel { get; }

        /// <summary>"A tu pega: Metro Línea 5 y Línea 1 · 50 min" o vacío.</summary>
        public string CommuteLabel { get; }

        /// <summary>"Si te vas antes, pierdes la garantía de $450.000" o "Te devuelven la garantía".</summary>
        public string LeaveNote { get; }
    }
}

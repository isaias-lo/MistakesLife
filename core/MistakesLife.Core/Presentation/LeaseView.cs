using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu arriendo en Dónde vives (D7a-3): qué arriendas, tu contrato, tu parte y el viaje a la pega.</summary>
    public sealed class LeaseView
    {
        public LeaseView(string title, string typeId, string contractLabel, string shareLabel, string commuteLabel, string leaveNote, string formId, string classId, string shareAmount, IReadOnlyList<ProfileRowView>? neighbors = null)
        {
            Neighbors = neighbors ?? System.Array.Empty<ProfileRowView>();
            FormId = formId;
            Class = classId;
            ShareAmount = shareAmount;
            Title = title;
            TypeId = typeId;
            ContractLabel = contractLabel;
            ShareLabel = shareLabel;
            CommuteLabel = commuteLabel;
            LeaveNote = leaveNote;
        }

        /// <summary>Tus vecinos (D7a-5c): el nombre, la edad y si ya se conocen. Vacío si no tienes.</summary>
        public IReadOnlyList<ProfileRowView> Neighbors { get; }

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

        /// <summary>"vivienda.departamento" (para la foto 3D).</summary>
        public string FormId { get; }

        /// <summary>"baja", "media" o "alta" (para la foto 3D).</summary>
        public string Class { get; }

        /// <summary>Tu parte al mes, solo el monto: "$260.000" (el número grande de la pantalla).</summary>
        public string ShareAmount { get; }
    }
}

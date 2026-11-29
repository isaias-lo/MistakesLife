using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La ficha de una comuna (D7a-3): el viaje a la pega y los arriendos, con datos reales.</summary>
    public sealed class CommuneProfileView
    {
        public CommuneProfileView(string id, string name, string classLabel, string commuteLabel, string commuteNote, string rentsLabel, string rangeLabel, bool isHere, string fromAmount, IReadOnlyList<ProfileRowView> facts)
        {
            Facts = facts;
            FromAmount = fromAmount;
            Id = id;
            Name = name;
            ClassLabel = classLabel;
            CommuteLabel = commuteLabel;
            CommuteNote = commuteNote;
            RentsLabel = rentsLabel;
            RangeLabel = rangeLabel;
            IsHere = isHere;
        }

        /// <summary>Los datos reales de la comuna (D7a-5b): delitos, colegios, consultorios. Vacía si no hay.</summary>
        public IReadOnlyList<ProfileRowView> Facts { get; }

        /// <summary>"comuna.maipu".</summary>
        public string Id { get; }

        /// <summary>"Maipú".</summary>
        public string Name { get; }

        /// <summary>"clase media".</summary>
        public string ClassLabel { get; }

        /// <summary>"Metro Línea 5 y Línea 1 · 50 min".</summary>
        public string CommuteLabel { get; }

        /// <summary>"Te quita 1 tarde libre al mes" o vacío si no trabajas ni estudias.</summary>
        public string CommuteNote { get; }

        /// <summary>"3 tipos de vivienda · 9 avisos este mes".</summary>
        public string RentsLabel { get; }

        /// <summary>"$450.000 a $800.000".</summary>
        public string RangeLabel { get; }

        /// <summary>Si vives en esa comuna.</summary>
        public bool IsHere { get; }

        /// <summary>El arriendo más barato de este mes, solo el monto: "$180.000" (vacío si no hay avisos).</summary>
        public string FromAmount { get; }
    }
}

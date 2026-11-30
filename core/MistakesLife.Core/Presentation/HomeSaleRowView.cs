namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso de venta en la lista de la app de casas (D7b-1a).</summary>
    public sealed class HomeSaleRowView
    {
        public HomeSaleRowView(string id, string typeId, string formId, string classId, string title, string details, string priceLabel,
            string pesosLabel, string paymentLabel, bool meetsAll, string fitLabel)
        {
            Id = id;
            TypeId = typeId;
            FormId = formId;
            ClassId = classId;
            Title = title;
            Details = details;
            PriceLabel = priceLabel;
            PesosLabel = pesosLabel;
            PaymentLabel = paymentLabel;
            MeetsAll = meetsAll;
            FitLabel = fitLabel;
        }

        public string Id { get; }

        /// <summary>La vivienda, para su foto 3D.</summary>
        public string TypeId { get; }

        /// <summary>La forma genérica, para la foto de reserva.</summary>
        public string FormId { get; }

        /// <summary>"baja", "media" o "alta".</summary>
        public string ClassId { get; }

        /// <summary>"Depto de 2 dormitorios".</summary>
        public string Title { get; }

        /// <summary>"55 m² · 2 dormitorios · 1 baño · piso 4".</summary>
        public string Details { get; }

        /// <summary>"UF 2.370".</summary>
        public string PriceLabel { get; }

        /// <summary>"$97.975.800".</summary>
        public string PesosLabel { get; }

        /// <summary>"Al mes aprox. $520.000".</summary>
        public string PaymentLabel { get; }

        /// <summary>Si cumples todo lo que piden para comprarla con crédito.</summary>
        public bool MeetsAll { get; }

        /// <summary>En palabras: "✓ Cumples lo que piden" o "✗ Te falta pie" (nunca solo el color).</summary>
        public string FitLabel { get; }
    }
}

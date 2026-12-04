namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un banco en "¿Cómo la pagas?" (D7b-1c): su tasa, el dividendo con el pie y los años elegidos, y
    /// qué contestó a la preaprobación (sin pedir, revisando, preaprobado o el motivo del no).
    /// </summary>
    public sealed class HomeBankView
    {
        public HomeBankView(string bankId, string name, string rateLabel, string paymentLabel, string state, string statusLabel, bool canAccept)
        {
            BankId = bankId;
            Name = name;
            RateLabel = rateLabel;
            PaymentLabel = paymentLabel;
            State = state;
            StatusLabel = statusLabel;
            CanAccept = canAccept;
        }

        public string BankId { get; }

        /// <summary>"Banco Pacífico".</summary>
        public string Name { get; }

        /// <summary>"4 % al año en UF".</summary>
        public string RateLabel { get; }

        /// <summary>"Dividendo $412.000 al mes".</summary>
        public string PaymentLabel { get; }

        /// <summary>"sin_pedir", "revisando", "aprobado" o "rechazado".</summary>
        public string State { get; }

        /// <summary>"✓ Preaprobado", "✗ No: te falta pie" o "Revisando: contesta en unos días" (siempre en palabras).</summary>
        public string StatusLabel { get; }

        /// <summary>Si puede seguir con este crédito (se lo preaprobó).</summary>
        public bool CanAccept { get; }

        /// <summary>Por qué esa tasa, si el banco tiene rebajas: "Con tu sueldo en el banco", o lo que cobraría con el sueldo ahí. Vacío si no hay rebajas.</summary>
        public string RateNote { get; set; } = string.Empty;

        /// <summary>La cuota de hoy, con su año: "Año 1 · $ 574.000". Vacío si el país no muestra cómo sube la cuota.</summary>
        public string NowLabel { get; set; } = string.Empty;

        /// <summary>La cuota en unos años si la inflación sigue igual: "Año 6 · $ 1.420.000".</summary>
        public string LaterLabel { get; set; } = string.Empty;

        /// <summary>Cuántas veces la cuota de hoy es la de después (2.5 = dos veces y media), para dibujar las dos barras.</summary>
        public double LaterRatio { get; set; } = 1;
    }
}

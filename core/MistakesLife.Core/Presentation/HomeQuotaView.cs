namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu cuota UVA" (D7b-3d-4, pantalla G de los bocetos aprobados el 12-12-2026): cuánto pagas este mes en
    /// pesos y qué parte de lo que ganas se lleva, al lado del tope con que el banco te dio el crédito. Solo en
    /// los países que lo piden ("mide_sueldo"). Lo arma <c>LifePresenter.HomeQuota()</c>.
    /// </summary>
    public sealed class HomeQuotaView
    {
        /// <summary>"Tu cuota de este mes, en pesos".</summary>
        public string Title { get; internal set; } = string.Empty;

        public string Amount { get; internal set; } = string.Empty;

        /// <summary>Por qué sube ("Sube con la inflación (UVA)").</summary>
        public string Note { get; internal set; } = string.Empty;

        /// <summary>Qué parte de lo que ganas se lleva (0.34 = 34 %), o null si no ganas nada.</summary>
        public double? Share { get; internal set; }

        /// <summary>La parte máxima con que el banco te la dio (0.25 = 25 %).</summary>
        public double Limit { get; internal set; }

        /// <summary>Hasta dónde llega la regla del dibujo (la parte más grande que muestra).</summary>
        public double Scale { get; internal set; }

        public string ShareTitle { get; internal set; } = string.Empty;

        /// <summary>"34 %", sobre la marca.</summary>
        public string ShareLabel { get; internal set; } = string.Empty;

        /// <summary>"0 %" y "25 %": los extremos de la zona que acepta el banco.</summary>
        public string LowLabel { get; internal set; } = string.Empty;

        public string LimitLabel { get; internal set; } = string.Empty;

        /// <summary>La frase: si pasa del tope, cuánto es; si no, que está dentro.</summary>
        public string ShareNote { get; internal set; } = string.Empty;

        /// <summary>Si pasa del tope del banco (o no ganas nada).</summary>
        public bool Over { get; internal set; }

        /// <summary>El dato corto para la puerta en Tu casa: "$612.000 · 34 % de tu sueldo".</summary>
        public string DoorFact { get; internal set; } = string.Empty;

        /// <summary>Quien paga contigo (tu pareja), para su cara, o null.</summary>
        public int? PartnerId { get; internal set; }

        public string PartnerName { get; internal set; } = string.Empty;

        /// <summary>"Paga $306.000 de esta cuota".</summary>
        public string PartnerLine { get; internal set; } = string.Empty;
    }
}

using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "¿Cómo la pagas?" (D7b-1c), en la app de casas, para la casa que eligió: al contado si le
    /// alcanza, o con crédito eligiendo el pie y los años y pidiendo la preaprobación a los bancos.
    /// </summary>
    public sealed class HomePayView
    {
        public HomePayView(string title, string priceLabel, string cashLabel, bool canPayCash, IReadOnlyList<HomePayChoiceView> downOptions,
            IReadOnlyList<HomePayChoiceView> yearOptions, IReadOnlyList<RequirementView> requirements, IReadOnlyList<HomeBankView> banks,
            bool canRequest, string requestLabel, double downShare, int years, string note)
        {
            Title = title;
            PriceLabel = priceLabel;
            CashLabel = cashLabel;
            CanPayCash = canPayCash;
            DownOptions = downOptions;
            YearOptions = yearOptions;
            Requirements = requirements;
            Banks = banks;
            CanRequest = canRequest;
            RequestLabel = requestLabel;
            DownShare = downShare;
            Years = years;
            Note = note;
        }

        /// <summary>"Depto de 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>El precio acordado: "UF 2.230 · $92.188.200 hoy".</summary>
        public string PriceLabel { get; }

        /// <summary>"Al contado: $94.493.000 con los gastos" y, si no alcanza, cuánto falta.</summary>
        public string CashLabel { get; }

        public bool CanPayCash { get; }

        /// <summary>Los pies para elegir (desde el mínimo del país).</summary>
        public IReadOnlyList<HomePayChoiceView> DownOptions { get; }

        /// <summary>Los años para elegir.</summary>
        public IReadOnlyList<HomePayChoiceView> YearOptions { get; }

        /// <summary>Lo que piden los bancos con ese pie y esos años, con si lo cumple.</summary>
        public IReadOnlyList<RequirementView> Requirements { get; }

        /// <summary>Los bancos que dan créditos hipotecarios, con lo que contestó cada uno.</summary>
        public IReadOnlyList<HomeBankView> Banks { get; }

        /// <summary>Si puede pedir la preaprobación ahora (a los bancos que no le han contestado que sí).</summary>
        public bool CanRequest { get; }

        /// <summary>"Pedir la preaprobación a 2 bancos", o por qué no se puede.</summary>
        public string RequestLabel { get; }

        /// <summary>El pie elegido.</summary>
        public double DownShare { get; }

        /// <summary>Los años elegidos.</summary>
        public int Years { get; }

        /// <summary>Cómo funciona: "Cada banco contesta en una o dos semanas por correo..."</summary>
        public string Note { get; }

        /// <summary>
        /// Si no te alcanza el pie (D7b-1c2): cuánto te falta, en palabras. Null si te alcanza.
        /// Abajo vienen las salidas: tu familia (<see cref="Family"/>) y la meta de ahorro.
        /// </summary>
        public string? ShortLabel { get; set; }

        /// <summary>A quiénes de tu familia les puedes pedir ayuda para el pie, con lo que contestaron.</summary>
        public IReadOnlyList<HomeHelpView> Family { get; set; } = new List<HomeHelpView>();

        /// <summary>La meta de ahorro para el pie: cuánto llevas o en cuántos meses llegas. Null si no te falta.</summary>
        public string? SaveLabel { get; set; }

        /// <summary>Si puedes abrir la meta de ahorro por lo que te falta (ver <see cref="LifePresenter.SaveForDownPayment"/>).</summary>
        public bool CanSave { get; set; }

        /// <summary>Lo que se puede hacer con el sueldo de tu pareja: "Sumar el sueldo de Camila ($ 900.000)". Vacío si no tienes con quién pedir el crédito.</summary>
        public string PartnerLabel { get; set; } = string.Empty;

        /// <summary>El texto del botón: sumarlo o pedirlo solo.</summary>
        public string PartnerButton { get; set; } = string.Empty;

        /// <summary>Si ya está sumado el sueldo de tu pareja.</summary>
        public bool WithPartner { get; set; }

        /// <summary>Si se puede cambiar ahora (no mientras los bancos revisan).</summary>
        public bool CanTogglePartner { get; set; }
    }
}

using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Arrendar tu casa (D7b-3b, sección Casa aprobada por Isaias el 06-12-2026): publicarla en Mi Techo o
    /// Mudate con las cuentas reales a la vista, elegir entre los postulantes y ver a tu arrendatario.
    /// </summary>
    public sealed class HomeRentalView
    {
        public HomeRentalView(string stage, string note, string marketLabel, string yieldLabel, string dividendLabel, string balanceLabel, bool balanceGood,
            string taxLabel, IReadOnlyList<HomeRentalOptionView> prices, IReadOnlyList<HomeRentalOptionView> deposits, string brokerLabel,
            IReadOnlyList<TenantApplicantView> applicants, string tenantName, IReadOnlyList<ProfileRowView> tenantRows, bool canAskForHome, bool canMoveIn)
        {
            Stage = stage;
            Note = note;
            MarketLabel = marketLabel;
            YieldLabel = yieldLabel;
            DividendLabel = dividendLabel;
            BalanceLabel = balanceLabel;
            BalanceGood = balanceGood;
            TaxLabel = taxLabel;
            Prices = prices;
            Deposits = deposits;
            BrokerLabel = brokerLabel;
            Applicants = applicants;
            TenantName = tenantName;
            TenantRows = tenantRows;
            CanAskForHome = canAskForHome;
            CanMoveIn = canMoveIn;
        }

        /// <summary>"no_puede", "publicar", "esperando", "postulantes" o "arrendada".</summary>
        public string Stage { get; }

        /// <summary>Lo que pasa ahora ("Para arrendarla tienes que vivir en otro lado", "Te escriben en 2 semanas").</summary>
        public string Note { get; }

        /// <summary>"Casas como la tuya se arriendan en Maipú en $580.000 al mes".</summary>
        public string MarketLabel { get; }

        /// <summary>"Casas como la tuya se arriendan en Maipú" (el título del número grande).</summary>
        public string MarketTitle { get; set; } = string.Empty;

        /// <summary>"$580.000 al mes" (el número grande).</summary>
        public string MarketAmount { get; set; } = string.Empty;

        /// <summary>"Te deja 5,3 % al año de lo que vale".</summary>
        public string YieldLabel { get; }

        /// <summary>"Tu dividendo con seguros: $598.000" (vacío sin crédito).</summary>
        public string DividendLabel { get; }

        /// <summary>"Te sobran $..." o "Te faltan $..." cada mes entre el arriendo y el dividendo.</summary>
        public string BalanceLabel { get; }

        /// <summary>Si el arriendo alcanza para el dividendo.</summary>
        public bool BalanceGood { get; }

        /// <summary>"No paga impuesto a la renta (DFL2)" o vacío.</summary>
        public string TaxLabel { get; }

        /// <summary>Los precios que puedes pedir.</summary>
        public IReadOnlyList<HomeRentalOptionView> Prices { get; }

        /// <summary>Los meses de garantía que puedes pedir.</summary>
        public IReadOnlyList<HomeRentalOptionView> Deposits { get; }

        /// <summary>Lo que cobra y hace el corredor.</summary>
        public string BrokerLabel { get; }

        /// <summary>Quienes te escribieron.</summary>
        public IReadOnlyList<TenantApplicantView> Applicants { get; }

        /// <summary>"Camila Rojas, tu arrendataria" o vacío.</summary>
        public string TenantName { get; }

        /// <summary>El arriendo, desde cuándo, el reajuste, el contrato y cuándo se va.</summary>
        public IReadOnlyList<ProfileRowView> TenantRows { get; }

        /// <summary>Si puedes pedirle la casa.</summary>
        public bool CanAskForHome { get; }

        /// <summary>Si puedes mudarte a tu casa (está libre y no vives ahí).</summary>
        public bool CanMoveIn { get; }
    }
}

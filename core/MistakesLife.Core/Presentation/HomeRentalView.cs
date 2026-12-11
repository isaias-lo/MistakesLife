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

        /// <summary>
        /// La app donde pasa todo (regla del 07-12-2026: lo que haces en una app se vive como esa app):
        /// "mitecho" o "mudate". La pantalla toma sus colores y su logo.
        /// </summary>
        public string Brand { get; set; } = string.Empty;

        /// <summary>Tu aviso como lo ven los demás: "Casa pareada · Maipú".</summary>
        public string ListingLine { get; set; } = string.Empty;

        /// <summary>El letrero de la foto del aviso: "SE ARRIENDA" o "SE ALQUILA".</summary>
        public string Sign { get; set; } = string.Empty;

        /// <summary>"al mes" o "por mes", junto al precio grande.</summary>
        public string PerMonth { get; set; } = string.Empty;

        /// <summary>La caja de lo que entra: "Te pagarían" o "Te paga".</summary>
        public string InTitle { get; set; } = string.Empty;

        /// <summary>La caja de lo que sale: "Tu dividendo" o "Tu cuota UVA" (vacío si ya no debes).</summary>
        public string OutTitle { get; set; } = string.Empty;

        /// <summary>El monto de tu dividendo hoy (vacío si no debes).</summary>
        public string OutAmount { get; set; } = string.Empty;

        /// <summary>Qué tan llena va la barra del dividendo frente al arriendo (0 a 1); la del arriendo va llena si es mayor.</summary>
        public double OutShare { get; set; }

        /// <summary>Qué tan llena va la barra del arriendo (0 a 1).</summary>
        public double InShare { get; set; } = 1;

        /// <summary>"Te quedan al mes" o "Te faltan al mes".</summary>
        public string BalanceTitle { get; set; } = string.Empty;

        /// <summary>"+$68.000" o "−$40.000".</summary>
        public string BalanceAmount { get; set; } = string.Empty;

        /// <summary>La franja de lo que se arrienda en tu comuna (idea 1): "Se arrienda en Maipú".</summary>
        public string BandTitle { get; set; } = string.Empty;

        /// <summary>El arriendo bajo y alto de la franja.</summary>
        public string BandLow { get; set; } = string.Empty;

        /// <summary>El arriendo alto de la franja.</summary>
        public string BandHigh { get; set; } = string.Empty;

        /// <summary>Dónde empieza y termina la franja en la regla (0 a 1).</summary>
        public double BandFrom { get; set; }

        /// <summary>Dónde termina la franja en la regla (0 a 1).</summary>
        public double BandTo { get; set; }

        /// <summary>Lo que te rinde al año (idea 5), en grande: "5,1 %"; vacío si no hay con qué calcular.</summary>
        public string YieldBig { get; set; } = string.Empty;

        /// <summary>"Un depósito a plazo rinde 1 % al año sobre la inflación".</summary>
        public string YieldCompare { get; set; } = string.Empty;

        /// <summary>Si el arriendo rinde más que el depósito.</summary>
        public bool YieldBetter { get; set; }

        /// <summary>La persona que vive ahí (para su cara), o 0.</summary>
        public int TenantId { get; set; }

        /// <summary>Su nombre corto: "Carla Muñoz".</summary>
        public string TenantShort { get; set; } = string.Empty;

        /// <summary>"Desde marzo 2027 · contrato de 12 meses".</summary>
        public string TenantSince { get; set; } = string.Empty;

        /// <summary>El letrero sobre la foto de la casa arrendada: "Vive Carla".</summary>
        public string HouseCaption { get; set; } = string.Empty;

        /// <summary>El último recibo (idea 2), o null si todavía no paga ninguno a la cuenta.</summary>
        public RentReceiptView? Receipt { get; set; }

        /// <summary>Cuántos recibos hay debajo del último (para la pila, máximo 2).</summary>
        public int OlderReceipts { get; set; }

        /// <summary>"Así va el contrato".</summary>
        public string MonthsTitle { get; set; } = string.Empty;

        /// <summary>Los meses del año de contrato que corre: pagados (✓) y los que vienen.</summary>
        public IReadOnlyList<RentMonthView> Months { get; set; } = new List<RentMonthView>();

        /// <summary>"Próximo reajuste: septiembre, según el IPC".</summary>
        public string NextAdjust { get; set; } = string.Empty;

        /// <summary>
        /// El letrero 3D que pones frente a tu casa mientras la publicas (idea 14, D7b-3b-2): el modelo de
        /// Blender en el color de tu app ("letrero.mitecho"), o vacío si ya está arrendada.
        /// </summary>
        public string SignModel { get; set; } = string.Empty;

        /// <summary>Si tu arrendatario no paga (D7b-3b-2): el cobro, o null si paga al día.</summary>
        public RentTroubleView? Trouble { get; set; }

        /// <summary>El aviso falso que copió tus fotos (idea 10 de D7b-3b-2), o null.</summary>
        public CopiedListingView? Copy { get; set; }

        /// <summary>La contraoferta del reajuste que espera tu respuesta (idea 13), o null.</summary>
        public RentAdjustView? Adjust { get; set; }

        /// <summary>Tu referencia pendiente del arrendatario que se fue (idea 8), o null.</summary>
        public TenantReviewView? Review { get; set; }

        /// <summary>El gesto de su foto (idea 4: su cara cambia con cómo va la relación) y la palabra al lado.</summary>
        public string TenantExpression { get; set; } = string.Empty;

        public string TenantMood { get; set; } = string.Empty;

        /// <summary>El último mensaje de tu arrendatario por Mensajito (idea 7), o vacío.</summary>
        public string TenantMessage { get; set; } = string.Empty;

        /// <summary>Cuándo te lo mandó.</summary>
        public string TenantMessageWhen { get; set; } = string.Empty;

        /// <summary>"Pedir la casa" o "Terminar al vencer".</summary>
        public string AskLabel { get; set; } = string.Empty;

        /// <summary>El arriendo de la caja de lo que entra: "$480.000".</summary>
        public string InAmount { get; set; } = string.Empty;

        /// <summary>La garantía que pediste, en la carta de cada postulante: "Garantía: 1 mes".</summary>
        public string DepositNote { get; set; } = string.Empty;
    }
}

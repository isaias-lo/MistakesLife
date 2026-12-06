using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Mercado, la app de inversiones del celular: cómo está la bolsa hoy (el índice con su
    /// gráfico de la semana, el mes o el año, lo que más subió y bajó), todo lo que se transa por rubro, y lo tuyo
    /// (lo que tienes, cuánto ganas o pierdes y tus movimientos).
    /// </summary>
    public sealed class MercadoView
    {
        public MercadoView(string appName, string indexLabel, MercadoChangeView indexWeek, MercadoChangeView indexYear,
            IReadOnlyList<MercadoChartView> indexCharts, string phaseNote,
            IReadOnlyList<MercadoRowView> risers, IReadOnlyList<MercadoRowView> fallers, IReadOnlyList<MercadoSectorView> sectors,
            bool canTrade, string blockedNote, string cashLabel, string totalLabel, string gainLabel, MercadoChangeView gain,
            IReadOnlyList<MercadoHoldingView> holdings, IReadOnlyList<MercadoTradeView> trades, string taxNote,
            IReadOnlyList<MercadoOrderView> orders, IReadOnlyList<MercadoTipView>? tips = null, IReadOnlyList<MercadoMeetingView>? meetings = null)
        {
            Tips = tips ?? new List<MercadoTipView>();
            Meetings = meetings ?? new List<MercadoMeetingView>();
            AppName = appName;
            IndexLabel = indexLabel;
            IndexWeek = indexWeek;
            IndexYear = indexYear;
            IndexCharts = indexCharts;
            PhaseNote = phaseNote;
            Risers = risers;
            Fallers = fallers;
            Sectors = sectors;
            CanTrade = canTrade;
            BlockedNote = blockedNote;
            CashLabel = cashLabel;
            TotalLabel = totalLabel;
            GainLabel = gainLabel;
            Gain = gain;
            Holdings = holdings;
            Trades = trades;
            TaxNote = taxNote;
            Orders = orders;
        }

        public string AppName { get; }


        /// <summary>El índice de la bolsa, en puntos.</summary>
        public string IndexLabel { get; }

        public MercadoChangeView IndexWeek { get; }

        public MercadoChangeView IndexYear { get; }

        /// <summary>Los gráficos de línea del índice: la semana, el mes y el año, en ese orden.</summary>
        public IReadOnlyList<MercadoChartView> IndexCharts { get; }

        /// <summary>Si la economía está en recesión o crisis, lo dice; si no, vacío.</summary>
        public string PhaseNote { get; }

        /// <summary>Lo que más subió en la semana.</summary>
        public IReadOnlyList<MercadoRowView> Risers { get; }

        /// <summary>Lo que más bajó en la semana.</summary>
        public IReadOnlyList<MercadoRowView> Fallers { get; }

        public IReadOnlyList<MercadoSectorView> Sectors { get; }

        /// <summary>Si puedes comprar (tienes cuenta en el banco).</summary>
        public bool CanTrade { get; }

        /// <summary>Por qué no puedes comprar, o vacío.</summary>
        public string BlockedNote { get; }

        /// <summary>La plata de tu cuenta del banco, con la que compras.</summary>
        public string CashLabel { get; }

        /// <summary>Lo que vale hoy todo lo que tienes en la bolsa.</summary>
        public string TotalLabel { get; }

        /// <summary>La plata que ganas o pierdes con lo que tienes hoy.</summary>
        public string GainLabel { get; }

        public MercadoChangeView Gain { get; }

        public IReadOnlyList<MercadoHoldingView> Holdings { get; }

        /// <summary>Tus últimos movimientos, el más nuevo primero.</summary>
        public IReadOnlyList<MercadoTradeView> Trades { get; }

        /// <summary>Lo que llevas ganado al vender este año y el impuesto que pagará en la declaración; vacío si nada.</summary>
        public string TaxNote { get; }

        /// <summary>Las órdenes con precio límite que esperan, de la más antigua a la más nueva.</summary>
        public IReadOnlyList<MercadoOrderView> Orders { get; }

        /// <summary>Los datos que te contaron y que todavía sirven (el hecho, si es verdad, se informa esta semana).</summary>
        public IReadOnlyList<MercadoTipView> Tips { get; }

        /// <summary>Las juntas de accionistas que vienen y las que se hicieron hace poco (para Hoy).</summary>
        public IReadOnlyList<MercadoMeetingView> Meetings { get; }
    }
}

using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Mercado, la app de inversiones del celular: cómo está la bolsa hoy (el índice, los cinco
    /// días de la semana, lo que más subió y bajó), todo lo que se transa por rubro, y lo tuyo
    /// (lo que tienes, cuánto ganas o pierdes y tus movimientos).
    /// </summary>
    public sealed class MercadoView
    {
        public MercadoView(string appName, string schedule, string indexLabel, MercadoChangeView indexWeek, MercadoChangeView indexYear,
            IReadOnlyList<double> indexDays, IReadOnlyList<double> indexWeeks, string phaseNote,
            IReadOnlyList<MercadoRowView> risers, IReadOnlyList<MercadoRowView> fallers, IReadOnlyList<MercadoSectorView> sectors,
            bool canTrade, string blockedNote, string cashLabel, string totalLabel, string gainLabel, MercadoChangeView gain,
            IReadOnlyList<MercadoHoldingView> holdings, IReadOnlyList<MercadoTradeView> trades, string taxNote)
        {
            AppName = appName;
            Schedule = schedule;
            IndexLabel = indexLabel;
            IndexWeek = indexWeek;
            IndexYear = indexYear;
            IndexDays = indexDays;
            IndexWeeks = indexWeeks;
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
        }

        public string AppName { get; }

        /// <summary>El horario del remate ("Remate de lunes a viernes, de 9:30 a 16:00").</summary>
        public string Schedule { get; }

        /// <summary>El índice de la bolsa, en puntos.</summary>
        public string IndexLabel { get; }

        public MercadoChangeView IndexWeek { get; }

        public MercadoChangeView IndexYear { get; }

        /// <summary>El cierre del viernes anterior y los cinco cierres de esta semana (para el gráfico).</summary>
        public IReadOnlyList<double> IndexDays { get; }

        /// <summary>Los cierres de cada viernes del último año.</summary>
        public IReadOnlyList<double> IndexWeeks { get; }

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
    }
}

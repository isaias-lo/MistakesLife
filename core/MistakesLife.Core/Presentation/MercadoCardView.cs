using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ficha de algo que se transa en Mercado: su precio, cómo le fue en el día, la semana y
    /// el año, sus gráficos, su dividendo, y si es una empresa, su gerente general y quién de tu
    /// gente trabaja ahí. También lo que tienes de ella y cuánto alcanzas a comprar.
    /// </summary>
    public sealed class MercadoCardView
    {
        public MercadoCardView(MercadoRowView row, string kindLabel, MercadoChangeView day, MercadoChangeView year, IReadOnlyList<double> days, IReadOnlyList<double> weeks,
            string dividendLabel, string lastDividendLabel, MercadoPersonView? manager, IReadOnlyList<MercadoPersonView> people, string hiresLabel,
            MercadoHoldingView? holding, int maxUnits, string maxUnitsLabel, string unitWord)
        {
            Row = row;
            KindLabel = kindLabel;
            Day = day;
            Year = year;
            Days = days;
            Weeks = weeks;
            DividendLabel = dividendLabel;
            LastDividendLabel = lastDividendLabel;
            Manager = manager;
            People = people;
            HiresLabel = hiresLabel;
            Holding = holding;
            MaxUnits = maxUnits;
            MaxUnitsLabel = maxUnitsLabel;
            UnitWord = unitWord;
        }

        public MercadoRowView Row { get; }

        /// <summary>"Acción", "Fondo" o "Moneda".</summary>
        public string KindLabel { get; }

        /// <summary>Cómo le fue el último día de bolsa.</summary>
        public MercadoChangeView Day { get; }

        public MercadoChangeView Year { get; }

        /// <summary>El cierre del viernes anterior y los cinco cierres de esta semana.</summary>
        public IReadOnlyList<double> Days { get; }

        /// <summary>Los cierres de cada viernes del último año.</summary>
        public IReadOnlyList<double> Weeks { get; }

        /// <summary>"Reparte cerca de 5,5 % al año, en mayo", o vacío si no reparte.</summary>
        public string DividendLabel { get; }

        /// <summary>"Último dividendo: $6,33 por acción", o vacío si nunca pagó.</summary>
        public string LastDividendLabel { get; }

        /// <summary>Su gerente general (solo empresas).</summary>
        public MercadoPersonView? Manager { get; }

        /// <summary>Quién de tu gente trabaja ahí.</summary>
        public IReadOnlyList<MercadoPersonView> People { get; }

        /// <summary>"Aquí trabaja gente de: contabilidad, software...", o vacío.</summary>
        public string HiresLabel { get; }

        /// <summary>Lo que tienes, o null.</summary>
        public MercadoHoldingView? Holding { get; }

        /// <summary>Cuántas alcanzas a comprar con tu saldo, con la comisión.</summary>
        public int MaxUnits { get; }

        /// <summary>"Te alcanza para 1.200 acciones", o vacío si no te alcanza para ninguna.</summary>
        public string MaxUnitsLabel { get; }

        /// <summary>"acciones", "cuotas" o "dólares".</summary>
        public string UnitWord { get; }
    }
}

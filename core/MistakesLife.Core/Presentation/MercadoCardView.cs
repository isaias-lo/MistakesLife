using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ficha de algo que se transa en Mercado: su precio, cómo le fue en la semana, el mes y
    /// el año, sus gráficos, su dividendo, y si es una empresa, su gerente general y quién de tu
    /// gente trabaja ahí. También lo que tienes de ella y cuánto alcanzas a comprar.
    /// </summary>
    public sealed class MercadoCardView
    {
        public MercadoCardView(MercadoRowView row, string kindLabel, MercadoChangeView month, MercadoChangeView year, IReadOnlyList<MercadoChartView> charts,
            string dividendLabel, string lastDividendLabel, MercadoPersonView? manager, IReadOnlyList<MercadoPersonView> people, string hiresLabel,
            MercadoHoldingView? holding, int maxUnits, string maxUnitsLabel, string unitWord, MercadoTipView? tip = null, MercadoMeetingView? meeting = null)
        {
            Tip = tip;
            Meeting = meeting;
            Row = row;
            KindLabel = kindLabel;
            Month = month;
            Year = year;
            Charts = charts;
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

        /// <summary>Cómo le fue en el último mes de bolsa.</summary>
        public MercadoChangeView Month { get; }

        public MercadoChangeView Year { get; }

        /// <summary>Sus gráficos de línea: la semana, el mes y el año, en ese orden.</summary>
        public IReadOnlyList<MercadoChartView> Charts { get; }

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

        /// <summary>El dato que te contaron de esta empresa y que todavía sirve, o null.</summary>
        public MercadoTipView? Tip { get; }

        /// <summary>La junta de accionistas de esta empresa a la que te citaron (la que viene o la última), o null.</summary>
        public MercadoMeetingView? Meeting { get; }

        /// <summary>Tu camino a gerente general, si trabajas aquí en una carrera que lo tiene (Mercado parte 4c), o null.</summary>
        public MercadoCareerView? Career { get; internal set; }
    }
}

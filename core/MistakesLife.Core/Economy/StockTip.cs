using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un dato de la bolsa que alguien de tu gente te contó por Mensajito: que una empresa va a
    /// subir o a bajar. Si te lo contó alguien que trabaja ahí, es un dato de adentro (y es
    /// verdad); si es un rumor, puede que no pase nada. Usar un dato de adentro para comprar o
    /// vender es usar información privilegiada (Ley 18.045, art. 165): si lo hiciste y la CMF
    /// lo descubre, te investiga y te multa (ver <see cref="StockTipRules"/>).
    /// </summary>
    public sealed class StockTip
    {
        public StockTip(GameDate date, int toId, int fromId, string instrumentId, bool up, bool inside, bool real)
        {
            Date = date;
            ToId = toId;
            FromId = fromId;
            InstrumentId = instrumentId;
            Up = up;
            Inside = inside;
            Real = real;
        }

        /// <summary>La semana en que te lo contaron (el hecho, si es verdad, se informa la semana siguiente).</summary>
        public GameDate Date { get; }

        /// <summary>A quién se lo contaron.</summary>
        public int ToId { get; }

        /// <summary>Quién lo contó.</summary>
        public int FromId { get; }

        public string InstrumentId { get; }

        /// <summary>Si dijo que sube (si no, que baja).</summary>
        public bool Up { get; }

        /// <summary>Si quien lo contó trabaja en la empresa (dato de adentro); si no, es un rumor.</summary>
        public bool Inside { get; }

        /// <summary>Si de verdad viene un hecho que la mueve así (un dato de adentro, siempre).</summary>
        public bool Real { get; }

        /// <summary>Lo que ganó (o dejó de perder) por comprar o vender con el dato, cuando se informó el hecho. 0 si no lo usó.</summary>
        public decimal Gain { get; internal set; }

        /// <summary>Si ya se revisó qué hizo con el dato (la semana en que se informó el hecho).</summary>
        public bool Checked { get; internal set; }

        /// <summary>Cuándo le llega a la CMF (primero el oficio y después la multa), o null si nadie lo nota.</summary>
        public GameDate? CaseOpened { get; internal set; }

        /// <summary>Si ya le llegó el oficio de la CMF.</summary>
        public bool Questioned { get; internal set; }

        /// <summary>La multa que pagó, o 0 si todavía no.</summary>
        public decimal Fine { get; internal set; }
    }
}

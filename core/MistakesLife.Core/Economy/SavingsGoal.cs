using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Una meta de ahorro del jugador (D6-3c): para qué ahorra, cuánto le falta y dónde lo guarda
    /// (cuenta de ahorro, depósito a plazo o fondo de renta fija). Lo guardado ya no está en su
    /// saldo: está en el banco ganando lo que gana ese producto.
    /// </summary>
    public sealed class SavingsGoal
    {
        public SavingsGoal(int id, string kindId, decimal target, string productId)
        {
            Id = id;
            KindId = kindId;
            Target = target;
            ProductId = productId;
        }

        /// <summary>Número de la meta dentro de la cuenta (no se repite).</summary>
        public int Id { get; }

        /// <summary>Qué meta es (id de economia.bancos.ahorro.metas).</summary>
        public string KindId { get; }

        /// <summary>Cuánto quieres juntar, en dinero de los paquetes (así no pierde valor con la inflación). 0 = sin monto.</summary>
        public decimal Target { get; }

        /// <summary>Dónde está guardada (id de economia.bancos.ahorro.productos).</summary>
        public string ProductId { get; }

        /// <summary>Lo que tiene, en dinero de hoy.</summary>
        public decimal Balance { get; internal set; }

        /// <summary>Solo depósito a plazo: el plazo elegido, en días (30, 90, 365).</summary>
        public int TermDays { get; internal set; }

        /// <summary>Solo depósito a plazo: la semana en que vence, o null si no hay depósito corriendo.</summary>
        public GameDate? Maturity { get; internal set; }

        /// <summary>Solo depósito a plazo: la tasa anual que quedó fija al abrirlo o renovarlo.</summary>
        public double FixedRate { get; internal set; }

        /// <summary>Solo depósito a plazo: si pediste sacarlo cuando venza (si no, se renueva solo).</summary>
        public bool WithdrawAtMaturity { get; internal set; }

        /// <summary>Si ya se cumplió (para avisar una sola vez).</summary>
        public bool Met { get; internal set; }
    }
}

using MistakesLife.Core.Time;

namespace MistakesLife.Core.Night
{
    /// <summary>
    /// Una denuncia que el jugador puso o dejó pasar (un robo, un asalto). Por pedido de Isaias
    /// (06-12-2026) queda abierta para el módulo de justicia: aquí solo se anota qué pasó, cuándo y
    /// si denunció; el panel de la denuncia y sus consecuencias los pone ese módulo.
    /// </summary>
    public sealed class PoliceReport
    {
        public PoliceReport(string kind, GameDate date, bool filed)
        {
            Kind = kind;
            Date = date;
            Filed = filed;
        }

        /// <summary>Qué se denuncia: <c>denuncia.robo_celular</c>, <c>denuncia.asalto</c>.</summary>
        public string Kind { get; }

        public GameDate Date { get; }

        /// <summary>Si la puso (false: la dejó pasar).</summary>
        public bool Filed { get; internal set; }
    }
}

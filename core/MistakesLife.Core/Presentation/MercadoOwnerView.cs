namespace MistakesLife.Core.Presentation
{
    /// <summary>Quién tiene los votos de una empresa en su junta: su nombre, su parte con palabra y cifra, y si eres tú.</summary>
    public sealed class MercadoOwnerView
    {
        public MercadoOwnerView(string label, string shareLabel, double share, bool isPlayer)
        {
            Label = label;
            ShareLabel = shareLabel;
            Share = share;
            IsPlayer = isPlayer;
        }

        /// <summary>"El accionista controlador", "AFP y fondos", "Otros accionistas" o "Tú: 1.200 acciones".</summary>
        public string Label { get; }

        /// <summary>"52 %" o "0,0006 %".</summary>
        public string ShareLabel { get; }

        /// <summary>De 0 a 1, para el largo de la barra.</summary>
        public double Share { get; }

        public bool IsPlayer { get; }
    }
}

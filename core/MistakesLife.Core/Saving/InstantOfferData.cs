namespace MistakesLife.Core.Saving
{
    /// <summary>Una foto de Instante por subir, guardada.</summary>
    internal sealed class InstantOfferData
    {
        public string PhotoId { get; set; } = string.Empty;

        public int Week { get; set; }
    }
}

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Una línea de la cuenta del tiempo libre: algo que se lleva tiempo (la pega, los hijos
    /// chicos) o algo que lo devuelve (la ayuda en la casa que pagas). <see cref="Amount"/> es
    /// negativo si se lleva y positivo si devuelve. <see cref="Key"/> es la clave de su nombre:
    /// el id de la causa ("tiempo.pega") o el de la opción del servicio que pagas.
    /// </summary>
    public sealed class FreeTimeLine
    {
        public FreeTimeLine(string key, string icon, int amount, string? serviceId = null)
        {
            Key = key;
            Icon = icon;
            Amount = amount;
            ServiceId = serviceId;
        }

        public string Key { get; }

        public string Icon { get; }

        public int Amount { get; }

        /// <summary>Si viene de un servicio que pagas, su id (para cambiarlo desde la pantalla).</summary>
        public string? ServiceId { get; }
    }
}

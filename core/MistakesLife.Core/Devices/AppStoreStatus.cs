namespace MistakesLife.Core.Devices
{
    /// <summary>Lo que dice Vitrina de una app para un personaje.</summary>
    public enum AppStoreStatus
    {
        /// <summary>Se puede bajar ahora, gratis.</summary>
        Available,

        /// <summary>Ya la tiene en el celular.</summary>
        Installed,

        /// <summary>Le falta edad (puede mentirla si la app no la revisa).</summary>
        TooYoung,

        /// <summary>Le falta una cuenta en el banco.</summary>
        NeedsAccount,

        /// <summary>No tiene celular.</summary>
        NoPhone,
    }
}

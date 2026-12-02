namespace MistakesLife.Core.Devices
{
    /// <summary>Qué hizo el jugador con un perfil de Flechazo.</summary>
    public enum FlechazoProfileState
    {
        /// <summary>Todavía no lo mira.</summary>
        New,

        /// <summary>Le dijo que no.</summary>
        Passed,

        /// <summary>Le dio me gusta, pero no fue mutuo.</summary>
        Liked,

        /// <summary>Le dio me gusta y fue mutuo: nació la persona y hay match.</summary>
        Matched,
    }
}

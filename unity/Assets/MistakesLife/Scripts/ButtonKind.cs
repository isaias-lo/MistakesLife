namespace MistakesLife.Unity
{
    /// <summary>
    /// Las tres clases del único botón del juego (docs/diseno-juego.md, "Identidad visual":
    /// "una sola forma de botón"). Todas tienen la misma forma recta; solo cambia el color.
    /// </summary>
    public enum ButtonKind
    {
        /// <summary>La acción principal de la pantalla: amarillo destacador, porque es lo tuyo.</summary>
        Primary,

        /// <summary>Las demás acciones: sin relleno, con borde de tinta.</summary>
        Secondary,

        /// <summary>La opción urgente de un momento grave: borde rojo. Solo una por momento.</summary>
        Urgent,
    }
}

#nullable enable

namespace MistakesLife.Unity
{
    /// <summary>
    /// Filtro de color de toda la pantalla (Configuración, Ver mejor, idea 35): para quien ve distinto los
    /// colores. Lo dibuja <see cref="ScreenFilter"/>.
    /// </summary>
    public enum ColorFilterMode
    {
        /// <summary>Los colores como vienen.</summary>
        None = 0,

        /// <summary>Rojo-verde (deuteranopía y protanopía, lo más común): lo que se pierde entre rojo y verde se pasa a azules.</summary>
        RedGreen = 1,

        /// <summary>Azul-amarillo (tritanopía, rara): lo que se pierde entre azul y amarillo se pasa a rojos y verdes.</summary>
        BlueYellow = 2,

        /// <summary>Sin color: todo en grises, para quien no distingue colores o prefiere no depender de ellos.</summary>
        NoColor = 3,
    }
}

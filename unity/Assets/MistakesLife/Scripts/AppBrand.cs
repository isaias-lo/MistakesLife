using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La marca de una app del celular: sus colores con nombre según para qué se usan. Cada app
    /// tiene identidad propia (pedido de Isaias del 30-11-2026); el portal de empleo cambia de
    /// marca con el país: Vacante en Chile (naranjo y azul noche) y Laburo en Argentina (celeste,
    /// amarillo sol y fondo claro). Las marcas están en <see cref="Theme"/>; aquí solo su forma.
    /// Todas las letras sobre su fondo pasan 4,5:1 de contraste.
    /// </summary>
    public sealed class AppBrand
    {
        /// <summary>El nombre de la marca en los paquetes ("vacante", "laburo").</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>La franja de arriba con el logo.</summary>
        public Color Header { get; set; }

        /// <summary>Las letras sobre la franja de arriba.</summary>
        public Color HeaderInk { get; set; }

        /// <summary>El fondo de la app, debajo de la franja.</summary>
        public Color Screen { get; set; }

        /// <summary>El relleno de cada tarjeta (aviso, postulación, ficha).</summary>
        public Color Card { get; set; }

        /// <summary>El borde de cada tarjeta.</summary>
        public Color Border { get; set; }

        /// <summary>La sombra dura de las tarjetas que puedes postular (corrida abajo a la derecha).</summary>
        public Color Shadow { get; set; }

        /// <summary>La sombra de las tarjetas apagadas (te falta algo que no pasan por alto).</summary>
        public Color FadedShadow { get; set; }

        /// <summary>Las letras de las tarjetas y del fondo.</summary>
        public Color Ink { get; set; }

        /// <summary>Las letras de segundo plano (la empresa, cuándo).</summary>
        public Color MutedInk { get; set; }

        /// <summary>Las letras de lo que está apagado (sigue pasando 4,5:1).</summary>
        public Color FadedInk { get; set; }

        /// <summary>El color de la marca: el botón Postular, el rubro elegido, los títulos de sección.</summary>
        public Color Accent { get; set; }

        /// <summary>Las letras sobre <see cref="Accent"/>.</summary>
        public Color AccentInk { get; set; }

        /// <summary>Los títulos de sección ("NUEVO PARA TI").</summary>
        public Color SectionInk { get; set; }

        /// <summary>
        /// El color de la marca cuando va en letras sobre la pantalla: el amarillo del juego no se lee sobre claro, y
        /// ahí se usa la tinta de los títulos.
        /// </summary>
        public Color WordInk => SectionInk.a > 0f ? SectionInk : Accent;

        /// <summary>El fondo de la etiqueta del sueldo.</summary>
        public Color Pay { get; set; }

        /// <summary>Las letras de la etiqueta del sueldo.</summary>
        public Color PayInk { get; set; }

        /// <summary>El fondo del logo con iniciales de la empresa.</summary>
        public Color Badge { get; set; }

        /// <summary>Las iniciales sobre <see cref="Badge"/>.</summary>
        public Color BadgeInk { get; set; }

        /// <summary>El fondo del buscador.</summary>
        public Color Search { get; set; }

        /// <summary>Las letras del buscador.</summary>
        public Color SearchInk { get; set; }

        /// <summary>Lo que cumples y te llamaron, sobre el fondo de la app.</summary>
        public Color Good { get; set; }

        /// <summary>Lo que no cumples y te descartaron, sobre el fondo de la app.</summary>
        public Color Bad { get; set; }

        /// <summary>La palabra "Sí" o "No" dentro del cuadro verde o rojo de lo que piden.</summary>
        public Color MarkInk { get; set; }

        /// <summary>El timbre ENVIADA / POSTULASTE: el color de la marca que se lee sobre su fondo.</summary>
        public Color Sent { get; set; }

        /// <summary>El fondo de los timbres (TE LLAMARON, ENVIADA).</summary>
        public Color StampBack { get; set; }

        /// <summary>
        /// Si el ícono de cada aviso va en un cuadro de color a la izquierda (Vacante) o suelto
        /// y grande a la derecha (Laburo).
        /// </summary>
        public bool IconTile { get; set; }

        /// <summary>Si muestra tu ficha arriba (Vacante) o la ciudad junto al nombre (Laburo).</summary>
        public bool ProfileCard { get; set; }

        /// <summary>El logo en minúscula ("vacante", "laburo") con su punto de color.</summary>
        public Color LogoDot { get; set; }
    }
}

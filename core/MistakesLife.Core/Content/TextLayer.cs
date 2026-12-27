namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Las capas en que se traduce el juego (decisión 4b de docs/publicacion.md), de la más
    /// visible a la más larga.
    /// </summary>
    public enum TextLayer
    {
        /// <summary>Capa 1: pantallas, menú, botones y apps (claves que empiezan con <c>ui.</c>).</summary>
        Screens,

        /// <summary>Capa 2: la vida (eventos, opciones, diario, correos, chats, capítulos, nombres de cosas).</summary>
        Life,

        /// <summary>Capa 3: preguntas y temas de estudio (<c>pregunta.</c> y <c>tema.</c>).</summary>
        Questions,
    }
}

#nullable enable

namespace MistakesLife.Unity
{
    /// <summary>
    /// La escala de tamaños de letra de toda la interfaz, en un solo lugar.
    /// Ninguna pantalla escribe un número de tamaño: usa uno de estos nombres. Así, para que
    /// toda la letra del juego sea más grande (o para probar otra escala en un rediseño), se
    /// cambian estos números y cambia en todas las pantallas a la vez.
    /// Los números son píxeles de la pantalla de referencia (1080 de ancho): 34 equivale a
    /// unos 12 puntos en un celular de 390 de ancho, el mínimo para que se lea bien.
    /// Los colores están en <see cref="Theme"/> y las letras en <see cref="Fonts"/>.
    /// </summary>
    public static class TextSize
    {
        /// <summary>Lo más chico que se escribe: notas, fechas, etiquetas, globos de avisos.</summary>
        public const int Note = 34;

        /// <summary>El texto de siempre: líneas de una lista, lo que dice una tarjeta.</summary>
        public const int Body = 38;

        /// <summary>Texto que tiene que destacar: botones, montos de una línea, nombres en una lista.</summary>
        public const int Emphasis = 42;

        /// <summary>Subtítulos dentro de una pantalla y notas grandes.</summary>
        public const int Subtitle = 46;

        /// <summary>Títulos de una tarjeta o de una parte de la pantalla.</summary>
        public const int Title = 52;

        /// <summary>El nombre de una fila que se toca o se cambia, y los timbres grandes (18 puntos en los bocetos).</summary>
        public const int Row = 50;

        /// <summary>La frase que acompaña a un título grande (20 puntos en los bocetos).</summary>
        public const int Lead = 55;

        /// <summary>Títulos grandes: el nombre de una persona en su ficha, tu plata en la cabecera.</summary>
        public const int BigTitle = 58;

        /// <summary>El título de la franja de color de cada pantalla (Tu gente, Estudios, Trabajo).</summary>
        public const int ScreenTitle = 64;

        /// <summary>El título de una hoja entera y de sus ventanitas (25 puntos en los bocetos).</summary>
        public const int SheetTitle = 69;

        /// <summary>Un monto grande que es lo principal de la pantalla (el saldo de tu cuenta).</summary>
        public const int Amount = 74;

        /// <summary>El signo de un botón redondo (la × de cerrar, la flecha de volver).</summary>
        public const int RoundMark = 84;

        /// <summary>El nombre del juego en el menú de inicio.</summary>
        public const int Cover = 84;

        /// <summary>El número gigante del puntaje del banco.</summary>
        public const int Score = 110;

        /// <summary>La edad de un momento de Tus 17 años: lo primero que se lee en la pantalla.</summary>
        public const int Age = 288;

        /// <summary>El nombre del juego en la portada.</summary>
        public const int Logo = 160;

        /// <summary>El mismo nombre cuando la tarjeta de abajo es alta y le deja menos lugar.</summary>
        public const int LogoSmall = 128;

        /// <summary>La letra a mano del cuaderno donde estudias (lo que se anota encima: marcas y explicaciones).</summary>
        public const int Handwriting = 46;

        /// <summary>El número grande escrito a mano en el cuaderno (cuántas acertaste).</summary>
        public const int HandwritingQuestion = 56;

        /// <summary>La pregunta impresa en la hoja del cuaderno, como una guía del colegio.</summary>
        public const int NotebookQuestion = 46;

        /// <summary>Las alternativas impresas en la hoja del cuaderno.</summary>
        public const int NotebookOption = 42;
    }
}

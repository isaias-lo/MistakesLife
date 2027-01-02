#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Todos los colores de la interfaz (las pantallas 2D), en un solo lugar.
    /// Para cambiar el aspecto del juego se cambian aquí: ninguna pantalla escribe un color
    /// propio. Cada color tiene un nombre según para qué se usa ("fondo del celular",
    /// "tinta de lo bueno sobre el papel"), no según cómo se ve, así un rediseño puede cambiar
    /// el tono sin cambiar el nombre. Los tamaños de letra están en <see cref="TextSize"/> y las
    /// letras en <see cref="Fonts"/>. Los colores de la maqueta 3D están en <see cref="Palette"/>.
    /// Si una pantalla nueva necesita un color, se agrega aquí con su nombre.
    /// </summary>
    public static class Theme
    {
        // ─── Base de toda la interfaz (docs/diseno-juego.md, "Identidad visual", aprobada el 29-11-2026) ───
        // Cuatro colores con trabajo: amarillo destacador = lo tuyo, verde billete = lo que ganas,
        // rojo de imprenta = lo que sale mal, y todo lo demás en tinta cálida y papel de diario.

        /// <summary>
        /// Pacífico (#0F4C5C): el color de marca del juego. Franja de arriba (tu cara, nombre y plata,
        /// o el título de la sección) y franja de abajo (los grupos) en todas las pantallas. No cambia
        /// con el modo negro o blanco: es lo que hace reconocible al juego (elegido el 29-11-2026).
        /// </summary>
        public static readonly Color Brand = UiFactory.Hex(0x0F4C5C);

        /// <summary>Texto e íconos sobre las franjas Pacífico.</summary>
        public static readonly Color BrandInk = UiFactory.Hex(0xF4EEE2);

        /// <summary>El botón Volver: Pacífico oscuro, siempre en el mismo lugar.</summary>
        public static readonly Color BrandBack = UiFactory.Hex(0x0A3540);

        /// <summary>Un grupo sin elegir en la franja de abajo: la misma tinta, más apagada.</summary>
        public static readonly Color BrandFadedInk = new Color(0.957f, 0.933f, 0.886f, 0.6f);

        /// <summary>El fondo de toda la interfaz (Isaias, 26-12-2026: adiós al fondo negro): de día un celeste muy claro (#EAF1F2) y de noche el Pacífico de la marca (#0F4C5C), nunca negro.</summary>
        public static Color Background => LightMode ? UiFactory.Hex(0xEAF1F2) : UiFactory.Hex(0x0F4C5C);

        /// <summary>Tarjetas y botones sobre el fondo: blancas de día, Pacífico más claro de noche.</summary>
        public static Color Card => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Botones sobre una tarjeta: un poco más oscuros que ella, para que se noten.</summary>
        public static Color Option => LightMode ? UiFactory.Hex(0xD8E5E8) : UiFactory.Hex(0x0A3945);

        /// <summary>Texto principal sobre el fondo: azul muy oscuro de día, crema de noche.</summary>
        public static Color Ink => LightMode ? UiFactory.Hex(0x0B2E38) : UiFactory.Hex(0xF6F2E8);

        /// <summary>Texto secundario; siempre pasa 4,5:1 sobre el fondo y las tarjetas.</summary>
        public static Color MutedInk => HighContrast ? Ink : LightMode ? UiFactory.Hex(0x41606A) : UiFactory.Hex(0xC5DBE0);

        /// <summary>Texto apagado: etiquetas chicas en mayúscula ("LO QUE PASA") y gente que ya no está.</summary>
        public static Color FadedInk => HighContrast ? MutedInk : LightMode ? UiFactory.Hex(0x4F6C75) : UiFactory.Hex(0xAFCAD1);

        /// <summary>Amarillo destacador (#F2DC3A): solo lo tuyo (tu botón principal, lo que elegiste, lo que debes leer).</summary>
        public static readonly Color Accent = UiFactory.Hex(0xF2DC3A);

        /// <summary>
        /// Lo tuyo escrito en letra (o en una línea fina) sobre el fondo del juego: el amarillo no se lee sobre
        /// el fondo claro, así que de día es un ocre hondo y de noche el mismo amarillo.
        /// </summary>
        public static Color YoursInk => LightMode ? UiFactory.Hex(0x6B4E00) : Accent;

        /// <summary>Texto sobre el amarillo: casi negro, para que se lea.</summary>
        public static readonly Color AccentText = UiFactory.Hex(0x0B2E38);

        /// <summary>Fondo vacío de las barras de 0 a 100.</summary>
        public static Color BarBack => LightMode ? UiFactory.Hex(0xD5E1E3) : UiFactory.Hex(0x0A3945);

        /// <summary>El fondo de un aviso que baja (D15-5b, idea 13): oscuro y cálido, encima de la escena.</summary>
        public static Color NoticeCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>La primera hoja que asoma bajo un aviso agrupado (D15-6e, idea 31): un poco más clara que el aviso.</summary>
        public static Color NoticeSheet => LightMode ? UiFactory.Hex(0xDCE8EA) : UiFactory.Hex(0x175566);

        /// <summary>La segunda hoja, la de más atrás, bajo un aviso agrupado.</summary>
        public static Color NoticeSheetBack => LightMode ? UiFactory.Hex(0xC9D8DB) : UiFactory.Hex(0x124F60);

        /// <summary>El fondo de una ficha de estado en la pantalla principal (D15-5, idea 11): un poco más clara que la hoja.</summary>
        public static Color StatusChip => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>La nota de cada año del colegio en el carnet; los años que cuentan en el promedio van en verde.</summary>
        public static Color BarBefore => LightMode ? Brand : BrandInk;

        public static Color Health => LightMode ? UiFactory.Hex(0x0F6B3F) : UiFactory.Hex(0x7FE0B0);
        public static Color Happiness => LightMode ? UiFactory.Hex(0x8A5200) : UiFactory.Hex(0xF0B757);
        public static Color Smarts => LightMode ? UiFactory.Hex(0x2F5C99) : UiFactory.Hex(0xB9CCE8);

        /// <summary>Papel de diario viejo, beige oscuro (Isaias, 29-11-2026: de noche un papel casi blanco molesta a los ojos; de día es crema): tarjetas de eventos, boletas, hojas y etiquetas de los lugares.</summary>
        public static Color Paper => LightMode ? UiFactory.Hex(0xFAF4E6) : UiFactory.Hex(0xD9CBAE);

        /// <summary>El cartón de tu carpeta de papeles (D15-5c): café claro, más oscuro que el papel para que los papeles se vean encima.</summary>
        public static readonly Color Folder = UiFactory.Hex(0x9C7A4C);

        /// <summary>Tinta sobre el cartón de la carpeta.</summary>
        public static readonly Color FolderInk = UiFactory.Hex(0x121212);

        /// <summary>Tinta sobre el papel (#121212).</summary>
        public static readonly Color PaperInk = UiFactory.Hex(0x121212);

        /// <summary>La tinta de tu firma: azul de lápiz pasta, como se firma un papel de verdad (idea 34).</summary>
        public static readonly Color SignatureInk = UiFactory.Hex(0x1B2F6B);

        /// <summary>Tinta suave sobre el papel.</summary>
        public static Color PaperMutedInk => HighContrast ? UiFactory.Hex(0x121212) : UiFactory.Hex(0x3F3A33);

        /// <summary>Botones sobre el papel: el mismo papel, un poco más oscuro.</summary>
        public static Color PaperOption => LightMode ? UiFactory.Hex(0xEDE3CC) : UiFactory.Hex(0xC9B996);

        // ─── Ficha de Nueva vida (P4b, la ficha del Registro Civil) ───

        /// <summary>El fondo de la opción elegida en la ficha de Nueva vida: el papel un poco más claro.</summary>
        public static Color BirthChosen => LightMode ? UiFactory.Hex(0xFFFDF6) : UiFactory.Hex(0xEADFC6);

        /// <summary>El relleno del timbre elegido en la ficha de Nueva vida: Pacífico muy suave sobre el papel.</summary>
        public static readonly Color BirthStampFill = new Color(0.059f, 0.298f, 0.361f, 0.10f);

        /// <summary>El borde de la foto de cada opción de la ficha: blanco papel, como una foto pegada.</summary>
        public static readonly Color BirthPhotoEdge = UiFactory.Hex(0xF4EEE2);

        /// <summary>El paso que todavía no llega en la barrita de pasos de la ficha (sobre Pacífico).</summary>
        public static readonly Color BirthStepNext = UiFactory.Hex(0x3E7484);

        /// <summary>Líneas finas sobre el papel (separan los semestres de la malla).</summary>
        public static Color PaperRule => HighContrast ? UiFactory.Hex(0x5E523F) : LightMode ? UiFactory.Hex(0xDDD1B5) : UiFactory.Hex(0xB9A985);

        /// <summary>El lomo de la libreta de notas; de noche, más oscuro que el fondo Pacífico para que se vea.</summary>
        public static Color BookSpine => LightMode ? Brand : UiFactory.Hex(0x072A33);

        /// <summary>Lo que ya pasó, sobre el papel (un semestre que no cursaste).</summary>
        public static Color PaperFaded => HighContrast ? UiFactory.Hex(0x4A4033) : LightMode ? UiFactory.Hex(0x6E6148) : UiFactory.Hex(0x584C36);

        /// <summary>Fondo vacío de una barra dibujada sobre el papel.</summary>
        public static Color PaperBarBack => LightMode ? UiFactory.Hex(0xE2D7BD) : UiFactory.Hex(0xBDAD8B);

        /// <summary>Las líneas del cuaderno donde estudias (D15-3b): tinta muy suave sobre el papel.</summary>
        public static readonly Color NotebookLine = new Color(0.106f, 0.098f, 0.09f, 0.16f);

        /// <summary>La letra de quien estudia contigo en tu cuaderno: el Pacífico de la marca, oscurecido para que se lea bien sobre el papel.</summary>
        public static readonly Color NotebookHelper = UiFactory.Hex(0x0A3540);

        /// <summary>La explicación anotada a mano cuando te equivocas: rojo más oscuro que el de las marcas, para leerse cómodo.</summary>
        public static readonly Color NotebookBadNote = UiFactory.Hex(0x6B0F0D);

        /// <summary>La explicación anotada a mano cuando aciertas: verde más oscuro que el de las marcas.</summary>
        public static readonly Color NotebookGoodNote = UiFactory.Hex(0x0A4026);

        /// <summary>"Día clave": rojo de imprenta, como timbre sobre el papel.</summary>
        public static Color KeyInk => LightMode ? UiFactory.Hex(0xB81C1A) : UiFactory.Hex(0x9A1311);

        /// <summary>Cambios buenos (verde billete) y malos (rojo de imprenta) sobre el fondo oscuro, siempre acompañados de palabras.</summary>
        public static Color Good => LightMode ? UiFactory.Hex(0x0F6B3F) : UiFactory.Hex(0x7FE0B0);
        public static Color Bad => LightMode ? UiFactory.Hex(0xA82722) : UiFactory.Hex(0xFFA79B);

        /// <summary>Fondo oscuro y semitransparente detrás de un aviso (tutorial, confirmar).</summary>
        public static Color Shade => new Color(0.031f, 0.133f, 0.165f, 0.66f);

        /// <summary>Barra oscura y casi opaca encima de la escena 3D (mapa y lugares).</summary>
        public static Color OverSceneBar => LightMode ? new Color(1f, 1f, 1f, 0.94f) : new Color(0.059f, 0.298f, 0.361f, 0.94f);

        /// <summary>Cartelitos oscuros encima de la escena 3D (pistas del mapa, cosas de un lugar).</summary>
        public static Color OverSceneHint => LightMode ? new Color(1f, 1f, 1f, 0.92f) : new Color(0.059f, 0.298f, 0.361f, 0.92f);

        /// <summary>Pestaña sin elegir sobre una franja de color: blanco muy transparente.</summary>
        public static readonly Color TabIdle = new Color(1f, 1f, 1f, 0.14f);

        /// <summary>Cómo se oscurece una cosa de dibujo al apretarla.</summary>
        public static readonly Color PressedTint = new Color(0.8f, 0.8f, 0.8f);

        // ─── Las piezas comunes (Pieces.cs, D15-1): las mismas en todas las pantallas ───

        /// <summary>Línea fina que separa las filas de una lista y encierra la ficha de expediente.</summary>
        public static Color Rule => HighContrast ? StrongRule : LightMode ? UiFactory.Hex(0xC9D8DB) : UiFactory.Hex(0x2F7688);

        /// <summary>Línea más marcada: el borde de una opción dentro de un momento.</summary>
        public static Color StrongRule => LightMode ? UiFactory.Hex(0x8FAAB1) : UiFactory.Hex(0x4F93A5);

        /// <summary>Texto sobre la franja roja "Última hora": blanco.</summary>
        public static Color BreakingInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x3A0C08);

        /// <summary>Texto sobre la franja verde de una buena noticia: casi negro, con algo de verde.</summary>
        public static Color GoodBandInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x08140D);

        /// <summary>Lo que hay detrás del timbre: el fondo, un poco transparente, para que el timbre se lea sobre una foto.</summary>
        public static Color StampBack => LightMode ? new Color(1f, 1f, 1f, 0.88f) : new Color(0.039f, 0.208f, 0.251f, 0.85f);

        /// <summary>Los puntitos de la trama de imprenta sobre una foto del pasado.</summary>
        public static readonly Color PastDots = new Color(0f, 0f, 0f, 0.42f);

        /// <summary>Lo que se ve de una foto mientras se saca (la cara todavía no está).</summary>
        public static Color PhotoEmpty => LightMode ? UiFactory.Hex(0xD5E1E3) : UiFactory.Hex(0x0A3945);

        // ─── Bueno, regular y malo (barras, notas y respuestas) ───

        // ─── Tus 17 años: cada momento con su color (el timbre siempre dice qué es) ───

        /// <summary>El bloque de un momento: Pacífico al nacer, amarillo lo que se guardó, verde y rojo lo que volvió, y claro u oscuro los años que marcaron.</summary>
        public static Color ChildhoodBlock(string kind, bool dark) => kind switch
        {
            "nacer" => Brand,
            "guardado" => Accent,
            "bueno" => UiFactory.Hex(0x0F6B3F),
            "error" => UiFactory.Hex(0xA82722),
            "vuelve" => Brand,
            _ => dark ? UiFactory.Hex(0x16323B) : Card,
        };

        /// <summary>La letra sobre ese bloque.</summary>
        public static Color ChildhoodInk(string kind, bool dark) => kind switch
        {
            "guardado" => AccentText,
            "hito" when !dark => Ink,
            _ => UiFactory.Hex(0xFFFFFF),
        };

        /// <summary>El número de la edad sobre ese bloque.</summary>
        public static Color ChildhoodNumber(string kind, bool dark) => kind switch
        {
            "nacer" => Accent,
            "bueno" => Accent,
            "hito" when !dark => LightMode ? Brand : Accent,
            _ => ChildhoodInk(kind, dark),
        };

        /// <summary>Los botones blancos que flotan sobre el 3D de la portada (idioma y música): iguales de día y de noche.</summary>
        public static readonly Color CoverRound = UiFactory.Hex(0xFFFFFF);

        /// <summary>La casa de la portada cuando en el celular ya es de noche (idea 73): un velo azul encima del 3D.</summary>
        public static Color CoverNight => new Color(0.035f, 0.157f, 0.243f, 0.46f);

        /// <summary>El centro de la perilla de una barra que se arrastra: blanco de día y de noche.</summary>
        public static readonly Color KnobCenter = UiFactory.Hex(0xFFFFFF);

        /// <summary>El tamaño de letra elegido (relleno) y su letra.</summary>
        public static Color LetterChosen => LightMode ? Brand : Accent;
        public static Color LetterChosenInk => LightMode ? BrandInk : AccentText;

        /// <summary>El fondo de las fotos de la infancia, detrás del lugar o de la cara.</summary>
        public static Color ChildhoodPhotoBack => LightMode ? UiFactory.Hex(0xC9DEE3) : UiFactory.Hex(0x1D6679);

        /// <summary>El piso redondo bajo tus pies en esas fotos.</summary>
        public static Color ChildhoodFloor => LightMode ? UiFactory.Hex(0xA9C6CD) : UiFactory.Hex(0x2B7A8F);

        /// <summary>Lo que falta de la barrita de momentos, sobre la foto.</summary>
        public static readonly Color ChildhoodBarNext = new Color(1f, 1f, 1f, 0.45f);

        /// <summary>El borde de la barrita de momentos, para que se vea sobre cualquier foto.</summary>
        public static readonly Color ChildhoodBarEdge = new Color(0.043f, 0.18f, 0.22f, 0.7f);

        /// <summary>Barra que va bien: verde.</summary>
        public static Color LevelGood => LightMode ? UiFactory.Hex(0x0F7A48) : UiFactory.Hex(0x7FE0B0);

        /// <summary>Barra que va más o menos: tinta clara (el amarillo queda solo para lo tuyo).</summary>
        public static Color LevelMiddle => LightMode ? UiFactory.Hex(0x5B7880) : UiFactory.Hex(0xC5DBE0);

        /// <summary>Barra que va mal: rojo.</summary>
        public static Color LevelLow => LightMode ? UiFactory.Hex(0xC2352F) : UiFactory.Hex(0xFF9C8F);

        /// <summary>Tinta de una barra según cómo va, sobre el papel del mapa (más oscura para leerse).</summary>
        public static Color LevelGoodInk => LightMode ? UiFactory.Hex(0x12683E) : UiFactory.Hex(0x0D5230);
        public static Color LevelMiddleInk => LightMode ? UiFactory.Hex(0x5E5A53) : UiFactory.Hex(0x48443D);

        /// <summary>Rojo de reprobar: nota roja, semestre que repites, barra de estudio baja.</summary>
        public static readonly Color FailRed = UiFactory.Hex(0xD63B3B);

        /// <summary>Verde de aprobar en la malla.</summary>
        public static readonly Color PassGreen = UiFactory.Hex(0x2E9A63);

        /// <summary>Fondo de algo bueno sobre el papel (respuesta correcta, lo que ganas).</summary>
        public static Color GoodTint => LightMode ? UiFactory.Hex(0xDCE9D2) : UiFactory.Hex(0xB9C6A0);

        /// <summary>Tinta de algo bueno sobre el papel: lo que entra, la respuesta correcta.</summary>
        public static readonly Color GoodPaperInk = UiFactory.Hex(0x0F5A35);

        /// <summary>Fondo de algo malo sobre el papel (respuesta errada, lo que te cuesta).</summary>
        public static Color BadTint => LightMode ? UiFactory.Hex(0xF4DACE) : UiFactory.Hex(0xDBB79C);

        /// <summary>Tinta de algo malo sobre el papel.</summary>
        public static readonly Color BadPaperInk = UiFactory.Hex(0x8C1210);

        /// <summary>El papelito amarillo de la tarea del mes (D16c, parte 3).</summary>
        public static Color Sticky => LightMode ? UiFactory.Hex(0xFFF3A6) : UiFactory.Hex(0xE9D98A);

        /// <summary>La cinta que pega el papelito.</summary>
        public static readonly Color StickyTape = new Color(0.788f, 0.847f, 0.859f, 0.9f);

        /// <summary>Letra chica sobre el papelito amarillo.</summary>
        public static readonly Color StickyMutedInk = UiFactory.Hex(0x4F4100);

        /// <summary>El papel más claro de "Lo que hiciste por costumbre" en el capítulo (P4a, boceto A aprobado el 10-12-2026).</summary>
        public static Color HabitPaper => LightMode ? UiFactory.Hex(0xFFF9EC) : UiFactory.Hex(0xE8DFCC);

        /// <summary>El timbre "Como la última vez": azul Pacífico, porque repite lo que elegiste tú.</summary>
        public static readonly Color HabitLastInk = UiFactory.Hex(0x0F4C5C);

        /// <summary>El timbre "Por cómo eres": tinta ocre oscura sobre amarillo claro (el texto dice cuál es).</summary>
        public static readonly Color HabitYouInk = UiFactory.Hex(0x6B4E00);

        /// <summary>El fondo del timbre "Por cómo eres".</summary>
        public static readonly Color HabitYouBack = new Color(0.949f, 0.863f, 0.227f, 0.35f);

        // ─── Las franjas de título de cada sección ───
        // Desde la identidad del 29-11-2026 ya no hay un color por sección: cada pantalla es una
        // página del mismo diario. Los nombres quedan para que el cambio de forma (D15) las reemplace.

        /// <summary>Franja de Tu gente.</summary>
        public static Color PeopleBand => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Franja de Estudios en el colegio.</summary>
        public static Color SchoolBand => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Franja de Estudios en la universidad.</summary>
        public static Color UniversityBand => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Tu curso (los compañeros).</summary>
        public static Color ClassBand => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Franja del trabajo.</summary>
        public static Color WorkBand => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Franja de Salud.</summary>
        public static Color HealthBand => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>Tu dinero: cuero café oscuro de billetera (también la billetera dibujada del menú).</summary>
        public static readonly Color Wallet = UiFactory.Hex(0x3A2A1F);

        /// <summary>
        /// El color de cada tramo del anillo de tu sueldo (D15-3h2): tonos bajos para lo que se va
        /// y el verde de lo que ganas para lo que te queda. Nunca van solos: cada tramo lleva su
        /// leyenda escrita con su porcentaje.
        /// </summary>
        public static Color BudgetSlice(string id) => id switch
        {
            "casa" => BudgetHome,
            "comida" => BudgetFood,
            "moverte" => BudgetMove,
            "tu" => BudgetYou,
            "ahorro" => BudgetSaved,
            "queda" => Good,
            _ => FadedInk,
        };

        private static readonly Color BudgetHome = UiFactory.Hex(0xC98B5E);
        private static readonly Color BudgetFood = UiFactory.Hex(0xE2B84A);
        private static readonly Color BudgetMove = UiFactory.Hex(0x6FA8C9);
        private static readonly Color BudgetYou = UiFactory.Hex(0xB58BC4);
        private static readonly Color BudgetSaved = UiFactory.Hex(0x5E7FC4);

        /// <summary>
        /// El reparto de una herencia (F2c-2, idea 14): tu parte en amarillo (lo tuyo) y la de cada otro heredero
        /// en un tono apagado distinto, siempre con su nombre al lado (el color nunca va solo).
        /// </summary>
        public static Color InheritanceSlice(int order, bool you) =>
            you ? Accent : InheritanceOthers[order % InheritanceOthers.Length];

        private static readonly Color[] InheritanceOthers =
        {
            UiFactory.Hex(0xC98B5E), UiFactory.Hex(0x6FA8C9), UiFactory.Hex(0xB58BC4), UiFactory.Hex(0x5E7FC4), UiFactory.Hex(0x8F8A83),
        };

        /// <summary>El cuadro detrás del ícono de un gasto en tu presupuesto.</summary>
        public static Color BudgetIconTile => LightMode ? UiFactory.Hex(0xD8E5E8) : UiFactory.Hex(0x0A3945);

        // ─── Pantalla principal ───

        /// <summary>Fondo de las barras y de la barra de grupos (boceto S1Filas).</summary>
        public static Color Panel => LightMode ? UiFactory.Hex(0xEAF1F2) : UiFactory.Hex(0x0F4C5C);

        /// <summary>Fondo vacío de cada barra y la línea de arriba de la barra de grupos.</summary>
        public static Color PanelLine => LightMode ? UiFactory.Hex(0xC9D8DB) : UiFactory.Hex(0x2F7688);

        /// <summary>La sombra de abajo del botón "Seguir un mes" y su nota.</summary>
        public static readonly Color MonthButtonInk = UiFactory.Hex(0x0B2E38);
        public static readonly Color MonthButtonShadow = UiFactory.Hex(0xA8961F);

        /// <summary>La pastilla elegida sobre papel (Crédito o Tarjeta, Mes o Año): Pacífico con letra crema.</summary>
        public static readonly Color ChipOn = Brand;
        public static readonly Color ChipOnInk = BrandInk;

        /// <summary>El relleno y el dibujo de una estadística que va bien (la línea de la pantalla principal).</summary>
        public static Color StatFill => LightMode ? Brand : UiFactory.Hex(0x7FE0B0);

        /// <summary>El botón dentro de la noticia ("Leer"): Pacífico de día, amarillo de noche.</summary>
        public static Color SoftButton => LightMode ? Brand : Accent;
        public static Color SoftButtonInk => LightMode ? UiFactory.Hex(0xFFFFFF) : AccentText;

        /// <summary>Las muestras de los dos modos en Configuración: siempre iguales, se vea el que se vea.</summary>
        public static readonly Color DaySample = UiFactory.Hex(0xEAF1F2);

        /// <summary>El reloj del tiempo libre y su número sobre un botón amarillo: vino hondo, para que se lea en los dos modos.</summary>
        public static readonly Color FreeTimeOnYours = UiFactory.Hex(0x7A1E24);

        /// <summary>El número (o el punto) rojo de lo que te espera, y su número en blanco.</summary>
        public static readonly Color Waiting = UiFactory.Hex(0xD2302A);
        public static readonly Color WaitingInk = UiFactory.Hex(0xFFFFFF);

        /// <summary>El grupo de la barra en que estás: Pacífico con letra blanca de día, crema con tinta de noche.</summary>
        public static Color BarSelected => LightMode ? UiFactory.Hex(0x0F4C5C) : UiFactory.Hex(0xF6F2E8);
        public static Color BarSelectedInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x0B2E38);

        /// <summary>El fondo de las fotos de los lugares (Tu gente, Estudios, Trabajo): lo que se ve fuera de sus muros.</summary>
        public static Color PlacePhotoBack => LightMode ? UiFactory.Hex(0xD5E1E3) : UiFactory.Hex(0x0A3945);

        /// <summary>El borde de la mesa de Tu dinero: lo que se ve si la foto pasa de la madera.</summary>
        public static Color TableEdge => LightMode ? UiFactory.Hex(0x8A5F3C) : UiFactory.Hex(0x3B2A1F);

        /// <summary>La lámpara de la mesa: de día clara; de noche, tibia y más baja.</summary>
        public static Color TableLamp => LightMode ? UiFactory.Hex(0xFFEFD8) : UiFactory.Hex(0xFFD09A);

        /// <summary>El dibujo de cada cosa que puedes hacer en Tu dinero: Pacífico de día, verde claro de noche.</summary>
        public static Color TableIcon => LightMode ? UiFactory.Hex(0x0F4C5C) : UiFactory.Hex(0x7FE0B0);

        /// <summary>La luz pareja de la mesa, la que llega a las sombras.</summary>
        public static Color TableShade => LightMode ? UiFactory.Hex(0x7E7A72) : UiFactory.Hex(0x54565C);

        /// <summary>Lo que se oscurece la pantalla detrás de la ventanita de una estadística: apenas, para seguir viéndola.</summary>
        public static readonly Color PopupShade = new Color(0.031f, 0.133f, 0.165f, 0.38f);

        /// <summary>El segundo botón para avanzar ("Una semana" o "Un año"), con su sombra.</summary>
        public static Color YearButton => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);
        public static Color YearButtonShadow => LightMode ? UiFactory.Hex(0xB4C8CD) : UiFactory.Hex(0x0A3540);

        /// <summary>El círculo de "Volver al pasado": su borde y el globito con las cargas.</summary>
        public static Color GoBackRim => LightMode ? UiFactory.Hex(0x5B7880) : UiFactory.Hex(0x8FB4BD);
        public static Color GoBackBadge => LightMode ? UiFactory.Hex(0x41606A) : UiFactory.Hex(0xC5DBE0);

        /// <summary>La línea de color de cada cosa de "Lo que pasa": amarillo lo tuyo, tinta las noticias.</summary>
        public static readonly Color JournalStrip = UiFactory.Hex(0xF2DC3A);
        public static Color NewsStrip => LightMode ? UiFactory.Hex(0x0B2E38) : UiFactory.Hex(0xF6F2E8);

        /// <summary>Verde de billete para el ícono de la plata.</summary>
        public static Color MoneyGreen => LightMode ? UiFactory.Hex(0x0F6B3F) : UiFactory.Hex(0x7FE0B0);

        /// <summary>Dorado de moneda, para la plata de niño (efectivo).</summary>
        public static Color CoinGold => LightMode ? UiFactory.Hex(0x8A5E00) : UiFactory.Hex(0xF0C95A);

        /// <summary>El círculo de cada barra de la vida: el mismo para todas; el color lo pone el nivel de la barra.</summary>
        public static Color LifeBarIcon(string bar) => bar switch
        {
            "felicidad" => Option,
            "salud" => Option,
            "inteligencia" => Option,
            "apariencia" => Option,
            "energia" => Option,
            _ => Option,
        };

        // ─── Las cosas dibujadas del menú (billetera, celular, libreta, carpeta) ───

        public static readonly Color WalletFlap = UiFactory.Hex(0x163A2F);
        public static readonly Color WalletStitch = UiFactory.Hex(0x3C7A62);
        public static readonly Color Bill = UiFactory.Hex(0xB9D3B0);
        public static readonly Color ThingScreenOff = UiFactory.Hex(0x2A2724);
        public static readonly Color ThingScreenOn = UiFactory.Hex(0x5E7FC4);
        public static readonly Color PhotoSky = UiFactory.Hex(0x7E9DBA);
        public static readonly Color PhotoWarm = UiFactory.Hex(0xC9906C);
        public static readonly Color ThingSkin = UiFactory.Hex(0xE2B694);
        public static readonly Color ClockRim = UiFactory.Hex(0x8A6A4A);
        public static readonly Color NotebookElastic = UiFactory.Hex(0x16294F);
        public static readonly Color BadgeCord = UiFactory.Hex(0x8C2E28);

        // ─── La invalidez (D8-3b) ───

        /// <summary>Los tramos de la regla del porcentaje del dictamen: rechazada, parcial y total (cada tramo lleva además su número escrito).</summary>
        public static Color ScaleRejected => LightMode ? UiFactory.Hex(0x9DB5BB) : UiFactory.Hex(0x3E7484);
        public static Color ScalePartial => LightMode ? UiFactory.Hex(0xB08A2E) : UiFactory.Hex(0x8F7630);
        public static Color ScaleTotal => LightMode ? UiFactory.Hex(0x0F4C5C) : UiFactory.Hex(0x0A3540);

        /// <summary>La marca de tu porcentaje en la regla: amarilla, porque es lo tuyo.</summary>
        public static readonly Color ScaleMark = UiFactory.Hex(0xF2DC3A);

        /// <summary>Los pasos del trámite: listo (verde, con ✓), ahora (amarillo, con ●) y después (apagado, con ○).</summary>
        public static Color PaperworkStepDone => LightMode ? UiFactory.Hex(0x0F6B3F) : UiFactory.Hex(0x7FE0B0);
        public static Color PaperworkStepNow => YoursInk;
        public static Color PaperworkStepNext => LightMode ? UiFactory.Hex(0xB4C8CD) : UiFactory.Hex(0x3E7484);

        // ─── Acciones con el tiempo parado ───

        /// <summary>Un puntito del contador de tardes ya usado (los que quedan van en amarillo).</summary>
        public static Color DotUsed => LightMode ? UiFactory.Hex(0xB4C8CD) : UiFactory.Hex(0x3E7484);

        /// <summary>El cuadro detrás de un emoji oscuro de noche, para que se distinga del fondo.</summary>
        public static Color EmojiPlate => LightMode ? UiFactory.Hex(0xD8E5E8) : UiFactory.Hex(0x8FB3BC);

        // ─── Tiempo libre (12-12-2026: Isaias eligió el reloj de la tarde y el rosa de la tarde, color 3) ───
        // Un solo color en todo el juego para el tiempo libre: el número de la cabecera, el costo de
        // cada acción y de cada respuesta de las cartas. Siempre va con el reloj: el color nunca solo.

        /// <summary>Rosa de la tarde: el tiempo libre (#F4A3A8 en oscuro; #A8434B, más hondo, en claro para que se lea).</summary>
        public static Color FreeTime => LightMode ? UiFactory.Hex(0xA8434B) : UiFactory.Hex(0xF4A3A8);

        /// <summary>Texto y reloj sobre una ficha rosa llena.</summary>
        public static Color FreeTimeOnChip => LightMode ? UiFactory.Hex(0xFFF6F3) : UiFactory.Hex(0x191613);

        /// <summary>Fondo suave rosa: la pestaña elegida, la caja del total, lo que devuelve tiempo.</summary>
        public static Color FreeTimeSoft => LightMode ? new Color(0.659f, 0.263f, 0.294f, 0.12f) : new Color(0.957f, 0.639f, 0.659f, 0.14f);

        /// <summary>Un tiempo libre ya usado este mes: el reloj apagado.</summary>
        public static Color FreeTimeUsed => LightMode ? UiFactory.Hex(0xD9CFC4) : UiFactory.Hex(0x3A3530);

        /// <summary>La raya de lo que se lleva tiempo en "A qué se va" (tinta apagada, para que el rosa sea lo tuyo).</summary>
        public static Color FreeTimeTaken => LightMode ? UiFactory.Hex(0x8F8A83) : UiFactory.Hex(0x5A534B);

        // ─── Tu gente ───

        /// <summary>Texto y fichas sobre la franja ciruela de Tu gente.</summary>
        public static Color PeopleBandInk => LightMode ? UiFactory.Hex(0x0B2E38) : UiFactory.Hex(0xF6F2E8);
        public static Color PeopleChip => LightMode ? UiFactory.Hex(0xEDE3CC) : UiFactory.Hex(0xC9B996);
        public static readonly Color PeopleChipInk = UiFactory.Hex(0x121212);

        /// <summary>Las tarjetas de "Gente que podrías conocer" (D4b2): papel más claro con borde dorado.</summary>
        public static Color InterestingPaper => LightMode ? UiFactory.Hex(0xFFF7DD) : UiFactory.Hex(0xDECFA6);
        public static readonly Color InterestingBorder = UiFactory.Hex(0xC9A24A);
        public static readonly Color InterestingInk = UiFactory.Hex(0x5A4A1E);

        /// <summary>Los colores de las caras de Tu gente: cálidos y apagados, uno por persona según su id.</summary>
        public static readonly Color[] PeopleFaces =
        {
            UiFactory.Hex(0xC9906C), UiFactory.Hex(0x8FB3D9), UiFactory.Hex(0xB5A2D6), UiFactory.Hex(0xE0B36A),
            UiFactory.Hex(0x8CC5A5), UiFactory.Hex(0xD98F8F), UiFactory.Hex(0xA9B8C9),
        };

        // ─── Estudios ───

        /// <summary>La ficha de cada nota.</summary>
        public static Color MarkChip => LightMode ? UiFactory.Hex(0xEDE3CC) : UiFactory.Hex(0xC9B996);

        /// <summary>Las caras de tus compañeros de curso (tonos apagados, uno por persona según su número).</summary>
        public static readonly Color[] ClassmateFaces =
        {
            UiFactory.Hex(0x7E9DBA), UiFactory.Hex(0xC9906C), UiFactory.Hex(0x8FAF8A),
            UiFactory.Hex(0xB58DB0), UiFactory.Hex(0xD1B36A), UiFactory.Hex(0x6F8F9E),
        };

        /// <summary>Estudiar un ramo: la ficha de la prueba que viene y la de la prueba que debes.</summary>
        public static Color TestChip => LightMode ? UiFactory.Hex(0xF1E8D3) : UiFactory.Hex(0xCFC09F);
        public static readonly Color TestInk = UiFactory.Hex(0x121212);
        public static Color MakeupChip => LightMode ? UiFactory.Hex(0xF6DFD0) : UiFactory.Hex(0xDBBFA4);

        /// <summary>La hoja del texto que se lee y la línea de cada respuesta.</summary>
        public static Color Reading => LightMode ? UiFactory.Hex(0xFFFDF6) : UiFactory.Hex(0xDFD2B6);
        public static Color AnswerLine => LightMode ? UiFactory.Hex(0xCDBF9F) : UiFactory.Hex(0xA59475);

        // ─── Tu dinero y el banco ───

        /// <summary>El color del logo de cada tipo de banco.</summary>
        public static Color BankKind(string kind) => kind switch
        {
            "estatal" => UiFactory.Hex(0x2E6B4F),
            "grande" => UiFactory.Hex(0x1F3A68),
            "digital" => UiFactory.Hex(0x6B3FA0),
            _ => UiFactory.Hex(0x5A6178),
        };

        /// <summary>El color de cada tramo del puntaje, del más bajo al más alto.</summary>
        public static Color ScoreBand(int band) => band switch
        {
            0 => UiFactory.Hex(0xE5484D),
            1 => UiFactory.Hex(0xE9A23B),
            2 => UiFactory.Hex(0x4CC38A),
            _ => UiFactory.Hex(0x2E9A63),
        };

        /// <summary>
        /// La app de tu banco con los colores de su logo (bocetos aprobados por Isaias el 26-12-2026): en
        /// modo oscuro, su fondo oscuro con identidad (nunca negro); en modo claro, su color sobre blanco.
        /// Todas las letras pasan 4,5:1 sobre su fondo y su tarjeta.
        /// </summary>
        public static AppBrand Bank(string bankId)
        {
            if (LightMode)
            {
                Color own = BankOwn(bankId);
                return BankBrand(bankId, own, Color.Lerp(own, Color.white, 0.9f), Color.white, Color.Lerp(own, Color.white, 0.6f),
                    Color.Lerp(own, Color.black, 0.75f), Color.Lerp(own, Color.black, 0.4f), own, Color.white,
                    UiFactory.Hex(0x1B6E46), UiFactory.Hex(0xB3261E), Color.Lerp(own, Color.white, 0.8f));
            }

            Color good = UiFactory.Hex(0x9BE3BD);
            Color bad = UiFactory.Hex(0xFF9C92);
            return bankId switch
            {
                "banco.chile.nacional" => BankBrand(bankId, UiFactory.Hex(0x2E6B4F), UiFactory.Hex(0x12241B), UiFactory.Hex(0x1D392C), UiFactory.Hex(0x345846),
                    UiFactory.Hex(0xEDF5F0), UiFactory.Hex(0xADC9BA), UiFactory.Hex(0x8FE0B6), UiFactory.Hex(0x0B1A12), UiFactory.Hex(0x8FE0B6), bad, UiFactory.Hex(0x0F1E16)),
                "banco.chile.pacifico" => BankBrand(bankId, UiFactory.Hex(0x1F3A68), UiFactory.Hex(0x101A2C), UiFactory.Hex(0x1C2B47), UiFactory.Hex(0x35486B),
                    UiFactory.Hex(0xEBF1FB), UiFactory.Hex(0xAFC0DB), UiFactory.Hex(0xA9C6F8), UiFactory.Hex(0x0D1626), good, bad, UiFactory.Hex(0x0C1423)),
                "banco.chile.tapp" => BankBrand(bankId, UiFactory.Hex(0x6B3FA0), UiFactory.Hex(0x1C1229), UiFactory.Hex(0x2E1E42), UiFactory.Hex(0x4D3769),
                    UiFactory.Hex(0xF4EEFB), UiFactory.Hex(0xC4B1DA), UiFactory.Hex(0xD2B5F7), UiFactory.Hex(0x1C1229), good, bad, UiFactory.Hex(0x160D21)),
                "banco.argentina.patria" => BankBrand(bankId, UiFactory.Hex(0x24557A), UiFactory.Hex(0x0F1D29), UiFactory.Hex(0x1B3346), UiFactory.Hex(0x345A74),
                    UiFactory.Hex(0xEAF3FA), UiFactory.Hex(0xAFC6D8), UiFactory.Hex(0xA5CFF0), UiFactory.Hex(0x0B1620), good, bad, UiFactory.Hex(0x0B1720)),
                "banco.argentina.porteno" => BankBrand(bankId, UiFactory.Hex(0x8A4B2A), UiFactory.Hex(0x22140C), UiFactory.Hex(0x3C2618), UiFactory.Hex(0x6B4730),
                    UiFactory.Hex(0xFAF1EA), UiFactory.Hex(0xD9BFAD), UiFactory.Hex(0xF5BC96), UiFactory.Hex(0x22140C), good, bad, UiFactory.Hex(0x1A0F09)),
                _ => BankBrand(bankId, BankOwn(bankId), UiFactory.Hex(0x171A20), UiFactory.Hex(0x272C36), UiFactory.Hex(0x475064),
                    UiFactory.Hex(0xF1F4F8), UiFactory.Hex(0xB5BDCB), UiFactory.Hex(0xD3DAE6), UiFactory.Hex(0x171A20), good, bad, UiFactory.Hex(0x101319)),
            };
        }

        /// <summary>El color propio de cada banco: el de su plástico y el de su logo en modo claro.</summary>
        public static Color BankOwn(string bankId) => bankId switch
        {
            "banco.chile.nacional" => UiFactory.Hex(0x2E6B4F),
            "banco.chile.pacifico" => UiFactory.Hex(0x1F3A68),
            "banco.chile.tapp" => UiFactory.Hex(0x6B3FA0),
            "banco.argentina.patria" => UiFactory.Hex(0x24557A),
            "banco.argentina.porteno" => UiFactory.Hex(0x8A4B2A),
            _ => UiFactory.Hex(0x4A5568),
        };

        private static AppBrand BankBrand(string id, Color own, Color screen, Color card, Color border, Color ink, Color muted,
            Color accent, Color accentInk, Color good, Color bad, Color header) => new AppBrand
        {
            Id = id,
            Header = header,
            HeaderInk = ink,
            Screen = screen,
            Card = card,
            Border = border,
            Ink = ink,
            MutedInk = muted,
            Accent = accent,
            AccentInk = accentInk,
            Good = good,
            Bad = bad,
            Badge = own,
            BadgeInk = Color.white,
        };

        /// <summary>El color de cada grupo de la cartola (siempre con su ícono y su nombre).</summary>
        public static Color BankGroup(string groupId) => groupId switch
        {
            "casa" => UiFactory.Hex(0xF2C14E),
            "comida" => UiFactory.Hex(0xF09A6B),
            "tu" => UiFactory.Hex(0xA9C6F8),
            "moverte" => UiFactory.Hex(0xC9B2F2),
            "deudas" => UiFactory.Hex(0xF2A0A0),
            "ahorro" => UiFactory.Hex(0x8FE0B6),
            _ => UiFactory.Hex(0xC9CDD4),
        };

        /// <summary>El ícono sobre el color de cada grupo de la cartola.</summary>
        public static readonly Color BankGroupInk = UiFactory.Hex(0x1A1712);

        /// <summary>
        /// La tarjeta de tu banco arriba de la pantalla (D15-3h3): del color de tu banco si no tienes
        /// tarjeta de crédito o tienes la más básica; dorada, platino o negra (grafito, nunca negro
        /// puro) según su nivel, como la que queda sobre la mesa en la escena. El nivel va escrito.
        /// </summary>
        public static Color BankCardFill(int tier, string bankId) =>
            tier >= 3 ? UiFactory.Hex(0x24252A)
            : tier == 2 ? UiFactory.Hex(0xA7ABB2)
            : tier == 1 ? UiFactory.Hex(0xC9A55A)
            : BankOwn(bankId);

        /// <summary>La letra de la tarjeta del banco: oscura sobre la dorada y la platino, clara sobre las demás.</summary>
        public static Color BankCardInk(int tier) => tier == 1 || tier == 2 ? UiFactory.Hex(0x1A1712) : UiFactory.Hex(0xF7F4EE);

        /// <summary>La letra chica de la tarjeta del banco (titular, saldo disponible).</summary>
        public static Color BankCardMutedInk(int tier) => tier == 1 || tier == 2 ? UiFactory.Hex(0x3A3428) : UiFactory.Hex(0xDCD6CB);

        /// <summary>El borde fino de la tarjeta del banco, para que la negra se vea sobre el fondo oscuro.</summary>
        public static Color BankCardEdge => LightMode ? UiFactory.Hex(0x8FAAB1) : UiFactory.Hex(0x4F93A5);

        /// <summary>El fondo de la barra del cupo, sobre cualquiera de los colores de la tarjeta.</summary>
        public static readonly Color BankCardTrack = new Color(0f, 0f, 0f, 0.35f);

        /// <summary>El chip dorado de la tarjeta del banco.</summary>
        public static readonly Color BankCardChip = UiFactory.Hex(0xD8BC72);

        /// <summary>La tarjeta de un banco: el que elegiste y el que no te abre cuenta.</summary>
        public static Color OfferChosen => LightMode ? UiFactory.Hex(0xF6E9A8) : UiFactory.Hex(0xD6BE72);
        public static Color OfferClosed => LightMode ? UiFactory.Hex(0xE3DBC8) : UiFactory.Hex(0xB7A88A);

        // ─── Juzgado ───

        /// <summary>El material del juzgado: cartulina (docs/archivo/diseno-app.md), y su pestaña más oscura.</summary>
        public static readonly Color Cardboard = UiFactory.Hex(0xD9B36E);
        public static readonly Color CardboardDark = UiFactory.Hex(0xB48D4C);

        /// <summary>El timbre de una causa abierta y de una cerrada.</summary>
        public static readonly Color StampOpen = UiFactory.Hex(0xC8211F);
        public static readonly Color StampClosed = UiFactory.Hex(0x5E5A53);

        /// <summary>Las etapas de una causa: las que ya pasaron y las que faltan.</summary>
        public static readonly Color StepDone = UiFactory.Hex(0x5E5A53);
        public static Color StepPending => LightMode ? UiFactory.Hex(0xA08E66) : UiFactory.Hex(0x8A7A5A);

        // ─── Mapa del barrio ───

        /// <summary>El lugar que elegiste en el mapa.</summary>
        public static Color MapChosen => LightMode ? UiFactory.Hex(0xF6E9A8) : UiFactory.Hex(0xD6C27A);

        /// <summary>Las caras de quienes pueden ir contigo.</summary>
        public static readonly Color[] MapFaces =
        {
            UiFactory.Hex(0x5B8DB8), UiFactory.Hex(0xB86B8F), UiFactory.Hex(0x6FA37E), UiFactory.Hex(0xC98F4E), UiFactory.Hex(0x8E7CC3),
        };

        /// <summary>El celular sobre la escena: Pacífico con borde de tinta de día y borde claro de noche, para que se despegue del 3D.</summary>
        public static readonly Color ScenePhone = Brand;
        public static Color ScenePhoneEdge => LightMode ? UiFactory.Hex(0x082B35) : UiFactory.Hex(0xBFD9E2);
        public static readonly Color ScenePhoneInk = UiFactory.Hex(0xFFFFFF);

        /// <summary>El globo de avisos sobre ese celular: rojo oscuro, para que el número blanco se lea bien (5,4:1).</summary>
        public static readonly Color ScenePhoneBadge = UiFactory.Hex(0xC62F26);

        // ─── Celular ───
        // Las apps del celular NO siguen la identidad del juego: cada app tiene su propio diseño,
        // como las de verdad (acuerdo con Isaias del 29-11-2026).

        /// <summary>El material del celular (docs/archivo/diseno-app.md, colores de cada tema): el marco.</summary>
        public static readonly Color PhoneBody = UiFactory.Hex(0x0B0F1A);

        /// <summary>El fondo de pantalla, un poco más claro que el marco.</summary>
        private static readonly Color PhoneWallpaperNight = UiFactory.Hex(0x0F3E4B);

        /// <summary>El fondo del celular: celeste claro de día (los nombres de las apps van en tinta), Pacífico de noche.</summary>
        public static Color PhoneWallpaper => LightMode ? UiFactory.Hex(0xBFD9E2) : PhoneWallpaperNight;

        /// <summary>El dock, la rayita de inicio y la batería: blanco transparente sobre el fondo.</summary>
        public static Color PhoneDock => new Color(1f, 1f, 1f, LightMode ? 0.5f : 0.12f);
        public static Color PhoneHomeLine => LightMode ? new Color(0.043f, 0.18f, 0.22f, 0.6f) : new Color(1f, 1f, 1f, 0.6f);
        public static Color PhoneBattery => LightMode ? new Color(0.043f, 0.18f, 0.22f, 0.45f) : new Color(1f, 1f, 1f, 0.45f);

        /// <summary>El borde de la app que elegiste al ordenar tu celular (idea 10 de los logos); el texto dice cuál es.</summary>
        public static readonly Color PhonePicked = new Color(1f, 1f, 1f, 0.9f);

        /// <summary>Descargar apps (idea 7 de los logos): la sombra sobre el ícono, el anillo de fondo y el que se llena.</summary>
        public static readonly Color PhoneDownloadShade = new Color(0f, 0f, 0f, 0.5f);
        public static readonly Color PhoneDownloadTrack = new Color(1f, 1f, 1f, 0.3f);
        public static readonly Color PhoneDownloadFill = new Color(1f, 1f, 1f, 0.95f);

        /// <summary>La tinta del timbre "Nueva" sobre una app recién bajada: azul claro, que se lea sobre el timbre oscuro.</summary>
        public static Color PhoneNewInk => LightMode ? UiFactory.Hex(0x1A5FB4) : UiFactory.Hex(0x8AB8FF);

        /// <summary>
        /// Íconos en un color (idea 8 de los logos, como el modo "teñido" de los celulares de verdad): todas
        /// las apps con el mismo cuadro y el símbolo del mismo tono ámbar. El símbolo pasa 4,5:1 sobre el cuadro.
        /// </summary>
        public static Color PhoneOneTile => LightMode ? UiFactory.Hex(0xEDE4D3) : UiFactory.Hex(0x2B2620);
        public static Color PhoneOneInk => LightMode ? UiFactory.Hex(0x6B4A12) : UiFactory.Hex(0xE8C47A);

        // ─── El inicio del celular con la foto de tu vida (apps del celular, PR 1, opción A del 27-12-2026) ───
        // La foto en 3D va de fondo en los dos modos, con un velo oscuro para que la letra blanca se lea encima.

        /// <summary>La letra sobre la foto de fondo (el mes, los nombres de las apps): blanca en los dos modos.</summary>
        public static readonly Color PhoneWallInk = UiFactory.Hex(0xFFFFFF);

        /// <summary>El velo sobre la foto de fondo: Pacífico oscuro transparente, para que lo blanco pase 4,5:1.</summary>
        public static Color PhoneWallShade => new Color(0.031f, 0.118f, 0.149f, LightMode ? 0.5f : 0.56f);

        /// <summary>El dock y el botón Ordenar sobre la foto: vidrio oscuro (lo blanco encima se lee).</summary>
        public static Color PhoneWallGlass => new Color(0.031f, 0.118f, 0.149f, 0.62f);

        /// <summary>El fondo del estudio de la foto del celular, mientras no hay foto.</summary>
        public static Color PhoneWallPhotoBack => PhoneWallpaper;

        /// <summary>Los avisos de arriba (Mensajito, correo): blancos de día, Pacífico de noche.</summary>
        public static Color PhoneWidget => LightMode ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.071f, 0.204f, 0.247f, 0.96f);

        /// <summary>El aviso del correo, un poco más cálido (papel), para no confundirlo con el de Mensajito.</summary>
        public static Color PhoneWidgetWarm => LightMode ? new Color(1f, 0.973f, 0.902f, 0.96f) : new Color(0.173f, 0.145f, 0.09f, 0.96f);

        /// <summary>La letra de los avisos.</summary>
        public static Color PhoneWidgetInk => LightMode ? UiFactory.Hex(0x14232A) : UiFactory.Hex(0xF1F5F6);

        /// <summary>La letra secundaria de los avisos (pasa 4,5:1 sobre su fondo).</summary>
        public static Color PhoneWidgetMuted => LightMode ? UiFactory.Hex(0x4C5A63) : UiFactory.Hex(0xB7C7CC);

        /// <summary>El rótulo de Mensajito en su aviso: el verde de la app.</summary>
        public static Color PhoneWidgetChat => LightMode ? UiFactory.Hex(0x1F7A4A) : UiFactory.Hex(0x8FD6A0);

        /// <summary>El botón de un aviso (Leer, Responder): tinta llena, con la letra del fondo.</summary>
        public static Color PhoneWidgetButton => PhoneWidgetInk;
        public static Color PhoneWidgetButtonInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x14232A);

        /// <summary>La flecha de bajar sobre el ícono de Vitrina (idea 7 del 27-12): amarillo con la flecha oscura.</summary>
        public static readonly Color PhoneStoreArrow = UiFactory.Hex(0xF2C94C);
        public static readonly Color PhoneStoreArrowInk = UiFactory.Hex(0x14232A);

        /// <summary>El globo rojo de avisos sobre una app.</summary>
        public static readonly Color PhoneNotice = UiFactory.Hex(0xE5483D);

        /// <summary>La app de correo, blanca como las de verdad.</summary>
        public static readonly Color MailWhite = UiFactory.Hex(0xFAFAFC);
        public static readonly Color MailLine = UiFactory.Hex(0xE3E5EC);
        public static readonly Color MailBlue = UiFactory.Hex(0x1A73E8);

        /// <summary>Mensajito: la barra verde, el fondo de la conversación, las burbujas y el cartelito del día.</summary>
        public static readonly Color ChatGreen = UiFactory.Hex(0x1F7A4A);
        public static readonly Color ChatWallpaper = UiFactory.Hex(0xECE5DD);
        public static readonly Color BubbleMine = UiFactory.Hex(0xD9F7C4);
        public static readonly Color BubbleTheirs = UiFactory.Hex(0xFFFFFF);
        public static readonly Color ChatBadge = UiFactory.Hex(0x25A35A);
        public static readonly Color ChatPill = UiFactory.Hex(0xE1F2FB);

        // Mensajito con vida (apps del celular, PR 2, boceto MensajitoChats y MensajitoChatA del 27-12-2026).
        // De día, blanco con el verde de la app; de noche, verde muy oscuro (nunca negro) con el verde claro.

        /// <summary>El fondo de la lista de chats y de la cabecera.</summary>
        public static Color MsjBack => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x10201A);

        /// <summary>La letra de Mensajito (nombres, mensajes nuevos).</summary>
        public static Color MsjInk => LightMode ? UiFactory.Hex(0x14232A) : UiFactory.Hex(0xEEF5F1);

        /// <summary>La letra secundaria (mensajes leídos, horas, rótulos); pasa 4,5:1 sobre su fondo.</summary>
        public static Color MsjMuted => LightMode ? UiFactory.Hex(0x55626A) : UiFactory.Hex(0xA9BDB3);

        /// <summary>El verde de la app: el filtro elegido, el globo de no leídos, el botón de nuevo chat, "escribiendo…".</summary>
        public static Color MsjGreen => LightMode ? UiFactory.Hex(0x1F7A4A) : UiFactory.Hex(0x5CC08A);

        /// <summary>Lo que va encima del verde (la cifra del globo, el ícono del botón).</summary>
        public static Color MsjOnGreen => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x0B1A13);

        /// <summary>Los filtros sin elegir: verde muy suave con letra verde.</summary>
        public static Color MsjSoft => LightMode ? UiFactory.Hex(0xE9F4EC) : UiFactory.Hex(0x1D3A2C);
        public static Color MsjSoftInk => LightMode ? UiFactory.Hex(0x1F6B42) : UiFactory.Hex(0xA8E2C0);

        /// <summary>La línea que separa los fijados de los demás.</summary>
        public static Color MsjLine => LightMode ? UiFactory.Hex(0xE3E7E4) : UiFactory.Hex(0x274034);

        /// <summary>El fondo de la conversación (papel beige de día).</summary>
        public static Color MsjWallpaper => LightMode ? UiFactory.Hex(0xEFE8DC) : UiFactory.Hex(0x15261F);

        /// <summary>Tus burbujas y las de la otra persona.</summary>
        public static Color MsjMine => LightMode ? UiFactory.Hex(0xD5F0DB) : UiFactory.Hex(0x1F4A33);
        public static Color MsjTheirs => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x22352C);

        /// <summary>El cartelito del día sobre el fondo de la conversación.</summary>
        public static Color MsjDay => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x22352C);

        /// <summary>La franja de abajo donde respondes.</summary>
        public static Color MsjComposer => LightMode ? UiFactory.Hex(0xF7F3EC) : UiFactory.Hex(0x13231C);

        /// <summary>Una respuesta corta: blanca con borde verde.</summary>
        public static Color MsjChip => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1A2E25);

        /// <summary>El visto ✓✓ (azul, y además dos marcas en vez de una: nunca solo el color).</summary>
        public static Color MsjSeen => LightMode ? UiFactory.Hex(0x2A6FC2) : UiFactory.Hex(0x7DB8FF);

        /// <summary>Las rayitas de la nota de voz.</summary>
        public static Color MsjWave => LightMode ? new Color(0.122f, 0.478f, 0.29f, 0.5f) : new Color(0.36f, 0.75f, 0.54f, 0.55f);

        /// <summary>Las fotos de perfil: un color que no cambia para cada persona.</summary>
        public static readonly Color[] ProfilePhotos =
        {
            UiFactory.Hex(0xE07A3F), UiFactory.Hex(0x3D7EDB), UiFactory.Hex(0x8E5BD8), UiFactory.Hex(0x1F9D74),
            UiFactory.Hex(0xD04F8F), UiFactory.Hex(0x607089), UiFactory.Hex(0xC2862E),
        };

        /// <summary>
        /// Vacante, el portal de empleo de Chile (D15-3d, rediseño aprobado por Isaias el 30-11-2026):
        /// naranjo damasco arriba (más suave que el primero, elegido por Isaias el 30-11-2026),
        /// azul noche abajo y tarjetas con sombra dura del mismo naranjo.
        /// </summary>
        public static readonly AppBrand Vacante = new AppBrand
        {
            Id = "vacante",
            Header = UiFactory.Hex(0xEE9E6A),
            HeaderInk = UiFactory.Hex(0x141414),
            Screen = UiFactory.Hex(0x0E1626),
            Card = UiFactory.Hex(0x18223A),
            Border = UiFactory.Hex(0x2E3B57),
            Shadow = UiFactory.Hex(0xEE9E6A),
            FadedShadow = UiFactory.Hex(0x2E3B57),
            Ink = UiFactory.Hex(0xF3F5F9),
            MutedInk = UiFactory.Hex(0xC8CFDB),
            FadedInk = UiFactory.Hex(0x9AA5BA),
            Accent = UiFactory.Hex(0xEE9E6A),
            AccentInk = UiFactory.Hex(0x141414),
            SectionInk = UiFactory.Hex(0xFFB07A),
            Pay = UiFactory.Hex(0x0E1626),
            PayInk = UiFactory.Hex(0xF3F5F9),
            Badge = UiFactory.Hex(0xFFB07A),
            BadgeInk = UiFactory.Hex(0x141414),
            Search = UiFactory.Hex(0x0E1626),
            SearchInk = UiFactory.Hex(0xC8CFDB),
            Good = UiFactory.Hex(0x4CC38A),
            Bad = UiFactory.Hex(0xFF7A7E),
            Sent = UiFactory.Hex(0xEE9E6A),
            MarkInk = UiFactory.Hex(0x0E1626),
            StampBack = new Color(0.055f, 0.086f, 0.149f, 0.9f),
            IconTile = true,
            ProfileCard = true,
            LogoDot = UiFactory.Hex(0x141414),
        };

        /// <summary>
        /// Laburo, el portal de empleo de Argentina: celeste y amarillo sol, fondo claro, tarjetas
        /// blancas con borde y sombra dura negros, como los portales de allá. Es una app clara a
        /// propósito (Isaias la eligió como la más linda); la pantalla del juego sigue oscura.
        /// </summary>
        public static readonly AppBrand Laburo = new AppBrand
        {
            Id = "laburo",
            Header = UiFactory.Hex(0x6CB4EE),
            HeaderInk = UiFactory.Hex(0x0B1B2B),
            Screen = UiFactory.Hex(0xF4F1EA),
            Card = UiFactory.Hex(0xFFFFFF),
            Border = UiFactory.Hex(0x0B1B2B),
            Shadow = UiFactory.Hex(0x0B1B2B),
            FadedShadow = UiFactory.Hex(0x8A929C),
            Ink = UiFactory.Hex(0x15171A),
            MutedInk = UiFactory.Hex(0x3D4652),
            FadedInk = UiFactory.Hex(0x5F6773),
            Accent = UiFactory.Hex(0xF6B40E),
            AccentInk = UiFactory.Hex(0x0B1B2B),
            SectionInk = UiFactory.Hex(0x15171A),
            Pay = UiFactory.Hex(0xF6B40E),
            PayInk = UiFactory.Hex(0x0B1B2B),
            Badge = UiFactory.Hex(0xEEF5FC),
            BadgeInk = UiFactory.Hex(0x0B1B2B),
            Search = UiFactory.Hex(0xFFFFFF),
            SearchInk = UiFactory.Hex(0x55606E),
            Good = UiFactory.Hex(0x0F6B3D),
            Bad = UiFactory.Hex(0xA3161A),
            Sent = UiFactory.Hex(0x1C5D99),
            MarkInk = UiFactory.Hex(0xFFFFFF),
            StampBack = new Color(1f, 1f, 1f, 0.92f),
            IconTile = false,
            ProfileCard = false,
            LogoDot = UiFactory.Hex(0xF6B40E),
        };

        /// <summary>La marca del portal de empleo según el país (el campo "marca" del paquete).</summary>
        public static AppBrand JobPortalBrand(string brand) => brand == Laburo.Id ? Laburo : Vacante;

        /// <summary>
        /// El cuadro de color detrás del ícono de cada rubro del portal (D15-3d): software azul,
        /// contabilidad morado, psicología fucsia, construcción ámbar, gastronomía verde, ventas
        /// turquesa y los puestos generales café. Solo acompaña: el nombre del cargo va escrito.
        /// </summary>
        public static Color JobTile(string rubroId) => rubroId switch
        {
            "carrera.software" => UiFactory.Hex(0x3B5BDB),
            "carrera.contabilidad" => UiFactory.Hex(0x7048E8),
            "carrera.psicologia" => UiFactory.Hex(0xC2255C),
            "oficio.maestro" => UiFactory.Hex(0xE67700),
            "oficio.garzon" => UiFactory.Hex(0x2B8A3E),
            "oficio.vendedor" => UiFactory.Hex(0x0C8599),
            _ => UiFactory.Hex(0x8C5A1E),
        };

        /// <summary>Mi Techo, la app de casas de Chile (D7b-1a): la terracota de los techos, clara de día y oscura de noche.</summary>
        public static AppBrand MiTecho => LightMode ? MiTechoDay : MiTechoNight;

        /// <summary>Mi Techo de día.</summary>
        private static readonly AppBrand MiTechoDay = new AppBrand
        {
            Id = "mitecho",
            Header = UiFactory.Hex(0xFFFFFF),
            HeaderInk = UiFactory.Hex(0x2B1A12),
            Screen = UiFactory.Hex(0xFBF1EA),
            Card = UiFactory.Hex(0xFFFFFF),
            Border = UiFactory.Hex(0xDDBFAF),
            Ink = UiFactory.Hex(0x2B1A12),
            MutedInk = UiFactory.Hex(0x6B5044),
            Accent = UiFactory.Hex(0xB4472C),
            AccentInk = UiFactory.Hex(0xFFFFFF),
            Good = UiFactory.Hex(0x1A6B42),
            Bad = UiFactory.Hex(0xA82722),
        };

        /// <summary>Mi Techo de noche.</summary>
        private static readonly AppBrand MiTechoNight = new AppBrand
        {
            Id = "mitecho",
            Header = UiFactory.Hex(0x231E1A),
            HeaderInk = UiFactory.Hex(0xEDEAE4),
            Screen = UiFactory.Hex(0x1A1714),
            Card = UiFactory.Hex(0x2A241F),
            Border = UiFactory.Hex(0x4A3F36),
            Ink = UiFactory.Hex(0xEDEAE4),
            MutedInk = UiFactory.Hex(0xBDB1A6),
            Accent = UiFactory.Hex(0xE07A5F),
            AccentInk = UiFactory.Hex(0x111111),
            Good = UiFactory.Hex(0x5CCB8F),
            Bad = UiFactory.Hex(0xF08A80),
        };

        /// <summary>
        /// Mudate, la app de casas de Argentina (bocetos D7b-1d aprobados el 01-12-2026): celeste
        /// porteño sobre tinta azul. El celeste sobre el fondo pasa 7:1 de contraste.
        /// </summary>
        public static AppBrand Mudate => LightMode ? MudateDay : MudateNight;

        /// <summary>Mudate de día.</summary>
        private static readonly AppBrand MudateDay = new AppBrand
        {
            Id = "mudate",
            Header = UiFactory.Hex(0xFFFFFF),
            HeaderInk = UiFactory.Hex(0x0F2330),
            Screen = UiFactory.Hex(0xEDF5F9),
            Card = UiFactory.Hex(0xFFFFFF),
            Border = UiFactory.Hex(0xB5D0DD),
            Ink = UiFactory.Hex(0x0F2330),
            MutedInk = UiFactory.Hex(0x3F5C6B),
            Accent = UiFactory.Hex(0x1F6E96),
            AccentInk = UiFactory.Hex(0xFFFFFF),
            Good = UiFactory.Hex(0x1A6B42),
            Bad = UiFactory.Hex(0xA82722),
        };

        /// <summary>Mudate de noche.</summary>
        private static readonly AppBrand MudateNight = new AppBrand
        {
            Id = "mudate",
            Header = UiFactory.Hex(0x132C3B),
            HeaderInk = UiFactory.Hex(0xEAF3F8),
            Screen = UiFactory.Hex(0x0F2330),
            Card = UiFactory.Hex(0x1B3A4B),
            Border = UiFactory.Hex(0x3A6178),
            Ink = UiFactory.Hex(0xEAF3F8),
            MutedInk = UiFactory.Hex(0xB2CCDA),
            Accent = UiFactory.Hex(0x6CB4D9),
            AccentInk = UiFactory.Hex(0x0F2330),
            Good = UiFactory.Hex(0x66D6A0),
            Bad = UiFactory.Hex(0xF4958C),
        };

        /// <summary>
        /// El cuadro del logo de cada app y de cada banco (AppLogos, regla del 07-12-2026; colores del
        /// tablero de logos aprobado por Isaias, https://claude.ai/artifact/Ae1z5AVNfVcT5Ax3xi1W5i). En modo
        /// oscuro el cuadro es el fondo oscuro de la app (nunca negro) y el símbolo va en su color; en modo
        /// claro el cuadro va en el color de la app y el símbolo encima. Mi Techo y Mudate al revés, como
        /// los eligió Isaias. Cada banco tiene su propio color. Todo símbolo pasa 3:1 sobre su cuadro.
        /// </summary>
        public static Color AppLogoTile(string appId) => appId switch
        {
            "correo" => LightMode ? UiFactory.Hex(0x1A73E8) : UiFactory.Hex(0x17233A),
            "llamadas" => LightMode ? UiFactory.Hex(0x1E7A4E) : UiFactory.Hex(0x1B2A2F),
            "mensajito" => LightMode ? UiFactory.Hex(0x1F7A4A) : UiFactory.Hex(0x10241A),
            "instante" => LightMode ? UiFactory.Hex(0x2747D9) : UiFactory.Hex(0x17130F),
            "flechazo" => LightMode ? UiFactory.Hex(0xA8264F) : UiFactory.Hex(0x1A1014),
            "mitubo" => LightMode ? UiFactory.Hex(0xC62828) : UiFactory.Hex(0x1E1414),
            "sonar" => LightMode ? UiFactory.Hex(0x167A5F) : UiFactory.Hex(0x0F1F1B),
            "mercado" => LightMode ? UiFactory.Hex(0x0F6B4F) : UiFactory.Hex(0x11211D),
            "vacante" => LightMode ? UiFactory.Hex(0xEE9E6A) : UiFactory.Hex(0x0E1626),
            "laburo" => LightMode ? UiFactory.Hex(0x6CB4EE) : UiFactory.Hex(0x0B1B2B),
            "banco.chile.nacional" => LightMode ? UiFactory.Hex(0x2E6B4F) : UiFactory.Hex(0x12241B),
            "banco.chile.pacifico" => LightMode ? UiFactory.Hex(0x1F3A68) : UiFactory.Hex(0x101A2C),
            "banco.chile.tapp" => LightMode ? UiFactory.Hex(0x6B3FA0) : UiFactory.Hex(0x1C1229),
            "banco.argentina.patria" => LightMode ? UiFactory.Hex(0x24557A) : UiFactory.Hex(0x0F1D29),
            "banco.argentina.porteno" => LightMode ? UiFactory.Hex(0x8A4B2A) : UiFactory.Hex(0x22140C),
            "banco.argentina.plata" => LightMode ? UiFactory.Hex(0x4A5568) : UiFactory.Hex(0x171A20),
            "mitecho" => LightMode ? UiFactory.Hex(0xB4472C) : UiFactory.Hex(0xE07A5F),
            "mudate" => LightMode ? UiFactory.Hex(0x1F6E96) : UiFactory.Hex(0x6CB4D9),
            "vitrina" => LightMode ? UiFactory.Hex(0x9A5B12) : UiFactory.Hex(0x1F1A10),
            _ => App(appId),
        };

        /// <summary>El símbolo sobre el cuadro del logo.</summary>
        public static Color AppLogoInk(string appId) => appId switch
        {
            "correo" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x8AB4F8),
            "llamadas" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x4CC38A),
            "mensajito" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x5BD08A),
            "instante" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xFF7A4D),
            "flechazo" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xE0577E),
            "mitubo" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xFF6B5E),
            "sonar" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x3FD0A6),
            "mercado" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x5FD3A6),
            "vacante" => LightMode ? UiFactory.Hex(0x141414) : UiFactory.Hex(0xEE9E6A),
            "laburo" => LightMode ? UiFactory.Hex(0x0B1B2B) : UiFactory.Hex(0x6CB4EE),
            "banco.chile.nacional" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x7FCFA6),
            "banco.chile.pacifico" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x8FB3F0),
            "banco.chile.tapp" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xC4A2F0),
            "banco.argentina.patria" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x8EC1E8),
            "banco.argentina.porteno" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xF0A878),
            "banco.argentina.plata" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xC9D1DE),
            "mitecho" => LightMode ? UiFactory.Hex(0xFFF7F0) : UiFactory.Hex(0x1A1714),
            "mudate" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x0F2330),
            "vitrina" => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0xF2B544),
            _ => Color.white,
        };

        /// <summary>
        /// El cuadro del logo falso de una estafa (idea 5 de los logos): el mismo color de la app, un poco
        /// más claro, para que se parezca sin ser igual.
        /// </summary>
        public static Color AppLogoFakeTile(string appId) => Color.Lerp(AppLogoTile(appId), Color.white, FakeLogoLighten);

        /// <summary>Cuánto más claro es el cuadro del logo falso.</summary>
        private const float FakeLogoLighten = 0.16f;

        /// <summary>
        /// El símbolo suelto, sin su cuadro (en la franja de una app o sobre una foto): el color de la app
        /// que se ve sobre el fondo del juego en cada modo.
        /// </summary>
        public static Color AppLogoMark(string appId) => appId switch
        {
            "correo" => LightMode ? UiFactory.Hex(0x1A73E8) : UiFactory.Hex(0x8AB4F8),
            "llamadas" => LightMode ? UiFactory.Hex(0x1E7A4E) : UiFactory.Hex(0x4CC38A),
            "mensajito" => LightMode ? UiFactory.Hex(0x1F7A4A) : UiFactory.Hex(0x5BD08A),
            "instante" => LightMode ? UiFactory.Hex(0x2747D9) : UiFactory.Hex(0xFF7A4D),
            "flechazo" => LightMode ? UiFactory.Hex(0xA8264F) : UiFactory.Hex(0xE0577E),
            "mitubo" => LightMode ? UiFactory.Hex(0xC62828) : UiFactory.Hex(0xFF6B5E),
            "sonar" => LightMode ? UiFactory.Hex(0x167A5F) : UiFactory.Hex(0x3FD0A6),
            "mercado" => LightMode ? UiFactory.Hex(0x0F6B4F) : UiFactory.Hex(0x5FD3A6),
            "vacante" => LightMode ? UiFactory.Hex(0xEE9E6A) : UiFactory.Hex(0xEE9E6A),
            "laburo" => LightMode ? UiFactory.Hex(0x6CB4EE) : UiFactory.Hex(0x6CB4EE),
            "banco.chile.nacional" => LightMode ? UiFactory.Hex(0x2E6B4F) : UiFactory.Hex(0x7FCFA6),
            "banco.chile.pacifico" => LightMode ? UiFactory.Hex(0x1F3A68) : UiFactory.Hex(0x8FB3F0),
            "banco.chile.tapp" => LightMode ? UiFactory.Hex(0x6B3FA0) : UiFactory.Hex(0xC4A2F0),
            "banco.argentina.patria" => LightMode ? UiFactory.Hex(0x24557A) : UiFactory.Hex(0x8EC1E8),
            "banco.argentina.porteno" => LightMode ? UiFactory.Hex(0x8A4B2A) : UiFactory.Hex(0xF0A878),
            "banco.argentina.plata" => LightMode ? UiFactory.Hex(0x4A5568) : UiFactory.Hex(0xC9D1DE),
            "mitecho" => LightMode ? UiFactory.Hex(0xB4472C) : UiFactory.Hex(0xE07A5F),
            "mudate" => LightMode ? UiFactory.Hex(0x1F6E96) : UiFactory.Hex(0x6CB4D9),
            "vitrina" => LightMode ? UiFactory.Hex(0x9A5B12) : UiFactory.Hex(0xF2B544),
            _ => App(appId),
        };

        /// <summary>El papel de atrás de una pila de recibos (los meses que ya pasaron), un poco más oscuro que el de adelante.</summary>
        public static Color PaperBehind => LightMode ? UiFactory.Hex(0xE2D7BD) : UiFactory.Hex(0xBDAD8B);

        /// <summary>El segundo papel de atrás de la pila.</summary>
        public static Color PaperBehindFar => LightMode ? UiFactory.Hex(0xCFC2A4) : UiFactory.Hex(0xA8987A);

        /// <summary>El fondo del letrero "Así te ven" sobre la foto del aviso (oscuro, la letra blanca pasa 7:1).</summary>
        public static readonly Color PhotoCaption = new Color(0.07f, 0.06f, 0.05f, 0.82f);

        /// <summary>La marca de la app de casas según el país (el campo "marca" de "comprar").</summary>
        public static AppBrand HomeMarketBrand(string brand) => brand == Mudate.Id ? Mudate : MiTecho;

        /// <summary>El color de cada app parodia (solo cómo se ve; el amarillo queda para lo tuyo).</summary>
        public static Color App(string appId) => appId switch
        {
            "app.correo" => UiFactory.Hex(0x1A73E8),
            "app.mensajito" => UiFactory.Hex(0x25A35A),
            "app.instante" => InstanteAccent,
            "app.flechazo" => FlechazoAccent,
            "app.mitubo" => UiFactory.Hex(0xD92B2B),
            "app.sonar" => UiFactory.Hex(0x1E9E7A),
            "app.banco" => UiFactory.Hex(0x0F5E73),
            "app.mercado" => MercadoAccent,
            "app.vacante" => Vacante.Header,
            "app.mi_techo" => UiFactory.Hex(0xE07A5F),
            "app.llamadas" => CallAnswer,
            "costumbre" => HabitYouInk,
            _ => UiFactory.Hex(0x55607A),
        };

        /// <summary>
        /// El color del círculo de quien manda un correo, según su tema. La estafa usa el mismo
        /// color del banco: en la vida real el correo falso se ve igual al de verdad.
        /// </summary>
        public static Color MailTopic(string topic) => topic switch
        {
            "trabajo" => UiFactory.Hex(0x3D7EDB),
            "estudio" => UiFactory.Hex(0x8E5BD8),
            "banco" => UiFactory.Hex(0x1F9D74),
            "estafa" => UiFactory.Hex(0x1F9D74),
            "estado" => UiFactory.Hex(0x607089),
            "juzgado" => UiFactory.Hex(0x8A5A3C),
            "personal" => UiFactory.Hex(0xE07A3F),
            "publicidad" => UiFactory.Hex(0xD04F8F),
            _ => UiFactory.Hex(0x55607A),
        };

        // ─── Instante, la app de fotos (bocetos aprobados el 30-11-2026) ───
        // Tiene su propia identidad y sigue el modo del juego (Isaias, 30-11-2026): en modo oscuro
        // "Revelado" (café tinta y papel de foto, rojo tomate) y en modo claro "Postal" (claro, azul
        // cobalto y amarillo). El oscuro nunca es negro.

        /// <summary>
        /// Si el juego está de día (claro) o de noche (azul Pacífico). Viene de día (aprobado por Isaias el
        /// 26-12-2026); lo cambia Configuración con <see cref="Settings.NightMode"/>. Las apps que tienen
        /// sus dos modos también lo leen.
        /// </summary>
        public static bool LightMode { get; set; } = true;

        /// <summary>
        /// Alto contraste (Ver mejor, boceto CF2): los textos grises pasan a la tinta principal y las líneas y bordes
        /// se marcan más. Lo enciende <see cref="Settings.Apply"/>. Los colores de cada app (sus marcas) no cambian.
        /// </summary>
        public static bool HighContrast { get; set; }

        /// <summary>
        /// El fondo del sello de la foto carnet con el ícono de su trabajo (D15-3g, pedido de Isaias
        /// del 02-12-2026): sigue el modo, oscuro como la pantalla en modo oscuro (nunca negro puro)
        /// y claro en modo claro, para que el sello no sea un bloque claro sobre fondo oscuro.
        /// </summary>
        public static Color CarnetSeal => LightMode ? UiFactory.Hex(0xFFFFFF) : Background;

        /// <summary>El borde del sello de la foto carnet, para que se separe de la foto.</summary>
        public static Color CarnetSealEdge => LightMode ? UiFactory.Hex(0x0B2E38) : UiFactory.Hex(0x4F93A5);

        /// <summary>El fondo de Instante.</summary>
        public static Color InstanteBack => LightMode ? UiFactory.Hex(0xEEF1F8) : UiFactory.Hex(0x17130F);

        /// <summary>Las tarjetas (cada foto, cada aviso, los botones secundarios).</summary>
        public static Color InstanteCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x241E19);

        /// <summary>El texto (más de 12:1 sobre el fondo en los dos modos).</summary>
        public static Color InstanteInk => LightMode ? UiFactory.Hex(0x141A2E) : UiFactory.Hex(0xF3EAE0);

        /// <summary>El texto secundario (cuándo, para quién): más de 4.5:1 sobre las tarjetas.</summary>
        public static Color InstanteMuted => LightMode ? UiFactory.Hex(0x4A5068) : UiFactory.Hex(0xB8AA9B);

        /// <summary>El color de Instante: rojo tomate en oscuro, azul cobalto en claro. La página abierta y el botón Subir.</summary>
        public static Color InstanteAccent => LightMode ? UiFactory.Hex(0x2747D9) : UiFactory.Hex(0xFF7A4D);

        /// <summary>El texto sobre el color de Instante.</summary>
        public static Color InstanteAccentInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x17130F);

        /// <summary>La opción elegida al subir (va también con ✓ y en negrita).</summary>
        public static Color InstanteChosen => LightMode ? UiFactory.Hex(0xDDE2EE) : UiFactory.Hex(0x3A2F27);

        /// <summary>El recuadro de la huella: papel tostado en oscuro, amarillo suave en claro.</summary>
        public static Color InstanteNote => LightMode ? UiFactory.Hex(0xFFF1BF) : UiFactory.Hex(0x2A2420);

        /// <summary>El texto del aviso de la huella (va también con "!").</summary>
        public static Color InstanteWarning => LightMode ? UiFactory.Hex(0x6B4300) : UiFactory.Hex(0xFFB08F);

        /// <summary>El marco de papel de cada foto.</summary>
        public static Color InstantePhotoFrame => LightMode ? UiFactory.Hex(0xDDE2EE) : UiFactory.Hex(0x3A2F27);

        /// <summary>La franja de abajo de cada foto, con lo que se ve en ella.</summary>
        public static Color InstanteCaptionBack => LightMode ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.09f, 0.075f, 0.059f, 0.85f);

        public static Color InstanteCaptionInk => InstanteInk;

        private static readonly Color[] InstanteDarkPhotos =
        {
            UiFactory.Hex(0x4E3B2C), UiFactory.Hex(0x3F4A4E), UiFactory.Hex(0x4D4232), UiFactory.Hex(0x5B3A3A), UiFactory.Hex(0x3E4A3A), UiFactory.Hex(0x4A3F55),
        };

        private static readonly Color[] InstanteLightPhotos =
        {
            UiFactory.Hex(0xC9D3EC), UiFactory.Hex(0xD8E6DA), UiFactory.Hex(0xF3E2B8), UiFactory.Hex(0xEBCFCF), UiFactory.Hex(0xD6E4F0), UiFactory.Hex(0xE2D6EE),
        };

        /// <summary>El tono de una foto: siempre el mismo para la misma foto (por su id).</summary>
        public static Color InstantePhoto(string photoId)
        {
            int sum = 0;
            foreach (char c in photoId)
            {
                sum += c;
            }

            Color[] tones = LightMode ? InstanteLightPhotos : InstanteDarkPhotos;
            return tones[sum % tones.Length];
        }

        // ─── Mercado, la app de inversiones (bocetos aprobados el 03-12-2026, identidad A "Pizarra") ───
        // Sigue el modo del juego: pizarra verde oscura con menta en oscuro (nunca negro), papel
        // verdoso con verde botella en claro. Los titulares van en Space Grotesk (Fonts.Brands["mercado"]).

        /// <summary>El fondo de Mercado.</summary>
        public static Color MercadoBack => LightMode ? UiFactory.Hex(0xF1F6F3) : UiFactory.Hex(0x11211D);

        /// <summary>Una tarjeta de Mercado (el índice, una empresa, lo tuyo).</summary>
        public static Color MercadoCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1A302A);

        /// <summary>La letra de Mercado.</summary>
        public static Color MercadoInk => LightMode ? UiFactory.Hex(0x10241D) : UiFactory.Hex(0xE8F3EE);

        /// <summary>La letra chica de Mercado (nemotécnico, rubro, notas).</summary>
        public static Color MercadoMuted => LightMode ? UiFactory.Hex(0x47605A) : UiFactory.Hex(0xA3BDB3);

        /// <summary>El color de Mercado: menta en oscuro, verde botella en claro. La página abierta, Comprar y lo que sube.</summary>
        public static Color MercadoAccent => LightMode ? UiFactory.Hex(0x0F6B4F) : UiFactory.Hex(0x5FD3A6);

        /// <summary>El texto sobre el color de Mercado.</summary>
        public static Color MercadoAccentInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x11211D);

        /// <summary>Lo que sube (siempre con su flecha y la palabra "sube").</summary>
        public static Color MercadoUp => MercadoAccent;

        /// <summary>Lo que baja (siempre con su flecha y la palabra "baja").</summary>
        public static Color MercadoDown => LightMode ? UiFactory.Hex(0xA8321F) : UiFactory.Hex(0xFF9D8A);

        /// <summary>El fondo del cuadro de un ícono, de un botón secundario y de una barra del gráfico que no se movió.</summary>
        public static Color MercadoSoft => LightMode ? UiFactory.Hex(0xDBE8E2) : UiFactory.Hex(0x26433B);

        /// <summary>Lo tuyo dentro de Mercado: la empresa donde trabajas y lo que ya tienes (amarillo, como en todo el juego).</summary>
        public static Color MercadoYours => LightMode ? UiFactory.Hex(0x6B4A00) : UiFactory.Hex(0xF2C94C);

        // ─── Vitrina, la tienda de apps (logo B "vidrio con apps", elegido por Isaias el 10-12-2026) ───
        // Sigue el modo del juego: ámbar sobre café muy oscuro en oscuro (nunca negro), papel tibio
        // con ámbar tostado en claro. Los colores son los del tablero del logo (#1F1A10 / #F2B544).

        /// <summary>El fondo de Vitrina.</summary>
        public static Color VitrinaBack => LightMode ? UiFactory.Hex(0xFBF6EC) : UiFactory.Hex(0x1F1A10);

        /// <summary>La barra de arriba de Vitrina (un poco más clara que el fondo en oscuro).</summary>
        public static Color VitrinaTop => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x282114);

        /// <summary>Una tarjeta de Vitrina (una app, lo que pide, tu gente).</summary>
        public static Color VitrinaCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x2C2517);

        /// <summary>El borde fino de tarjetas y pestañas.</summary>
        public static Color VitrinaLine => LightMode ? UiFactory.Hex(0xE6DAC2) : UiFactory.Hex(0x463B25);

        /// <summary>La letra de Vitrina.</summary>
        public static Color VitrinaInk => LightMode ? UiFactory.Hex(0x2A1F0E) : UiFactory.Hex(0xF5EEDC);

        /// <summary>La letra chica (lo que es cada app, los rótulos).</summary>
        public static Color VitrinaMuted => LightMode ? UiFactory.Hex(0x6E5E45) : UiFactory.Hex(0xBFB397);

        /// <summary>El color de Vitrina: Bajar, la pestaña abierta, el globo.</summary>
        public static Color VitrinaAccent => LightMode ? UiFactory.Hex(0x9A5B12) : UiFactory.Hex(0xF2B544);

        /// <summary>El texto sobre el color de Vitrina.</summary>
        public static Color VitrinaAccentInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1F1A10);

        /// <summary>Lo que ya cumples (siempre con su ✓, nunca solo el color).</summary>
        public static Color VitrinaGood => LightMode ? UiFactory.Hex(0x1E6B45) : UiFactory.Hex(0x8FD6A0);

        /// <summary>Lo que te falta (siempre con su candado, nunca solo el color).</summary>
        public static Color VitrinaLocked => LightMode ? UiFactory.Hex(0x9A3324) : UiFactory.Hex(0xF0A08F);

        /// <summary>El velo sobre la foto de la portada "La vida te la pide" (apps del celular, PR 1): la letra blanca se lee encima.</summary>
        public static readonly Color VitrinaCoverShade = new Color(0.078f, 0.047f, 0f, 0.66f);

        /// <summary>La letra sobre la portada, blanca en los dos modos.</summary>
        public static readonly Color VitrinaCoverInk = UiFactory.Hex(0xFFFFFF);

        /// <summary>La etiqueta "LA VIDA TE LA PIDE" sobre la portada: amarilla con letra oscura (la palabra lo dice, no solo el color).</summary>
        public static readonly Color VitrinaFlag = UiFactory.Hex(0xF2C94C);
        public static readonly Color VitrinaFlagInk = UiFactory.Hex(0x14232A);

        // ─── El portal de empleo en la web (sin la app; boceto aprobado por Isaias el 14-12-2026) ───
        // Una página sencilla en el navegador: barra gris, fondo liso, enlaces azules subrayados.
        // Sigue el modo del juego (en oscuro, gris oscuro, nunca negro puro).

        /// <summary>La barra del navegador (arriba, con la dirección).</summary>
        public static Color WebChrome => LightMode ? UiFactory.Hex(0xECECEF) : UiFactory.Hex(0x2E3035);

        /// <summary>La letra de la barra del navegador.</summary>
        public static Color WebChromeInk => LightMode ? UiFactory.Hex(0x3C3C43) : UiFactory.Hex(0xD6D7DC);

        /// <summary>El fondo de la página.</summary>
        public static Color WebBack => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1F2023);

        /// <summary>La letra de la página.</summary>
        public static Color WebInk => LightMode ? UiFactory.Hex(0x222222) : UiFactory.Hex(0xE8E8EA);

        /// <summary>La letra apagada (empresa, sueldo, pie de página).</summary>
        public static Color WebMuted => LightMode ? UiFactory.Hex(0x5C5C63) : UiFactory.Hex(0xA9AAB1);

        /// <summary>Un enlace (siempre subrayado: no solo el color).</summary>
        public static Color WebLink => LightMode ? UiFactory.Hex(0x1A5FB4) : UiFactory.Hex(0x8AB4F8);

        /// <summary>El botón de la página (Buscar, Enviar postulación).</summary>
        public static Color WebButton => LightMode ? UiFactory.Hex(0x1A5FB4) : UiFactory.Hex(0x8AB4F8);

        /// <summary>La letra sobre el botón de la página.</summary>
        public static Color WebButtonInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x10233F);

        /// <summary>Las rayas entre avisos y los bordes de las cajas.</summary>
        public static Color WebLine => LightMode ? UiFactory.Hex(0xDEDEE2) : UiFactory.Hex(0x3A3C42);

        /// <summary>El fondo del pie de página y de la caja de búsqueda.</summary>
        public static Color WebSoft => LightMode ? UiFactory.Hex(0xF4F4F5) : UiFactory.Hex(0x27292D);

        /// <summary>La franja "Mejor en la app".</summary>
        public static Color WebBanner => LightMode ? UiFactory.Hex(0xFFF3E8) : UiFactory.Hex(0x3A2E24);

        /// <summary>La etiqueta "nuevo" de un aviso de tu área.</summary>
        public static Color WebTag => LightMode ? UiFactory.Hex(0xE6F0FB) : UiFactory.Hex(0x23324A);

        // ─── MiTubo, la app de videos (bocetos v3 aprobados el 11-12-2026) ───
        // Sigue el modo del juego: café oscuro con coral en oscuro (nunca negro), rosa muy claro con
        // rojo tomate en claro. El rojo es el de su logo (tele de tubo).

        /// <summary>El fondo de MiTubo.</summary>
        public static Color MiTuboBack => LightMode ? UiFactory.Hex(0xFBF1EF) : UiFactory.Hex(0x1E1414);

        /// <summary>Una tarjeta de MiTubo (un video, un comentario, tu perfil).</summary>
        public static Color MiTuboCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x2D1F1F);

        /// <summary>La letra de MiTubo.</summary>
        public static Color MiTuboInk => LightMode ? UiFactory.Hex(0x2A1414) : UiFactory.Hex(0xF1E8E6);

        /// <summary>La letra chica de MiTubo (canal, vistas, hace cuánto).</summary>
        public static Color MiTuboMuted => LightMode ? UiFactory.Hex(0x76524E) : UiFactory.Hex(0xBFA9A5);

        /// <summary>El color de MiTubo: coral en oscuro, rojo tomate en claro. Me gusta dado, suscrito, lo nuevo.</summary>
        public static Color MiTuboAccent => LightMode ? UiFactory.Hex(0xC62828) : UiFactory.Hex(0xFF6B5E);

        /// <summary>El texto sobre el color de MiTubo.</summary>
        public static Color MiTuboAccentInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1E1414);

        /// <summary>El fondo de un botón secundario, de un filtro y de una línea separadora.</summary>
        public static Color MiTuboSoft => LightMode ? UiFactory.Hex(0xEAD3CF) : UiFactory.Hex(0x43302E);

        /// <summary>Lo tuyo dentro de MiTubo: tu comentario y tu apoyo (amarillo, como en todo el juego).</summary>
        public static Color MiTuboMine => LightMode ? UiFactory.Hex(0xFFF4D6) : UiFactory.Hex(0x2E2716);

        /// <summary>La letra sobre lo tuyo.</summary>
        public static Color MiTuboMineInk => LightMode ? UiFactory.Hex(0x6B4A00) : UiFactory.Hex(0xF2C94C);

        /// <summary>El fondo de un comentario feo (siempre con su marca, nunca solo el color).</summary>
        public static Color MiTuboBad => LightMode ? UiFactory.Hex(0xFDE3E1) : UiFactory.Hex(0x3A1A1A);

        /// <summary>La letra de lo feo y de lo que no se puede.</summary>
        public static Color MiTuboBadInk => LightMode ? UiFactory.Hex(0xA8321F) : UiFactory.Hex(0xFF9D8A);

        /// <summary>Lo bueno dentro de MiTubo (SE BUSCA, lo que ya descubriste): verde, siempre con ✓ escrito.</summary>
        public static Color MiTuboGood => LightMode ? UiFactory.Hex(0xE3F4E8) : UiFactory.Hex(0x1E3A2A);

        /// <summary>La letra sobre lo bueno de MiTubo.</summary>
        public static Color MiTuboGoodInk => LightMode ? UiFactory.Hex(0x1E6B3A) : UiFactory.Hex(0x9FE0B5);

        /// <summary>La barra de abajo de MiTubo (Inicio, Cortos, Crear, Suscripciones, Tú) y la de arriba.</summary>
        public static Color MiTuboTop => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x261A1A);

        /// <summary>La sombra de abajo de un corto, para que su título se lea sobre la foto.</summary>
        public static Color MiTuboShade => new Color(0.06f, 0.03f, 0.03f, 0.72f);

        /// <summary>La letra sobre la sombra de un corto (siempre clara).</summary>
        public static Color MiTuboShadeInk => UiFactory.Hex(0xFFFFFF);

        /// <summary>El largo del video, en su cajita sobre la miniatura.</summary>
        public static Color MiTuboBadge => UiFactory.Hex(0x140C0C);

        public static Color MiTuboBadgeInk => UiFactory.Hex(0xFFFFFF);

        /// <summary>El fondo de la miniatura de un video, de un tono por categoría (el mismo cada vez).</summary>
        public static Color MiTuboThumb(string categoryId)
        {
            int sum = 0;
            foreach (char c in categoryId)
            {
                sum += c;
            }

            Color[] tones = LightMode ? MiTuboLightThumbs : MiTuboDarkThumbs;
            return tones[sum % tones.Length];
        }

        private static readonly Color[] MiTuboDarkThumbs =
        {
            UiFactory.Hex(0x4A2A26), UiFactory.Hex(0x2B3A4A), UiFactory.Hex(0x3D4A2B), UiFactory.Hex(0x4A3B26),
            UiFactory.Hex(0x3A2B4A), UiFactory.Hex(0x264A44), UiFactory.Hex(0x4A2640),
        };

        private static readonly Color[] MiTuboLightThumbs =
        {
            UiFactory.Hex(0xF6CFC8), UiFactory.Hex(0xC9DCEF), UiFactory.Hex(0xD6E8C4), UiFactory.Hex(0xF2DDB8),
            UiFactory.Hex(0xDCCFF0), UiFactory.Hex(0xC4E8E2), UiFactory.Hex(0xF0C9E3),
        };

        // ─── Flechazo, la app de citas (bocetos aprobados el 01-12-2026, identidad A "Vino") ───
        // Granate profundo con rosado en modo oscuro (nunca negro) y rosado claro con vino en modo
        // claro. Los titulares van en Fraunces (Fonts.Brands["flechazo"]).

        /// <summary>El fondo de Flechazo.</summary>
        public static Color FlechazoBack => LightMode ? UiFactory.Hex(0xFBF3F5) : UiFactory.Hex(0x1A1014);

        /// <summary>Las tarjetas (el perfil, cada match, las burbujas de la otra persona).</summary>
        public static Color FlechazoCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x2A1A21);

        /// <summary>La letra de Flechazo.</summary>
        public static Color FlechazoInk => LightMode ? UiFactory.Hex(0x2A0F1A) : UiFactory.Hex(0xF6E9EC);

        /// <summary>La letra secundaria (más de 4,5:1 sobre el fondo y las tarjetas).</summary>
        public static Color FlechazoMuted => LightMode ? UiFactory.Hex(0x6B4A55) : UiFactory.Hex(0xC9AEB6);

        /// <summary>El color de Flechazo: rosado en oscuro, vino en claro. Me gusta, la página abierta y tus burbujas.</summary>
        public static Color FlechazoAccent => LightMode ? UiFactory.Hex(0xA8264F) : UiFactory.Hex(0xE0577E);

        /// <summary>El texto sobre el color de Flechazo.</summary>
        public static Color FlechazoAccentInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1A1014);

        /// <summary>Lo que todavía no sabes de alguien (sus barras en gris) y el botón No.</summary>
        public static Color FlechazoUnknown => LightMode ? UiFactory.Hex(0xE8D9DE) : UiFactory.Hex(0x3A2A31);

        /// <summary>Un gusto en común contigo: fondo suave con el color de Flechazo.</summary>
        public static Color FlechazoShared => LightMode ? UiFactory.Hex(0xF6DCE4) : UiFactory.Hex(0x4A2232);

        // ─── Las llamadas del celular y la app Llamadas (bocetos aprobados el 01-12-2026) ───
        // Verde azulado oscuro, como una llamada de noche; tus globos van en el Damasco de Vacante.
        // Sigue el modo del juego: en claro, verde agua suave. El oscuro nunca es negro. Todas las
        // letras pasan 4,5:1 sobre su fondo; Cortar y Contestar llevan la palabra, no solo el color.

        /// <summary>El fondo de la llamada.</summary>
        public static Color CallBack => LightMode ? UiFactory.Hex(0xE6F0EE) : UiFactory.Hex(0x1B2A2F);

        /// <summary>La franja de arriba (quién llama) y la de abajo (lo que puedes contestar).</summary>
        public static Color CallTop => LightMode ? UiFactory.Hex(0xD2E3E0) : UiFactory.Hex(0x0F1B1E);

        /// <summary>Los bordes de las franjas y las tarjetas.</summary>
        public static Color CallBorder => LightMode ? UiFactory.Hex(0x9DB8B4) : UiFactory.Hex(0x2C4147);

        /// <summary>Las letras de la llamada.</summary>
        public static Color CallInk => LightMode ? UiFactory.Hex(0x10201F) : UiFactory.Hex(0xF2EFE8);

        /// <summary>Las letras de segundo plano (la empresa, la hora, las pistas).</summary>
        public static Color CallMuted => LightMode ? UiFactory.Hex(0x3B524F) : UiFactory.Hex(0xC9D3D0);

        /// <summary>El globo de lo que dice quien llama.</summary>
        public static Color CallBubble => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x24383E);

        /// <summary>El nombre arriba del globo de quien llama.</summary>
        public static Color CallBubbleLabel => LightMode ? UiFactory.Hex(0x3B524F) : UiFactory.Hex(0xA9BEB9);

        /// <summary>Tu globo: el Damasco de Vacante, con letras oscuras.</summary>
        public static readonly Color CallMine = UiFactory.Hex(0xEE9E6A);

        public static readonly Color CallMineInk = UiFactory.Hex(0x141414);

        /// <summary>El "TÚ" arriba de tu globo.</summary>
        public static readonly Color CallMineLabel = UiFactory.Hex(0x3A2414);

        /// <summary>"PREGUNTA 1 DE 3": Damasco en oscuro, naranjo tostado en claro.</summary>
        public static Color CallQuestion => LightMode ? UiFactory.Hex(0x8A3F12) : UiFactory.Hex(0xEE9E6A);

        /// <summary>El fondo de cada respuesta que puedes tocar.</summary>
        public static Color CallOption => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x1B2A2F);

        /// <summary>El borde de cada respuesta.</summary>
        public static Color CallOptionBorder => LightMode ? UiFactory.Hex(0x5A7A82) : UiFactory.Hex(0x5A7A82);

        /// <summary>La foto con iniciales de quien llama.</summary>
        public static Color CallAvatar => LightMode ? UiFactory.Hex(0x3F5F66) : UiFactory.Hex(0x8DB0B6);

        public static Color CallAvatarInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x10201F);

        /// <summary>El botón Contestar (y el timbre "TE OFRECEN LA PEGA" y el ícono de la app).</summary>
        public static Color CallAnswer => LightMode ? UiFactory.Hex(0x1E7A4E) : UiFactory.Hex(0x4CC38A);

        public static Color CallAnswerInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x10201F);

        /// <summary>El botón Cortar (dice "Cortar": el rojo solo acompaña).</summary>
        public static Color CallHangUp => LightMode ? UiFactory.Hex(0xB3261E) : UiFactory.Hex(0xFF8A8D);

        public static Color CallHangUpInk => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x10201F);

        /// <summary>El círculo de una llamada perdida en el historial, y su borde y su texto.</summary>
        public static Color CallMissedBack => LightMode ? UiFactory.Hex(0xFBE4E3) : UiFactory.Hex(0x3A2626);

        public static Color CallMissed => LightMode ? UiFactory.Hex(0xB3261E) : UiFactory.Hex(0xFF9A9D);

        // ─── Tu pieza de la invalidez (D8-3b parte 3) ───

        /// <summary>El fondo de la palabra "Antes" o "Ahora" sobre una foto: oscuro y un poco transparente.</summary>
        public static readonly Color PhotoTag = new Color(0.075f, 0.067f, 0.059f, 0.8f);

        // ─── Tu casa (D7b-3a) ───

        /// <summary>La parte de tu casa que todavía es del banco, en la barra de Tu casa (lo tuyo va en amarillo, Accent).</summary>
        public static Color EquityBank => LightMode ? UiFactory.Hex(0x9DB5BB) : UiFactory.Hex(0x3E7484);

        /// <summary>
        /// Tu casa con vida (D7b-3c): las piezas de las apps (tira de meses, cajas) dibujadas con los colores
        /// del juego, porque Tu casa no está dentro de una app. Lo tuyo en amarillo.
        /// </summary>
        public static AppBrand OwnHome => new AppBrand
        {
            Id = "casa",
            Header = Brand,
            HeaderInk = BrandInk,
            Screen = Background,
            Card = Card,
            Border = Rule,
            Ink = Ink,
            MutedInk = MutedInk,
            Accent = Accent,
            AccentInk = AccentText,
            SectionInk = YoursInk,
            Good = Good,
            Bad = Bad,
        };

        // ─── La carta del momento al centro (regla de Isaias del 11-12-2026) ───

        /// <summary>El fondo detrás de la carta: la escena oscurecida, que se ve pero no se toca.</summary>
        public static Color MomentShade => new Color(0.031f, 0.133f, 0.165f, 0.76f);

        /// <summary>
        /// Los seis sellos de lugar de la carta (ronda 2 del hilo de pantallas sin vida, 13-12-2026):
        /// la pega, la casa, el colegio o la U, la plata y los trámites, la salud y la calle de noche.
        /// Fondos oscuros que se leen con tinta clara; el sello siempre va con su dibujo y su nombre.
        /// </summary>
        public static readonly Color SealWork = UiFactory.Hex(0x2E4057);
        public static readonly Color SealHome = UiFactory.Hex(0x5A3E2B);
        public static readonly Color SealSchool = UiFactory.Hex(0x2F4F3A);
        public static readonly Color SealMoney = UiFactory.Hex(0x5C4A1A);
        public static readonly Color SealHealth = UiFactory.Hex(0x1F4E52);
        public static readonly Color SealStreet = UiFactory.Hex(0x3B2E5A);
        public static readonly Color SealInk = UiFactory.Hex(0xF1ECE4);

        /// <summary>El color del sello de lugar ("pega", "casa"...); el de la carta si no se conoce.</summary>
        public static Color Seal(string kind)
        {
            switch (kind)
            {
                case "pega": return SealWork;
                case "casa": return SealHome;
                case "estudio": return SealSchool;
                case "plata": return SealMoney;
                case "salud": return SealHealth;
                case "calle": return SealStreet;
                default: return Brand;
            }
        }

        /// <summary>La carta da vuelta al confirmar (idea 15): su reverso, un poco más claro que el frente.</summary>
        public static Color MomentBack => LightMode ? UiFactory.Hex(0xF3F8F9) : UiFactory.Hex(0x175566);

        /// <summary>Lo que ganas en la carta (✓): fondo verde oscuro, tinta verde clara.</summary>
        public static Color MomentGain => LightMode ? UiFactory.Hex(0xDDF1E5) : UiFactory.Hex(0x0B4A3A);
        public static Color MomentGainInk => LightMode ? UiFactory.Hex(0x0F5A35) : UiFactory.Hex(0xBFE8CF);

        /// <summary>Lo que pierdes en la carta (▲): fondo rojo oscuro, tinta rosada.</summary>
        public static Color MomentLoss => LightMode ? UiFactory.Hex(0xFBE3E0) : UiFactory.Hex(0x5A2420);
        public static Color MomentLossInk => LightMode ? UiFactory.Hex(0x8C1210) : UiFactory.Hex(0xF8D0C8);

        /// <summary>
        /// La carta de un momento sin app (la mayoría): blanca de día y Pacífico de noche, como el resto del juego,
        /// con el amarillo de "lo tuyo" en el botón.
        /// </summary>
        public static AppBrand MomentCard => LightMode ? MomentCardDay : MomentCardNight;

        /// <summary>El borde de la respuesta tocada.</summary>
        public static Color MomentChosen => LightMode ? Brand : Accent;

        /// <summary>La carta de día.</summary>
        private static readonly AppBrand MomentCardDay = new AppBrand
        {
            Id = "momento",
            Header = UiFactory.Hex(0x0F4C5C),
            HeaderInk = UiFactory.Hex(0xFFFFFF),
            Screen = UiFactory.Hex(0xF0F5F6),
            Card = UiFactory.Hex(0xFFFFFF),
            Border = UiFactory.Hex(0xC3D3D8),
            Shadow = UiFactory.Hex(0xA9BFC5),
            FadedShadow = UiFactory.Hex(0xC3D3D8),
            Ink = UiFactory.Hex(0x0B2E38),
            MutedInk = UiFactory.Hex(0x41606A),
            FadedInk = UiFactory.Hex(0x4F6C75),
            Accent = UiFactory.Hex(0xF2DC3A),
            AccentInk = UiFactory.Hex(0x0B2E38),
            SectionInk = UiFactory.Hex(0x6B4E00),
            Pay = UiFactory.Hex(0xF2DC3A),
            PayInk = UiFactory.Hex(0x0B2E38),
            Badge = UiFactory.Hex(0xF2DC3A),
            BadgeInk = UiFactory.Hex(0x0B2E38),
            Search = UiFactory.Hex(0xF0F5F6),
            SearchInk = UiFactory.Hex(0x41606A),
            Good = UiFactory.Hex(0x0F6B3F),
            Bad = UiFactory.Hex(0xA82722),
            Sent = UiFactory.Hex(0xE3EEF0),
            MarkInk = UiFactory.Hex(0x0B2E38),
            StampBack = new Color(1.0f, 1.0f, 1.0f, 0.9f),
            IconTile = false,
            ProfileCard = false,
            LogoDot = UiFactory.Hex(0xF2DC3A),
        };

        /// <summary>La carta de noche.</summary>
        private static readonly AppBrand MomentCardNight = new AppBrand
        {
            Id = "momento",
            Header = UiFactory.Hex(0x0A3945),
            HeaderInk = UiFactory.Hex(0xF6F2E8),
            Screen = UiFactory.Hex(0x0A3945),
            Card = UiFactory.Hex(0x16586A),
            Border = UiFactory.Hex(0x3F7F90),
            Shadow = UiFactory.Hex(0x07303A),
            FadedShadow = UiFactory.Hex(0x3F7F90),
            Ink = UiFactory.Hex(0xF6F2E8),
            MutedInk = UiFactory.Hex(0xC5DBE0),
            FadedInk = UiFactory.Hex(0xAFCAD1),
            Accent = UiFactory.Hex(0xF2DC3A),
            AccentInk = UiFactory.Hex(0x0B2E38),
            SectionInk = UiFactory.Hex(0xF2DC3A),
            Pay = UiFactory.Hex(0xF2DC3A),
            PayInk = UiFactory.Hex(0x0B2E38),
            Badge = UiFactory.Hex(0xF2DC3A),
            BadgeInk = UiFactory.Hex(0x0B2E38),
            Search = UiFactory.Hex(0x0A3945),
            SearchInk = UiFactory.Hex(0xC5DBE0),
            Good = UiFactory.Hex(0x7FE0B0),
            Bad = UiFactory.Hex(0xFFA79B),
            Sent = UiFactory.Hex(0x1D6679),
            MarkInk = UiFactory.Hex(0xF6F2E8),
            StampBack = new Color(0.09f, 0.35f, 0.42f, 0.9f),
            IconTile = false,
            ProfileCard = false,
            LogoDot = UiFactory.Hex(0xF2DC3A),
        };

        /// <summary>
        /// Mensajito como carta al centro (la invitación del grupo, carta A aprobada el 11-12-2026):
        /// blanca con el verde de la app de día, y el verde oscuro de la app en modo oscuro.
        /// </summary>
        public static AppBrand MensajitoCard => LightMode ? MensajitoCardDay : MensajitoCardNight;

        /// <summary>Mensajito de día.</summary>
        private static readonly AppBrand MensajitoCardDay = new AppBrand
        {
            Id = "mensajito",
            Header = UiFactory.Hex(0x1A7A44),
            HeaderInk = UiFactory.Hex(0xFFFFFF),
            Screen = UiFactory.Hex(0xEEF5F0),
            Card = UiFactory.Hex(0xFFFFFF),
            Border = UiFactory.Hex(0xBFD5C7),
            Shadow = UiFactory.Hex(0xA5C1AF),
            FadedShadow = UiFactory.Hex(0xBFD5C7),
            Ink = UiFactory.Hex(0x10241A),
            MutedInk = UiFactory.Hex(0x3A5A47),
            FadedInk = UiFactory.Hex(0x48675A),
            Accent = UiFactory.Hex(0x1A7A44),
            AccentInk = UiFactory.Hex(0xFFFFFF),
            SectionInk = UiFactory.Hex(0x1A7A44),
            Pay = UiFactory.Hex(0x1A7A44),
            PayInk = UiFactory.Hex(0xFFFFFF),
            Badge = ChatBadge,
            BadgeInk = UiFactory.Hex(0xFFFFFF),
            Search = UiFactory.Hex(0xEEF5F0),
            SearchInk = UiFactory.Hex(0x3A5A47),
            Good = UiFactory.Hex(0x0F6B3F),
            Bad = UiFactory.Hex(0xA82722),
            Sent = UiFactory.Hex(0xD5EADC),
            MarkInk = UiFactory.Hex(0x10241A),
            StampBack = new Color(1.0f, 1.0f, 1.0f, 0.9f),
            IconTile = false,
            ProfileCard = false,
            LogoDot = UiFactory.Hex(0x1A7A44),
        };

        /// <summary>Mensajito de noche.</summary>
        private static readonly AppBrand MensajitoCardNight = new AppBrand
        {
            Id = "mensajito",
            Header = UiFactory.Hex(0x0C1D14),
            HeaderInk = UiFactory.Hex(0xE8F3EC),
            Screen = UiFactory.Hex(0x10241A),
            Card = UiFactory.Hex(0x183526),
            Border = UiFactory.Hex(0x2A4A38),
            Shadow = UiFactory.Hex(0x0C1D14),
            FadedShadow = UiFactory.Hex(0x2A4A38),
            Ink = UiFactory.Hex(0xE8F3EC),
            MutedInk = UiFactory.Hex(0xC4DACB),
            FadedInk = UiFactory.Hex(0xA3C2AF),
            Accent = UiFactory.Hex(0x5BD08A),
            AccentInk = UiFactory.Hex(0x10241A),
            SectionInk = UiFactory.Hex(0x5BD08A),
            Pay = UiFactory.Hex(0x5BD08A),
            PayInk = UiFactory.Hex(0x10241A),
            Badge = ChatBadge,
            BadgeInk = UiFactory.Hex(0xFFFFFF),
            Search = UiFactory.Hex(0x10241A),
            SearchInk = UiFactory.Hex(0xC4DACB),
            Good = UiFactory.Hex(0x5BD08A),
            Bad = UiFactory.Hex(0xF0907F),
            Sent = UiFactory.Hex(0x2F6B4A),
            MarkInk = UiFactory.Hex(0xE8F3EC),
            StampBack = new Color(0.06f, 0.14f, 0.1f, 0.9f),
            IconTile = false,
            ProfileCard = false,
            LogoDot = UiFactory.Hex(0x5BD08A),
        };

        /// <summary>La burbuja de quien te escribe dentro de la carta de Mensajito: clara, con tinta oscura.</summary>
        public static readonly Color MensajitoCardBubble = UiFactory.Hex(0xE8F3EC);
        public static readonly Color MensajitoCardBubbleInk = UiFactory.Hex(0x10241A);

        // ─── Tu testamento (idea 18) ───

        /// <summary>El lacre del testamento: el color de la cabecera y del sello de sus pantallas.</summary>
        public static readonly Color WillSeal = UiFactory.Hex(0x7A2E2E);

        /// <summary>
        /// Tu testamento (idea 18, bocetos A-D): papel notarial beige con el lacre arriba, para que se sienta un
        /// papel serio de notaría y no una lista. Lo tuyo (lo que eliges) en amarillo.
        /// </summary>
        public static AppBrand Will => new AppBrand
        {
            Id = "testamento",
            Header = WillSeal,
            HeaderInk = BrandInk,
            Screen = Background,
            Card = Paper,
            Border = PaperRule,
            Ink = PaperInk,
            MutedInk = PaperMutedInk,
            Accent = WillSeal,
            AccentInk = BrandInk,
            Good = GoodPaperInk,
            Bad = BadPaperInk,
        };

        /// <summary>
        /// El fondo de la carta de elegir: casi opaco para que lo de atrás no se cuele y la carta quede sola al centro
        /// (regla de cartas del 11-12). Azul noche, nunca negro puro.
        /// </summary>
        public static readonly Color WillShade = new Color(0.031f, 0.133f, 0.165f, 0.94f);

        /// <summary>El color de cada parte de tu herencia en el anillo: lo que reparte la ley apagado; mejoras y libre, lo tuyo.</summary>
        public static Color WillPart(int order, bool yours) => !yours ? EquityBank : order % 2 == 0 ? Accent : UiFactory.Hex(0xC9B42E);

        // ─── Configuración ───

        /// <summary>El color de cada app en su fila de "Sonido de cada app" (el mismo de sus avisos).</summary>
        public static Color SettingsApp(string appId) => App(appId);

        // ─── Tienda del menú (A "La repisa", elegida el 26-12-2026) ───

        /// <summary>El fondo de la Tienda: el Pacífico oscuro de la marca, como la pared de la repisa.</summary>
        public static readonly Color StoreBack = UiFactory.Hex(0x0A2129);

        /// <summary>Las cajas de una ficha y las filas de Tus compras: un poco más claras que el fondo.</summary>
        public static readonly Color StoreCard = UiFactory.Hex(0x17353F);

        /// <summary>La etiqueta de precio colgada de la repisa: papel beige (contraste 12:1 con la tinta).</summary>
        public static readonly Color StoreTag = UiFactory.Hex(0xD8C69C);

        /// <summary>El timbre de lo que ya es tuyo o espera el pago (dice la palabra; contraste 9:1 sobre el fondo).</summary>
        public static readonly Color StoreOwned = UiFactory.Hex(0x7BD9A4);

        // ─── Tu historia: toda la pantalla, sin franja ───

        /// <summary>El fondo de Tu historia, a pantalla completa.</summary>
        public static Color StoryBack => Background;

        /// <summary>Cada cuadro de grupo y cada fila de módulo: un poco más claro que el fondo.</summary>
        public static Color StoryCard => LightMode ? UiFactory.Hex(0xFFFFFF) : UiFactory.Hex(0x16586A);

        /// <summary>El aro y el dibujo de la tuerca, para que se note que ahí están los ajustes.</summary>
        public static Color StoryRing => LightMode ? Brand : UiFactory.Hex(0xD8E5E8);
    }
}

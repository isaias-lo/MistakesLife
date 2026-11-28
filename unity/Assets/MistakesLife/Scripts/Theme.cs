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
        // ─── Base de toda la interfaz (docs/archivo/diseno-app.md, sección "Colores") ───

        /// <summary>Noche: el fondo de toda la interfaz (#141B2D).</summary>
        public static readonly Color Background = UiFactory.Hex(0x141B2D);

        /// <summary>Noche 2: tarjetas y botones sobre el fondo (#1E2740).</summary>
        public static readonly Color Card = UiFactory.Hex(0x1E2740);

        /// <summary>Botones sobre una tarjeta, un poco más claros que ella.</summary>
        public static readonly Color Option = UiFactory.Hex(0x2B3758);

        /// <summary>Texto principal sobre la noche (#F3F5FA).</summary>
        public static readonly Color Ink = UiFactory.Hex(0xF3F5FA);

        /// <summary>Texto secundario (#C3CBDD); nunca más oscuro, para que se lea bien.</summary>
        public static readonly Color MutedInk = UiFactory.Hex(0xC3CBDD);

        /// <summary>Texto apagado: etiquetas chicas en mayúscula ("LO QUE PASA") y gente que ya no está.</summary>
        public static readonly Color FadedInk = UiFactory.Hex(0x9AA4BD);

        /// <summary>Amarillo del jugador (#F5C842): solo lo tuyo (tu botón principal, lo que elegiste).</summary>
        public static readonly Color Accent = UiFactory.Hex(0xF5C842);

        /// <summary>Texto sobre el amarillo: la noche, para que se lea.</summary>
        public static readonly Color AccentText = UiFactory.Hex(0x141B2D);

        /// <summary>Fondo vacío de las barras de 0 a 100.</summary>
        public static readonly Color BarBack = UiFactory.Hex(0x2B3758);

        public static readonly Color Health = UiFactory.Hex(0x4FD1A5);
        public static readonly Color Happiness = UiFactory.Hex(0xF2A65A);
        public static readonly Color Smarts = UiFactory.Hex(0x7FA7FF);

        /// <summary>Papel (#F4EFE4): tarjetas de eventos, boletas, hojas y etiquetas de los lugares.</summary>
        public static readonly Color Paper = UiFactory.Hex(0xF4EFE4);

        /// <summary>Tinta sobre el papel (#1C2236).</summary>
        public static readonly Color PaperInk = UiFactory.Hex(0x1C2236);

        /// <summary>Tinta suave sobre el papel.</summary>
        public static readonly Color PaperMutedInk = UiFactory.Hex(0x5A6178);

        /// <summary>Botones sobre el papel: el mismo papel, un poco más oscuro.</summary>
        public static readonly Color PaperOption = UiFactory.Hex(0xE6DCC8);

        /// <summary>Líneas finas sobre el papel (separan los semestres de la malla).</summary>
        public static readonly Color PaperRule = UiFactory.Hex(0xE2D9C8);

        /// <summary>Lo que ya pasó, sobre el papel (un semestre que no cursaste).</summary>
        public static readonly Color PaperFaded = UiFactory.Hex(0xB7B0A2);

        /// <summary>Fondo vacío de una barra dibujada sobre el papel.</summary>
        public static readonly Color PaperBarBack = UiFactory.Hex(0xDCD3C2);

        /// <summary>"Día clave": un rojo ladrillo, como timbre sobre el papel.</summary>
        public static readonly Color KeyInk = UiFactory.Hex(0xB5462B);

        /// <summary>Cambios buenos y malos sobre la noche (siempre acompañados de palabras).</summary>
        public static readonly Color Good = UiFactory.Hex(0x4FD1A5);
        public static readonly Color Bad = UiFactory.Hex(0xFF8A7A);

        /// <summary>Fondo oscuro y semitransparente detrás de un aviso (tutorial, confirmar).</summary>
        public static readonly Color Shade = new Color(0f, 0f, 0f, 0.6f);

        /// <summary>Barra oscura y casi opaca encima de la escena 3D (mapa y lugares).</summary>
        public static readonly Color OverSceneBar = new Color(0.08f, 0.11f, 0.18f, 0.92f);

        /// <summary>Cartelitos oscuros encima de la escena 3D (pistas del mapa, cosas de un lugar).</summary>
        public static readonly Color OverSceneHint = new Color(0.08f, 0.11f, 0.18f, 0.88f);

        /// <summary>Pestaña sin elegir sobre una franja de color: blanco muy transparente.</summary>
        public static readonly Color TabIdle = new Color(1f, 1f, 1f, 0.14f);

        /// <summary>Cómo se oscurece una cosa de dibujo al apretarla.</summary>
        public static readonly Color PressedTint = new Color(0.8f, 0.8f, 0.8f);

        // ─── Bueno, regular y malo (barras, notas y respuestas) ───

        /// <summary>Barra que va bien: verde.</summary>
        public static readonly Color LevelGood = UiFactory.Hex(0x3BAE7A);

        /// <summary>Barra que va más o menos: ámbar.</summary>
        public static readonly Color LevelMiddle = UiFactory.Hex(0xE0A93B);

        /// <summary>Barra que va mal: rojo.</summary>
        public static readonly Color LevelLow = UiFactory.Hex(0xD9534F);

        /// <summary>Tinta de una barra según cómo va, sobre el papel del mapa (más oscura para leerse).</summary>
        public static readonly Color LevelGoodInk = UiFactory.Hex(0x2F7A55);
        public static readonly Color LevelMiddleInk = UiFactory.Hex(0x8A6A12);

        /// <summary>Rojo de reprobar: nota roja, semestre que repites, barra de estudio baja.</summary>
        public static readonly Color FailRed = UiFactory.Hex(0xD9483B);

        /// <summary>Verde de aprobar en la malla.</summary>
        public static readonly Color PassGreen = UiFactory.Hex(0x4FA36B);

        /// <summary>Fondo de algo bueno sobre el papel (respuesta correcta, lo que ganas).</summary>
        public static readonly Color GoodTint = UiFactory.Hex(0xDCEFE3);

        /// <summary>Tinta de algo bueno sobre el papel: lo que entra, la respuesta correcta.</summary>
        public static readonly Color GoodPaperInk = UiFactory.Hex(0x1D6B4F);

        /// <summary>Fondo de algo malo sobre el papel (respuesta errada, lo que te cuesta).</summary>
        public static readonly Color BadTint = UiFactory.Hex(0xF8E1DC);

        /// <summary>Tinta de algo malo sobre el papel.</summary>
        public static readonly Color BadPaperInk = UiFactory.Hex(0x8A2A20);

        // ─── El color de cada sección (sus franjas de título) ───

        /// <summary>Tu gente: un ciruela apagado, adulto.</summary>
        public static readonly Color PeopleBand = UiFactory.Hex(0x7A4E63);

        /// <summary>Estudios en el colegio: azul libreta.</summary>
        public static readonly Color SchoolBand = UiFactory.Hex(0x24407A);

        /// <summary>Estudios en la universidad: azul U.</summary>
        public static readonly Color UniversityBand = UiFactory.Hex(0x2B4E73);

        /// <summary>Tu curso (los compañeros).</summary>
        public static readonly Color ClassBand = UiFactory.Hex(0x3E5C8A);

        /// <summary>El trabajo: corcho, un poco más oscuro para leer la franja.</summary>
        public static readonly Color WorkBand = UiFactory.Hex(0x7E5A3A);

        /// <summary>Salud: verde hospital apagado.</summary>
        public static readonly Color HealthBand = UiFactory.Hex(0x2F6B5A);

        /// <summary>Tu dinero: verde billetera.</summary>
        public static readonly Color Wallet = UiFactory.Hex(0x1D4A3C);

        // ─── Pantalla principal ───

        /// <summary>Fondo de las barras y de la barra de grupos (boceto S1Filas).</summary>
        public static readonly Color Panel = UiFactory.Hex(0x1B2338);

        /// <summary>Fondo vacío de cada barra y la línea de arriba de la barra de grupos.</summary>
        public static readonly Color PanelLine = UiFactory.Hex(0x2A3350);

        /// <summary>La sombra de abajo del botón "Seguir un mes" y su nota.</summary>
        public static readonly Color MonthButtonInk = UiFactory.Hex(0x2A2008);
        public static readonly Color MonthButtonShadow = UiFactory.Hex(0xB98F1E);

        /// <summary>El botón "Un año": azul, el segundo en importancia, con su sombra.</summary>
        public static readonly Color YearButton = UiFactory.Hex(0x24407A);
        public static readonly Color YearButtonShadow = UiFactory.Hex(0x14254A);

        /// <summary>El círculo de "Volver al pasado": su borde y el globito con las cargas.</summary>
        public static readonly Color GoBackRim = UiFactory.Hex(0x6C7898);
        public static readonly Color GoBackBadge = UiFactory.Hex(0x8FA0C4);

        /// <summary>La línea de color de cada cosa de "Lo que pasa": azul lo tuyo, ámbar las noticias.</summary>
        public static readonly Color JournalStrip = UiFactory.Hex(0x5B8DB8);
        public static readonly Color NewsStrip = UiFactory.Hex(0xE0A93B);

        /// <summary>Verde de billete para el ícono de la plata.</summary>
        public static readonly Color MoneyGreen = UiFactory.Hex(0x5FD39A);

        /// <summary>Dorado de moneda, para la plata de niño (efectivo).</summary>
        public static readonly Color CoinGold = UiFactory.Hex(0xE2B84A);

        /// <summary>El color del círculo de cada barra de la vida (boceto S1Filas).</summary>
        public static Color LifeBarIcon(string bar) => bar switch
        {
            "felicidad" => UiFactory.Hex(0xF2A93B),
            "salud" => UiFactory.Hex(0xE0544B),
            "inteligencia" => UiFactory.Hex(0x4C7FD6),
            "apariencia" => UiFactory.Hex(0xB565C9),
            "energia" => UiFactory.Hex(0x3BAE7A),
            _ => Option,
        };

        // ─── Las cosas dibujadas del menú (billetera, celular, libreta, carpeta) ───

        public static readonly Color WalletFlap = UiFactory.Hex(0x163A2F);
        public static readonly Color WalletStitch = UiFactory.Hex(0x3C7A62);
        public static readonly Color Bill = UiFactory.Hex(0xB9D3B0);
        public static readonly Color ThingScreenOff = UiFactory.Hex(0x222C45);
        public static readonly Color ThingScreenOn = UiFactory.Hex(0x5E7FC4);
        public static readonly Color PhotoSky = UiFactory.Hex(0x7E9DBA);
        public static readonly Color PhotoWarm = UiFactory.Hex(0xC9906C);
        public static readonly Color ThingSkin = UiFactory.Hex(0xE2B694);
        public static readonly Color ClockRim = UiFactory.Hex(0x8A6A4A);
        public static readonly Color NotebookElastic = UiFactory.Hex(0x16294F);
        public static readonly Color BadgeCord = UiFactory.Hex(0x8C2E28);

        // ─── Acciones con el tiempo parado ───

        /// <summary>Un puntito del contador de tardes ya usado (los que quedan van en amarillo).</summary>
        public static readonly Color DotUsed = UiFactory.Hex(0x3A4566);

        // ─── Tu gente ───

        /// <summary>Texto y fichas sobre la franja ciruela de Tu gente.</summary>
        public static readonly Color PeopleBandInk = UiFactory.Hex(0xEBDDE4);
        public static readonly Color PeopleChip = UiFactory.Hex(0xEBDDE4);
        public static readonly Color PeopleChipInk = UiFactory.Hex(0x5A3446);

        /// <summary>Las tarjetas de "Gente que podrías conocer" (D4b2): papel más claro con borde dorado.</summary>
        public static readonly Color InterestingPaper = UiFactory.Hex(0xFBF6EA);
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
        public static readonly Color MarkChip = UiFactory.Hex(0xE6DECF);

        /// <summary>Las caras de tus compañeros de curso (tonos apagados, uno por persona según su número).</summary>
        public static readonly Color[] ClassmateFaces =
        {
            UiFactory.Hex(0x7E9DBA), UiFactory.Hex(0xC9906C), UiFactory.Hex(0x8FAF8A),
            UiFactory.Hex(0xB58DB0), UiFactory.Hex(0xD1B36A), UiFactory.Hex(0x6F8F9E),
        };

        /// <summary>Estudiar un ramo: la ficha de la prueba que viene y la de la prueba que debes.</summary>
        public static readonly Color TestChip = UiFactory.Hex(0xE6ECF7);
        public static readonly Color TestInk = UiFactory.Hex(0x24407A);
        public static readonly Color MakeupChip = UiFactory.Hex(0xFBE9E6);

        /// <summary>La hoja del texto que se lee y la línea de cada respuesta.</summary>
        public static readonly Color Reading = UiFactory.Hex(0xFBF8F1);
        public static readonly Color AnswerLine = UiFactory.Hex(0xD6CDBC);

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
            0 => UiFactory.Hex(0xC0392B),
            1 => UiFactory.Hex(0xD68910),
            2 => UiFactory.Hex(0x2E8B57),
            _ => UiFactory.Hex(0x1D6B4F),
        };

        /// <summary>La tarjeta de un banco: el que elegiste y el que no te abre cuenta.</summary>
        public static readonly Color OfferChosen = UiFactory.Hex(0xF7E3A1);
        public static readonly Color OfferClosed = UiFactory.Hex(0xDCD6CB);

        // ─── Juzgado ───

        /// <summary>El material del juzgado: cartulina (docs/archivo/diseno-app.md), y su pestaña más oscura.</summary>
        public static readonly Color Cardboard = UiFactory.Hex(0xD9B36E);
        public static readonly Color CardboardDark = UiFactory.Hex(0xB48D4C);

        /// <summary>El timbre de una causa abierta y de una cerrada.</summary>
        public static readonly Color StampOpen = UiFactory.Hex(0xB5462B);
        public static readonly Color StampClosed = UiFactory.Hex(0x3E5A8A);

        /// <summary>Las etapas de una causa: las que ya pasaron y las que faltan.</summary>
        public static readonly Color StepDone = UiFactory.Hex(0x5A6178);
        public static readonly Color StepPending = UiFactory.Hex(0xC9C1AE);

        // ─── Mapa del barrio ───

        /// <summary>El lugar que elegiste en el mapa.</summary>
        public static readonly Color MapChosen = UiFactory.Hex(0xFFF3C4);

        /// <summary>Las caras de quienes pueden ir contigo.</summary>
        public static readonly Color[] MapFaces =
        {
            UiFactory.Hex(0x5B8DB8), UiFactory.Hex(0xB86B8F), UiFactory.Hex(0x6FA37E), UiFactory.Hex(0xC98F4E), UiFactory.Hex(0x8E7CC3),
        };

        // ─── Celular ───

        /// <summary>El material del celular (docs/archivo/diseno-app.md, colores de cada tema): el marco.</summary>
        public static readonly Color PhoneBody = UiFactory.Hex(0x0B0F1A);

        /// <summary>El fondo de pantalla, un poco más claro que el marco.</summary>
        public static readonly Color PhoneWallpaper = UiFactory.Hex(0x1C2B4D);

        /// <summary>El dock, la rayita de inicio y la batería: blanco transparente sobre el fondo.</summary>
        public static readonly Color PhoneDock = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color PhoneHomeLine = new Color(1f, 1f, 1f, 0.6f);
        public static readonly Color PhoneBattery = new Color(1f, 1f, 1f, 0.45f);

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

        /// <summary>Las fotos de perfil: un color que no cambia para cada persona.</summary>
        public static readonly Color[] ProfilePhotos =
        {
            UiFactory.Hex(0xE07A3F), UiFactory.Hex(0x3D7EDB), UiFactory.Hex(0x8E5BD8), UiFactory.Hex(0x1F9D74),
            UiFactory.Hex(0xD04F8F), UiFactory.Hex(0x607089), UiFactory.Hex(0xC2862E),
        };

        /// <summary>El color de cada app parodia (solo cómo se ve; el amarillo queda para lo tuyo).</summary>
        public static Color App(string appId) => appId switch
        {
            "app.correo" => UiFactory.Hex(0x1A73E8),
            "app.mensajito" => UiFactory.Hex(0x25A35A),
            "app.instante" => UiFactory.Hex(0xD6336C),
            "app.flechazo" => UiFactory.Hex(0xF2545B),
            "app.mitubo" => UiFactory.Hex(0xD92B2B),
            "app.sonar" => UiFactory.Hex(0x1E9E7A),
            "app.banco" => UiFactory.Hex(0x0F5E73),
            "app.mercado" => UiFactory.Hex(0x6C4AB6),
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
    }
}

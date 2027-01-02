#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Los íconos propios del juego (docs/diseno-juego.md, "Íconos de los grupos" y "Barras de la
    /// vida"), copiados de los bocetos aprobados: línea fina (estilo A) para los grupos y un
    /// dibujo blanco sobre un círculo de color para cada barra. Cada ícono es un dibujo de
    /// trazos (<see cref="VectorIcon"/>) que se pinta una sola vez en blanco y se tiñe con el
    /// color de la imagen. Para cambiar un ícono se cambia solo su línea en <see cref="Draw"/>.
    /// </summary>
    public static class Icons
    {
        /// <summary>Lado de la imagen en la que se pinta cada ícono (nítido hasta unos 96 puntos).</summary>
        private const int Pixels = 128;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Tu gente: dos personas.</summary>
        public const string People = "tu_gente";

        /// <summary>Estudios y trabajo: el birrete.</summary>
        public const string Studies = "estudios";

        /// <summary>Trabajo: un maletín (D15-3g; antes usaba el birrete de Estudios).</summary>
        public const string Work = "trabajo";

        /// <summary>Dinero: la tarjeta.</summary>
        public const string Money = "dinero";

        /// <summary>Dónde vives: la casa.</summary>
        public const string Home = "donde_vives";

        /// <summary>Compras: la bolsa.</summary>
        public const string Shopping = "compras";

        /// <summary>Salud: el corazón con pulso, en línea.</summary>
        public const string Health = "salud";

        /// <summary>Celular.</summary>
        public const string Phone = "celular";

        /// <summary>Trámites y leyes: la balanza.</summary>
        public const string Law = "tramites";

        /// <summary>Tu historia: el libro abierto.</summary>
        public const string History = "historia";

        /// <summary>Más: tres puntos.</summary>
        public const string More = "mas";

        /// <summary>Volver al pasado: el reloj con la flecha hacia atrás.</summary>
        public const string GoBack = "volver";

        /// <summary>Menú del juego: tres rayas.</summary>
        public const string Menu = "menu";

        /// <summary>Tu plata en una cuenta (D6-1a): un billete.</summary>
        public const string Bill = "billete";

        /// <summary>Tu plata de niño, en efectivo (D6-1a): una moneda.</summary>
        public const string Coin = "moneda";

        /// <summary>Tu carpeta de papeles (D15-5c): una carpeta con su pestaña.</summary>
        public const string Folder = "carpeta";

        /// <summary>Un círculo lleno, para el fondo de los íconos de las barras.</summary>
        public const string Disc = "disco";

        /// <summary>Un anillo (la app que se descarga, idea 7 de los logos): se llena con el relleno radial de la imagen.</summary>
        public const string Ring = "anillo";

        /// <summary>Tu familia: un árbol de tres personas (portada del menú).</summary>
        public const string Family = "familia";

        /// <summary>Tienda: un local con su toldo.</summary>
        public const string Store = "tienda";

        /// <summary>El idioma: un globo del mundo.</summary>
        public const string World = "mundo";

        /// <summary>
        /// Tiempo libre (12-12-2026, Isaias eligió la opción B): el reloj de la tarde, un reloj
        /// con las agujas a las cuatro y tres rayitos de sol arriba. Va en la cabecera, en cada
        /// costo y en cada respuesta que gasta tiempo, siempre con su número.
        /// </summary>
        public const string FreeTime = "tiempo_libre";

        /// <summary>Configuración: dos perillas.</summary>
        public const string Settings = "configuracion";

        /// <summary>Los ajustes de esta vida, en Tu historia: una tuerca.</summary>
        public const string Gear = "tuerca";

        /// <summary>Cómo se juega: un signo de pregunta en un círculo.</summary>
        public const string Help = "ayuda";

        /// <summary>El dado de cada fila de Crear tu vida: deja ese dato al azar.</summary>
        public const string Dice = "dado";

        /// <summary>Tu vida (reemplaza a Más, 14-12-2026): cuatro cuadros redondeados, tus grupos.</summary>
        public const string City = "ciudad";

        /// <summary>Buscar en Tu vida (idea 52): una lupa.</summary>
        public const string Search = "buscar";

        /// <summary>Lo que todavía no tienes (idea 48): un candado.</summary>
        public const string Lock = "candado";

        /// <summary>Cómo estás: un medidor con su aguja.</summary>
        public const string Status = "estados";

        /// <summary>El ícono de algo que se hace, según el "icono" de su acción en los paquetes; si no tiene dibujo, el de conversar.</summary>
        public static string Action(string icon) => Draw("accion." + icon) != null ? "accion." + icon : "accion.charla";

        /// <summary>La música encendida: dos notas unidas.</summary>
        public const string Music = "musica";

        /// <summary>La música apagada: las notas tachadas.</summary>
        public const string MusicOff = "musica_no";

        /// <summary>Los efectos de sonido: un parlante con sus ondas.</summary>
        public const string Sound = "sonido";

        /// <summary>Los efectos apagados: el parlante tachado.</summary>
        public const string SoundOff = "sonido_no";

        /// <summary>La vibración: un celular que tiembla.</summary>
        public const string Vibration = "vibracion";

        /// <summary>El modo claro: un sol.</summary>
        public const string Sun = "sol";

        /// <summary>El modo oscuro: una luna.</summary>
        public const string Moon = "luna";

        /// <summary>Ver y oír mejor: un ojo.</summary>
        public const string Eye = "ojo";

        /// <summary>Volver, abrir y cerrar: las flechas y la cruz de Configuración.</summary>
        public const string Previous = "anterior";
        public const string Next = "siguiente";
        public const string Cross = "cerrar";

        /// <summary>Lo que te detiene el tiempo: un cronómetro.</summary>
        public const string Stopwatch = "cronometro";

        /// <summary>
        /// El dibujo de un ícono, por su nombre. Los de las barras son "barra." más el id de la
        /// barra ("barra.felicidad", "barra.salud", "barra.inteligencia", "barra.apariencia",
        /// "barra.energia"); "barra.salud.pulso" es la línea del pulso que va encima del corazón.
        /// Null si no existe.
        /// </summary>
        public static VectorIcon? Draw(string name)
        {
            switch (name)
            {
                // Grupos, línea fina (boceto "Logos A · Línea fina").
                case People:
                    return new VectorIcon().StrokeCircle(9f, 8f, 3.2f).StrokeCircle(16.5f, 9.5f, 2.5f)
                        .Stroke("M3.5 19c0-3.2 2.5-5.2 5.5-5.2s5.5 2 5.5 5.2").Stroke("M14.5 14.4c.6-.2 1.3-.3 2-.3 2.4 0 4 1.6 4 4.4");
                case Studies:
                    return new VectorIcon().Stroke("M3 9.5 12 5l9 4.5-9 4.5z").Stroke("M7 11.5V16c0 1.4 2.2 2.6 5 2.6s5-1.2 5-2.6v-4.5").Stroke("M21 9.5V15");
                case Work:
                    return new VectorIcon().StrokeRect(3.5f, 7.5f, 17f, 11.5f, 2.2f).Stroke("M9 7.5V6a1.5 1.5 0 0 1 1.5-1.5h3A1.5 1.5 0 0 1 15 6v1.5").Stroke("M3.5 12.5h17").Stroke("M11 12.5v1.5h2v-1.5");
                // La app de tu banco (26-12-2026): lo que puedes hacer y en qué se fue la plata.
                case "banco.pedir":
                    return new VectorIcon().Stroke("M12 15V4").Stroke("M8 8L12 4L16 8").Stroke("M7 11H5V20H19V11H17");
                case "banco.guardar":
                case "banco.grupo.ahorro":
                    return new VectorIcon().Stroke("M12 4V15").Stroke("M8 11L12 15L16 11").Stroke("M4 14V20H20V14");
                case "banco.gastos":
                case "banco.grupo.otros":
                    return new VectorIcon().Stroke("M6 4H18V20L15.6 18.2L13.2 20L10.8 18.2L8.4 20L6 18.2Z").Stroke("M9 8.5H15").Stroke("M9 12.5H15");
                // Tu mesa (27-12-2026): gastar menos, ir al banco y tu ahorro.
                case "mesa.gastar":
                    return new VectorIcon().Stroke("M12 4V19").Stroke("M6 13L12 19L18 13");
                case "mesa.banco":
                    return new VectorIcon().Stroke("M4 9L12 4L20 9Z").Stroke("M6.5 9V17").Stroke("M10.2 9V17").Stroke("M13.8 9V17").Stroke("M17.5 9V17").Stroke("M4 20H20");
                case "mesa.volver":
                    return new VectorIcon().Stroke("M15 5L8 12L15 19", 2.2f);
                case "servicio.transporte.bus_y_metro":
                    return new VectorIcon().Stroke("M8 3H16A2 2 0 0 1 18 5V15A2 2 0 0 1 16 17H8A2 2 0 0 1 6 15V5A2 2 0 0 1 8 3Z").Stroke("M6 11H18").Stroke("M9 14V14.2").Stroke("M15 14V14.2").Stroke("M8 20L10 17").Stroke("M16 20L14 17");
                case "servicio.transporte.bus":
                    return new VectorIcon().Stroke("M6 5H18A2 2 0 0 1 20 7V15A2 2 0 0 1 18 17H6A2 2 0 0 1 4 15V7A2 2 0 0 1 6 5Z").Stroke("M4 11H20").Stroke("M8 17V19").Stroke("M16 17V19").Stroke("M7.5 14V14.2").Stroke("M16.5 14V14.2");
                case "servicio.transporte.caminando":
                    return new VectorIcon().Stroke("M13 4.5V4.7", 2.6f).Stroke("M10 21L12 15L10 12L11 8L14 11L17 12").Stroke("M12 15L15 21").Stroke("M8 12L9 9");
                case "banco.reclamo":
                    return new VectorIcon().Stroke("M12 3.5L19 6.5V12C19 16.5 16 19.3 12 20.5C8 19.3 5 16.5 5 12V6.5Z").Stroke("M12 8.5V12.5").FillCircle(12f, 15.6f, 1.1f);
                case "banco.grupo.comida":
                    return new VectorIcon().Stroke("M3 4.5H5.5L8 15H18L20 8H6.5").StrokeCircle(9.5f, 18.8f, 1.2f).StrokeCircle(16.5f, 18.8f, 1.2f);
                case "banco.grupo.moverte":
                    return new VectorIcon().StrokeRect(5f, 4f, 14f, 13f, 2f).Stroke("M5 11H19").Stroke("M8 17V19.5").Stroke("M16 17V19.5").FillCircle(8.4f, 14f, 0.9f).FillCircle(15.6f, 14f, 0.9f);
                case "banco.grupo.tu":
                    return new VectorIcon().StrokeCircle(12f, 8f, 3.6f).Stroke("M5 20C5 16.2 8 14 12 14C16 14 19 16.2 19 20");
                case Money:
                case "banco.tarjeta":
                case "banco.grupo.deudas":
                    return new VectorIcon().StrokeRect(3f, 6.5f, 18f, 12f, 2.5f).Stroke("M16 12.5h2.5").Stroke("M3 10h18");
                case Home:
                case "banco.casa":
                case "banco.grupo.casa":
                    return new VectorIcon().Stroke("M4 11 12 4.5l8 6.5").Stroke("M6 9.8V19h12V9.8").Stroke("M10 19v-5h4v5");
                case Shopping:
                    return new VectorIcon().Stroke("M6 8h12l-1 11H7z").Stroke("M9 8V6.5a3 3 0 0 1 6 0V8");
                case Health:
                    return new VectorIcon().Stroke("M12 19s-7-4.3-7-9.2A3.8 3.8 0 0 1 12 7.6a3.8 3.8 0 0 1 7 2.2C19 14.7 12 19 12 19z").Stroke("M8.5 12h2l1-2 1.5 4 1-2h1.5");
                case Phone:
                    return new VectorIcon().StrokeRect(7f, 3.5f, 10f, 17f, 2.2f).Stroke("M11 17.5h2");
                case Law:
                    return new VectorIcon().Stroke("M12 4v15").Stroke("M8 19h8").Stroke("M5 7h14").Stroke("M5 7l-2.5 6a2.5 2.5 0 0 0 5 0z").Stroke("M19 7l-2.5 6a2.5 2.5 0 0 0 5 0z");
                case History:
                    return new VectorIcon().Stroke("M5 5.5h6a2 2 0 0 1 2 2V19a1.8 1.8 0 0 0-1.8-1.8H5z").Stroke("M19 5.5h-6").Stroke("M19 5.5v11.7h-5.2A1.8 1.8 0 0 0 12 19");
                case More:
                    return new VectorIcon().FillCircle(6f, 12f, 1.6f).FillCircle(12f, 12f, 1.6f).FillCircle(18f, 12f, 1.6f);
                case GoBack:
                    return new VectorIcon().Stroke("M4.5 12a7.5 7.5 0 1 0 2.2-5.3", 2f).Stroke("M4 4.5v3.2h3.2", 2f).Stroke("M12 8v4.3l2.8 1.8", 2f);
                case Menu:
                    return new VectorIcon().Stroke("M5 7h14").Stroke("M5 12h14").Stroke("M5 17h14");
                case Disc:
                    return new VectorIcon().FillCircle(12f, 12f, 12f);
                case Ring:
                    return new VectorIcon().StrokeCircle(12f, 12f, 10f, 2.8f);
                case Folder:
                    return new VectorIcon().Stroke("M3.5 7.5a1.5 1.5 0 0 1 1.5-1.5h4.2l2 2H19a1.5 1.5 0 0 1 1.5 1.5v8.5A1.5 1.5 0 0 1 19 19.5H5A1.5 1.5 0 0 1 3.5 18z").Stroke("M3.5 10.5h17");
                case Bill:
                    return new VectorIcon().StrokeRect(2f, 6f, 20f, 12f, 1.8f).StrokeCircle(12f, 12f, 3f)
                        .FillCircle(5.5f, 9.5f, 1f).FillCircle(18.5f, 14.5f, 1f);
                case Coin:
                    return new VectorIcon().StrokeCircle(12f, 12f, 8.5f).StrokeCircle(12f, 12f, 5.5f);

                // Portada del menú (boceto A, 05-12-2026).
                case Family:
                    return new VectorIcon().StrokeCircle(12f, 5f, 2.5f).StrokeCircle(6f, 17f, 2.5f).StrokeCircle(18f, 17f, 2.5f)
                        .Stroke("M12 7.5v4").Stroke("M12 11.5H6v3").Stroke("M12 11.5h6v3");
                case Store:
                    return new VectorIcon().Stroke("M4 9l1.5-5h13L20 9").Stroke("M4 9v11h16V9").Stroke("M4 9c0 3 4 3 4 0c0 3 4 3 4 0c0 3 4 3 4 0c0 3 4 3 4 0").Stroke("M10 20v-5h4v5");
                case World:
                    return new VectorIcon().StrokeCircle(12f, 12f, 9f).Stroke("M3 12h18").Stroke("M12 3c3 3 3 15 0 18").Stroke("M12 3c-3 3-3 15 0 18");
                case Settings:
                    return new VectorIcon().Stroke("M4 7h10").Stroke("M18 7h2").Stroke("M4 17h4").Stroke("M12 17h8").StrokeCircle(16f, 7f, 2f).StrokeCircle(10f, 17f, 2f);
                case City:
                    return new VectorIcon().Stroke("M3 20h18").Stroke("M5 20V9h6v11").Stroke("M11 20V4.5h8V20")
                        .Stroke("M8 12.5v0.6").Stroke("M8 16v0.6").Stroke("M14 8v0.6").Stroke("M16.5 8v0.6").Stroke("M14 12v0.6").Stroke("M16.5 12v0.6").Stroke("M15.2 20v-4");
                case Search:
                    return new VectorIcon().StrokeCircle(10.5f, 10.5f, 6f).Stroke("M15 15l5 5");
                case Lock:
                    return new VectorIcon().StrokeRect(5f, 10.5f, 14f, 10f, 2f).Stroke("M8 10.5V8a4 4 0 0 1 8 0v2.5").Stroke("M12 14.5v2");
                case Status:
                case "banco.puntaje":
                    return new VectorIcon().Stroke("M4 17a8 8 0 0 1 16 0").Stroke("M12 17l3.5-5").FillCircle(12f, 17f, 1.4f);
                case Music:
                    return new VectorIcon().Stroke("M9 17.5V6l10-2v11.5").StrokeCircle(6.8f, 17.5f, 2.2f).StrokeCircle(16.8f, 15.5f, 2.2f);
                case MusicOff:
                    return new VectorIcon().Stroke("M9 17.5V6l10-2v11.5").StrokeCircle(6.8f, 17.5f, 2.2f).StrokeCircle(16.8f, 15.5f, 2.2f).Stroke("M4 4l16 16", 2.4f);
                case Sound:
                    return new VectorIcon().Stroke("M4 9.5v5h3.5l4.5 4v-13l-4.5 4z").Stroke("M15.5 9.5a4 4 0 0 1 0 5").Stroke("M18 7a7.5 7.5 0 0 1 0 10");
                case SoundOff:
                    return new VectorIcon().Stroke("M4 9.5v5h3.5l4.5 4v-13l-4.5 4z").Stroke("M15.5 9.5l5 5", 2.2f).Stroke("M20.5 9.5l-5 5", 2.2f);
                case Vibration:
                    return new VectorIcon().StrokeRect(8f, 4f, 8f, 16f, 1.8f).Stroke("M5 8.5v7").Stroke("M19 8.5v7").Stroke("M2.3 10.5v3").Stroke("M21.7 10.5v3");
                case Sun:
                    return new VectorIcon().StrokeCircle(12f, 12f, 4f).Stroke("M12 2.8v2.4").Stroke("M12 18.8v2.4").Stroke("M2.8 12h2.4").Stroke("M18.8 12h2.4")
                        .Stroke("M5.5 5.5l1.7 1.7").Stroke("M16.8 16.8l1.7 1.7").Stroke("M18.5 5.5l-1.7 1.7").Stroke("M7.2 16.8l-1.7 1.7");
                case Moon:
                    return new VectorIcon().Stroke("M19.5 14.5a8 8 0 1 1-10-10 6.5 6.5 0 0 0 10 10z");
                case Previous:
                    return new VectorIcon().Stroke("M15 5l-7 7 7 7", 2.5f);
                case Next:
                    return new VectorIcon().Stroke("M9 5l7 7-7 7", 2f);
                case Cross:
                    return new VectorIcon().Stroke("M6 6l12 12", 2.5f).Stroke("M18 6L6 18", 2.5f);
                case Eye:
                    return new VectorIcon().Stroke("M2.5 12c2.5-4.3 5.8-6.5 9.5-6.5s7 2.2 9.5 6.5c-2.5 4.3-5.8 6.5-9.5 6.5s-7-2.2-9.5-6.5z").StrokeCircle(12f, 12f, 3f);
                case Stopwatch:
                    return new VectorIcon().StrokeCircle(12f, 13.5f, 7.5f).Stroke("M12 13.5V9").Stroke("M9.5 2.8h5").Stroke("M12 2.8V6").Stroke("M18 6.5l1.5 1.5");
                case Dice:
                    return new VectorIcon().StrokeRect(4f, 4f, 16f, 16f, 3f, 2f)
                        .FillCircle(9f, 9f, 1.3f).FillCircle(15f, 15f, 1.3f).FillCircle(15f, 9f, 1.3f).FillCircle(9f, 15f, 1.3f);
                case FreeTime:
                    return new VectorIcon().StrokeCircle(12f, 13.5f, 7.5f).Stroke("M12 13.5V9.2").Stroke("M12 13.5l3.6 2.2")
                        .Stroke("M12 2.5v1.8").Stroke("M5.2 4.6l1.2 1.3").Stroke("M18.8 4.6l-1.2 1.3");
                case Gear:
                    return new VectorIcon().StrokeCircle(12f, 12f, 3f).StrokeCircle(12f, 12f, 6.8f)
                        .Stroke("M12 2.2v3", 2.6f).Stroke("M12 18.8v3", 2.6f).Stroke("M2.2 12h3", 2.6f).Stroke("M18.8 12h3", 2.6f)
                        .Stroke("M5 5l2.2 2.2", 2.6f).Stroke("M16.8 16.8L19 19", 2.6f).Stroke("M5 19l2.2-2.2", 2.6f).Stroke("M16.8 7.2L19 5", 2.6f);
                case Help:
                    return new VectorIcon().StrokeCircle(12f, 12f, 9f).Stroke("M9.5 9.5a2.5 2.5 0 1 1 3.5 2.3c-.7.3-1 .8-1 1.5").Stroke("M12 16.5v.5");

                // Lo que se hace con tu gente (D16c, bocetos del 27-12-2026): el "icono" de cada acción.
                case "accion.charla":
                    return new VectorIcon().Stroke("M4 5H17V14H10L6.5 17V14H4Z").Stroke("M20 9V17H18V19.5L15 17H11.5").FillCircle(8f, 9.5f, 0.9f).FillCircle(10.8f, 9.5f, 0.9f).FillCircle(13.6f, 9.5f, 0.9f);
                case "accion.salida":
                    return new VectorIcon().Stroke("M12 21C12 21 18.5 15 18.5 9.8A6.5 6.5 0 0 0 5.5 9.8C5.5 15 12 21 12 21Z").StrokeCircle(12f, 9.8f, 2.3f);
                case "accion.cine":
                    return new VectorIcon().StrokeRect(3.5f, 9.5f, 17f, 10.5f, 1.6f).Stroke("M3.8 9.3L19.5 4.6").Stroke("M8 8L9.4 5.2").Stroke("M13 6.6L14.4 3.8").Fill("M10.4 12.4V17.2L14.6 14.8Z");
                case "accion.comida":
                    return new VectorIcon().Stroke("M7 3.5V20.5").Stroke("M4.5 3.5V8A2.5 2.5 0 0 0 9.5 8V3.5").Stroke("M17 20.5V3.5C14.5 5 14 8.5 14 12.5H17");
                case "accion.cafe":
                    return new VectorIcon().Stroke("M5 9H16V15A4 4 0 0 1 12 19H9A4 4 0 0 1 5 15Z").Stroke("M16 10.5H18A2.2 2.2 0 0 1 18 15H16").Stroke("M8.5 3.5V6").Stroke("M12.5 3.5V6");
                case "accion.arbol":
                    return new VectorIcon().StrokeCircle(12f, 8.8f, 5.6f).Stroke("M12 9.5V21").Stroke("M12 14.5L15 12").Stroke("M8 21H16");
                case "accion.sol":
                    return new VectorIcon().StrokeCircle(12f, 12f, 4f).Stroke("M12 3V5").Stroke("M12 19V21").Stroke("M3 12H5").Stroke("M19 12H21").Stroke("M5.6 5.6L7 7").Stroke("M17 17L18.4 18.4").Stroke("M18.4 5.6L17 7").Stroke("M7 17L5.6 18.4");
                case "accion.pelota":
                    return new VectorIcon().StrokeCircle(12f, 12f, 8.5f).Stroke("M12 8.5L15.3 10.9L14 14.8H10L8.7 10.9Z").Stroke("M12 8.5V3.6").Stroke("M15.3 10.9L20 9.4").Stroke("M14 14.8L17 18.8").Stroke("M10 14.8L7 18.8").Stroke("M8.7 10.9L4 9.4");
                case "accion.pesas":
                    return new VectorIcon().Stroke("M8 12H16").Stroke("M6.5 7V17").Stroke("M17.5 7V17").Stroke("M3.5 9.5V14.5").Stroke("M20.5 9.5V14.5");
                case "accion.libro":
                    return new VectorIcon().Stroke("M12 6.5C10 5 7 4.7 3.5 5V18C7 17.7 10 18 12 19.5C14 18 17 17.7 20.5 18V5C17 4.7 14 5 12 6.5Z").Stroke("M12 6.5V19.5");
                case "accion.regalo":
                    return new VectorIcon().StrokeRect(4.5f, 11f, 15f, 9f, 1.2f).StrokeRect(3.5f, 7.5f, 17f, 3.8f, 1f).Stroke("M12 7.5V20").Stroke("M12 7.5C9 7.5 7 6.5 7.5 4.7C8 3 11 3.8 12 7.5C13 3.8 16 3 16.5 4.7C17 6.5 15 7.5 12 7.5Z");
                case "accion.corazon":
                    return new VectorIcon().Stroke("M12 19.5S4.5 15 4.5 9.6A4 4 0 0 1 12 7.4A4 4 0 0 1 19.5 9.6C19.5 15 12 19.5 12 19.5Z");
                case "accion.risa":
                    return new VectorIcon().StrokeCircle(12f, 12f, 8.5f).Stroke("M7.5 13H16.5C16 16 14.3 17.5 12 17.5C9.7 17.5 8 16 7.5 13Z").Stroke("M7.5 9.8L10 9").Stroke("M16.5 9.8L14 9");
                case "accion.secreto":
                    return new VectorIcon().StrokeCircle(9f, 9f, 5f).Stroke("M4 20C4.3 16.8 6.3 15.2 9 15.2").Stroke("M16 7.5C17.2 8.7 17.2 10.5 16 11.7").Stroke("M18.5 5.5C20.8 7.8 20.8 11.4 18.5 13.7");
                case "accion.manos":
                    return new VectorIcon().Stroke("M3 9L7 7L12 9L17 7L21 9").Stroke("M3 15.5L6 15L10.5 19L13 18.5L17.5 14.5L21 15.5").Stroke("M12 9L9.5 12.5C10.5 13.8 12 13.6 13 12.4L17.5 14.5");
                case "accion.plata":
                    return new VectorIcon().StrokeRect(3f, 6.5f, 18f, 11f, 1.8f).StrokeCircle(12f, 12f, 2.8f).FillCircle(6f, 12f, 1f).FillCircle(18f, 12f, 1f);
                case "accion.pega":
                    return Draw(Work);
                case "accion.casa":
                    return Draw(Home);
                case "accion.viaje":
                    return new VectorIcon().StrokeRect(5f, 7.5f, 14f, 12f, 2f).Stroke("M9 7.5V4.5H15V7.5").Stroke("M9 11V16").Stroke("M15 11V16");
                case "accion.baile":
                    return new VectorIcon().Stroke("M9 17.5V5.5L18.5 3.5V15.5").Stroke("M9 9L18.5 7").FillCircle(6.8f, 17.5f, 2.4f).FillCircle(16.3f, 15.5f, 2.4f);
                case "accion.copa":
                    return new VectorIcon().Stroke("M6 4H18L17 10A5 5 0 0 1 7 10Z").Stroke("M12 14.5V20").Stroke("M8 20H16").Stroke("M6.6 8H17.4");

                // Lo que pide el jugador (27-12-2026, regla "acciones con íconos"): el "icono" de cada a_pedido.
                case "accion.subir":
                    return new VectorIcon().Stroke("M3.5 17.5L9.5 11.5L13 15L20.5 7").Stroke("M14.5 6.5H20.5V12.5");
                case "accion.escalera":
                    return new VectorIcon().Stroke("M3.5 20H8.5V15.5H13.5V11H18.5V6.5H21").Stroke("M4 11.5L10 5.5").Stroke("M5.8 5.2H10.3V9.7");
                case "accion.puerta":
                    return new VectorIcon().Stroke("M6.5 20.5V3.5H17.5V20.5").Stroke("M3.5 20.5H20.5").FillCircle(14.5f, 12.3f, 1.1f);
                case "accion.bus":
                    return new VectorIcon().StrokeRect(4.5f, 4f, 15f, 13.5f, 2.2f).Stroke("M4.5 11.5H19.5").Stroke("M7.5 17.5V20").Stroke("M16.5 17.5V20").FillCircle(8f, 14.5f, 1f).FillCircle(16f, 14.5f, 1f);
                case "accion.internet":
                    return new VectorIcon().Stroke("M3.5 9.5C8.5 5 15.5 5 20.5 9.5").Stroke("M6.5 13C10 10 14 10 17.5 13").Stroke("M9.5 16.3C11 15.1 13 15.1 14.5 16.3").FillCircle(12f, 19.2f, 1.2f);
                case "accion.recibo":
                    return new VectorIcon().Stroke("M6 3.5H18V20.5L15 18.5L12 20.5L9 18.5L6 20.5Z").Stroke("M9 8H15").Stroke("M9 11.5H15");
                case "accion.cambiar":
                    return new VectorIcon().Stroke("M4 8.5H19").Stroke("M15.5 5L19 8.5L15.5 12").Stroke("M20 15.5H5").Stroke("M8.5 12L5 15.5L8.5 19");
                case "accion.tarea":
                    return new VectorIcon().StrokeRect(5f, 4.5f, 14f, 16f, 2f).Stroke("M9 3V6").Stroke("M15 3V6").Stroke("M8.5 13L11 15.5L15.5 10.5");
                case "accion.chequeo":
                    return new VectorIcon().Stroke("M6.5 4H5V9A4.2 4.2 0 0 0 13.4 9V4H12").Stroke("M9.2 13.2V15.5A4.6 4.6 0 0 0 18.4 15.5V13").StrokeCircle(18.4f, 10.8f, 2.2f);
                case "accion.sin_cigarro":
                    return new VectorIcon().StrokeCircle(12f, 12f, 8.5f).StrokeRect(6.5f, 11f, 11f, 3f, 0.5f).Stroke("M14.5 11V14").Stroke("M16.5 8.6C16.5 7.4 15 7.6 15 6.4").Stroke("M6 6L18 18");
                case "accion.ojo":
                    return Draw(Eye);
                case "accion.compra":
                    return Draw(Shopping);
                case "accion.celular":
                    return Draw(Phone);
                case "accion.familia":
                    return Draw(Family);
                case "accion.anillo":
                    return Draw(Ring);
                case "accion.buscar":
                    return Draw(Search);
                case "accion.arreglar":
                    return Draw(Gear);
                case "accion.adios":
                    return new VectorIcon().Stroke("M12 19.5S4.5 15 4.5 9.6A4 4 0 0 1 12 7.4A4 4 0 0 1 19.5 9.6C19.5 15 12 19.5 12 19.5Z").Stroke("M12 7.4L10 11L13.5 13L11.5 16.5");

                // MiTubo, la app de videos (boceto v3, 11-12-2026): la barra de abajo y los botones del video.
                case "mitubo.inicio":
                    return new VectorIcon().Stroke("M4 11 12 4.5l8 6.5").Stroke("M6 9.8V19h12V9.8").Stroke("M10 19v-5h4v5");
                case "mitubo.cortos":
                    return new VectorIcon().StrokeRect(7f, 3.5f, 10f, 17f, 2.5f).Fill("M10.5 9.3v5.4l4.3-2.7z");
                case "mitubo.crear":
                    return new VectorIcon().StrokeCircle(12f, 12f, 8.5f).Stroke("M12 8v8").Stroke("M8 12h8");
                case "mitubo.suscripciones":
                    return new VectorIcon().StrokeRect(3.5f, 8f, 17f, 12f, 2.2f).Stroke("M6.5 5h11").Fill("M10.5 11.3v5.4l4.3-2.7z");
                case "mitubo.tu":
                    return new VectorIcon().StrokeCircle(12f, 8.5f, 3.6f).Stroke("M5 20c0-4 3.1-6.5 7-6.5s7 2.5 7 6.5");
                case "mitubo.buscar":
                    return new VectorIcon().StrokeCircle(10.5f, 10.5f, 6f).Stroke("M15 15l5 5", 2.2f);
                case "mitubo.campana":
                    return new VectorIcon().Stroke("M6.5 16.5V11a5.5 5.5 0 0 1 11 0v5.5l1.5 1.5h-14z").Stroke("M10 20.5a2 2 0 0 0 4 0");
                case "mitubo.megusta":
                    return new VectorIcon().Stroke("M4.5 10.5h3v9h-3z").Stroke("M7.5 10.5l4-6.5c1.3 0 2.2 1 2 2.3l-.6 3.2h5.3c1 0 1.8 1 1.5 2l-1.6 6.5c-.2.8-.9 1.5-1.8 1.5H7.5");
                case "mitubo.megusta.dado":
                    return new VectorIcon().Fill("M4.5 10.5h3v9h-3z").Fill("M7.5 10.5l4-6.5c1.3 0 2.2 1 2 2.3l-.6 3.2h5.3c1 0 1.8 1 1.5 2l-1.6 6.5c-.2.8-.9 1.5-1.8 1.5H7.5z");
                case "mitubo.compartir":
                    return new VectorIcon().Stroke("M14 5l6 6-6 6").Stroke("M20 11h-8a7 7 0 0 0-7 7v1");
                case "mitubo.apoyar":
                    return new VectorIcon().StrokeCircle(12f, 12f, 8.5f).Stroke("M14.5 9.3c-.5-1-1.4-1.5-2.5-1.5-1.5 0-2.5.8-2.5 2 0 2.8 5 1.5 5 4.3 0 1.2-1.1 2-2.5 2-1.1 0-2.1-.5-2.6-1.5").Stroke("M12 6v1.6").Stroke("M12 16.4V18");
                case "mitubo.candado":
                    return new VectorIcon().StrokeRect(5.5f, 10.5f, 13f, 10f, 2f).Stroke("M8.5 10.5V8a3.5 3.5 0 0 1 7 0v2.5").Stroke("M12 14.5v2");
                case "mitubo.listo":
                    return new VectorIcon().Stroke("M5 12.5l4.5 4.5L19 7.5", 2.2f);
                case "mitubo.abajo":
                    return new VectorIcon().Stroke("M7 10l5 5 5-5", 2f);

                // Vitrina (apps del celular, PR 1): Categorías en la barra de abajo, cuatro cuadritos.
                case "vitrina.categorias":
                    return new VectorIcon().StrokeRect(4f, 4f, 7f, 7f, 1.6f).StrokeRect(13f, 4f, 7f, 7f, 1.6f).StrokeRect(4f, 13f, 7f, 7f, 1.6f).StrokeRect(13f, 13f, 7f, 7f, 1.6f);

                // Acciones con íconos (regla del 27-12-2026): bajar una app, leer un correo, borrar.
                case "vitrina.bajar":
                    return new VectorIcon().Stroke("M12 4v10").Stroke("M7.5 9.5 12 14l4.5-4.5").Stroke("M5 16.5V19h14v-2.5");
                case "vitrina.borrar":
                    return new VectorIcon().Stroke("M4.5 7h15").Stroke("M9.5 7V4.5h5V7").Stroke("M6.5 7l1 12.5h9l1-12.5").Stroke("M10.5 10.5v6").Stroke("M13.5 10.5v6");
                case "celular.leer":
                    return new VectorIcon().StrokeRect(3.5f, 6f, 17f, 12f, 1.8f).Stroke("M4 7l8 6 8-6");

                // Mensajito (apps del celular, PR 2): fijar, archivados, nuevo chat, el dado, la nota de voz y el visto.
                case "mensajito.fijado":
                    return new VectorIcon().Stroke("M9 4.5h6l-1 5 3 3v1.5H7V12.5l3-3z").Stroke("M12 14v6");
                case "mensajito.archivados":
                    return new VectorIcon().StrokeRect(4f, 5f, 16f, 4.5f, 1f).Stroke("M5.5 9.5v9.5h13V9.5").Stroke("M10 13h4");
                case "mensajito.nuevo":
                    return new VectorIcon().Stroke("M12 4.5c-4.4 0-8 3-8 6.8 0 2 1 3.8 2.6 5L6 20l4.1-2.2c.6.1 1.2.2 1.9.2 4.4 0 8-3 8-6.7s-3.6-6.8-8-6.8z").Stroke("M12 8.3v6").Stroke("M9 11.3h6");
                case "mensajito.dado":
                    return new VectorIcon().StrokeRect(4.5f, 4.5f, 15f, 15f, 3.5f).FillCircle(8.6f, 8.6f, 1.3f).FillCircle(15.4f, 8.6f, 1.3f).FillCircle(12f, 12f, 1.3f)
                        .FillCircle(8.6f, 15.4f, 1.3f).FillCircle(15.4f, 15.4f, 1.3f);
                case "mensajito.voz":
                    return new VectorIcon().Fill("M8 5.5v13l10.5-6.5z");
                case "mensajito.enviado":
                    return new VectorIcon().Stroke("M6 12.5l4 4L18.5 8", 2f);
                case "mensajito.visto":
                    return new VectorIcon().Stroke("M2.5 12.5l4 4L15 8", 2f).Stroke("M11 16l.5.5L20 8", 2f);

                // Vitrina (parte 3): las estrellas de las reseñas de tu gente, llena y vacía (nunca solo el color).
                case "vitrina.estrella":
                    return new VectorIcon().Fill("M12 3.5l2.6 5.4 5.9.8-4.3 4.1 1 5.8L12 16.8l-5.2 2.8 1-5.8-4.3-4.1 5.9-.8z");
                case "vitrina.estrella.vacia":
                    return new VectorIcon().Stroke("M12 3.5l2.6 5.4 5.9.8-4.3 4.1 1 5.8L12 16.8l-5.2 2.8 1-5.8-4.3-4.1 5.9-.8z", 1.6f);

                // Barras de la vida: dibujo blanco que va sobre el círculo de color (boceto S1Filas).
                case "barra.felicidad":
                    return new VectorIcon().StrokeCircle(12f, 12f, 7.5f).FillCircle(9.3f, 10.3f, 1.1f).FillCircle(14.7f, 10.3f, 1.1f)
                        .Stroke("M8.6 13.6c.9 1.5 2 2.2 3.4 2.2s2.5-.7 3.4-2.2");
                case "barra.salud":
                    return new VectorIcon().Fill("M12 18.2s-6-3.7-6-8a3.3 3.3 0 0 1 6-1.9 3.3 3.3 0 0 1 6 1.9c0 4.3-6 8-6 8z");
                case "barra.salud.pulso":
                    return new VectorIcon().Stroke("M8.7 11.6h1.8l.9-1.6 1.3 3.2.9-1.6h1.7", 1.4f);
                case "barra.inteligencia":
                    return new VectorIcon().Fill("M12 5.5a4.6 4.6 0 0 0-2.8 8.3c.5.4.8 1 .8 1.6v.6h4v-.6c0-.6.3-1.2.8-1.6A4.6 4.6 0 0 0 12 5.5z").Stroke("M10.2 18.2h3.6");
                case "barra.apariencia":
                    return new VectorIcon().Fill("M12 5.2l1.9 4 4.3.5-3.2 2.9.9 4.3L12 14.7l-3.9 2.2.9-4.3-3.2-2.9 4.3-.5z");
                case "barra.energia":
                    return new VectorIcon().Fill("M13.4 4.8 7.6 13h4l-1.2 6.2L16.4 11h-4z");
                default:
                    // Los logos de las apps (AppLogos): "logo.mitecho", "logo.mudate".
                    return name.StartsWith("logo.", System.StringComparison.Ordinal) ? AppLogos.Draw(name.Substring(5)) : null;
            }
        }

        /// <summary>El color del círculo de cada barra (boceto S1Filas).</summary>
        public static Color BarColor(string bar) => Theme.LifeBarIcon(bar);

        /// <summary>El ícono pintado como imagen blanca (se tiñe con <see cref="Image.color"/>). Null si no existe.</summary>
        public static Sprite? Get(string name)
        {
            if (Cache.TryGetValue(name, out Sprite sprite))
            {
                return sprite;
            }

            VectorIcon? icon = Draw(name);
            if (icon == null)
            {
                return null;
            }

            float[] alpha = icon.Rasterize(Pixels);
            var pixels = new Color32[alpha.Length];
            for (int i = 0; i < alpha.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha[i] * 255f));
            }

            var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, Pixels, Pixels), new Vector2(0.5f, 0.5f), 100f);
            Cache[name] = sprite;
            return sprite;
        }

        /// <summary>Un ícono al centro de su cuadro (el cuadrito de una fila).</summary>
        public static void Center(Transform parent, string name, float size, Color color)
        {
            Image image = Place(parent, name, size, color);
            image.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
        }

        /// <summary>Pone un ícono de <paramref name="size"/> puntos dentro de <paramref name="parent"/>, con su color.</summary>
        public static Image Place(Transform parent, string name, float size, Color color)
        {
            RectTransform rect = UiFactory.Child(parent, "Icono " + name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Get(name);
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            LayoutElement layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
            rect.sizeDelta = new Vector2(size, size);
            return image;
        }

        /// <summary>
        /// El ícono de una barra: su círculo de color con el dibujo blanco encima (y, en Salud,
        /// la línea del pulso del color del círculo).
        /// </summary>
        public static RectTransform BarIcon(Transform parent, string bar, float size)
        {
            Color color = BarColor(bar);
            Image disc = Place(parent, Disc, size, color);
            RectTransform holder = disc.rectTransform;
            Layer(holder, "barra." + bar, Theme.Ink);
            if (bar == "salud")
            {
                Layer(holder, "barra.salud.pulso", color);
            }

            return holder;
        }

        /// <summary>El dibujo de una barra sin círculo, del color pedido (la fila de estadísticas de la pantalla principal).</summary>
        public static RectTransform BarMark(Transform parent, string bar, float size, Color ink, Color back)
        {
            Image mark = Place(parent, "barra." + bar, size, ink);
            if (bar == "salud")
            {
                Layer(mark.rectTransform, "barra.salud.pulso", back);
            }

            return mark.rectTransform;
        }

        /// <summary>Un dibujo encima de otro, del mismo tamaño.</summary>
        private static void Layer(RectTransform holder, string name, Color color)
        {
            RectTransform rect = UiFactory.Child(holder, "Capa " + name);
            UiFactory.Stretch(rect);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Get(name);
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }
}

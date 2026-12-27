using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El inicio del celular (apps del celular, PR 1, bocetos aprobados por Isaias el 27-12-2026,
    /// opción A "foto de tu vida y widgets"): de fondo, la foto en 3D de lo que más te marcó este año
    /// (o tu casa, si todavía no pasa nada); arriba, quién te escribió en Mensajito y el último correo
    /// sin leer. Solo se lee: abrir el celular no cambia nada de la vida.
    /// </summary>
    public sealed class PhoneHomeView
    {
        public PhoneHomeView(YearPhotoView wallpaper, string where, ChatSummaryView? writer, IReadOnlyList<ChatSummaryView> otherWriters,
            int waitingChats, MailView? mail, int unreadMail, bool welcomeVitrina)
        {
            Wallpaper = wallpaper;
            Where = where;
            Writer = writer;
            OtherWriters = otherWriters;
            WaitingChats = waitingChats;
            Mail = mail;
            UnreadMail = unreadMail;
            WelcomeVitrina = welcomeVitrina;
        }

        /// <summary>La foto de fondo: el momento del año con su lugar y su persona, o tu casa contigo.</summary>
        public YearPhotoView Wallpaper { get; }

        /// <summary>Dónde es la foto, al lado del mes ("La plaza · con Tomás", "Tu casa").</summary>
        public string Where { get; }

        /// <summary>Lo último sin leer en Mensajito (de otra persona, no tuyo); null si nadie te escribió.</summary>
        public ChatSummaryView? Writer { get; }

        /// <summary>Hasta dos personas más que también te escribieron (sus caras van en la línea de abajo).</summary>
        public IReadOnlyList<ChatSummaryView> OtherWriters { get; }

        /// <summary>Cuántas conversaciones tienen algo sin leer ("3 te esperan").</summary>
        public int WaitingChats { get; }

        /// <summary>El correo sin leer más nuevo; null si los leíste todos.</summary>
        public MailView? Mail { get; }

        /// <summary>Cuántos correos sin leer hay.</summary>
        public int UnreadMail { get; }

        /// <summary>
        /// La carta de la primera vez de Vitrina ("Esta es la Vitrina: aquí bajas tus apps"): sale
        /// mientras no la hayas abierto nunca, en tu primer celular.
        /// </summary>
        public bool WelcomeVitrina { get; }
    }
}

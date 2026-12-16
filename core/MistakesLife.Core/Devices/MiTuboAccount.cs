using System.Collections.Generic;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Lo que el jugador hace en MiTubo como espectador (la parte gratis, acuerdo con Isaias del
    /// 10-12-2026): a qué canales se suscribió, qué videos le gustaron, compartió, apoyó o comentó,
    /// qué categorías mira y cuánto tiempo pasó viendo este mes. Los videos y canales se nombran
    /// con una clave: <c>p:&lt;persona&gt;:&lt;número de video&gt;</c> para los de tu gente y
    /// <c>c:&lt;id del video&gt;</c> para los de desconocidos; los canales, <c>p:&lt;persona&gt;</c>
    /// o <c>c:&lt;id del canal&gt;</c>. Ver <see cref="MiTuboRules"/>.
    /// </summary>
    public sealed class MiTuboAccount
    {
        /// <summary>Las personas de tu vida que ya se miró si tienen canal (cada una una sola vez).</summary>
        public HashSet<int> Checked { get; } = new HashSet<int>();

        /// <summary>Los canales a los que te suscribiste.</summary>
        public HashSet<string> Subscriptions { get; } = new HashSet<string>();

        /// <summary>Los videos a los que les diste me gusta.</summary>
        public HashSet<string> Likes { get; } = new HashSet<string>();

        /// <summary>Los videos que compartiste por Mensajito.</summary>
        public HashSet<string> Shared { get; } = new HashSet<string>();

        /// <summary>Los videos que apoyaste con plata, y con cuánto.</summary>
        public Dictionary<string, decimal> Supported { get; } = new Dictionary<string, decimal>();

        /// <summary>Los videos que comentaste, y cómo (<see cref="MiTuboRules.Tones"/>).</summary>
        public Dictionary<string, string> Comments { get; } = new Dictionary<string, string>();

        /// <summary>Lo que te contestó cada persona a tu comentario en su video (clave de texto), fijo desde que comentaste.</summary>
        public Dictionary<string, string> Replies { get; } = new Dictionary<string, string>();

        /// <summary>Cuántos videos de cada categoría has visto (la portada te muestra más de lo que miras).</summary>
        public Dictionary<string, int> Watched { get; } = new Dictionary<string, int>();

        /// <summary>El mes (año y mes en un número) de <see cref="WatchMinutes"/>.</summary>
        public int WatchMonthKey { get; internal set; }

        /// <summary>Los minutos que viste videos en ese mes.</summary>
        public int WatchMinutes { get; internal set; }

        /// <summary>Si ya viste el aviso de que crear tu canal viene con el paquete Creador de contenido (se muestra una sola vez).</summary>
        public bool LockSeen { get; internal set; }

        /// <summary>Tu canal (paquete Creador de contenido), o null si no lo has abierto.</summary>
        public MiTuboStudio? Studio { get; internal set; }

        /// <summary>La semana (desde el inicio de los tiempos) en que abriste la app por última vez: los videos de tu gente más nuevos son avisos.</summary>
        public int LastOpenedWeek { get; internal set; }
    }
}

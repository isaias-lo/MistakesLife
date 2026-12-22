using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un video que grabó el jugador en su canal de MiTubo (paquete Creador de contenido), con lo
    /// que eligió en el estudio y las cifras que va juntando. Las vistas crecen durante
    /// <see cref="MiTuboRules.GrowWeeks"/> semanas desde <see cref="Date"/> hasta
    /// <see cref="TargetViews"/>; si <see cref="Date"/> todavía no llega, está programado.
    /// </summary>
    public sealed class MiTuboOwnVideo
    {
        public MiTuboOwnVideo(string ideaId, string categoryId, string form, int part, GameDate date)
        {
            IdeaId = ideaId;
            CategoryId = categoryId;
            Form = form;
            Part = part;
            Date = date;
        }

        /// <summary>La carta de idea (id de ideas de packs/*/mitubo/: también la clave de sus títulos).</summary>
        public string IdeaId { get; }

        /// <summary>La categoría del video.</summary>
        public string CategoryId { get; }

        /// <summary>El largo: <see cref="MiTuboStudioRules.FormShort"/>, <see cref="MiTuboStudioRules.FormLong"/> o <see cref="MiTuboStudioRules.FormSeries"/>.</summary>
        public string Form { get; }

        /// <summary>En una serie, qué parte es (1 a 3); si no, 1.</summary>
        public int Part { get; }

        /// <summary>Cuándo sale (si es más adelante, está programado).</summary>
        public GameDate Date { get; }

        /// <summary>La persona de tu gente que sale en el video, o null si lo grabaste solo.</summary>
        public int? WithId { get; internal set; }

        /// <summary>Cómo es la miniatura: 0 plano medio, 1 de cerca sonriendo, 2 cara exagerada.</summary>
        public int Thumbnail { get; internal set; }

        /// <summary>Si la miniatura lleva letras grandes encima.</summary>
        public bool BigText { get; internal set; }

        /// <summary>Qué título eligió: 0 honesto, 1 con gancho, 2 clickbait.</summary>
        public int Title { get; internal set; }

        /// <summary>Si dejó los anuncios prendidos (cobrar llega en la parte de la plata, desde los 18).</summary>
        public bool Ads { get; internal set; }

        /// <summary>Si dejó los comentarios abiertos.</summary>
        public bool CommentsOpen { get; internal set; }

        /// <summary>Qué tan bueno salió, de 0 a 1 (lo que sabes, con quién, tu experiencia).</summary>
        public double Quality { get; internal set; }

        /// <summary>De cada 100 que lo abren, cuántos se quedan (de 0 a 1): baja con el clickbait.</summary>
        public double Retention { get; internal set; }

        /// <summary>Hasta cuántas vistas llega.</summary>
        public int TargetViews { get; internal set; }

        /// <summary>Las vistas que tiene.</summary>
        public int Views { get; internal set; }

        /// <summary>Los me gusta que tiene.</summary>
        public int Likes { get; internal set; }

        /// <summary>Cuántos comentarios tiene.</summary>
        public int Comments { get; internal set; }

        /// <summary>Los minutos que lo vio la gente (suman para las 4.000 horas del programa de socios).</summary>
        public int WatchMinutes { get; internal set; }

        /// <summary>Los suscriptores que trajo.</summary>
        public int NewSubscribers { get; internal set; }

        /// <summary>Los suscriptores que se fueron por este video (un título que no cumple espanta).</summary>
        public int LostSubscribers { get; internal set; }

        /// <summary>De cada 100 personas a las que la app se lo mostró, cuántas entraron (título y miniatura).</summary>
        public double ClickRate { get; internal set; }

        /// <summary>Si ya le cambiaste la miniatura después de subirlo (se puede una vez).</summary>
        public bool ThumbnailChanged { get; internal set; }

        /// <summary>Los comentarios que importan (tu gente, otros canales, los feos, la propaganda y algunos desconocidos), del más viejo al más nuevo.</summary>
        public List<MiTuboComment> Thread { get; } = new List<MiTuboComment>();

        /// <summary>A quiénes de tu gente les mandaste el video por Mensajito.</summary>
        public List<int> SharedWith { get; } = new List<int>();

        /// <summary>Lo que pasó con el video y llega como aviso, del más viejo al más nuevo.</summary>
        public List<MiTuboNews> News { get; } = new List<MiTuboNews>();
    }
}

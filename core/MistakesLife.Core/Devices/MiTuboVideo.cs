using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un video que subió alguien de tu gente a su canal de MiTubo, con sus cifras. Las vistas
    /// crecen durante <see cref="MiTuboRules.GrowWeeks"/> semanas hasta <see cref="TargetViews"/>.
    /// </summary>
    public sealed class MiTuboVideo
    {
        public MiTuboVideo(string templateId, GameDate date, int targetViews)
        {
            TemplateId = templateId;
            Date = date;
            TargetViews = targetViews;
        }

        /// <summary>De qué es (id de videos_gente de packs/*/mitubo/: también la clave de su título).</summary>
        public string TemplateId { get; }

        /// <summary>Cuándo lo subió.</summary>
        public GameDate Date { get; }

        /// <summary>Hasta cuántas vistas llega solo (lo que compartes suma aparte).</summary>
        public int TargetViews { get; }

        /// <summary>Las vistas que tiene.</summary>
        public int Views { get; internal set; }

        /// <summary>Los me gusta que tiene (el tuyo incluido).</summary>
        public int Likes { get; internal set; }

        /// <summary>Cuántos comentarios tiene (el tuyo incluido).</summary>
        public int Comments { get; internal set; }
    }
}

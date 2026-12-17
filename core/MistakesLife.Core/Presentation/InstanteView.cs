using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Instante, la app de fotos del celular: tus fotos por subir, las que subiste con sus me
    /// gusta, los avisos de quién te dio me gusta y tu huella (lo que vería una empresa).
    /// </summary>
    public sealed class InstanteView
    {
        public InstanteView(
            IReadOnlyList<InstantOfferView> offers,
            IReadOnlyList<InstantPostView> posts,
            IReadOnlyList<InstantNoticeView> notices,
            int unseen,
            int viewers,
            IReadOnlyList<string> footprint)
        {
            Offers = offers;
            Posts = posts;
            Notices = notices;
            Unseen = unseen;
            Viewers = viewers;
            Footprint = footprint;
        }

        /// <summary>Las fotos listas para subir (de lo que te pasó hace poco), la más nueva primero.</summary>
        public IReadOnlyList<InstantOfferView> Offers { get; }

        /// <summary>Tus fotos, la más nueva primero.</summary>
        public IReadOnlyList<InstantPostView> Posts { get; }

        /// <summary>Quién te dio me gusta, lo más nuevo primero (como mucho <see cref="MaxNotices"/>).</summary>
        public IReadOnlyList<InstantNoticeView> Notices { get; }

        /// <summary>Cuántos avisos no has visto.</summary>
        public int Unseen { get; }

        /// <summary>Cuántas personas de tu vida ven lo que subes para "Todos".</summary>
        public int Viewers { get; }

        /// <summary>Qué muestran las fotos que una empresa vería con malos ojos (para "Todos" y sin archivar). Vacía si ninguna.</summary>
        public IReadOnlyList<string> Footprint { get; }

        /// <summary>
        /// Tu jefe o jefa ("Tu jefa, Paula"), para ver tu perfil como lo ve (D8-E2d-2, idea 65): solo
        /// las fotos para "Todos" sin archivar. Vacío si no tienes jefe que te siga.
        /// </summary>
        public string Boss { get; internal set; } = string.Empty;

        /// <summary>Cuántos avisos muestra.</summary>
        public const int MaxNotices = 20;
    }
}

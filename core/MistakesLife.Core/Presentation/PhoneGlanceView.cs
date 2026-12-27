namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que se ve del celular sin abrirlo (D16c): va sobre la escena 3D, con la cara de quien te
    /// escribió y cuántas cosas te esperan.
    /// </summary>
    public sealed class PhoneGlanceView
    {
        public PhoneGlanceView(bool hasPhone, int waiting, int? writerId)
        {
            HasPhone = hasPhone;
            Waiting = waiting;
            WriterId = writerId;
        }

        /// <summary>Si tiene celular; si no, solo tiene correo y lo lee en el computador de la casa.</summary>
        public bool HasPhone { get; }

        /// <summary>Lo que te mandaron y no has visto: correos, mensajes, avisos del banco y llamadas por devolver.</summary>
        public int Waiting { get; }

        /// <summary>Quien te escribió lo último que no has visto en Mensajito; null si nadie.</summary>
        public int? WriterId { get; }
    }
}

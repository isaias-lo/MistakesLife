namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La foto de tu casa por fuera para la foto del año (D7b-3b-2, idea 9): el año que la pusiste en
    /// arriendo se ve con el letrero de la app ("letrero.mitecho" o "letrero.mudate").
    /// </summary>
    public sealed class HousePhotoView
    {
        public HousePhotoView(string typeId, string formId, string classId, string sign)
        {
            TypeId = typeId;
            FormId = formId;
            Class = classId;
            Sign = sign;
        }

        public string TypeId { get; }

        public string FormId { get; }

        public string Class { get; }

        /// <summary>El modelo del letrero, o vacío.</summary>
        public string Sign { get; }
    }
}

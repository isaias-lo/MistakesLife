namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La foto del año (D15-6g, idea 26 aprobada por Isaias el 06-12-2026, de los recuerdos de
    /// Google Fotos): la imagen en 3D del momento que más marcó ese año, en la línea de tu vida.
    /// Es el lugar de la escena que se ve al cerrar el año (<see cref="LifePresenter.ChapterScene"/>),
    /// contigo y la persona de ese momento con la edad que tenían ese año. No se guarda: sale de
    /// tu diario cada vez.
    /// </summary>
    public sealed class YearPhotoView
    {
        public YearPhotoView(OutingView scene, string caption)
        {
            Scene = scene;
            Caption = caption;
        }

        /// <summary>
        /// La foto de tu casa por fuera con el letrero del arriendo (idea 9 de D7b-3b-2).
        /// </summary>
        public YearPhotoView(HousePhotoView house, string caption)
        {
            House = house;
            Caption = caption;
        }

        /// <summary>
        /// El lugar (su forma, para el modelo de Blender "salida.&lt;forma&gt;"), tú y quien estaba contigo; null
        /// si la foto es tu casa por fuera (<see cref="House"/>).
        /// </summary>
        public OutingView? Scene { get; }

        /// <summary>Tu casa por fuera con el letrero, o null si la foto es un lugar con gente.</summary>
        public HousePhotoView? House { get; }

        /// <summary>Dónde y con quién, escrito bajo la foto ("La plaza · con Tomás").</summary>
        public string Caption { get; }

        /// <summary>Una clave por foto: la misma escena no se vuelve a sacar.</summary>
        public string Key => House != null ? "casa_afuera|" + House.TypeId + "|" + House.Sign : Scene!.Shape + "|" + Scene.Signature;
    }
}

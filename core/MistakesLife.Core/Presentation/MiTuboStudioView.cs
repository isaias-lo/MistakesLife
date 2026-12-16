using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El estudio para grabar un video en 5 pasos: categorías, ideas, largo y con quién, miniatura y título.</summary>
    public sealed class MiTuboStudioView
    {
        public MiTuboStudioView(string channelName, IReadOnlyList<MiTuboCategoryOptionView> categories, IReadOnlyList<MiTuboIdeaCardView> ideas, IReadOnlyList<MiTuboChoiceView> forms, IReadOnlyList<MiTuboCompanionView> companions, IReadOnlyList<MiTuboChoiceView> thumbnails, IReadOnlyList<MiTuboChoiceView> titles, bool adsAllowed, string adsNote, int freeTime, HomeMemberView me, IReadOnlyList<string> stars)
        {
            ChannelName = channelName;
            Categories = categories;
            Ideas = ideas;
            Forms = forms;
            Companions = companions;
            Thumbnails = thumbnails;
            Titles = titles;
            AdsAllowed = adsAllowed;
            AdsNote = adsNote;
            FreeTime = freeTime;
            Me = me;
            Stars = stars;
        }

        /// <summary>El nombre de tu canal.</summary>
        public string ChannelName { get; }

        /// <summary>Las categorías.</summary>
        public IReadOnlyList<MiTuboCategoryOptionView> Categories { get; }

        /// <summary>Las cartas de idea de la categoría elegida.</summary>
        public IReadOnlyList<MiTuboIdeaCardView> Ideas { get; }

        /// <summary>Corto, largo y serie.</summary>
        public IReadOnlyList<MiTuboChoiceView> Forms { get; }

        /// <summary>Con quién puede grabar la idea elegida.</summary>
        public IReadOnlyList<MiTuboCompanionView> Companions { get; }

        /// <summary>Las tres miniaturas.</summary>
        public IReadOnlyList<MiTuboChoiceView> Thumbnails { get; }

        /// <summary>Los tres títulos de la idea elegida.</summary>
        public IReadOnlyList<MiTuboChoiceView> Titles { get; }

        /// <summary>Si puede prender anuncios (edad).</summary>
        public bool AdsAllowed { get; }

        /// <summary>Por qué sí o no.</summary>
        public string AdsNote { get; }

        /// <summary>El tiempo libre que le queda.</summary>
        public int FreeTime { get; }

        /// <summary>Su cara (para la miniatura).</summary>
        public HomeMemberView Me { get; }

        /// <summary>Las combinaciones con ★ (categoría|con quién).</summary>
        public IReadOnlyList<string> Stars { get; }
    }
}

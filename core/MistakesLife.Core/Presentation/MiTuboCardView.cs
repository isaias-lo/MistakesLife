namespace MistakesLife.Core.Presentation
{
    /// <summary>Un video en la portada de MiTubo (o en la página de un video).</summary>
    public sealed class MiTuboCardView
    {
        public MiTuboCardView(string key, string title, string channel, string channelKey, string categoryId, string categoryIcon,
            string views, string when, string length, bool isShort, HomeMemberView? figure, string relation, bool isNew)
        {
            Key = key;
            Title = title;
            Channel = channel;
            ChannelKey = channelKey;
            CategoryId = categoryId;
            CategoryIcon = categoryIcon;
            Views = views;
            When = when;
            Length = length;
            IsShort = isShort;
            Figure = figure;
            Relation = relation;
            IsNew = isNew;
        }

        /// <summary>Con qué se abre, se le da me gusta o se comenta (ver <see cref="Devices.MiTuboAccount"/>).</summary>
        public string Key { get; }

        public string Title { get; }

        /// <summary>El nombre del canal.</summary>
        public string Channel { get; }

        /// <summary>Con qué se suscribe uno al canal.</summary>
        public string ChannelKey { get; }

        public string CategoryId { get; }

        /// <summary>El emoji de su categoría (la miniatura de un desconocido).</summary>
        public string CategoryIcon { get; }

        /// <summary>"1.284 vistas".</summary>
        public string Views { get; }

        /// <summary>"Hace 3 semanas".</summary>
        public string When { get; }

        /// <summary>"11:24" o "0:48".</summary>
        public string Length { get; }

        /// <summary>Si es un corto (vertical).</summary>
        public bool IsShort { get; }

        /// <summary>Si el video es de alguien de tu gente, su figura (para su foto carnet); si no, null.</summary>
        public HomeMemberView? Figure { get; }

        /// <summary>Qué es para ti quien lo subió ("Amiga", "Mamá"), o vacío.</summary>
        public string Relation { get; }

        /// <summary>Si llegó desde la última vez que abriste la app.</summary>
        public bool IsNew { get; }
    }
}

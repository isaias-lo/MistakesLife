namespace MistakesLife.Core.Presentation
{
    /// <summary>Un comentario bajo un video de MiTubo.</summary>
    public sealed class MiTuboCommentView
    {
        public MiTuboCommentView(string author, HomeMemberView? figure, string relation, string text, string when, int likes, bool isYours, bool isRude, string reply)
        {
            Author = author;
            Figure = figure;
            Relation = relation;
            Text = text;
            When = when;
            Likes = likes;
            IsYours = isYours;
            IsRude = isRude;
            Reply = reply;
        }

        /// <summary>Quién lo escribió: el nombre de alguien de tu gente o el usuario de un desconocido.</summary>
        public string Author { get; }

        /// <summary>Si es de alguien de tu gente (o tuyo), su figura para la foto carnet; si no, null.</summary>
        public HomeMemberView? Figure { get; }

        /// <summary>Qué es para ti ("Tu mamá"), o vacío.</summary>
        public string Relation { get; }

        public string Text { get; }

        public string When { get; }

        public int Likes { get; }

        /// <summary>Si es el tuyo (va arriba, marcado).</summary>
        public bool IsYours { get; }

        /// <summary>Si es desagradable.</summary>
        public bool IsRude { get; }

        /// <summary>Lo que te contestó quien subió el video, o vacío.</summary>
        public string Reply { get; }
    }
}

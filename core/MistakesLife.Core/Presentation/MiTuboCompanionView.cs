namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien de tu gente que puede salir en tu video.</summary>
    public sealed class MiTuboCompanionView
    {
        public MiTuboCompanionView(int id, string name, string relation, HomeMemberView? figure, bool willAppear)
        {
            Id = id;
            Name = name;
            Relation = relation;
            Figure = figure;
            WillAppear = willAppear;
        }

        /// <summary>Su id.</summary>
        public int Id { get; }

        /// <summary>Su nombre.</summary>
        public string Name { get; }

        /// <summary>Qué es tuyo.</summary>
        public string Relation { get; }

        /// <summary>Su cara.</summary>
        public HomeMemberView? Figure { get; }

        /// <summary>Si quiere salir (te tiene cariño suficiente).</summary>
        public bool WillAppear { get; }
    }
}

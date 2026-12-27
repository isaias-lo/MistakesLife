namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien del grupo de la familia: su nombre y qué es del jugador.</summary>
    public sealed class GroupPersonView
    {
        public GroupPersonView(int id, string name, string relation)
        {
            Id = id;
            Name = name;
            Relation = relation;
        }

        public int Id { get; }

        public string Name { get; }

        public string Relation { get; }
    }
}

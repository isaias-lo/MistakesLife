namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien a quien puedes mandarle un video por Mensajito.</summary>
    public sealed class MiTuboContactView
    {
        public MiTuboContactView(int id, string name, HomeMemberView? figure)
        {
            Id = id;
            Name = name;
            Figure = figure;
        }

        public int Id { get; }

        public string Name { get; }

        public HomeMemberView? Figure { get; }
    }
}

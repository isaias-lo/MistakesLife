namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien que trabaja en una empresa de la bolsa: su gerente general o alguien de tu gente.</summary>
    public sealed class MercadoPersonView
    {
        public MercadoPersonView(int personId, string name, string role, HomeMemberView figure)
        {
            PersonId = personId;
            Name = name;
            Role = role;
            Figure = figure;
        }

        public int PersonId { get; }

        public string Name { get; }

        /// <summary>"Gerente general" o "Tu papá trabaja aquí".</summary>
        public string Role { get; }

        /// <summary>Su figura, para la foto carnet.</summary>
        public HomeMemberView Figure { get; }
    }
}

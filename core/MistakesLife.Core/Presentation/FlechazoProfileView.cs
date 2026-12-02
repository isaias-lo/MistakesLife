using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un perfil de Flechazo como se ve en la app: lo que muestra una app de citas de verdad.</summary>
    public sealed class FlechazoProfileView
    {
        public FlechazoProfileView(int index, string name, string work, string commune, string lookingFor,
            IReadOnlyList<FlechazoInterestView> interests, HomeMemberView figure)
        {
            Index = index;
            Name = name;
            Work = work;
            Commune = commune;
            LookingFor = lookingFor;
            Interests = interests;
            Figure = figure;
        }

        /// <summary>Su número entre los perfiles de la semana (para dar me gusta o no).</summary>
        public int Index { get; }

        /// <summary>"Valentina, 27".</summary>
        public string Name { get; }

        /// <summary>En qué anda: "Contadora", "Estudia", "Busca pega"; vacío si no anda en nada de eso.</summary>
        public string Work { get; }

        /// <summary>Su comuna.</summary>
        public string Commune { get; }

        /// <summary>Qué busca: "Algo serio".</summary>
        public string LookingFor { get; }

        /// <summary>Sus gustos, con su ícono y si lo tienen en común contigo.</summary>
        public IReadOnlyList<FlechazoInterestView> Interests { get; }

        /// <summary>Su figura, para sacarle la foto (su cara, su edad, su sexo).</summary>
        public HomeMemberView Figure { get; }
    }
}

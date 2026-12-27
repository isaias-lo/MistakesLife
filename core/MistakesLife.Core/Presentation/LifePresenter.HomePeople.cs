using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La gente de tu casa al tocarla en el 3D (D16b, idea 2).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas cosas para hacer juntos caben en la ventanita; el resto está en su ficha.</summary>
        public const int HomePersonActions = 3;

        /// <summary>La persona de la casa que se tocó, o null si ya no está ahí.</summary>
        public HomePersonView? HomePerson(int personId)
        {
            Character player = Session.World.Player;
            HomeMemberView? member = Home(player).Members.FirstOrDefault(m => m.Id == personId);
            if (member == null)
            {
                return null;
            }

            string name = Text("ui.casa.persona", Session.World.GetCharacter(personId).FirstName, member.AgeInYears);
            string doing = T(DoingKey(Session.World.GetCharacter(personId), member));
            if (member.IsPlayer)
            {
                return new HomePersonView(personId, name, string.Empty, doing, null, new List<DoableActionView>(), isPlayer: true);
            }

            List<DoableActionView> actions = (PersonCard(personId)?.Actions ?? new List<DoableActionView>())
                .OrderByDescending(a => a.CanAfford)
                .Take(HomePersonActions)
                .ToList();
            return new HomePersonView(personId, name, member.Relation, doing, PersonMood(personId), actions, isPlayer: false);
        }

        /// <summary>La frase de lo que hace; quien busca pega no mira el celular porque sí.</summary>
        private static string DoingKey(Character person, HomeMemberView member)
        {
            string you = member.IsPlayer ? ".tu" : string.Empty;
            return member.Activity switch
            {
                HomeActivity.Talk => "ui.casa.haciendo.conversar" + you,
                HomeActivity.Phone when !member.IsPlayer && person.Job == null && person.WorkStatus == WorkStatus.Unemployed => "ui.casa.haciendo.buscar_pega",
                HomeActivity.Phone => "ui.casa.haciendo.celular" + you,
                HomeActivity.Cook => "ui.casa.haciendo.cocinar" + you,
                HomeActivity.WatchTv => "ui.casa.haciendo.tele" + you,
                HomeActivity.Read => "ui.casa.haciendo.leer" + you,
                HomeActivity.Study => "ui.casa.haciendo.estudiar" + you,
                HomeActivity.Play => "ui.casa.haciendo.jugar" + you,
                _ => "ui.casa.haciendo.nada" + you,
            };
        }
    }
}

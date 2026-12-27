using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu gente te muestra el camino (B3 de la barra): una amistad te invita y así conoces Tiempo libre; al cumplir la
    /// mayoría de edad tu mamá o tu papá te manda al banco y así conoces Ciudad. El presentador dice quién y qué; la
    /// pantalla recuerda, en el teléfono, cuáles ya se vieron.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Desde qué edad te invitan a salir por tu cuenta.</summary>
        public const int GuideAge = 14;

        /// <summary>La frase con que te invitan a una actividad: solo las actividades que la traen sirven para mostrarte Tiempo libre.</summary>
        private const string InviteSuffix = ".invita";

        /// <summary>
        /// Lo que toca mostrarte hoy, de a una cosa; null si ya lo viste (<paramref name="seen"/>), si hay una decisión
        /// esperando o si no hay nadie cercano que te lo diga.
        /// </summary>
        public GuideView? Guide(Func<string, bool> seen)
        {
            Character player = Session.World.Player;
            if (Phase != LifePhase.Living || Session.Pending != null)
            {
                return null;
            }

            GuideView? free = seen(BarButtonView.FreeTime) || player.AgeInYears(Session.World.Date) < GuideAge ? null : FreeTimeGuide();
            return free ?? (seen(BarButtonView.City) || !IsAdult(player) ? null : CityGuide(player));
        }

        private GuideView? FreeTimeGuide()
        {
            foreach (LeisureActivityView activity in LeisureActivities().Where(a => a.CanAfford && a.Outing != null && HasText(a.Id + InviteSuffix)))
            {
                // Te invita una amistad; si no tienes, tu pareja o alguien del curso.
                CompanionView? friend = Companions(activity.Id).Tabs.SelectMany(t => t.People)
                    .Where(p => p.Tab == "amigos" || p.Tab == "pareja" || p.Tab == "curso")
                    .OrderByDescending(p => p.Tab == "amigos").ThenByDescending(p => p.Closeness).ThenBy(p => p.Id).FirstOrDefault();
                if (friend != null)
                {
                    string name = friend.Name.Split(' ')[0];
                    return new GuideView(BarButtonView.FreeTime, friend.Id, name, T(activity.Id + InviteSuffix) + " " + T("ui.guia.tiempo_libre"),
                        Text(activity.Id + ".espera", name))
                    {
                        Plan = new LeisurePlanView(friend.Id, Text("ui.ocio.plan", activity.Label, name), T("ui.guia.te_espera"), activity),
                    };
                }
            }

            return null;
        }

        private GuideView? CityGuide(Character player)
        {
            World world = Session.World;
            foreach ((int? id, string key) in new[] { (player.MotherId, "ui.guia.tu_mama"), (player.FatherId, "ui.guia.tu_papa") })
            {
                if (Find(world, id) is Character parent && parent.IsAlive)
                {
                    // Si ya tienes cuenta (o en tu país no hay bancos), te habla de los trámites en general.
                    string about = CanOpenAccount(player) ? "banco" : "tramites";
                    return new GuideView(BarButtonView.City, parent.Id, T(key), Text("ui.guia.ciudad." + about, player.AgeInYears(world.Date)), Text("ui.guia.ciudad." + about + ".noticia", T(key)));
                }
            }

            return null;
        }

        /// <summary>Si todavía no tiene cuenta y algún banco se la abriría hoy.</summary>
        private bool CanOpenAccount(Character player) => player.Account == null && BankOffers().Any(o => o.CanOpen);
    }
}

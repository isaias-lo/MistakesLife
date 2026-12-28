#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Trabajo en una sola pantalla (D16c, parte 3, boceto A aprobado por Isaias el 27-12-2026): tu empresa (que se toca
    /// y abre todo lo que puedes hacer ahí), tu pega en 3D, la tarea del mes en un papelito, el medidor de cómo te ve tu
    /// jefa y las caras de tu equipo.
    /// </summary>
    public sealed partial class PlaceScreen
    {
        /// <summary>Alto de la hoja de Trabajo.</summary>
        private const float WorkSheet = 1010f;

        /// <summary>Caras del equipo que se ven en la pantalla que resume; todas están en el mapa.</summary>
        private const int TeamFaces = 4;

        /// <summary>Abre la ventanita de tu empresa.</summary>
        public System.Action? OpenCompany { get; set; }

        /// <summary>Abre el mapa de tu equipo.</summary>
        public System.Action? OpenTeam { get; set; }

        private void DrawWork(PlaceView place, WorkHomeView work)
        {
            LifePresenter presenter = _presenter!;
            SoftHead(work.Title);
            RectTransform company = UiFactory.Column(_top, "Empresa", 0, 0);
            company.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(38, 38, 0, 24);
            Pieces.CompanyRow(company, work.Icon, work.Company, work.Role, presenter.Text("ui.trabajo.ver_empresa"), () => Door(() => OpenCompany?.Invoke()));

            TeamView? team = work.Team;
            if (work.Task != null)
            {
                DrawTask(_body, presenter, work, _photos, StartTask);
            }
            else if (team != null && team.Tasks.Count > 0)
            {
                // El papelito se queda, ya cumplido: la pantalla no pierde su lugar para la tarea.
                Pieces.StickyNote(_body, presenter.Text("ui.trabajo.tarea"), null, string.Empty, "✓ " + presenter.Text("ui.trabajo.tarea.lista"), string.Empty);
            }

            if (team?.Boss != null && team.BossView is int view)
            {
                int boss = team.Boss.Id;
                Pieces.BossDial(_body, _photos.Of(presenter, boss), presenter.Text("ui.trabajo.como_te_ve", First(team.Boss.Name)), view, team.BossPhrase ?? string.Empty, team.NextStep,
                    LevelColor(LifeBarView.LevelOf(view)), () => TouchWorker(boss));
            }

            if (team != null && team.Colleagues.Count > 0)
            {
                Pieces.SoftSection(_body, presenter.Text("ui.trabajo.equipo"), presenter.Text("ui.trabajo.ver_equipo"), () => Door(() => OpenTeam?.Invoke()));
                RectTransform faces = Pieces.Line(_body, "Equipo");
                faces.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
                foreach (ClassmateView mate in team.Colleagues.Take(TeamFaces))
                {
                    int id = mate.Id;
                    string role = mate.Feeling ?? place.People.FirstOrDefault(p => p.Id == id)?.Role ?? mate.Bond ?? string.Empty;
                    Pieces.FaceTile(faces, _photos.Of(presenter, id), First(mate.Name), role, null, FeelingInk(mate), () => TouchWorker(id));
                }
            }
        }

        /// <summary>La tarea del mes en su papelito, con el botón para elegir cómo hacerla.</summary>
        public static void DrawTask(Transform body, LifePresenter presenter, WorkHomeView work, PeoplePhotos photos, System.Action start)
        {
            ClassmateView? boss = work.Team?.Boss;
            RectTransform note = Pieces.StickyNote(body, presenter.Text("ui.trabajo.tarea"), boss == null ? null : photos.Of(presenter, boss.Id),
                boss == null ? string.Empty : presenter.Text("ui.trabajo.tarea.te_la_dio", First(boss.Name)), work.Task!.Text, work.TaskStory);
            if (work.CanDoTask)
            {
                Pieces.SoftButton(note, presenter.Text("ui.trabajo.tarea.elegir"), true, () => start(), icon: Icons.Action("tarea"), onNote: true);
            }
        }

        /// <summary>Se pone con la tarea ahora: se abre su carta con las formas de hacerla.</summary>
        private void StartTask()
        {
            Sounds.Play(Sound.PencilTap);
            if (_presenter!.Session.StartWorkTask())
            {
                Close();
                Requested?.Invoke();
            }
        }

        /// <summary>Tocar a alguien de tu pega: la misma ventanita de Tu gente.</summary>
        private void TouchWorker(int personId)
        {
            Sounds.Play(Sound.PhotoClick);
            OpenPerson?.Invoke(personId, null, 0, null);
        }

        /// <summary>El color de cómo se siente contigo; la palabra ya lo dice, el color solo ayuda.</summary>
        public static Color FeelingInk(ClassmateView mate) =>
            mate.Feeling == null ? Theme.MutedInk : mate.FeelsGood ? Theme.Good : Theme.Bad;

        private static string First(string name) => name.Split(' ')[0];

        private static Color LevelColor(LifeBarLevel level) =>
            level == LifeBarLevel.Good ? Theme.LevelGood : level == LifeBarLevel.Middle ? Theme.LevelMiddle : Theme.LevelLow;
    }
}

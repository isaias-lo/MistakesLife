#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tocar a alguien de tu casa en el 3D (D16b, idea 2): se abre una ventanita con su cara, lo que está
    /// haciendo, cómo está contigo y dos o tres cosas para hacer juntos, sin pasar por el menú.
    /// </summary>
    public sealed partial class LifeScreen
    {
        private RectTransform? _homePerson;
        private PeoplePhotos? _homePhotos;

        private void OpenHomePerson(int personId, ActionResultView? result = null)
        {
            LifePresenter presenter = _presenter!;
            HomePersonView? person = presenter.HomePerson(personId);
            CloseHomePerson();
            if (person == null)
            {
                return;
            }

            _home.Highlight(personId);
            RectTransform layer = UiFactory.Overlay(_safe, "Ventanita de " + person.Name, Theme.PopupShade);
            _homePerson = layer;
            Button outside = layer.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(CloseHomePerson);

            // Va abajo: arriba se sigue viendo a la persona, marcada en la casa.
            RectTransform box = UiFactory.Column(layer, "Ventanita", 0, 22, Theme.Card);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 38, 44);
            box.anchorMin = Vector2.zero;
            box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.sizeDelta = new Vector2(-88f, 0f);
            box.anchoredPosition = new Vector2(0f, 60f);
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            box.GetComponent<Image>().raycastTarget = true;
            box.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            _homePhotos ??= new PeoplePhotos(transform);
            string line = person.Relation.Length > 0 ? person.Relation + " · " + person.Doing : person.Doing;
            string feeling = person.Mood == null ? string.Empty : person.Mood.Word + " · " + person.Mood.Reason;
            Pieces.PersonHead(box, _homePhotos.Of(presenter, personId), false, person.Name, line, feeling, -1f, RowTone.Normal);

            if (result != null)
            {
                Pieces.Clipping(box, result.Title, result.Text);
                Pieces.Changes(box, result.Changes.Select(c => (c.Label, c.IsGood)));
            }
            else if (!person.IsPlayer)
            {
                foreach (DoableActionView action in person.Actions)
                {
                    string id = action.Id;
                    int? with = action.PersonId;
                    Pieces.ActionRow(box, action.Title, action.Cost, null, action.Gives.Select(g => (g.Label, g.IsGood)), action.CanAfford, () =>
                    {
                        ActionResultView done = presenter.DoAction(id, with);
                        Sounds.Play(Sound.PencilTap);
                        ActionDone();
                        OpenHomePerson(personId, done);
                    }, action.FreeTimeCost);
                }

                if (person.Actions.Count == 0)
                {
                    UiFactory.Label(box, presenter.Text("ui.casa.persona.sin_acciones"), TextSize.Body, Theme.MutedInk);
                }
            }

            Pieces.Button(box, presenter.Text(person.IsPlayer ? "ui.casa.persona.ficha.tu" : "ui.casa.persona.ficha"), ButtonKind.Secondary, () =>
            {
                CloseHomePerson();
                if (person.IsPlayer)
                {
                    _profile.Show(presenter);
                }
                else
                {
                    _people.Show(presenter, personId);
                }
            });
            Pieces.Button(box, presenter.Text("ui.boton.cerrar"), ButtonKind.Secondary, CloseHomePerson);
            Moves.FadeIn(box.gameObject, 0.18f);
        }

        private void CloseHomePerson()
        {
            if (_homePerson == null)
            {
                return;
            }

            GameObject old = _homePerson.gameObject;
            _homePerson = null;
            old.SetActive(false);
            _home.Highlight(null);
            if (Application.isPlaying)
            {
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>Toca a la primera persona de la casa que no eres tú (o a ti, si vives solo), para las capturas.</summary>
        public void OpenHomePersonForCapture()
        {
            HomeMemberView[] members = _presenter!.Snapshot().Home.Members.ToArray();
            OpenHomePerson((members.FirstOrDefault(m => !m.IsPlayer) ?? members[0]).Id);
        }
    }
}

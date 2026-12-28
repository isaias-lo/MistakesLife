#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las ventanitas de Tu gente (D16c): la de una persona, con todo lo que pueden hacer juntos (Isaias, 27-12-2026:
    /// "si presionas a una persona, también puede haber más interacciones"), y la de un lugar, para elegir con quién ir.
    /// Lo que pasó se cuenta ahí mismo, con la foto 3D del lugar.
    /// </summary>
    public sealed partial class PeopleScreen
    {
        /// <summary>Cuántas cosas para hacer se ven antes de "Más cosas para hacer".</summary>
        private const int DeedsShown = 4;

        /// <summary>Cuántas personas se ofrecen de entrada para una salida.</summary>
        private const int GuestsShown = 4;

        /// <summary>Alto de la foto grande de una ventanita.</summary>
        private const float SheetPhoto = 520f;

        /// <summary>La foto al elegir con quién vas: más baja, para que el botón de ir se vea sin deslizar.</summary>
        private const float OutingPhotoHeight = 430f;

        private RectTransform? _sheet;

        // ─── Una persona ───

        /// <summary>Abre la ventanita de alguien; con <paramref name="result"/>, contando lo que recién hicieron.</summary>
        private void OpenPerson(int personId, bool all = false, ActionResultView? result = null, YearPhotoView? photo = null)
        {
            LifePresenter presenter = _presenter!;
            PersonSheetView? sheet = presenter.PersonSheet(personId);
            if (sheet == null)
            {
                return;
            }

            PersonRowView person = sheet.Card.Person;
            RectTransform body = NewSheet("Ventanita de " + person.Name, result == null && !all);
            RectTransform head = Row(body, "Quién es", 30);
            Pieces.FaceShape(head, _photos.Of(presenter, personId), 232f, null, round: false);
            RectTransform who = Column(head, "Nombre", 8);
            UiFactory.Label(who, person.Name, TextSize.BigTitle, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            UiFactory.Label(who, sheet.Card.Subtitle, TextSize.Body, Theme.MutedInk);
            if (person.IsAlive && person.Closeness > 0)
            {
                Pieces.Meter(who, person.Closeness / 100f, Tone(person));
            }

            // El motivo no se repite si ya sale abajo, en "Lo último que vivieron", ni tapa lo que recién hicieron.
            bool tellsWhy = sheet.Mood != null && result == null && (sheet.Last == null || !sheet.Mood.Reason.StartsWith(sheet.Last.Text, System.StringComparison.Ordinal));
            string feeling = !person.IsAlive ? person.Life : sheet.Mood == null ? Capitalized(person.Feeling) : tellsWhy ? sheet.Mood.Word + " · " + sheet.Mood.Reason : sheet.Mood.Word;
            UiFactory.Label(who, feeling, TextSize.Body, person.IsAlive ? MoodInk(person) : Theme.MutedInk, TMPro.FontStyles.Bold);
            Pieces.RoundButton(head, "×", "Cerrar", Theme.Option, CloseSheet);

            if (result != null)
            {
                Result(body, result, photo);
            }
            else if (sheet.Last != null)
            {
                Pieces.Memory(body, sheet.LastPhoto != null ? PlacePhotos.Get(sheet.LastPhoto) : null,
                    presenter.Text("ui.gente.ultimo") + " " + sheet.Last.When, sheet.Last.Text);
            }

            if (result == null && _outside?.First is string first && _outside.OnFirst is System.Action begin)
            {
                Pieces.SoftButton(body, first, true, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    CloseSheet();
                    begin();
                }, _outside.FreeTime);
            }

            Deeds(body, sheet, all, result != null);

            RectTransform doors = Row(body, "Más de esta persona", 20);
            if (OpenChat != null && presenter.Chats().Any(c => c.OtherId == personId))
            {
                Pieces.SoftButton(doors, presenter.Text("ui.gente.escribir"), false, () =>
                {
                    CloseSheet();
                    OpenChat(personId);
                }, icon: Icons.Phone);
            }

            Pieces.SoftButton(doors, presenter.Text("ui.gente.ver_ficha"), false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                System.Action back = _page;
                CloseSheet();
                if (_outside != null || !IsOpen)
                {
                    // Desde otra pantalla: la ficha se abre encima y al volver se queda en esa pantalla.
                    Show(presenter, personId);
                    return;
                }

                if (presenter.PersonCard(personId) is PersonCardView card)
                {
                    _backFromCard = back;
                    DrawCard(card, null);
                }
            }, icon: Icons.Folder);
        }

        /// <summary>Qué pueden hacer: primero lo que te alcanza; el resto detrás de "Más cosas para hacer".</summary>
        private void Deeds(RectTransform body, PersonSheetView sheet, bool all, bool after)
        {
            LifePresenter presenter = _presenter!;
            int personId = sheet.Card.Person.Id;
            IReadOnlyList<DoableActionView> actions = sheet.Actions;
            if (actions.Count == 0 && sheet.Card.Requests.Count == 0)
            {
                return;
            }

            if (after && !all)
            {
                // Recién hicieron algo: manda lo que pasó, y seguir queda a un toque.
                Pieces.SoftButton(body, presenter.Text("ui.gente.mas_opciones", actions.Count + sheet.Card.Requests.Count), true, () => More(personId));
                return;
            }

            Pieces.SoftSection(body, presenter.Text("ui.gente.hacer.titulo"));
            foreach (DoableActionView action in all ? actions : actions.Take(DeedsShown))
            {
                DoableActionView chosen = action;
                Pieces.DeedRow(body, Icons.Action(action.Icon), action.Title, action.FreeTimeCost, action.Price,
                    action.Gives.Select(g => (g.Label, g.IsGood)), action.CanAfford ? null : action.Blocked ?? presenter.Text("ui.gente.no_alcanza"),
                    () => Do(chosen.Id, personId));
            }

            int hidden = actions.Count - DeedsShown + sheet.Card.Requests.Count;
            if (!all && hidden > 0)
            {
                Pieces.SoftButton(body, presenter.Text("ui.gente.mas_opciones", hidden), true, () => More(personId));
                return;
            }

            if (sheet.Card.Requests.Count == 0)
            {
                return;
            }

            // Lo que se le puede proponer abre un momento: el tiempo se detiene y se ve dónde pasa.
            Pieces.SoftSection(body, presenter.Text("ui.gente.pedir.titulo"));
            foreach (ActionView request in sheet.Card.Requests)
            {
                string eventId = request.EventId;
                Pieces.SoftButton(body, request.Label, false, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId, personId))
                    {
                        System.Action? leave = _outside?.Requested;
                        CloseSheet();
                        Close();
                        leave?.Invoke();
                        Changed?.Invoke();
                    }
                }, icon: Icons.Action(request.Icon ?? string.Empty));
            }
        }

        private void More(int personId)
        {
            Sounds.Play(Sound.PageTurn);
            OpenPerson(personId, all: true);
        }

        /// <summary>Hace algo con alguien (o a solas) y muestra lo que pasó en su ventanita, con la foto del lugar.</summary>
        private void Do(string actionId, int? personId)
        {
            LifePresenter presenter = _presenter!;
            // La foto se pide antes: así salen como estaban en ese momento.
            YearPhotoView? photo = presenter.OutingPhoto(actionId, personId);
            ActionResultView result = presenter.DoAction(actionId, personId);
            Sounds.Play(Sound.PencilTap);
            Changed?.Invoke();
            _page();
            if (personId.HasValue)
            {
                OpenPerson(personId.Value, result: result, photo: photo);
                return;
            }

            RectTransform body = NewSheet("Lo que pasó", false);
            Result(body, result, photo);
            Pieces.SoftButton(body, presenter.Text("ui.boton.cerrar"), true, CloseSheet);
        }

        /// <summary>Lo que pasó: el lugar en 3D con ustedes, qué fue y lo que cambió.</summary>
        private void Result(RectTransform body, ActionResultView result, YearPhotoView? photo)
        {
            if (photo != null)
            {
                Pieces.WideShot(body, PlacePhotos.Get(photo), SheetPhoto);
            }

            RectTransform text = Column(body, "Lo que pasó", 16);
            UiFactory.Label(text, result.Title + " · " + result.DateLabel, TextSize.Note, Theme.MutedInk, TMPro.FontStyles.Bold);
            UiFactory.Label(text, result.Text, TextSize.Emphasis, Theme.Ink);
            Pieces.EffectChips(text, result.Changes.Select(c => (c.Label, c.IsGood)), SheetChips);
            if (result.TiredNote != null)
            {
                UiFactory.Label(text, result.TiredNote, TextSize.Note, Theme.YoursInk);
            }
        }

        /// <summary>Ancho de una ventanita para las fichas de lo que cambió.</summary>
        private const float SheetChips = 960f;

        // ─── Un lugar ───

        /// <summary>
        /// Abre la ventanita de un lugar sin pasar por Tu gente (desde Tiempo libre): la misma foto en 3D y los mismos
        /// invitados, sobre la pantalla principal.
        /// </summary>
        public void ShowOuting(LifePresenter presenter, OutingOfferView outing, int? guest)
        {
            _presenter = presenter;
            _outside = null;
            if (!IsOpen)
            {
                _page = () => { };
            }

            OpenOuting(outing, guest, false);
        }

        /// <summary>La cara de alguien, para mostrarla fuera de Tu gente (los planes de Tiempo libre).</summary>
        public Texture? FaceOf(LifePresenter presenter, int personId) => _photos.Of(presenter, personId);

        /// <summary>Un lugar: su foto (contigo y con quien elijas), con quién quieres ir y el botón para ir.</summary>
        private void OpenOuting(OutingOfferView outing, int? guest, bool alone)
        {
            LifePresenter presenter = _presenter!;
            CompanionsView companions = presenter.Companions(outing.ActivityId);
            List<CompanionView> everyone = companions.Tabs.SelectMany(t => t.People).ToList();
            CompanionView? chosen = guest.HasValue ? everyone.FirstOrDefault(c => c.Id == guest.Value) : null;
            RectTransform body = NewSheet("Ventanita de " + outing.Place, guest == null && !alone);

            RectTransform head = Row(body, "Lugar", 26);
            RectTransform title = Column(head, "Nombre", 4);
            UiFactory.Label(title, outing.Place, TextSize.BigTitle, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            UiFactory.Label(title, outing.Title, TextSize.Body, Theme.MutedInk);
            Pieces.RoundButton(head, "×", "Cerrar", Theme.Option, CloseSheet);

            // La foto cambia al elegir: ahí están tú y esa persona.
            Pieces.WideShot(body, PlacePhotos.Get(presenter.OutingPhoto(outing.ActivityId, chosen?.Id) ?? outing.Photo), OutingPhotoHeight);

            Pieces.SoftSection(body, presenter.Text("ui.gente.salir.con_quien"));
            List<CompanionView> shown = companions.Suggested.Concat(everyone.OrderByDescending(c => c.Closeness)).GroupBy(c => c.Id).Select(g => g.First()).Take(GuestsShown).ToList();
            if (chosen != null && shown.All(c => c.Id != chosen.Id))
            {
                shown[shown.Count - 1] = chosen;
            }

            RectTransform faces = Row(body, "Con quién", 12);
            faces.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            foreach (CompanionView person in shown)
            {
                int id = person.Id;
                bool on = chosen != null && chosen.Id == id;
                Pieces.FaceTile(faces, _photos.Of(presenter, id), First(person.Name), on ? "✓ " + person.Feeling : person.Feeling, on ? Theme.Accent : Theme.Rule,
                    on ? Theme.YoursInk : Theme.MutedInk, () =>
                    {
                        Sounds.Play(Sound.PhotoClick);
                        OpenOuting(outing, id, false);
                    });
            }

            if (companions.Alone != null)
            {
                Pieces.FaceTile(faces, _photos.Of(presenter, presenter.Session.World.Player.Id), companions.Alone, alone ? "✓" : string.Empty, alone ? Theme.Accent : Theme.Rule, Theme.YoursInk, () =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    OpenOuting(outing, null, true);
                });
            }

            if (everyone.Count > shown.Count)
            {
                Pieces.SoftButton(body, presenter.Text("ui.gente.salir.otra"), false, () =>
                {
                    // Buscar por nombre y por grupo ya lo hace el mapa del barrio, con este lugar elegido.
                    Sounds.Play(Sound.PageTurn);
                    CloseSheet();
                    OpenPlace?.Invoke(outing.PlaceId, outing.ActivityId);
                });
            }

            if (!outing.CanAfford)
            {
                UiFactory.Label(body, presenter.Text("ui.gente.no_alcanza"), TextSize.Body, Theme.Bad, TMPro.FontStyles.Bold);
                return;
            }

            if (chosen != null || alone)
            {
                Pieces.SoftButton(body, chosen != null ? presenter.Text("ui.gente.salir.ir_con", First(chosen.Name)) : outing.Title, true,
                    () => Do(outing.ActivityId, chosen?.Id), outing.FreeTimeCost, outing.Price, Icons.Action("salida"));
            }
        }

        // ─── La ventanita ───

        private RectTransform NewSheet(string name, bool fresh)
        {
            CloseSheet();
            _sheet = Pieces.HalfSheet(_parent, name, CloseSheet, out RectTransform body);
            if (fresh)
            {
                Moves.FadeIn(_sheet.gameObject, 0.18f);
            }

            return body;
        }

        private void CloseSheet()
        {
            if (_sheet == null)
            {
                return;
            }

            GameObject old = _sheet.gameObject;
            _sheet = null;
            old.SetActive(false);
            if (Application.isPlaying)
            {
                Object.Destroy(old);
            }
            else
            {
                Object.DestroyImmediate(old);
            }
        }

        private static RectTransform Row(Transform parent, string name, int spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        private static RectTransform Column(Transform parent, string name, int spacing)
        {
            RectTransform column = UiFactory.Column(parent, name, 0, spacing);
            LayoutElement size = column.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            return column;
        }
    }
}

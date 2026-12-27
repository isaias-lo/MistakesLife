#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Estudios en una sola pantalla (D16c, parte 2, boceto A aprobado por Isaias el 27-12-2026): tu sala en 3D, la
    /// tarjeta con lo que conviene estudiar y con quién, y tus notas. Sin carteles sobre la gente: tocar a alguien
    /// abre la misma ventanita de Tu gente, con "Estudiar con..." primero, para que en todo el juego sea el mismo gesto.
    /// </summary>
    public sealed partial class PlaceScreen
    {
        /// <summary>Alto de la hoja de Estudios: caben la tarjeta y tus notas; la sala usa todo lo demás.</summary>
        private const float StudiesSheet = 960f;

        /// <summary>El ramo de la tarjeta, si tocaste una nota; null: el que conviene ahora.</summary>
        private string? _subject;

        /// <summary>Con quién estudiar: el lugar en la lista de la tarjeta.</summary>
        private int _partner;

        private RectTransform? _moreSheet;

        /// <summary>Abre la ventanita de esa persona; con texto, costo y acción, el botón de estudiar va primero.</summary>
        public System.Action<int, string?, int, System.Action?>? OpenPerson { get; set; }

        /// <summary>Empieza a estudiar ese ramo con esa persona.</summary>
        public System.Action<string, StudyPartnerView>? StartStudy { get; set; }

        /// <summary>Abre lo que se pasa en ese ramo, para leerlo antes de las preguntas.</summary>
        public System.Action<string>? ReadSubject { get; set; }

        /// <summary>Abre "Tu tiempo libre".</summary>
        public System.Action? OpenFreeTime { get; set; }

        /// <summary>Si este lugar deja la barra de grupos a la vista.</summary>
        public bool KeepsBar => _barRoom > 0f;

        private void DrawStudies(PlaceView place, StudiesHomeView home)
        {
            LifePresenter presenter = _presenter!;
            FreeTimeView? free = home.FreeTime;
            Pieces.SoftTop(_top, home.Title, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            }, free == null ? null : presenter.Text("ui.gente.mes", free.Left, presenter.Text("ui.mes." + presenter.Session.World.Date.Month)), OpenFreeTime == null ? (UnityEngine.Events.UnityAction?)null : () =>
            {
                Sounds.Play(Sound.PageTurn);
                OpenFreeTime();
            });
            _follow.Follow(new List<(string Id, RectTransform Tag)>());
            UiFactory.Clear(_tags);

            if (home.Focus != null)
            {
                FocusCard(home.Focus);
            }

            if (home.HasReport)
            {
                Pieces.SoftSection(_body, presenter.Text("ui.lugar.libreta"), presenter.Text("ui.sala.ver_todo"), () => Door(() => OpenNotebook?.Invoke()));
                if (home.Grades.Count > 0)
                {
                    RectTransform grades = Pieces.Line(_body, "Notas");
                    grades.GetComponent<HorizontalLayoutGroup>().spacing = 18;
                    grades.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                    foreach (SubjectGradesView grade in home.Grades)
                    {
                        string? id = grade.SubjectId;
                        Pieces.GradeTile(grades, grade.Average, grade.Name, grade.Failing, presenter.Text("ui.notas.rojo.palabra"), () => TouchGrade(id));
                    }
                }
            }

            RectTransform doors = Pieces.Line(_body, "Más de Estudios");
            doors.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            Pieces.SoftButton(doors, presenter.Text("ui.sala.curso"), false, () => Door(() => OpenList?.Invoke("estudios")), icon: Icons.People);
            Pieces.SoftButton(doors, presenter.Text("ui.sala.mas"), false, () => Door(OpenMore), icon: Icons.Studies);
        }

        /// <summary>Qué estudiar ahora: el ramo, cuánto lo dominas, con quién y el botón para empezar.</summary>
        private void FocusCard(StudyFocusView focus)
        {
            LifePresenter presenter = _presenter!;
            RectTransform card = Pieces.SoftCard(_body, "Qué estudiar", 20);
            Pieces.TagLine(card, focus.When, focus.Name, focus.IsTest);
            UiFactory.Label(card, focus.Title, TextSize.Title, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            Pieces.BarLine(card, focus.Mastery / 100f, focus.MasteryLabel,
                focus.Level == LifeBarLevel.Good ? Theme.LevelGood : focus.Level == LifeBarLevel.Middle ? Theme.LevelMiddle : Theme.LevelLow);
            if (focus.Blocked != null)
            {
                UiFactory.Label(card, focus.Blocked, TextSize.Body, Theme.MutedInk, TMPro.FontStyles.Bold);
                return;
            }

            Pieces.SoftSection(card, presenter.Text("ui.sala.con_quien"), presenter.Text("ui.sala.leer"), () => Door(() => ReadSubject?.Invoke(focus.SubjectId)));
            _partner = Mathf.Clamp(_partner, 0, focus.Partners.Count - 1);
            RectTransform faces = Pieces.Line(card, "Con quién");
            faces.GetComponent<HorizontalLayoutGroup>().spacing = 18;
            faces.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            for (int i = 0; i < focus.Partners.Count; i++)
            {
                StudyPartnerView partner = focus.Partners[i];
                int index = i;
                int? face = partner.PersonId ?? (partner.Teacher ? _place!.Lead?.Id : presenter.Session.World.Player.Id);
                Pieces.PickTile(faces, face.HasValue ? _photos.Of(presenter, face.Value) : null, ShortName(partner), i == _partner, () =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    _partner = index;
                    Redraw();
                });
            }

            StudyPartnerView with = focus.Partners[_partner];
            Pieces.SoftButton(card, with.PersonId.HasValue || with.Teacher ? presenter.Text("ui.sala.estudiar_con", ShortName(with)) : presenter.Text("ui.sala.estudiar"), true,
                () => Door(() => StartStudy?.Invoke(focus.SubjectId, with)), focus.FreeTimeCost);
        }

        /// <summary>El nombre que cabe bajo la cara; quien te hace clases va con el nombre de la sala ("Profe Carolina").</summary>
        private string ShortName(StudyPartnerView partner) => partner.Teacher && _place?.Lead != null ? _place.Lead.Tag : partner.Name;

        /// <summary>Tocar una nota trae ese ramo a la tarjeta; si no se estudia con preguntas, abre la libreta.</summary>
        private void TouchGrade(string? subjectId)
        {
            Sounds.Play(Sound.PencilTap);
            if (subjectId == null || _presenter!.StudiesHome(subjectId)?.Focus?.SubjectId != subjectId)
            {
                OpenNotebook?.Invoke();
                return;
            }

            _subject = subjectId;
            _partner = 0;
            Redraw();
        }

        /// <summary>Tocar a alguien de la sala: su ventanita, con estudiar primero si puede estudiar contigo.</summary>
        private void TouchClassmate(int personId)
        {
            Sounds.Play(Sound.PhotoClick);
            LifePresenter presenter = _presenter!;
            StudyFocusView? focus = presenter.StudiesHome(_subject)?.Focus;
            bool lead = _place?.Lead?.Id == personId;
            StudyPartnerView? partner = focus == null || focus.Blocked != null ? null : focus.Partners.FirstOrDefault(p => lead ? p.Teacher : p.PersonId == personId);
            if (partner == null)
            {
                OpenPerson?.Invoke(personId, null, 0, null);
                return;
            }

            OpenPerson?.Invoke(personId, presenter.Text("ui.sala.estudiar_ramo", focus!.Name), focus.FreeTimeCost, () => StartStudy?.Invoke(focus.SubjectId, partner));
        }

        /// <summary>Lo demás de Estudios en una ventanita: otro ramo, lo que decides tú y otras cosas para hacer.</summary>
        private void OpenMore()
        {
            LifePresenter presenter = _presenter!;
            CloseMore();
            _moreSheet = Pieces.HalfSheet(_parent, "Más de Estudios", CloseMore, out RectTransform body);
            if (presenter.StudySubjects().Count > 0)
            {
                Pieces.SoftButton(body, presenter.Text("ui.sala.otro_ramo"), true, () => Leave(() => OpenStudy?.Invoke()));
            }

            if (presenter.FreeTime() != null && presenter.Actions("estudios").Count > 0)
            {
                Pieces.SoftButton(body, presenter.Text("ui.lugar.mas_acciones"), false, () => Leave(() => OpenOthers?.Invoke("estudios")));
            }

            IReadOnlyList<ActionView> decisions = presenter.StudyActions();
            if (decisions.Count > 0)
            {
                Pieces.SoftSection(body, presenter.Text("ui.estudio.decides_tu"));
                foreach (ActionView action in decisions)
                {
                    string eventId = action.EventId;
                    Pieces.SoftButton(body, action.Label, false, () => Leave(() =>
                    {
                        if (presenter.Session.Request(eventId))
                        {
                            Close();
                            Requested?.Invoke();
                        }
                    }));
                }
            }

            Moves.FadeIn(_moreSheet.gameObject, 0.18f);
        }

        /// <summary>Abre "Más" para las capturas.</summary>
        public void OpenMoreForCapture() => OpenMore();

        private void Leave(System.Action then)
        {
            Sounds.Play(Sound.PageTurn);
            CloseMore();
            then();
        }

        private void CloseMore()
        {
            if (_moreSheet == null)
            {
                return;
            }

            GameObject old = _moreSheet.gameObject;
            _moreSheet = null;
            old.SetActive(false);
            Object.Destroy(old);
        }
    }
}

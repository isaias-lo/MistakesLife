#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu embarazo" y "Buscar un hijo" en Salud (D8-5c, bocetos B, C y E aprobados por Isaias el 21-12-2026, ideas
    /// 81 y 83: https://claude.ai/artifact/G6WrpncwrGbdx63aWYLEUK). Solo dibuja lo que da el núcleo (LifePresenter.Fertility).
    /// </summary>
    public sealed partial class HealthScreen
    {
        /// <summary>Alto de la ecografía: 4:3, para que se vea entera.</summary>
        private const int ScanPhoto = 720;

        // El camino por el que se está preguntando "¿empiezan?" (vacío si no se pregunta).
        private string _askingPath = string.Empty;

        private void DrawFertility(LifePresenter presenter, FertilityView view)
        {
            Pieces.TopBar(_top, view.Title, Back);
            if (view.Pregnant)
            {
                DrawPregnancy(presenter, view);
            }
            else if (view.Couple.Count > 0)
            {
                DrawSearch(presenter, view);
            }

            if (view.Frozen.Length > 0 && !_askingQuit && _askingPath.Length == 0)
            {
                Pieces.Section(_body, presenter.Text("ui.fertilidad.congelados"));
                Pieces.Record(_body, view.Frozen, new List<string> { presenter.Text("ui.fertilidad.congelados.nota") }, string.Empty);
            }
        }

        /// <summary>
        /// El embarazo (boceto E): la ecografía del mes, que va creciendo; lo que dijo la matrona; los nueve meses
        /// con el de hoy marcado; los dos con su cara; y la pieza que preparan, en 3D.
        /// </summary>
        private void DrawPregnancy(LifePresenter presenter, FertilityView view)
        {
            if (view.Scan.Length > 0 && Resources.Load<Texture2D>(view.Scan) is Texture2D scan)
            {
                Pieces.CaptionPhoto(_body, scan, view.ScanCaption, ScanPhoto);
            }

            Pieces.Record(_body, view.NoteTitle, new List<string> { view.Note }, string.Empty);
            Pieces.Section(_body, presenter.Text("ui.fertilidad.mes_a_mes"), view.Summary);
            Pieces.PregnancyMonths(_body, view.Months.Select(m => (m.Icon, m.Title, m.Word, m.Done, m.Now)).ToList());
            DrawCouple(presenter, view);

            if (view.RoomModel.Length > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.fertilidad.pieza"));
                _photos ??= new HousingPhotos(_studioOwner, RoomView);
                Pieces.CaptionPhoto(_body, _photos.Get(view.RoomModel, "vivienda.casa", "media"), view.RoomCaption, PlacePhoto);
            }
        }

        /// <summary>
        /// Buscar un hijo (bocetos B y C): los dos lado a lado con lo que pesa y lo que está bien, lo que dijo su
        /// médica o lo que sigue, el tratamiento en curso y los caminos como cajas que se comparan.
        /// </summary>
        private void DrawSearch(LifePresenter presenter, FertilityView view)
        {
            FertilityPathView? asked = view.Paths.FirstOrDefault(p => p.Id == _askingPath);
            if (asked != null)
            {
                DrawPathQuestion(presenter, asked);
                return;
            }

            if (_askingQuit && view.TreatmentTitle.Length > 0)
            {
                DrawStopQuestion(presenter);
                return;
            }

            UiFactory.Label(_body, view.Summary, TextSize.Emphasis, Theme.Ink, TMPro.FontStyles.Bold);
            if (view.TreatmentTitle.Length > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.fertilidad.tratamiento"));
                RectTransform paper = Pieces.Record(_body, view.TreatmentTitle, view.TreatmentLines, string.Empty);
                Pieces.ReceiptStamp(paper, view.TreatmentStamp, bad: false);
            }

            DrawCouple(presenter, view);
            Pieces.Record(_body, view.NoteTitle, new List<string> { view.Note }, string.Empty);
            if (view.CanAskExams)
            {
                Pieces.WithFreeTime(Pieces.Button(_body, presenter.Text("ui.fertilidad.pedir_examenes"), ButtonKind.Primary, () =>
                {
                    presenter.AskFertilityExams();
                    Sounds.Play(Sound.Stamp);
                    Changed?.Invoke();
                    Redraw();
                }), 1);
            }
            else if (view.AskExamsNote.Length > 0)
            {
                UiFactory.Label(_body, view.AskExamsNote, TextSize.Body, Theme.MutedInk);
            }

            if (view.Paths.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.fertilidad.caminos"));
                UiFactory.Label(_body, presenter.Text("ui.fertilidad.caminos.nota"), TextSize.Note, Theme.MutedInk);
            }

            foreach (FertilityPathView path in view.Paths)
            {
                string id = path.Id;
                RectTransform card = Pieces.OptionCard(_body, path.Title, path.Price, null, new[] { path.Odds },
                    path.CanChoose ? new[] { path.Wait } : new[] { path.Wait, path.Why }, path.CanChoose ? presenter.Text("ui.fertilidad.elegir_camino") : null,
                    path.CanChoose ? () =>
                    {
                        _askingPath = id;
                        Redraw();
                    } : (UnityEngine.Events.UnityAction?)null, path.Icon, path.Detail);
                if (path.Recommended)
                {
                    Pieces.MarkYours(card);
                }

                // El que no se puede no se apaga: queda sin botón y dice por qué, y así se lee bien para comparar.
            }

            if (view.TreatmentTitle.Length > 0)
            {
                Pieces.Button(_body, presenter.Text("ui.fertilidad.dejar"), ButtonKind.Secondary, () =>
                {
                    _askingQuit = true;
                    Redraw();
                });
            }
        }

        /// <summary>Los dos, cada uno con su cara y, si buscan, lo que pesa (▲) y lo que está bien (✓).</summary>
        private void DrawCouple(LifePresenter presenter, FertilityView view)
        {
            Pieces.Section(_body, presenter.Text("ui.fertilidad.los_dos"));
            foreach (FertilityPersonView person in view.Couple)
            {
                Pieces.PersonRow(_body, People.Of(presenter, person.PersonId), false, person.Name, person.Line, -1f, RowTone.Normal, null);
                if (person.Causes.Count > 0)
                {
                    Pieces.CauseList(_body, person.Causes.Select(c => (c.Text, c.Active)).ToList());
                }
            }
        }

        /// <summary>Antes de pagar un intento: cuánto es y qué pasa si no resulta.</summary>
        private void DrawPathQuestion(LifePresenter presenter, FertilityPathView path)
        {
            string note = path.Free ? presenter.Text("ui.fertilidad.empezar.gratis") : presenter.Text("ui.fertilidad.empezar.nota", path.Price);
            Pieces.Record(_body, presenter.Text("ui.fertilidad.empezar.pregunta"), new List<string> { path.Title, path.Odds, note }, string.Empty);
            Pieces.Button(_body, presenter.Text("ui.fertilidad.empezar.si"), ButtonKind.Primary, () =>
            {
                presenter.StartFertilityTreatment(path.Id);
                _askingPath = string.Empty;
                Sounds.Play(Sound.Stamp);
                Changed?.Invoke();
                Redraw();
            });
            Pieces.Button(_body, presenter.Text("ui.fertilidad.empezar.no"), ButtonKind.Secondary, () =>
            {
                _askingPath = string.Empty;
                Redraw();
            });
        }

        /// <summary>La pregunta antes de dejar el tratamiento: lo que pasa, y seguir es lo que se destaca.</summary>
        private void DrawStopQuestion(LifePresenter presenter)
        {
            Pieces.Record(_body, presenter.Text("ui.fertilidad.dejar.pregunta"), new List<string> { presenter.Text("ui.fertilidad.dejar.nota") }, string.Empty);
            Pieces.Button(_body, presenter.Text("ui.fertilidad.dejar.no"), ButtonKind.Primary, () =>
            {
                _askingQuit = false;
                Redraw();
            });
            Pieces.Button(_body, presenter.Text("ui.fertilidad.dejar.si"), ButtonKind.Urgent, () =>
            {
                presenter.StopFertilityTreatment();
                _askingQuit = false;
                Sounds.Play(Sound.PageTurn);
                Changed?.Invoke();
                Redraw();
            });
        }
    }
}

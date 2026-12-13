#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El juicio con el banco (D8-E2c-2, bocetos aprobados por Isaias el 10-12-2026). Va dentro de
    /// la carta del momento, debajo del titular:
    /// la audiencia con la cara de quien juzga y su pregunta, "Tus pruebas" como fichas ✓/× (idea 51)
    /// y tres cajas para defenderte (con abogado y su precio, solo, aceptar lo del banco);
    /// la sentencia como un papel con su rol y su mes, lo que te devuelven o lo que devuelves, la
    /// firma a mano de quien juzga y el timbre Ganaste o Perdiste que cae una sola vez (idea 52).
    /// Solo dibuja lo que dan LifePresenter.FraudHearing() y FraudVerdict().
    /// </summary>
    public sealed partial class LifeScreen
    {
        private PeoplePhotos? _courtPhotos;

        /// <summary>Si el momento es la audiencia o la sentencia del juicio, la dibuja con sus opciones y devuelve true.</summary>
        private bool DrawCourtBlocks(RectTransform card, LifePresenter presenter, EventView pending)
        {
            if (presenter.FraudHearing() is CourtHearingView hearing)
            {
                DrawCourtHearing(card, presenter, pending, hearing);
                return true;
            }

            if (presenter.FraudVerdict() is CourtVerdictView verdict)
            {
                DrawCourtVerdict(card, presenter, pending, verdict);
                return true;
            }

            return false;
        }

        /// <summary>La audiencia: quien juzga con su cara, lo que pregunta, tus pruebas y cómo te defiendes.</summary>
        private void DrawCourtHearing(RectTransform card, LifePresenter presenter, EventView pending, CourtHearingView hearing)
        {
            _courtPhotos ??= new PeoplePhotos(transform);
            Texture? face = hearing.JudgeId.HasValue ? _courtPhotos.Of(presenter, hearing.JudgeId.Value) : null;
            Pieces.PersonHead(card, face, false, hearing.Judge, hearing.Court, string.Empty, -1f, RowTone.Normal, "⚖");
            UiFactory.Label(card, hearing.JudgeSays, TextSize.Emphasis, Theme.Ink, FontStyles.Italic);
            UiFactory.Label(card, hearing.AtStake, TextSize.Body, Theme.MutedInk);

            if (hearing.Evidence.Count > 0)
            {
                UiFactory.Label(card, presenter.Text("ui.noche.juicio.tus_pruebas"), TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
                Pieces.AbilityChips(card, hearing.Evidence.Select(c => (c.Text, c.Done ? 0 : 1)).ToList());
            }

            UiFactory.Label(card, presenter.Text("ui.noche.juicio.como_te_defiendes"), TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
            int order = 0;
            foreach (CourtOptionView choice in hearing.Options)
            {
                int option = choice.Position;
                RectTransform box = Pieces.OptionCard(card, choice.Title, choice.Price, null, new List<string>(), new List<string>(),
                    presenter.Text("ui.noche.juicio.elegir"), () => ChooseNight(pending, option),
                    choice.Icon.Length > 0 ? choice.Icon : null, choice.Note);
                Moves.FadeIn(box.gameObject, 0.25f, 0.06f * order++);
            }
        }

        /// <summary>La sentencia: el papel con su rol y su mes, lo que queda, la firma y el timbre que cae una vez.</summary>
        private void DrawCourtVerdict(RectTransform card, LifePresenter presenter, EventView pending, CourtVerdictView verdict)
        {
            RectTransform paper = Pieces.Receipt(card, presenter.Text("ui.noche.sentencia.titulo"), verdict.Heading,
                verdict.Lines.Select(l => (l.Text, l.Amount, l.Good, (UnityEngine.Events.UnityAction?)null)).ToList(), null, null);
            UiFactory.Label(paper, verdict.Reason, TextSize.Body, Theme.PaperInk);
            Pieces.SignatureLine(paper, new List<IReadOnlyList<(float X, float Y)>>(), verdict.Signature, verdict.SignatureRole);
            RectTransform stamp = Pieces.ReceiptStamp(paper, verdict.Stamp, !verdict.Won, true);
            Moves.StampHit(stamp, 0.5f);
            Sounds.Play(Sound.Stamp);

            int option = verdict.Position;
            Pieces.Button(card, presenter.Text("ui.noche.sentencia.leida"), ButtonKind.Primary, () => ChooseNight(pending, option));
        }
    }
}

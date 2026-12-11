#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Los momentos de la noche con su pantalla propia (D8-E2c, bocetos aprobados por Isaias el
    /// 10-12-2026). Van dentro de la carta del momento, debajo del titular:
    /// la vuelta como cajas que se comparan (precio, a favor y en contra) con "Volver así";
    /// el robo con los pasos de cada opción (bloquear, poner la denuncia) como fichas ✓/×;
    /// el seguro del celular como recibo con su timbre Cubierto o Rechazado;
    /// y lo que hicieron con tu celular como avisos con el logo de cada app (idea 54), con lo que
    /// dice la ley y lo que va a mirar el banco. Solo dibuja lo que da LifePresenter.NightCard().
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>
        /// Si el momento es de la noche, dibuja sus bloques. Devuelve true si ya dibujó las opciones
        /// (la vuelta y el robo las dibujan a su manera); si no, la carta pone sus botones de siempre.
        /// </summary>
        private bool DrawNightBlocks(RectTransform card, LifePresenter presenter, EventView pending)
        {
            // D8-E2c-3: la invitación del grupo, dentro de Mensajito.
            if (presenter.NightInvitation() is NightInvitationView invitation)
            {
                DrawNightInvitation(card, presenter, pending, invitation);
                return true;
            }

            // D8-E2c-2: el juicio con el banco (la audiencia y la sentencia) se dibuja aparte.
            if (DrawCourtBlocks(card, presenter, pending))
            {
                return true;
            }

            NightCardView? night = presenter.NightCard();
            if (night == null)
            {
                return false;
            }

            switch (night.Kind)
            {
                case NightCardKind.Ride:
                    DrawNightRides(card, presenter, pending, night);
                    return true;
                case NightCardKind.Theft:
                    DrawNightTheft(card, presenter, pending, night);
                    return true;
                case NightCardKind.Insurance:
                    DrawNightInsurance(card, presenter, night);
                    return false;
                default:
                    DrawNightFraud(card, presenter, night);
                    return false;
            }
        }

        /// <summary>¿Cómo vuelves? Una caja por vuelta, con su precio de hoy, lo bueno y lo malo; las otras opciones como botones.</summary>
        private void DrawNightRides(RectTransform card, LifePresenter presenter, EventView pending, NightCardView night)
        {
            if (night.Chip.Length > 0)
            {
                UiFactory.Label(card, night.Chip, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            }

            UiFactory.Label(card, presenter.Text("ui.noche.elige_vuelta"), TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            var shown = new HashSet<int>();
            foreach (NightRideView ride in night.Rides)
            {
                int option = ride.Position;
                shown.Add(option);
                RectTransform box = Pieces.OptionCard(card, ride.Name, ride.Price, null, ride.Pros, ride.Cons,
                    presenter.Text("ui.noche.volver_asi"), () => ChooseNight(pending, option), ride.Icon);
                Moves.FadeIn(box.gameObject, 0.25f, 0.06f * shown.Count);
            }

            DrawOtherNightOptions(card, pending, shown);
        }

        /// <summary>Sin celular: qué se apaga, qué pide el seguro y cada opción con sus pasos.</summary>
        private void DrawNightTheft(RectTransform card, LifePresenter presenter, EventView pending, NightCardView night)
        {
            Pieces.Band(card, presenter.Text("ui.noche.robo.sin_celular"), BandKind.Breaking);
            foreach (string note in night.TheftNotes)
            {
                UiFactory.Label(card, note, TextSize.Body, Theme.Ink);
            }

            UiFactory.Label(card, presenter.Text("ui.noche.robo.que_haces"), TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
            var shown = new HashSet<int>();
            foreach (NightTheftOptionView choice in night.TheftOptions)
            {
                int option = choice.Position;
                shown.Add(option);
                Pieces.Option(card, choice.Text, null, shown.Count == 1 ? ButtonKind.Primary : ButtonKind.Secondary, () => ChooseNight(pending, option));
                Pieces.AbilityChips(card, choice.Steps.Select(s => (s.Text, s.Done ? 0 : 1)).ToList());
            }

            DrawOtherNightOptions(card, pending, shown);
        }

        /// <summary>El recibo del seguro del celular: el deducible y el timbre Cubierto o Rechazado, con la razón a mano.</summary>
        private void DrawNightInsurance(RectTransform card, LifePresenter presenter, NightCardView night)
        {
            var lines = new List<(string Text, string Amount, bool Income, UnityEngine.Events.UnityAction? OnClick)>
            {
                (presenter.Text("ui.noche.seguro.deducible"), night.Amount, false, null),
            };
            RectTransform receipt = Pieces.Receipt(card, presenter.Text("ui.noche.seguro.titulo"), null, lines, null, night.Reason);
            RectTransform stamp = Pieces.ReceiptStamp(receipt, presenter.Text(night.Covered ? "ui.noche.seguro.timbre.cubierto" : "ui.noche.seguro.timbre.rechazado"), !night.Covered, true);
            Moves.StampHit(stamp, 0.5f);
        }

        /// <summary>
        /// Lo que hicieron con tu celular, en la app de tu banco: los avisos con el logo de cada app
        /// (idea 54), el timbre "No reconocido", lo que dice la ley y los cuidados que va a mirar el banco.
        /// </summary>
        private void DrawNightFraud(RectTransform card, LifePresenter presenter, NightCardView night)
        {
            if (night.BankLogoId.Length > 0)
            {
                // El logo de tu banco a la izquierda, de su tamaño: estás dentro de su app.
                RectTransform bar = UiFactory.Child(card, "Logo de tu banco");
                UnityEngine.UI.HorizontalLayoutGroup row = bar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = false;
                row.childAlignment = TextAnchor.MiddleLeft;
                Pieces.AppLogo(bar, night.BankLogoId, Pieces.AppBarLogo);
            }

            RectTransform paper = Pieces.AppTimeline(card, presenter.Text("ui.noche.fraude.movimientos"), presenter.Text("ui.noche.fraude.en_minutos"),
                night.Lines.Select(l => (l.LogoId, l.Title, l.Detail, l.Amount)).ToList(), presenter.Text("ui.dinero.salio"), night.Total);
            RectTransform stamp = Pieces.ReceiptStamp(paper, presenter.Text("ui.noche.fraude.no_reconocido"), true, true);
            Moves.StampHit(stamp, 0.6f);

            if (night.LoanNote != null)
            {
                UiFactory.Label(card, night.LoanNote, TextSize.Body, Theme.Bad, FontStyles.Bold);
            }

            if (night.LawNote.Length > 0)
            {
                UiFactory.Label(card, night.LawNote, TextSize.Body, Theme.Ink);
            }

            UiFactory.Label(card, presenter.Text("ui.noche.fraude.lo_que_mira"), TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
            Pieces.AbilityChips(card, night.Cares.Select(c => (c.Text, c.Done ? 0 : 1)).ToList());
        }

        /// <summary>Las opciones del momento que no tienen caja propia, como botones de siempre.</summary>
        private void DrawOtherNightOptions(RectTransform card, EventView pending, HashSet<int> shown)
        {
            for (int i = 0; i < pending.Options.Count; i++)
            {
                if (shown.Contains(i))
                {
                    continue;
                }

                int option = i;
                Pieces.Option(card, pending.Options[i], pending.NoticedBy[i].Length > 0 ? pending.NoticedBy[i] : null, ButtonKind.Secondary,
                    () => ChooseNight(pending, option));
            }
        }

        private void ChooseNight(EventView pending, int option)
        {
            if (pending.IsGrave)
            {
                ShowStamp();
            }

            Choose(option);
        }
    }
}

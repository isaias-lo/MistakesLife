#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.Events;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu dividendo atrasado (D7b-3d, pantalla A de los bocetos aprobados por Isaias el 12-12-2026), dibujado
    /// igual en la app del banco (puerta "Tu dividendo") y en Tu casa: el recibo con timbre ATRASADO y los
    /// atrasados apilados detrás, lo que necesitas para ponerte al día, cuántos meses faltan (idea 1), quién
    /// te llamó o te notificó con su cara, el camino al remate como un envío que sigues y el botón para pagar
    /// todo. Solo arma piezas de <see cref="Pieces"/> con lo que da <c>LifePresenter.HomeForeclosure()</c>.
    /// </summary>
    public static class ForeclosureDrawing
    {
        public static void Draw(Transform body, AppBrand brand, HomeForeclosureView view, Texture? face, UnityAction onPay)
        {
            Pieces.ReceiptPile(body, view.ReceiptTitle, view.ReceiptMonth, view.ReceiptFrom, view.ReceiptAmount, view.Stamp, view.OlderReceipts, true);
            if (view.Owed.Length > 0)
            {
                Pieces.AppFigure(body, brand, view.OwedTitle, view.Owed, view.OwedNote, false);
            }

            if (view.Countdown.Length > 0)
            {
                Pieces.AppFigure(body, brand, view.CountdownTitle, view.Countdown, view.CountdownNote, false);
            }

            if (view.PersonId.HasValue)
            {
                Pieces.AppPerson(body, brand, face, view.PersonName, view.PersonLine);
            }

            if (view.Law.Length > 0)
            {
                Pieces.AppKicker(body, brand, view.Law);
            }

            Pieces.Track(body, brand, view.Steps.Select(s => (s.Title, s.Note, s.When, s.State)).ToList());
            if (view.CatchUpLabel.Length > 0)
            {
                if (view.CanCatchUp)
                {
                    Pieces.AppButton(body, brand, view.CatchUpLabel, true, onPay);
                }

                RectTransform note = Pieces.AppCard(body, brand);
                UiFactory.Label(note, view.CatchUpNote, TextSize.Note, view.CanCatchUp ? brand.MutedInk : brand.Bad);
            }
        }

        /// <summary>
        /// Las salidas (D7b-3d-3, ideas 2, 3 y 7): repactar con el banco eligiendo los años en pasos y viendo la cuota
        /// nueva y cuánto pagas de más antes de pedirlo; pedirle plata a tu gente, cada uno con su cara; y el seguro de
        /// cesantía del crédito con lo que cubre. Solo arma piezas de <see cref="Pieces"/> con <c>HomeExits()</c>.
        /// </summary>
        public static void DrawExits(Transform body, AppBrand brand, HomeExitsView exits, string kicker, int selected, System.Func<int, Texture?> face,
            UnityAction<int> onPickYears, UnityAction<int> onReschedule, UnityAction<int> onAsk, UnityAction onContract, UnityAction onCancel)
        {
            if (exits.ShowReschedule || exits.ShowPeople)
            {
                Pieces.AppKicker(body, brand, kicker);
            }

            if (exits.ShowReschedule)
            {
                RectTransform card = Pieces.AppCard(body, brand);
                UiFactory.Label(card, exits.RescheduleTitle, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
                UiFactory.Label(card, exits.RescheduleNote, TextSize.Note, brand.MutedInk);
                if (exits.RescheduleOptions.Count > 0)
                {
                    int pick = Mathf.Clamp(selected, 0, exits.RescheduleOptions.Count - 1);
                    HomeRescheduleOptionView option = exits.RescheduleOptions[pick];
                    Pieces.Steps(body, brand, exits.RescheduleOptions.Select(o => (o.Label, o.Installment)).ToList(), pick, onPickYears);
                    Pieces.AppFigure(body, brand, option.Label, option.Installment, option.Extra, false);
                    if (exits.RescheduleBlocked.Length == 0)
                    {
                        Pieces.AppButton(body, brand, option.Button, false, () => onReschedule(option.Years));
                    }
                }

                if (exits.RescheduleBlocked.Length > 0)
                {
                    RectTransform why = Pieces.AppCard(body, brand);
                    UiFactory.Label(why, exits.RescheduleBlocked, TextSize.Note, brand.Bad);
                }
            }

            if (exits.ShowPeople)
            {
                RectTransform card = Pieces.AppCard(body, brand);
                UiFactory.Label(card, exits.PeopleTitle, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
                if (exits.People.Count == 0)
                {
                    UiFactory.Label(card, exits.PeopleEmpty, TextSize.Note, brand.MutedInk);
                }

                foreach (HomeLenderView person in exits.People)
                {
                    int id = person.PersonId;
                    Pieces.AppPerson(body, brand, face(id), person.Name, person.Line);
                    Pieces.AppButton(body, brand, person.Button, false, () => onAsk(id));
                }
            }

            DrawInsurance(body, brand, exits, onContract, onCancel);
        }

        /// <summary>El seguro de cesantía del crédito (idea 3): lo que cubre o lo que está pagando, y contratarlo o dejarlo.</summary>
        public static void DrawInsurance(Transform body, AppBrand brand, HomeExitsView exits, UnityAction onContract, UnityAction onCancel)
        {
            if (!exits.ShowInsurance)
            {
                return;
            }

            RectTransform card = Pieces.AppCard(body, brand);
            UiFactory.Label(card, exits.InsuranceTitle, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
            UiFactory.Label(card, exits.InsuranceLine, TextSize.Body, exits.InsurancePaying ? brand.Good : brand.Ink);
            if (exits.CanContract)
            {
                Pieces.AppButton(body, brand, exits.ContractLabel, false, onContract);
            }
            else if (exits.CanCancel)
            {
                Pieces.AppButton(body, brand, exits.CancelLabel, false, onCancel);
            }
        }

        /// <summary>La liquidación del remate (pantalla F): la última foto, el papel con timbre REMATADA y lo que valía.</summary>
        public static void DrawAuctioned(Transform body, AuctionedHomeView view, Texture? photo, int photoHeight)
        {
            Pieces.CaptionPhoto(body, photo, view.LastTitle, photoHeight);
            RectTransform receipt = Pieces.Receipt(body, view.Title, view.Heading,
                view.Lines.Select(l => (l.Title, l.Amount, !l.Bad, (UnityAction?)null)).ToList(),
                (view.NetTitle, view.Net, view.NetGood), view.Handover.Length > 0 ? view.Handover : null);
            Moves.StampHit(Pieces.ReceiptStamp(receipt, view.Stamp, true));
            Pieces.BigNumber(body, view.ValueTitle, view.Value, view.ValueNote);
        }
    }
}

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

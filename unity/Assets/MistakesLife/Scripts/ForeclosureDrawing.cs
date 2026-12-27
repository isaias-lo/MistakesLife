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
        public static void Draw(Transform body, AppBrand brand, HomeForeclosureView view, Texture? face, UnityAction onPay, bool onPaper = false)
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
                Kicker(body, brand, view.Law, onPaper);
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

        /// <summary>El título chico de una parte: en la hoja beige del banco va con tinta oscura, porque el color de la app ahí no se lee.</summary>
        private static void Kicker(Transform body, AppBrand brand, string text, bool onPaper)
        {
            if (onPaper)
            {
                UiFactory.Label(body, text, TextSize.Note, Theme.PaperMutedInk, TMPro.FontStyles.Bold, Face.Mono);
                return;
            }

            Pieces.AppKicker(body, brand, text);
        }

        /// <summary>Un monto en una sola línea que se achica si no cabe (en Argentina los precios crecen muchos ceros).</summary>
        private static void FitOneLine(TMPro.TextMeshProUGUI amount)
        {
            amount.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            amount.enableAutoSizing = true;
            amount.fontSizeMin = TextSize.Body;
            amount.fontSizeMax = TextSize.Amount;
        }

        /// <summary>
        /// Tu cuota UVA (D7b-3d-4, pantalla G de los bocetos aprobados el 12-12-2026): cuánto pagas este mes en
        /// pesos, por qué sube y qué parte de tu sueldo se lleva, en una regla con la zona que acepta el banco
        /// pintada y tu marca; si tu pareja paga contigo, su cara y su parte. No dibuja nada si el país no lo mide.
        /// </summary>
        public static void DrawQuota(Transform body, AppBrand brand, HomeQuotaView? quota, System.Func<int, Texture?> face)
        {
            if (quota == null)
            {
                return;
            }

            RectTransform card = Pieces.AppCard(body, brand);
            UiFactory.Label(card, quota.Title, TextSize.Note, brand.MutedInk);
            TMPro.TextMeshProUGUI big = UiFactory.Label(card, quota.Amount, TextSize.Amount, brand.Ink, TMPro.FontStyles.Bold, Face.Mono);
            FitOneLine(big);
            UiFactory.Label(card, quota.Note, TextSize.Note, brand.MutedInk);
            if (quota.Share is double share)
            {
                float scale = (float)quota.Scale;
                Pieces.PriceBand(card, brand, quota.ShareTitle, quota.LowLabel, quota.LimitLabel, 0f, (float)quota.Limit / scale,
                    new[] { Mathf.Clamp01((float)share / scale) }, 0, quota.ShareLabel);
            }

            UiFactory.Label(card, (quota.Over ? "▲ " : "✓ ") + quota.ShareNote, TextSize.Body, quota.Over ? brand.Bad : brand.Good, TMPro.FontStyles.Normal, Face.Mono);
            if (quota.PartnerId is int id)
            {
                Pieces.AppPerson(card, brand, face(id), quota.PartnerName, quota.PartnerLine);
            }
        }

        /// <summary>
        /// Las salidas (D7b-3d-3, ideas 2, 3 y 7): repactar con el banco eligiendo los años en pasos y viendo la cuota
        /// nueva y cuánto pagas de más antes de pedirlo; pedirle plata a tu gente, cada uno con su cara; y el seguro de
        /// cesantía del crédito con lo que cubre. Solo arma piezas de <see cref="Pieces"/> con <c>HomeExits()</c>.
        /// </summary>
        public static void DrawExits(Transform body, AppBrand brand, HomeExitsView exits, string kicker, int selected, System.Func<int, Texture?> face,
            UnityAction<int> onPickYears, UnityAction<int> onReschedule, UnityAction<int> onAsk, UnityAction onContract, UnityAction onCancel,
            UnityAction onPartner, UnityAction? onSell, bool onPaper = false)
        {
            if (exits.ShowReschedule || exits.ShowPeople || exits.ShowPartner || exits.ShowSell)
            {
                Kicker(body, brand, kicker, onPaper);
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
                    Pieces.Steps(card, brand, exits.RescheduleOptions.Select(o => (o.Label, o.Installment)).ToList(), pick, onPickYears);
                    // La cuota nueva va neutra: lo bueno y lo malo de esa opción van abajo, cada uno con su
                    // marca (✓ lo que mejora, ▲ lo que cuesta), nunca solo con el color.
                    UiFactory.Label(card, exits.InstallmentTitle, TextSize.Note, brand.MutedInk);
                    TMPro.TextMeshProUGUI big = UiFactory.Label(card, option.Installment, TextSize.Amount, brand.Ink, TMPro.FontStyles.Bold, Face.Mono);
                    big.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    UiFactory.Label(card, (option.Lower ? "✓ " : "▲ ") + option.Change, TextSize.Body, option.Lower ? brand.Good : brand.Bad, TMPro.FontStyles.Normal, Face.Mono);
                    if (option.Years > 0)
                    {
                        UiFactory.Label(card, "▲ " + option.Extra, TextSize.Body, brand.Bad, TMPro.FontStyles.Normal, Face.Mono);
                    }

                    if (exits.RescheduleBlocked.Length == 0)
                    {
                        Pieces.AppButton(card, brand, option.Button, true, () => onReschedule(option.Years));
                    }
                }

                if (exits.RescheduleBlocked.Length > 0)
                {
                    UiFactory.Label(card, "× " + exits.RescheduleBlocked, TextSize.Note, brand.Bad);
                }
            }

            if (exits.ShowPartner && exits.PartnerId is int partnerId)
            {
                RectTransform card = Pieces.AppCard(body, brand);
                UiFactory.Label(card, exits.PartnerTitle, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
                Pieces.AppPerson(card, brand, face(partnerId), exits.PartnerName, exits.PartnerLine);
                UiFactory.Label(card, "✓ " + exits.PartnerGain, TextSize.Body, brand.Good, TMPro.FontStyles.Normal, Face.Mono);
                UiFactory.Label(card, "▲ " + exits.PartnerLoss, TextSize.Body, brand.Bad, TMPro.FontStyles.Normal, Face.Mono);
                if (exits.PartnerBlocked.Length > 0)
                {
                    UiFactory.Label(card, "× " + exits.PartnerBlocked, TextSize.Note, brand.Bad, TMPro.FontStyles.Normal, Face.Mono);
                }
                else
                {
                    Pieces.AppButton(card, brand, exits.PartnerButton, false, onPartner);
                }
            }

            if (exits.ShowSell)
            {
                RectTransform card = Pieces.AppCard(body, brand);
                UiFactory.Label(card, exits.SellTitle, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
                UiFactory.Label(card, exits.SellNote, TextSize.Note, brand.MutedInk);
                UiFactory.Label(card, exits.SellNetTitle, TextSize.Note, brand.MutedInk);
                TMPro.TextMeshProUGUI net = UiFactory.Label(card, (exits.SellNetGood ? "✓ " : "▲ ") + exits.SellNet, TextSize.Amount, exits.SellNetGood ? brand.Good : brand.Bad, TMPro.FontStyles.Bold, Face.Mono);
                FitOneLine(net);
                if (onSell != null)
                {
                    Pieces.AppButton(card, brand, exits.SellButton, false, onSell);
                }
            }

            if (exits.ShowPeople)
            {
                RectTransform card = Pieces.AppCard(body, brand);
                UiFactory.Label(card, exits.PeopleTitle, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
                UiFactory.Label(card, exits.People.Count == 0 ? exits.PeopleEmpty : exits.PeopleNote, TextSize.Note, brand.MutedInk);
                foreach (HomeLenderView person in exits.People)
                {
                    int id = person.PersonId;
                    Pieces.AppPerson(card, brand, face(id), person.Name, person.Line);
                    Pieces.AppButton(card, brand, person.Button, false, () => onAsk(id));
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
            Moves.StampHit(Pieces.ReceiptStamp(receipt, view.Stamp, true, clearTitle: true));
            Pieces.BigNumber(body, view.ValueTitle, view.Value, view.ValueNote);
        }
    }
}

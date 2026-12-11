#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Arrendarla (D7b-3b) DENTRO de Mi Techo o Mudate: rediseño aprobado por Isaias el 07-12-2026
    /// (https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL, regla "lo que se hace en una app se vive como esa
    /// app"). La pantalla toma los colores y el logo de la app de casas del país; nunca su nombre escrito.
    /// Tres momentos, uno por pantalla: publicas (tu aviso como lo ven los demás, el precio en tres pasos con
    /// la franja de tu comuna, lo que entra contra tu dividendo y lo que rinde), eliges (una carta por
    /// postulante con su carnet y sus timbres, que se desliza o se elige con botones; quien pide rebaja
    /// ofrece menos) y cobras (su cara, tu casa, el recibo del mes con timbre y la tira del año).
    /// Solo dibuja lo que da el núcleo (LifePresenter): nada se calcula aquí.
    /// </summary>
    public sealed partial class HousingScreen
    {
        // La carta de postulante que se está mirando, y de qué grupo de postulantes (para volver a la primera si llegan otros).
        private int _rentCard;
        private string _rentDeck = string.Empty;

        // Lo que respondió la última acción dentro de la app (se muestra arriba, en un bloque de la app).
        private HousingAnswerView? _rentAnswer;

        private PeoplePhotos? _people;

        private PeoplePhotos Faces => _people ??= new PeoplePhotos(_studioOwner);

        /// <summary>Pinta el fondo de la pantalla (el de Dónde vives, o el de la app cuando estás dentro de una).</summary>
        private void Paint(Color color)
        {
            if (_layer != null && _layer.GetComponent<UnityEngine.UI.Image>() is UnityEngine.UI.Image image)
            {
                image.color = color;
            }
        }

        private void DrawRent(LifePresenter presenter)
        {
            HomeRentalView? rental = presenter.HomeRental();
            OwnedHomeView? owned = presenter.OwnedHome();
            if (rental == null || owned == null)
            {
                Top(presenter.Text("ui.arrendar.titulo"));
                return;
            }

            AppBrand brand = Theme.HomeMarketBrand(rental.Brand);
            Paint(brand.Screen);
            string page = rental.Stage == "arrendada" ? "ui.arrendar.pagina.arrendada" : rental.Stage == "postulantes" ? "ui.arrendar.pagina.postulantes" : "ui.arrendar.pagina.aviso";
            Pieces.AppTopBar(_top, brand, presenter.Text(page), () =>
            {
                _rentAnswer = null;
                Back();
            });

            if (_rentAnswer != null)
            {
                RectTransform said = Pieces.AppCard(_body, brand);
                UiFactory.Label(said, _rentAnswer.Title, TextSize.Subtitle, _rentAnswer.Done ? brand.Good : brand.Bad, TMPro.FontStyles.Bold);
                UiFactory.Label(said, _rentAnswer.Message, TextSize.Body, brand.Ink);
            }

            Texture? photo = _photos!.Get(owned.TypeId, owned.FormId, owned.Class, rental.SignModel);

            // Lo que pide tu atención primero (D7b-3b-2): el aviso falso, la contraoferta, tu referencia.
            DrawExtras(presenter, rental, brand, owned);
            switch (rental.Stage)
            {
                case "arrendada":
                    DrawRented(presenter, rental, brand, photo);
                    break;
                case "postulantes":
                    DrawApplicants(presenter, rental, brand);
                    break;
                default:
                    DrawListing(presenter, rental, brand, photo);
                    break;
            }
        }

        /// <summary>Publicar (o esperar postulantes): tu aviso como lo ven los demás y las cuentas con el precio que elijas.</summary>
        private void DrawListing(LifePresenter presenter, HomeRentalView rental, AppBrand brand, Texture? photo)
        {
            bool choosing = rental.Stage == "publicar" && rental.Prices.Count > 0;
            _rentPrice = Mathf.Clamp(_rentPrice, 0, Mathf.Max(0, rental.Prices.Count - 1));
            HomeRentalOptionView? price = choosing ? rental.Prices[_rentPrice] : null;
            string amount = price?.Label ?? (rental.InAmount.Length > 0 ? rental.InAmount : rental.MarketAmount);
            Pieces.ListingPreview(_body, brand, photo, rental.Sign, presenter.Text("ui.arrendar.asi_te_ven"), amount, rental.PerMonth, rental.ListingLine, BigPhoto * 3 / 4);

            if (rental.Note.Length > 0 && rental.Stage != "publicar")
            {
                RectTransform note = Pieces.AppCard(_body, brand);
                UiFactory.Label(note, rental.Note, TextSize.Body, brand.Ink);
            }

            if (choosing)
            {
                Pieces.AppKicker(_body, brand, presenter.Text("ui.arrendar.precio_titulo"));
                Pieces.Steps(_body, brand, rental.Prices.Select(p => (p.Tag, p.Count)).ToList(), _rentPrice, i =>
                {
                    _rentPrice = i;
                    Sounds.Play(Sound.PencilTap);
                    Redraw();
                });
                if (rental.BandTitle.Length > 0)
                {
                    Pieces.PriceBand(_body, brand, rental.BandTitle, rental.BandLow, rental.BandHigh, (float)rental.BandFrom, (float)rental.BandTo,
                        rental.Prices.Select(p => (float)p.Position).ToList(), _rentPrice, presenter.Text("ui.arrendar.tu_precio"));
                }
            }

            // Lo que entra contra tu dividendo, con el precio elegido.
            string balanceTitle = price?.BalanceTitle ?? rental.BalanceTitle;
            string balance = price?.Balance ?? rental.BalanceAmount;
            bool good = price?.BalanceGood ?? rental.BalanceGood;
            double inShare = price?.InShare ?? rental.InShare;
            double outShare = price?.OutShare ?? rental.OutShare;
            Pieces.InAndOut(_body, brand, (rental.InTitle, amount, (float)inShare), (rental.OutTitle, rental.OutAmount, (float)outShare), balanceTitle, balance, good);
            if (rental.OutTitle.Length == 0)
            {
                UiFactory.Label(_body, rental.BalanceLabel, TextSize.Note, brand.MutedInk);
            }

            string yield = price?.Yield ?? rental.YieldBig;
            if (yield.Length > 0)
            {
                Pieces.AppFigure(_body, brand, presenter.Text("ui.arrendar.rinde_titulo"), yield, rental.YieldCompare, price?.YieldBetter ?? rental.YieldBetter);
            }

            if (rental.TaxLabel.Length > 0)
            {
                UiFactory.Label(_body, rental.TaxLabel, TextSize.Note, brand.MutedInk);
            }

            if (choosing && price != null)
            {
                Pieces.AppKicker(_body, brand, presenter.Text("ui.arrendar.garantia_titulo"));
                int deposit = Mathf.Max(0, rental.Deposits.ToList().FindIndex(d => d.Value == _rentDeposit));
                Pieces.Steps(_body, brand, rental.Deposits.Select(d => (d.Label, string.Empty)).ToList(), deposit, i =>
                {
                    _rentDeposit = rental.Deposits[i].Value;
                    Redraw();
                });

                Pieces.AppKicker(_body, brand, presenter.Text("ui.arrendar.corredor_titulo"));
                Pieces.Steps(_body, brand, new List<(string, string)> { (presenter.Text("ui.arrendar.sin_corredor"), string.Empty), (presenter.Text("ui.arrendar.con_corredor"), string.Empty) },
                    _rentBroker ? 1 : 0, i =>
                    {
                        _rentBroker = i == 1;
                        Redraw();
                    });
                UiFactory.Label(_body, rental.BrokerLabel, TextSize.Note, brand.MutedInk);

                int step = price.Value;
                int months = rental.Deposits[deposit].Value;
                bool broker = _rentBroker;
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.publicar"), true, () => RentAction(presenter.ListHome(step, months, broker)));
            }
            else if (rental.Stage == "no_puede" && rental.Note.Length > 0)
            {
                RectTransform why = Pieces.AppCard(_body, brand);
                UiFactory.Label(why, rental.Note, TextSize.Body, brand.Ink);
            }

            if (rental.Stage == "esperando")
            {
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.sacar"), false, () =>
                {
                    presenter.UnlistHome();
                    Changed?.Invoke();
                    Redraw();
                });
            }

            if (rental.CanMoveIn)
            {
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.mudarte"), false, () => RentAction(presenter.MoveIntoOwnHome()));
            }
        }

        /// <summary>
        /// Los postulantes, una carta a la vez (idea 17): a la derecha le arriendas, a la izquierda pasas; los
        /// botones hacen lo mismo (nunca exige rapidez). Quien pide rebaja tiene además "Al medio".
        /// </summary>
        private void DrawApplicants(LifePresenter presenter, HomeRentalView rental, AppBrand brand)
        {
            IReadOnlyList<TenantApplicantView> applicants = rental.Applicants;
            string deck = string.Join(",", applicants.Select(a => a.PersonId));
            if (deck != _rentDeck)
            {
                _rentDeck = deck;
                _rentCard = 0;
            }

            if (_rentCard >= applicants.Count)
            {
                RectTransform done = Pieces.AppCard(_body, brand);
                UiFactory.Label(done, presenter.Text("ui.arrendar.todos_pasados"), TextSize.Body, brand.Ink);
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.ver_de_nuevo"), true, () =>
                {
                    _rentCard = 0;
                    Redraw();
                });
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.sacar"), false, () =>
                {
                    presenter.UnlistHome();
                    Changed?.Invoke();
                    Redraw();
                });
                return;
            }

            TenantApplicantView applicant = applicants[_rentCard];
            UiFactory.Label(_body, presenter.Text("ui.arrendar.carta_de", _rentCard + 1, applicants.Count), TextSize.Note, brand.MutedInk, TMPro.FontStyles.Bold, Face.Mono)
                .alignment = TMPro.TextAlignmentOptions.Center;

            var facts = new List<(string, string, int)>
            {
                (applicant.IncomeStamp, applicant.Income, applicant.IncomeBad ? -1 : 1),
                (applicant.DebtsStamp, applicant.Debts, applicant.DebtsUnknown ? 0 : applicant.DebtsBad ? -1 : 1),
                (applicant.ReferenceStamp, presenter.Text("ui.arrendar.dice_anterior"), applicant.ReferenceBad ? -1 : 1),
            };
            var notes = new List<(string, bool)>();
            if (applicant.Offer.Length > 0)
            {
                notes.Add((applicant.Offer, true));
            }

            if (applicant.Knows.Length > 0)
            {
                notes.Add((applicant.Knows, false));
            }

            if (rental.DepositNote.Length > 0)
            {
                notes.Add((rental.DepositNote, false));
            }

            RectTransform card = Pieces.PersonCard(_body, brand, Faces.Of(presenter, applicant.PersonId), applicant.FullName, applicant.Age, applicant.Work,
                facts, applicant.Quote, notes, applicants.Count - _rentCard - 1);
            CardSwipe swipe = card.gameObject.AddComponent<CardSwipe>();
            int id = applicant.PersonId;
            string deal = applicant.Offer.Length > 0 ? "suyo" : "tuyo";
            swipe.Chosen = side =>
            {
                if (side == 0)
                {
                    _rentCard++;
                    Sounds.Play(Sound.PageTurn);
                    Redraw();
                }
                else
                {
                    RentAction(presenter.AcceptTenant(id, deal));
                }
            };

            RectTransform buttons = UiFactory.Child(_body, "Botones");
            UnityEngine.UI.HorizontalLayoutGroup row = buttons.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            row.spacing = 16;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            Pieces.AppButton(buttons, brand, "× " + presenter.Text("ui.arrendar.boton.pasar"), false, () => swipe.Throw(0));
            string yes = applicant.Offer.Length > 0 ? presenter.Text("ui.arrendar.boton.aceptar_oferta", applicant.OfferAmount) : presenter.Text("ui.arrendar.boton.elegir");
            Pieces.AppButton(buttons, brand, "✓ " + yes, true, () => swipe.Throw(1));
            if (applicant.Middle.Length > 0)
            {
                Pieces.AppButton(_body, brand, applicant.Middle, false, () => RentAction(presenter.AcceptTenant(id, "medio")));
            }
        }

        /// <summary>Arrendada: quién vive ahí, tu casa, el recibo del mes, la tira del año, su último mensaje y lo que rinde.</summary>
        private void DrawRented(LifePresenter presenter, HomeRentalView rental, AppBrand brand, Texture? photo)
        {
            Pieces.CaptionPhoto(_body, photo, rental.HouseCaption, BigPhoto / 2);
            Texture? face = rental.TenantId > 0 ? Faces.Of(presenter, rental.TenantId) : null;
            Pieces.AppPerson(_body, brand, face, rental.TenantShort, rental.TenantMood.Length > 0 ? rental.TenantSince + " · " + rental.TenantMood : rental.TenantSince);

            if (rental.Receipt is RentReceiptView receipt)
            {
                Pieces.ReceiptPile(_body, receipt.Title, receipt.Month, receipt.From, receipt.Amount, receipt.Stamp, receipt.Late ? 0 : rental.OlderReceipts, receipt.Late);
            }

            if (rental.Trouble is RentTroubleView trouble)
            {
                DrawTrouble(presenter, trouble, brand, face);
            }
            else
            {
                Pieces.InAndOut(_body, brand, (rental.InTitle, rental.InAmount, (float)rental.InShare), (rental.OutTitle, rental.OutAmount, (float)rental.OutShare),
                    rental.BalanceTitle, rental.BalanceAmount, rental.BalanceGood);
            }

            if (rental.Months.Count > 0)
            {
                Pieces.MonthStrip(_body, brand, rental.MonthsTitle, rental.Months.Select(m => (m.Label, m.Paid)).ToList(), rental.Months.Select(m => m.Late).ToList());
            }

            if (rental.NextAdjust.Length > 0)
            {
                UiFactory.Label(_body, rental.NextAdjust, TextSize.Note, brand.MutedInk);
            }

            if (rental.TenantMessage.Length > 0)
            {
                Pieces.ChatPeek(_body, brand, face, presenter.Text("ui.arrendar.mensaje_titulo"), rental.TenantMessage, rental.TenantMessageWhen);
            }

            if (rental.YieldBig.Length > 0)
            {
                Pieces.AppFigure(_body, brand, presenter.Text("ui.arrendar.rinde_titulo"), rental.YieldBig, rental.YieldCompare, rental.YieldBetter);
            }

            if (rental.TenantRows.Count > 0)
            {
                RectTransform rows = Pieces.AppCard(_body, brand, 28, 10);
                foreach (ProfileRowView row in rental.TenantRows)
                {
                    UiFactory.Label(rows, row.Label + ": " + row.Value, TextSize.Body, brand.Ink, TMPro.FontStyles.Bold);
                    if (!string.IsNullOrEmpty(row.Detail))
                    {
                        UiFactory.Label(rows, row.Detail, TextSize.Note, brand.MutedInk);
                    }
                }
            }

            if (rental.CanAskForHome)
            {
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.pedir"), false, () => RentAction(presenter.AskForHome()));
            }
        }

        /// <summary>
        /// Cuando no te paga (D7b-3b-2): cuánto debe, lo que cubre tu garantía (idea 2), las dos cajas, el
        /// cobro paso a paso (idea 1), su último mensaje y una decisión a la vez.
        /// </summary>
        private void DrawTrouble(LifePresenter presenter, RentTroubleView trouble, AppBrand brand, Texture? face)
        {
            UiFactory.Label(_body, trouble.Title, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Normal, Face.Title);
            if (trouble.Stage != "juicio" && trouble.Stage != "cuotas")
            {
                Pieces.CoverStrip(_body, brand, trouble.CoversTitle, trouble.CoversLabel, trouble.MonthsCovered, trouble.MonthsOwed);
            }

            Pieces.InAndOut(_body, brand, (trouble.OwedTitle, trouble.Owed, (float)trouble.OwedShare), (trouble.CostTitle, trouble.Cost, (float)trouble.CostShare), string.Empty, string.Empty, true);
            if (trouble.Stage != "cuotas")
            {
                if (trouble.Law.Length > 0)
                {
                    Pieces.AppKicker(_body, brand, trouble.Law);
                }

                Pieces.Track(_body, brand, trouble.Steps.Select(st => (st.Title, st.Note, st.When, st.State)).ToList());
            }

            UiFactory.Label(_body, trouble.Note, TextSize.Note, brand.MutedInk);
            if (trouble.CanDemand)
            {
                Pieces.AppButton(_body, brand, trouble.DemandLabel, false, () => RentAction(presenter.DemandRent()));
            }

            if (trouble.CanOffer)
            {
                Pieces.AppButton(_body, brand, trouble.OfferLabel, false, () => RentAction(presenter.OfferRentInstallments()));
            }

            if (trouble.CanSue)
            {
                Pieces.AppButton(_body, brand, trouble.SueLabel, true, () => RentAction(presenter.SueTenant()));
            }

            if (trouble.CanEarly)
            {
                Pieces.AppButton(_body, brand, trouble.EarlyLabel, true, () => RentAction(presenter.AskEarlyRestitution()));
            }
        }

        /// <summary>
        /// Lo que pide tu atención en el arriendo (D7b-3b-2, parte 2): el aviso falso que copió tus fotos
        /// (idea 10) con quien cayó, la contraoferta del reajuste (idea 13) y tu referencia del arrendatario
        /// que se fue (idea 8). Una decisión a la vez, con botones grandes.
        /// </summary>
        private void DrawExtras(LifePresenter presenter, HomeRentalView rental, AppBrand brand, OwnedHomeView owned)
        {
            if (rental.Copy is CopiedListingView copy)
            {
                UiFactory.Label(_body, copy.Title, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Normal, Face.Title);
                if (copy.VictimMessage.Length > 0)
                {
                    Pieces.ChatPeek(_body, brand, null, copy.VictimName, copy.VictimMessage, copy.VictimWhen);
                }

                // El falso usa tus fotos: la misma casa, sin el letrero de tu app.
                Texture? fake = _photos!.Get(owned.TypeId, owned.FormId, owned.Class);
                Pieces.FakeListing(_body, brand, fake, copy.Stamp, copy.Fake, rental.PerMonth, copy.FakeLine, copy.FakeBy, BigPhoto / 2);
                Pieces.InAndOut(_body, brand, (copy.MineTitle, copy.Mine, 1f), (copy.FakeTitle, copy.Fake, (float)copy.FakeShare), string.Empty, string.Empty, true);
                UiFactory.Label(_body, copy.Note, TextSize.Note, brand.MutedInk);
                if (copy.CanTakeDown)
                {
                    Pieces.AppButton(_body, brand, copy.TakeDownLabel, true, () => RentAction(presenter.TakeDownCopiedListing()));
                }

                if (copy.CanReport)
                {
                    Pieces.AppButton(_body, brand, copy.ReportLabel, false, () => RentAction(presenter.ReportCopiedListing()));
                }
            }

            if (rental.Adjust is RentAdjustView adjust)
            {
                RectTransform card = Pieces.AppCard(_body, brand);
                Pieces.AppKicker(card, brand, adjust.Title);
                UiFactory.Label(card, adjust.From + "  →  " + adjust.To, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold, Face.Mono);
                UiFactory.Label(card, adjust.Note, TextSize.Body, brand.Ink);
                Pieces.AppButton(_body, brand, adjust.HalfwayLabel, false, () => RentAction(presenter.AnswerRentAdjustment(true)));
                Pieces.AppButton(_body, brand, adjust.FullLabel, true, () => RentAction(presenter.AnswerRentAdjustment(false)));
            }

            if (rental.Review is TenantReviewView review)
            {
                Pieces.AppPerson(_body, brand, Faces.Of(presenter, review.PersonId), review.Title, review.Note);
                foreach (HomeRentalOptionView option in review.Options)
                {
                    int value = option.Value;
                    Pieces.AppButton(_body, brand, option.Label, false, () => RentAction(presenter.ReviewTenant(value)));
                    UiFactory.Label(_body, option.Detail, TextSize.Note, brand.MutedInk);
                }
            }
        }

        /// <summary>Lo que respondió una acción dentro de la app: se queda en la app (bloque arriba), con su sonido.</summary>
        private void RentAction(HousingAnswerView answer)
        {
            _rentAnswer = answer;
            Sounds.Play(answer.Done ? Sound.Approved : Sound.RedMark);
            Haptics.Light();
            if (answer.Done)
            {
                Changed?.Invoke();
            }

            Redraw();
        }
    }
}

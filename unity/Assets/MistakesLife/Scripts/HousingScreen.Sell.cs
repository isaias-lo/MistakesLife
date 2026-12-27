#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Venderla (D7b-3c) DENTRO de Mi Techo o Mudate: bocetos aprobados por Isaias el 10-12-2026
    /// (https://claude.ai/artifact/KMhVCixniVH6rGCnMenVHZ). Con la misma vida que Arrendarla: tu aviso «SE
    /// VENDE» como lo ven los demás, el precio en tres pasos con el papel de lo que te queda, las ofertas como
    /// cartas de compradores con cara (se deslizan o se eligen con botones), la venta paso a paso en meses y la
    /// liquidación en papel con timbre VENDIDA y la última foto de la casa. Ideas 1 (visitas), 2 (vendidas
    /// cerca), 3 (lo que valió tu casa), 4 (bajar el precio) y 9 (te ofrecen sin publicar).
    /// Solo dibuja lo que da el núcleo (LifePresenter): nada se calcula aquí.
    /// </summary>
    public sealed partial class HousingScreen
    {
        // Lo que vas eligiendo al publicar la venta: el precio (su posición, -1 = el de tasación) y el corredor.
        private int _sellPrice = -1;
        private bool _sellBroker = true;

        // La carta de comprador que se está mirando, y de qué grupo de ofertas.
        private int _sellCard;
        private string _sellDeck = string.Empty;

        private void DrawSell(LifePresenter presenter)
        {
            SellHomeView? sale = presenter.SellHome();
            OwnedHomeView? owned = presenter.OwnedHome();
            if (sale == null || owned == null)
            {
                if (presenter.SoldHome() is SoldHomeView sold)
                {
                    DrawSold(presenter, sold);
                    return;
                }

                Top(presenter.Text("ui.vender.titulo"));
                return;
            }

            AppBrand brand = Theme.HomeMarketBrand(sale.Brand);
            Paint(brand.Screen);
            string page = sale.Stage == "venta" ? "ui.vender.pagina.venta" : sale.Stage == "ofertas" || sale.Stage == "sin_publicar" ? "ui.vender.pagina.ofertas" : "ui.vender.pagina.aviso";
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

            Texture? photo = _photos!.Get(owned.TypeId, owned.FormId, owned.Class, sale.SignModel);
            switch (sale.Stage)
            {
                case "publicar":
                    DrawSellListing(presenter, sale, brand, photo);
                    break;
                case "ofertas":
                case "sin_publicar":
                    DrawOffers(presenter, sale, brand, photo);
                    break;
                case "venta":
                    DrawSaleTrack(presenter, sale, brand, photo);
                    break;
                case "esperando":
                    DrawSellWaiting(presenter, sale, brand, photo);
                    break;
                default:
                    RectTransform why = Pieces.AppCard(_body, brand);
                    UiFactory.Label(why, sale.Note, TextSize.Body, brand.Ink);
                    DrawSellMarket(sale, brand);
                    break;
            }

            if (sale.UnitNote.Length > 0)
            {
                UiFactory.Label(_body, sale.UnitNote, TextSize.Note, brand.MutedInk);
            }
        }

        /// <summary>Publicar: tu aviso «SE VENDE», el precio en tres pasos, el papel de lo que te queda y el corredor.</summary>
        private void DrawSellListing(LifePresenter presenter, SellHomeView sale, AppBrand brand, Texture? photo)
        {
            IReadOnlyList<SellPriceView> prices = _sellBroker ? sale.Prices : sale.PricesWithoutBroker;
            if (prices.Count == 0)
            {
                return;
            }

            if (_sellPrice < 0 || _sellPrice >= prices.Count)
            {
                _sellPrice = Mathf.Clamp(sale.MarketIndex, 0, prices.Count - 1);
            }

            SellPriceView price = prices[_sellPrice];
            Pieces.ListingPreview(_body, brand, photo, sale.Sign, sale.SeenAs, price.Big, price.Small, sale.ListingLine, BigPhoto * 3 / 4);

            Pieces.AppKicker(_body, brand, sale.PriceTitle);
            Pieces.Steps(_body, brand, prices.Select(p => (p.Tag, p.Wait)).ToList(), _sellPrice, i =>
            {
                _sellPrice = i;
                Sounds.Play(Sound.PencilTap);
                Redraw();
            });

            // El papel: si se vende a ese precio, lo que te pagan, lo que se descuenta y lo que te queda.
            Pieces.Receipt(_body, sale.Note, null, price.Lines.Select(l => (l.Title, l.Amount, !l.Bad, (UnityEngine.Events.UnityAction?)null)).ToList(),
                (price.NetTitle, price.Net, price.NetGood), null);

            Pieces.AppKicker(_body, brand, sale.BrokerTitle);
            Pieces.Steps(_body, brand, new List<(string, string)> { (sale.WithoutBroker, string.Empty), (sale.WithBroker, string.Empty) }, _sellBroker ? 1 : 0, i =>
            {
                _sellBroker = i == 1;
                Redraw();
            });
            UiFactory.Label(_body, sale.BrokerNote, TextSize.Note, brand.MutedInk);

            int step = price.Index;
            bool broker = _sellBroker;
            Pieces.AppButton(_body, brand, sale.ListLabel, true, () => SellAction(presenter.ListHomeForSale(step, broker)));
            DrawSellMarket(sale, brand);
        }

        /// <summary>Publicada, esperando ofertas: tu aviso, las visitas del mes (idea 1) y, si pasan meses, bajar el precio (idea 4).</summary>
        private void DrawSellWaiting(LifePresenter presenter, SellHomeView sale, AppBrand brand, Texture? photo)
        {
            Pieces.ListingPreview(_body, brand, photo, sale.Sign, sale.SeenAs, sale.Price, sale.PriceSmall, sale.ListingLine, BigPhoto * 3 / 4);
            if (sale.Lowered.Length > 0)
            {
                UiFactory.Label(_body, sale.Lowered, TextSize.Body, brand.WordInk, TMPro.FontStyles.Bold, Face.Mono);
            }

            RectTransform card = Pieces.AppCard(_body, brand);
            UiFactory.Label(card, sale.Note, TextSize.Body, brand.Ink);
            if (sale.Visits.Length > 0)
            {
                UiFactory.Label(card, sale.Visits, TextSize.Subtitle, brand.Ink, TMPro.FontStyles.Bold);
                UiFactory.Label(card, sale.VisitsNote, TextSize.Note, brand.MutedInk);
            }

            if (sale.SuggestLower)
            {
                RectTransform lower = Pieces.AppCard(_body, brand);
                UiFactory.Label(lower, sale.LowerNote, TextSize.Body, brand.Ink);
                Pieces.AppButton(_body, brand, sale.LowerLabel, true, () => SellAction(presenter.LowerHomePrice()));
            }

            DrawSellMarket(sale, brand);
            Pieces.AppButton(_body, brand, sale.UnlistLabel, false, () =>
            {
                presenter.UnlistHomeForSale();
                Changed?.Invoke();
                Redraw();
            });
        }

        /// <summary>
        /// Las ofertas, una carta a la vez: a la derecha aceptas, a la izquierda pasas; los botones hacen lo
        /// mismo (nunca exige rapidez). Quien ofrece menos tiene además «Contraofertar al medio».
        /// </summary>
        private void DrawOffers(LifePresenter presenter, SellHomeView sale, AppBrand brand, Texture? photo)
        {
            IReadOnlyList<BuyerOfferView> offers = sale.Offers;
            string deck = string.Join(",", offers.Select(o => o.PersonId));
            if (deck != _sellDeck)
            {
                _sellDeck = deck;
                _sellCard = 0;
            }

            if (sale.Stage == "sin_publicar")
            {
                Pieces.CaptionPhoto(_body, photo, sale.ListingLine, BigPhoto / 2);
            }

            RectTransform intro = Pieces.AppCard(_body, brand);
            UiFactory.Label(intro, sale.Note, TextSize.Body, brand.Ink);
            if (sale.Lowered.Length > 0)
            {
                UiFactory.Label(intro, sale.Lowered, TextSize.Note, brand.WordInk, TMPro.FontStyles.Bold, Face.Mono);
            }

            if (_sellCard >= offers.Count)
            {
                RectTransform done = Pieces.AppCard(_body, brand);
                UiFactory.Label(done, presenter.Text("ui.arrendar.todos_pasados"), TextSize.Body, brand.Ink);
                Pieces.AppButton(_body, brand, presenter.Text("ui.arrendar.boton.ver_de_nuevo"), true, () =>
                {
                    _sellCard = 0;
                    Redraw();
                });
                if (sale.SuggestLower)
                {
                    UiFactory.Label(_body, sale.LowerNote, TextSize.Note, brand.MutedInk);
                    Pieces.AppButton(_body, brand, sale.LowerLabel, false, () => SellAction(presenter.LowerHomePrice()));
                }

                Pieces.AppButton(_body, brand, sale.UnlistLabel, false, () =>
                {
                    presenter.UnlistHomeForSale();
                    Changed?.Invoke();
                    Redraw();
                });
                return;
            }

            BuyerOfferView offer = offers[_sellCard];
            UiFactory.Label(_body, presenter.Text("ui.arrendar.carta_de", _sellCard + 1, offers.Count), TextSize.Note, brand.MutedInk, TMPro.FontStyles.Bold, Face.Mono)
                .alignment = TMPro.TextAlignmentOptions.Center;

            var facts = new List<(string, string, int)> { (offer.CreditStamp, offer.CreditLine, offer.Preapproved ? 1 : -1) };
            if (offer.LessStamp.Length > 0)
            {
                facts.Add((offer.LessStamp, offer.LessLine, 0));
            }

            var notes = new List<(string, bool)> { (offer.Offer + "  ·  " + offer.OfferSmall, true) };
            RectTransform card = Pieces.PersonCard(_body, brand, Faces.Of(presenter, offer.PersonId), offer.FullName, offer.Age, offer.Work,
                facts, offer.Quote, notes, offers.Count - _sellCard - 1);
            CardSwipe swipe = card.gameObject.AddComponent<CardSwipe>();
            int id = offer.PersonId;
            swipe.Chosen = side =>
            {
                if (side == 0)
                {
                    _sellCard++;
                    Sounds.Play(Sound.PageTurn);
                    Redraw();
                }
                else
                {
                    SellAction(presenter.AcceptHomeOffer(id, "suyo"));
                }
            };

            RectTransform buttons = UiFactory.Child(_body, "Botones");
            UnityEngine.UI.HorizontalLayoutGroup row = buttons.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            row.spacing = 16;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            Pieces.AppButton(buttons, brand, "× " + sale.PassLabel, false, () => swipe.Throw(0));
            Pieces.AppButton(buttons, brand, "✓ " + offer.AcceptLabel, true, () => swipe.Throw(1));
            if (offer.MiddleLabel.Length > 0)
            {
                Pieces.AppButton(_body, brand, offer.MiddleLabel, false, () => SellAction(presenter.AcceptHomeOffer(id, "medio")));
            }

            if (sale.Stage == "sin_publicar")
            {
                Pieces.AppButton(_body, brand, sale.UnlistLabel, false, () =>
                {
                    presenter.UnlistHomeForSale();
                    Changed?.Invoke();
                    Redraw();
                });
            }
        }

        /// <summary>La venta paso a paso, como el seguimiento de un envío: cada paso con su mes, el comprador y su último mensaje.</summary>
        private void DrawSaleTrack(LifePresenter presenter, SellHomeView sale, AppBrand brand, Texture? photo)
        {
            Pieces.CaptionPhoto(_body, photo, sale.ListingLine, BigPhoto / 2);
            Texture? face = sale.BuyerId > 0 ? Faces.Of(presenter, sale.BuyerId) : null;
            Pieces.AppPerson(_body, brand, face, sale.BuyerLine, sale.PriceSmall.Length > 0 ? sale.PriceSmall : sale.Price);
            Pieces.AppKicker(_body, brand, sale.TrackTitle);
            Pieces.Track(_body, brand, sale.Steps.Select(st => (st.Title, st.Note, st.When, st.State)).ToList());
            if (sale.BuyerMessage.Length > 0)
            {
                Pieces.ChatPeek(_body, brand, face, presenter.Text("ui.arrendar.mensaje_titulo"), sale.BuyerMessage, sale.BuyerMessageWhen);
            }

            if (sale.MoveNote.Length > 0)
            {
                RectTransform move = Pieces.AppCard(_body, brand);
                UiFactory.Label(move, sale.MoveNote, TextSize.Body, brand.Ink, TMPro.FontStyles.Bold);
            }

            UiFactory.Label(_body, sale.BackOutNote, TextSize.Note, brand.MutedInk);
            Pieces.AppButton(_body, brand, sale.BackOutLabel, false, () => SellAction(presenter.BackOutOfSale()));
        }

        /// <summary>Lo que valió tu casa cada año (idea 3) y las casas como la tuya vendidas cerca (idea 2).</summary>
        private void DrawSellMarket(SellHomeView sale, AppBrand brand)
        {
            if (sale.History.Count >= 2)
            {
                Pieces.AppKicker(_body, brand, sale.HistoryTitle);
                Pieces.Graph(_body, sale.History, sale.History.Count - 1, sale.HistoryFirst, sale.HistoryLast, sale.HistoryNote);
            }

            if (sale.Nearby.Count > 0)
            {
                Pieces.AppKicker(_body, brand, sale.NearbyTitle);
                RectTransform card = Pieces.AppCard(_body, brand, 28, 10);
                foreach (SellLineView line in sale.Nearby)
                {
                    UiFactory.Label(card, line.Amount + "  ·  " + line.Note, TextSize.Body, brand.Ink, TMPro.FontStyles.Bold, Face.Mono);
                    UiFactory.Label(card, line.Title, TextSize.Note, brand.MutedInk);
                }
            }
        }

        /// <summary>Vendida: la última foto de la casa y la liquidación en papel con timbre VENDIDA.</summary>
        private void DrawSold(LifePresenter presenter, SoldHomeView sold)
        {
            Top(presenter.Text("ui.vender.pagina.vendida"));
            Pieces.CaptionPhoto(_body, _photos!.Get(sold.TypeId, sold.FormId, sold.Class), sold.LastTitle, BigPhoto * 3 / 4);
            RectTransform receipt = Pieces.Receipt(_body, sold.Title, sold.Heading,
                sold.Lines.Select(l => (l.Note.Length > 0 ? l.Title + " · " + l.Note : l.Title, l.Amount, !l.Bad, (UnityEngine.Events.UnityAction?)null)).ToList(),
                (sold.NetTitle, sold.Net, sold.NetGood), null);
            Pieces.ReceiptStamp(receipt, sold.Stamp, false);
            Pieces.BigNumber(_body, sold.GainTitle, sold.Gain, sold.GainNote);
        }

        /// <summary>Lo que respondió una acción de la venta: se queda en la app (bloque arriba), con su sonido.</summary>
        private void SellAction(HousingAnswerView answer)
        {
            _sellCard = 0;
            RentAction(answer);
        }
    }
}

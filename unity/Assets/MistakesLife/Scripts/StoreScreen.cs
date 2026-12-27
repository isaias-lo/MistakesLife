#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Store;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La Tienda del menú (A "La repisa", con las ideas 12 a 17; elegida por Isaias el 26-12-2026:
    /// https://claude.ai/artifact/9yFofg61JPMjugxaoPJNFQ). Una repisa de madera en 3D donde cada compra es un
    /// objeto con su etiqueta; al tocarlo se abre su ficha, y después de pagar sale la boleta con su timbre y
    /// un agradecimiento. Es el único lugar que cobra plata real y vive afuera de la vida.
    /// Regla: aquí no se decide nada; qué se vende y qué abre cada compra lo dice el núcleo
    /// (<see cref="StoreCatalog"/>, <see cref="PurchaseBook"/>). Sin cuentas regresivas, precios tachados ni
    /// monedas inventadas (idea 16).
    /// </summary>
    public sealed class StoreScreen
    {
        /// <summary>Las páginas de la Tienda.</summary>
        public enum Page
        {
            /// <summary>La repisa con todo.</summary>
            Shelf,

            /// <summary>La ficha de un objeto.</summary>
            Product,

            /// <summary>La ventana de pago de mentira del armado de prueba.</summary>
            Pay,

            /// <summary>La boleta de lo recién comprado.</summary>
            Receipt,

            /// <summary>Google espera el pago.</summary>
            Waiting,

            /// <summary>Tus compras.</summary>
            Purchases,
        }

        /// <summary>Alto de la foto de la repisa por cada unidad de ancho (1080 × 1660).</summary>
        private const float ShelfRatio = 1660f / 1080f;

        /// <summary>El ancho de la interfaz: el lienzo siempre mide 1080 de ancho (ver <see cref="UiFactory.CreateCanvas"/>).</summary>
        private const float ScreenWidth = 1080f;
        private const int ProductPhotoHeight = 600;

        /// <summary>Lo que las etiquetas de abajo cuelgan por debajo de la foto.</summary>
        private const int TagOverhang = 60;

        /// <summary>El historial de compras de Google Play, donde se pide una devolución.</summary>
        private const string RefundPage = "https://play.google.com/store/account/orderhistory";

        /// <summary>
        /// Dónde está cada objeto en la foto (izquierda, arriba, ancho y alto, de 0 a 1), a qué altura va su
        /// etiqueta, y su foto de cerca con su forma (ancho dividido por alto). Si cambia la foto (tools/blender/tienda/repisa.py), cambian estas zonas.
        /// </summary>
        private static readonly Dictionary<string, (Rect Spot, float Tag, string Picture, float Aspect)> Spots =
            new Dictionary<string, (Rect, float, string, float)>
            {
                [StoreCatalog.Creator] = (new Rect(0.05f, 0.03f, 0.90f, 0.40f), 0.89f, "Tienda/creador", 1.5f),
                [StoreCatalog.TimeMachine] = (new Rect(0.05f, 0.46f, 0.42f, 0.28f), 0.80f, "Tienda/volver_al_pasado", 1f),
                [StoreCatalog.SecondWind] = (new Rect(0.52f, 0.46f, 0.42f, 0.28f), 0.80f, "Tienda/segundo_aliento", 1f),
                [StoreCatalog.NoAds] = (new Rect(0.05f, 0.77f, 0.42f, 0.23f), 0.83f, "Tienda/sin_anuncios", 1f),
                [StoreCatalog.Countries] = (new Rect(0.52f, 0.77f, 0.42f, 0.23f), 0.83f, "Tienda/paises", 1f),
            };

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private readonly PlayerPortrait _portrait;
        private RectTransform? _layer;
        private string _product = StoreCatalog.Creator;
        private bool _restored;

        public StoreScreen(Transform parent, ContentDatabase content, PlayerPortrait portrait)
        {
            _parent = parent;
            _content = content;
            _portrait = portrait;
        }

        /// <summary>La vida en curso, o null si no hay.</summary>
        public Func<LifePresenter?>? CurrentLife { get; set; }

        /// <summary>Se llama cuando algo quedó pagado, para abrirlo en la vida en curso.</summary>
        public Action? Purchased { get; set; }

        /// <summary>Se llama al tocar "Seguir con la vida de...".</summary>
        public Action? ContinueLife { get; set; }

        public bool IsOpen => _layer != null;

        /// <summary>Abre la repisa.</summary>
        public void Show() => Open(Page.Shelf);

        /// <summary>Abre Tus compras (desde Configuración).</summary>
        public void ShowPurchases()
        {
            _restored = false;
            Open(Page.Purchases);
        }

        /// <summary>Abre una página con un producto, para las capturas.</summary>
        public void ShowForCapture(Page page, string productId)
        {
            _product = productId;
            Open(page);
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_layer.gameObject);
                _layer = null;
            }
        }

        private void Open(Page page)
        {
            if (page == Page.Product && PurchaseStore.Book.IsPending(_product))
            {
                page = Page.Waiting;
            }

            Close();
            _layer = UiFactory.Overlay(_parent, "Tienda", Theme.StoreBack);
            VerticalLayoutGroup stack = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            switch (page)
            {
                case Page.Product:
                    DrawProduct(Product);
                    break;
                case Page.Pay:
                    DrawPay(Product);
                    break;
                case Page.Receipt:
                    DrawReceipt(Product);
                    break;
                case Page.Waiting:
                    DrawWaiting(Product);
                    break;
                case Page.Purchases:
                    DrawPurchases();
                    break;
                default:
                    DrawShelf();
                    break;
            }

            // Toda página empieza arriba, aunque sea más larga que la pantalla.
            Canvas.ForceUpdateCanvases();
            _layer.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition = 1f;
        }

        private StoreProduct Product => StoreCatalog.Find(_product)!;

        private void OpenProduct(string productId)
        {
            Sounds.Play(Sound.PencilTap);
            _product = productId;
            Open(Page.Product);
        }

        // ─── La repisa ───

        private void DrawShelf()
        {
            RectTransform top = Top(Text("ui.tienda.titulo"), Close);
            RectTransform mine = UiFactory.Child(top, "Tus compras");
            Image mineBack = UiFactory.RoundedImage(mine.gameObject, Theme.StoreCard);
            Button open = mine.gameObject.AddComponent<Button>();
            open.targetGraphic = mineBack;
            open.onClick.AddListener(ShowPurchases);
            HorizontalLayoutGroup pad = mine.gameObject.AddComponent<HorizontalLayoutGroup>();
            pad.padding = new RectOffset(36, 36, 0, 0);
            pad.childAlignment = TextAnchor.MiddleCenter;
            pad.childControlWidth = true;
            pad.childControlHeight = true;
            pad.childForceExpandWidth = false;
            pad.childForceExpandHeight = false;
            mine.gameObject.AddComponent<LayoutElement>().minHeight = Pieces.ButtonHeight;
            TextMeshProUGUI word = UiFactory.Label(mine, Text("ui.tienda.tus_compras"), TextSize.Body, Theme.BrandInk, FontStyles.Bold);
            word.textWrappingMode = TextWrappingModes.NoWrap;

            RectTransform page = Scroll(0, 0);
            // Las etiquetas van sobre la foto y no dentro: las de abajo cuelgan del borde de la repisa sin tapar los objetos.
            RectTransform shelf = UiFactory.Child(page, "Repisa");
            int height = Mathf.RoundToInt(ScreenWidth * ShelfRatio);
            shelf.gameObject.AddComponent<LayoutElement>().minHeight = height;
            UiFactory.Stretch(Pieces.StorePhoto(shelf, "Tienda/repisa", 1f / ShelfRatio, height));
            foreach (StoreProduct product in StoreCatalog.All)
            {
                (Rect spot, float tag, _, _) = Spots[product.Id];
                string id = product.Id;
                Pieces.ShelfSpot(shelf, spot, tag, Text(product.TextKey + ".nombre"), PriceLine(product), StampOf(product), PurchaseStore.Book.IsPending(id), () => OpenProduct(id));
            }

            RectTransform note = UiFactory.Column(page, "Nota", 0, 12);
            note.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 32 + TagOverhang, 40);
            UiFactory.Label(note, Text("ui.tienda.nota"), TextSize.Note, Theme.BrandInk);
            UiFactory.Label(note, Text(PurchaseStore.IsTest ? "ui.tienda.de_prueba" : "ui.tienda.cerrada"), TextSize.Note, Theme.BrandInk);
        }

        /// <summary>Lo que dice la etiqueta: el precio, "Gratis", "Comprado" o que llega pronto.</summary>
        private string PriceLine(StoreProduct product)
        {
            PurchaseBook book = PurchaseStore.Book;
            if (product.Kind == StoreProductKind.Included)
            {
                return Text("ui.tienda.gratis");
            }

            if (book.Owns(product.Id))
            {
                return Text("ui.tienda.comprado");
            }

            if (book.Unused(product.Id) > 0)
            {
                return Text("ui.tienda.te_quedan", book.Unused(product.Id));
            }

            if (book.IsPending(product.Id))
            {
                return Text("ui.tienda.falta_pago");
            }

            return IsComing(product) ? Text("ui.tienda.pronto") : PurchaseStore.PriceOf(product);
        }

        /// <summary>Si todavía no se vende porque le falta algo (en el armado de prueba, lo que tiene una parte hecha sí se prueba).</summary>
        private static bool IsComing(StoreProduct product) =>
            product.Status == StoreProductStatus.NotBuilt || (product.Status == StoreProductStatus.Partial && !PurchaseStore.IsTest);

        private string? StampOf(StoreProduct product)
        {
            if (product.Kind != StoreProductKind.Included && PurchaseStore.Book.Owns(product.Id))
            {
                return Text("ui.tienda.timbre_tuyo");
            }

            return PurchaseStore.Book.IsPending(product.Id) ? Text("ui.tienda.timbre_espera") : null;
        }

        // ─── La ficha ───

        private void DrawProduct(StoreProduct product)
        {
            Top(Text(product.TextKey + ".nombre"), Show);
            RectTransform page = Scroll(0, 0);
            Pieces.StorePhoto(page, Spots[product.Id].Picture, Spots[product.Id].Aspect, ProductPhotoHeight);
            RectTransform body = UiFactory.Column(page, "Ficha", 44, 28);
            UiFactory.Label(body, Text(product.TextKey + ".titulo"), TextSize.BigTitle, Theme.BrandInk, FontStyles.Normal, Face.Title);
            InYourLife(body, product);
            UiFactory.Label(body, Text(product.TextKey + ".que_es"), TextSize.Body, Theme.BrandInk);

            RectTransform boxes = Row(body, "Cajas", 24);
            boxes.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            boxes.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            foreach (string box in new[] { ".caja1", ".caja2" })
            {
                RectTransform drawn = Pieces.StoreBox(boxes, Text(product.TextKey + box), Text(product.TextKey + box + ".linea"));
                LayoutElement size = drawn.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = 0;
                size.flexibleWidth = 1;
            }

            if (product.Status != StoreProductStatus.Ready)
            {
                Pieces.StoreBox(body, Text(product.Status == StoreProductStatus.Partial ? "ui.tienda.falta_parte" : "ui.tienda.falta_titulo"), Text(product.TextKey + ".falta"));
            }

            Buy(product);
        }

        /// <summary>"En la vida de Vicente" (idea 12): su cara y lo que podría hacer hoy con esto, o lo que le falta.</summary>
        private void InYourLife(Transform parent, StoreProduct product)
        {
            StoreFitView? fit = CurrentLife?.Invoke()?.StoreFit(product.Id);
            if (fit == null)
            {
                return;
            }

            RectTransform card = Row(parent, "En tu vida", 28);
            UiFactory.RoundedImage(card.gameObject, Theme.Accent);
            card.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(28, 28, 22, 22);
            ProfileScreen.PortraitImage(card, _portrait.Texture, 132);
            RectTransform words = UiFactory.Column(card, "Palabras", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, fit.Title, TextSize.Body, Theme.AccentText, FontStyles.Bold);
            UiFactory.Label(words, fit.Line, TextSize.Body, Theme.AccentText);
        }

        /// <summary>Abajo, siempre a la vista: comprar con su precio, o por qué todavía no se puede.</summary>
        private void Buy(StoreProduct product)
        {
            PurchaseBook book = PurchaseStore.Book;
            RectTransform foot = Foot();
            if (product.Kind == StoreProductKind.Included)
            {
                Outlined(foot, Text("ui.tienda.volver_repisa"), ButtonKind.Secondary, Show);
            }
            else if (book.Owns(product.Id))
            {
                Centered(foot, Text("ui.tienda.ya_es_tuyo") + ". " + Text(product.TextKey + ".abre"));
                Outlined(foot, Text("ui.tienda.tus_compras"), ButtonKind.Secondary, ShowPurchases);
            }
            else if (PurchaseStore.CanBuy(product))
            {
                Pieces.Button(foot, Text("ui.tienda.comprar", PurchaseStore.PriceOf(product)), ButtonKind.Primary, () => Open(Page.Pay));
                Centered(foot, Text(product.Kind == StoreProductKind.Consumable ? "ui.tienda.por_uso" : "ui.tienda.un_pago"));
            }
            else
            {
                Centered(foot, Text("ui.tienda.precio_sera", PurchaseStore.PriceOf(product)));
                if (!IsComing(product))
                {
                    Centered(foot, Text("ui.tienda.cerrada"));
                }

                Outlined(foot, Text("ui.tienda.volver_repisa"), ButtonKind.Secondary, Show);
            }
        }

        // ─── El pago (de mentira, hasta P8) ───

        private void DrawPay(StoreProduct product)
        {
            Top(Text(product.TextKey + ".nombre"), () => Open(Page.Product));
            RectTransform page = Scroll(44, 32);
            Pieces.StorePhoto(page, Spots[product.Id].Picture, Spots[product.Id].Aspect, ProductPhotoHeight);
            RectTransform paper = UiFactory.Column(page, "Pago", 44, 18, Theme.StoreTag);
            UiFactory.Label(paper, Text("ui.tienda.pago_titulo"), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(paper, Text("ui.tienda.pago_linea"), TextSize.Body, Theme.PaperInk);
            RectTransform foot = Foot();
            Pieces.Button(foot, Text("ui.tienda.pago_si"), ButtonKind.Primary, () => Finish(product, PurchaseStore.NewTestOrder(), PurchaseState.Paid));
            Outlined(foot, Text("ui.tienda.pago_espera"), ButtonKind.Secondary, () => Finish(product, PurchaseStore.NewTestOrder(), PurchaseState.Pending));
            Outlined(foot, Text("ui.tienda.pago_no"), ButtonKind.Secondary, () => Open(Page.Product));
        }

        /// <summary>Anota la compra, la guarda y muestra su boleta (o que falta el pago).</summary>
        private void Finish(StoreProduct product, string order, PurchaseState state)
        {
            _product = product.Id;
            bool paid = PurchaseStore.Book.Register(order, product.Id, PurchaseStore.PriceOf(product), state);
            PurchaseStore.Save();
            if (paid)
            {
                Purchased?.Invoke();
            }

            Open(paid ? Page.Receipt : Page.Waiting);
        }

        // ─── Boleta y espera ───

        private void DrawReceipt(StoreProduct product)
        {
            Top(Text("ui.tienda.boleta_titulo"), Show);
            RectTransform page = Scroll(44, 36);
            string price = PurchaseStore.Book.Purchases.LastOrDefault(p => p.ProductId == product.Id)?.Price ?? PurchaseStore.PriceOf(product);
            RectTransform paper = Pieces.Receipt(page, Text(product.TextKey + ".nombre"), null, new (string, string, bool, UnityEngine.Events.UnityAction?)[]
            {
                (Text("ui.tienda.boleta.cobro"), Text(PurchaseStore.IsTest ? "ui.tienda.boleta.prueba" : "ui.tienda.boleta.google"), true, null),
                (Text("ui.tienda.boleta.sirve"), Text(product.Kind == StoreProductKind.Consumable ? "ui.tienda.boleta.un_uso" : "ui.tienda.boleta.todas"), true, null),
            }, (Text("ui.tienda.boleta.total"), price, true), Text("ui.tienda.boleta.gracias"));
            // El agradecimiento por colaborar (pedido de Isaias del 26-12-2026): la frase corta a mano y el resto en letra impresa.
            UiFactory.Label(paper, Text("ui.tienda.gracias_linea"), TextSize.Note, Theme.PaperInk);
            Moves.StampHit(Pieces.ReceiptStamp(paper, Text("ui.tienda.timbre_pagado"), false, true));

            Pieces.StorePhoto(page, Spots[product.Id].Picture, Spots[product.Id].Aspect, 460);
            UiFactory.Label(page, Text(product.TextKey + ".abre"), TextSize.Body, Theme.BrandInk);
            ContinueFoot(ButtonKind.Primary);
        }

        private void DrawWaiting(StoreProduct product)
        {
            Top(Text("ui.tienda.espera_titulo"), Show);
            RectTransform page = Scroll(44, 36);
            Purchase? waiting = PurchaseStore.Book.Purchases.LastOrDefault(p => p.ProductId == product.Id && p.State == PurchaseState.Pending);
            RectTransform paper = Pieces.Receipt(page, Text(product.TextKey + ".nombre"), null,
                Array.Empty<(string, string, bool, UnityEngine.Events.UnityAction?)>(),
                (Text("ui.tienda.boleta.total"), waiting?.Price ?? PurchaseStore.PriceOf(product), true), null);
            Pieces.ReceiptStamp(paper, Text("ui.tienda.timbre_espera"), false, true, Theme.PaperInk);
            UiFactory.Label(page, Text("ui.tienda.espera_linea"), TextSize.Body, Theme.BrandInk);
            Pieces.StorePhoto(page, Spots[product.Id].Picture, Spots[product.Id].Aspect, 460);
            RectTransform foot = ContinueFoot(ButtonKind.Secondary);
            if (PurchaseStore.IsTest && waiting != null)
            {
                string order = waiting.Order;
                Outlined(foot, Text("ui.tienda.pago_si"), ButtonKind.Secondary, () => Finish(product, order, PurchaseState.Paid));
            }
        }

        /// <summary>Volver a tu vida con un toque, si hay una, y volver a la repisa.</summary>
        private RectTransform ContinueFoot(ButtonKind kind)
        {
            RectTransform foot = Foot();
            LifeSnapshot? life = CurrentLife?.Invoke()?.Snapshot();
            if (life != null && life.Phase != LifePhase.Over)
            {
                string name = CurrentLife!.Invoke()!.Session.World.Player.FirstName;
                Outlined(foot, Text("ui.tienda.seguir_vida", name), kind, () =>
                {
                    Close();
                    ContinueLife?.Invoke();
                });
            }

            Outlined(foot, Text("ui.tienda.volver_repisa"), ButtonKind.Secondary, Show);
            return foot;
        }

        // ─── Tus compras ───

        private void DrawPurchases()
        {
            Top(Text("ui.tienda.tus_compras"), Show);
            RectTransform page = Scroll(44, 28);
            PurchaseBook book = PurchaseStore.Book;
            foreach (StoreProduct product in StoreCatalog.All)
            {
                bool pending = book.IsPending(product.Id);
                if (!book.Owns(product.Id) && book.Unused(product.Id) == 0 && !pending)
                {
                    continue;
                }

                string detail = product.Kind == StoreProductKind.Included ? Text("ui.tienda.creador.caja1")
                    : product.Kind == StoreProductKind.Consumable && !pending ? Text("ui.tienda.te_quedan", book.Unused(product.Id))
                    : Text("ui.tienda.boleta.todas");
                string? stamp = pending ? Text("ui.tienda.timbre_espera")
                    : product.Kind == StoreProductKind.Included ? null : Text("ui.tienda.timbre_pagado");
                string id = product.Id;
                Pieces.StorePurchase(page, Spots[product.Id].Picture, Spots[product.Id].Aspect, Text(product.TextKey + ".nombre"), detail, stamp, pending, () => OpenProduct(id));
            }

            UiFactory.Label(page, Text("ui.tienda.compras_nuevo"), TextSize.Note, Theme.BrandInk);
            RectTransform foot = Foot();
            if (!PurchaseStore.IsTest)
            {
                // Mientras no haya cobro de verdad no hay nada que recuperar ni que devolver.
                Centered(foot, Text("ui.tienda.cerrada"));
                return;
            }

            UiFactory.Label(page, Text("ui.tienda.compras_celular"), TextSize.Note, Theme.BrandInk);
            if (_restored)
            {
                Centered(foot, Text("ui.tienda.recuperadas"));
            }

            Outlined(foot, Text("ui.tienda.recuperar"), ButtonKind.Secondary, () =>
            {
                Purchased?.Invoke();
                _restored = true;
                Open(Page.Purchases);
            });
            Outlined(foot, Text("ui.tienda.devolucion"), ButtonKind.Secondary, () => Application.OpenURL(RefundPage));
        }

        // ─── Partes comunes de esta pantalla ───

        /// <summary>Un botón de la Tienda: como su fondo siempre es oscuro, el borde y la letra van claros también de día.</summary>
        private static void Outlined(Transform parent, string text, ButtonKind kind, UnityEngine.Events.UnityAction onClick) =>
            Pieces.Button(parent, text, kind, onClick, null, Theme.BrandInk);

        /// <summary>Arriba, compacto y sin franja: el botón Volver y el nombre de la página.</summary>
        private RectTransform Top(string title, UnityEngine.Events.UnityAction back)
        {
            RectTransform top = Row(_layer!, "Arriba", 28);
            top.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(36, 36, 32, 28);
            RectTransform square = UiFactory.Child(top, "Volver");
            Image image = UiFactory.RoundedImage(square.gameObject, Theme.StoreCard);
            Button button = square.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.WoodKnock);
                back();
            });
            LayoutElement size = square.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = Pieces.ButtonHeight;
            size.minHeight = size.preferredHeight = Pieces.ButtonHeight;
            TextMeshProUGUI arrow = UiFactory.Label(square, "‹", TextSize.BigTitle, Theme.BrandInk, FontStyles.Bold);
            UiFactory.Stretch(arrow.rectTransform);
            arrow.alignment = TextAlignmentOptions.Center;
            UiFactory.Label(top, title, TextSize.Title, Theme.BrandInk, FontStyles.Normal, Face.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return top;
        }

        /// <summary>El cuerpo de la página, con scroll y sin fondo propio.</summary>
        private RectTransform Scroll(int padding, int spacing)
        {
            RectTransform page = UiFactory.ScrollColumn(_layer!, "Pagina", padding, spacing);
            page.parent.parent.GetComponent<Image>().color = Color.clear;
            return page;
        }

        /// <summary>Los botones de abajo, siempre a la vista.</summary>
        private RectTransform Foot()
        {
            RectTransform foot = UiFactory.Column(_layer!, "Abajo", 0, 18);
            foot.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 24, 40);
            return foot;
        }

        private static void Centered(Transform parent, string text) =>
            UiFactory.Label(parent, text, TextSize.Note, Theme.BrandInk).alignment = TextAlignmentOptions.Center;

        private static RectTransform Row(Transform parent, string name, int spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        private string Text(string key, params object[] values)
        {
            LifePresenter? life = CurrentLife?.Invoke();
            string text = life != null ? life.Text(key) : _content.Text(key);
            return values.Length == 0 ? text : string.Format(System.Globalization.CultureInfo.InvariantCulture, text, values);
        }
    }
}

#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu tiempo libre" (12-12-2026, pedido de Isaias: "que se pueda administrar el tiempo desde
    /// ahí... en qué se gasta, por qué tengo menos, por qué tengo más, cómo puedo hacer más"). Se
    /// abre tocando el reloj rosa de la cabecera. A pantalla completa, con la franja Pacífico y tres
    /// pestañas:
    /// 1) Este mes: los relojes que te quedan, la boleta del mes (de dónde sale cada uno, con su
    ///    signo) y en qué se te fueron.
    /// 2) A qué se va: tu mes repartido en una barra (cada cosa de tu vida se lleva su tramo y el
    ///    rosa es lo tuyo) y cada causa con su frase.
    /// 3) Ganar tiempo: lo que puedes pagar cada mes para tener más (súper a domicilio, ayuda en la
    ///    casa). Elegir una opción abre una carta al centro con el fondo bloqueado (regla de cartas
    ///    del 11-12): lo que ganas y lo que pierdes, y se confirma con un botón. Se timbra la boleta.
    /// Solo dibuja lo que da el núcleo (LifePresenter.FreeTimePlan()): nada se inventa aquí.
    /// </summary>
    public sealed class FreeTimeScreen
    {
        /// <summary>Las tres pestañas, en orden.</summary>
        public enum Tab
        {
            Month,
            Where,
            Gain,
        }

        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _tabs = null!;
        private RectTransform _body = null!;
        private RectTransform? _card;
        private LifePresenter? _presenter;
        private Tab _tab;

        // La boleta timbrada después de activar algo (se muestra una vez, arriba de Ganar tiempo).
        private BudgetReceiptView? _done;

        public FreeTimeScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Se avisa cuando algo cambió (activaste algo): la pantalla principal se redibuja.</summary>
        public UnityAction? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter, Tab tab = Tab.Month)
        {
            Ensure();
            _presenter = presenter;
            _tab = tab;
            _done = null;
            CloseCard();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw(true);
        }

        public void Close()
        {
            CloseCard();
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Para las capturas: abre la carta de activar la primera opción que devuelve tiempo.</summary>
        public void OfferCardForCapture()
        {
            FreeTimePlanView? plan = _presenter?.FreeTimePlan();
            // La primera oferta que todavía tenga algo por activar (la que ya tienes no abre carta).
            foreach (FreeTimeOfferView offer in plan?.Offers.Where(o => o.Item.CanChange) ?? Enumerable.Empty<FreeTimeOfferView>())
            {
                BudgetOptionView? option = offer.Item.Options.Where(o => !o.Selected && offer.GainOf(o.Id) > 0)
                    .OrderBy(o => offer.GainOf(o.Id)).FirstOrDefault();
                if (option != null)
                {
                    OpenCard(offer, option);
                    return;
                }
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu tiempo libre", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _tabs = UiFactory.Column(_layer, "Pestañas", 0, 0);
            _tabs.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 8, 0);
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 48, 28);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        private void Back()
        {
            if (_card != null)
            {
                CloseCard();
                return;
            }

            Sounds.Play(Sound.WoodKnock);
            Close();
        }

        private void Draw(bool moving)
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_top);
            UiFactory.Clear(_tabs);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            Pieces.TopBar(_top, presenter.Text("ui.tiempo_libre.titulo"), Back);
            FreeTimePlanView? plan = presenter.FreeTimePlan();
            if (plan == null)
            {
                return;
            }

            Pieces.Tabs(_tabs, new[]
            {
                presenter.Text("ui.tiempo_libre.este_mes"),
                presenter.Text("ui.tiempo_libre.a_que_se_va"),
                presenter.Text("ui.tiempo_libre.ganar"),
            }, (int)_tab, index =>
            {
                Sounds.Play(Sound.PageTurn);
                _tab = (Tab)index;
                _done = null;
                Draw(false);
            });

            switch (_tab)
            {
                case Tab.Month:
                    DrawMonth(presenter, plan, moving);
                    break;
                case Tab.Where:
                    DrawWhere(presenter, plan, moving);
                    break;
                default:
                    DrawGain(presenter, plan, moving);
                    break;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            if (_body.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        // ─── Este mes ───

        /// <summary>Los relojes que te quedan, la boleta del mes y en qué se te fueron.</summary>
        private void DrawMonth(LifePresenter presenter, FreeTimePlanView plan, bool moving)
        {
            DrawHero(presenter, plan, moving);

            // La boleta del mes: de dónde sale cada tiempo libre, con su signo. Lo que devuelve lo
            // que pagas va en verde (entra); lo que se lleva tu vida, en rojo de imprenta.
            var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)>
            {
                (presenter.Text("ui.tiempo_libre.base_corto"), "+" + plan.Base, true, null),
            };
            UnityAction toWhere = () => Open(Tab.Where);
            UnityAction toGain = () => Open(Tab.Gain);
            foreach (FreeTimeLineView take in plan.Takes)
            {
                lines.Add((take.Label, take.AmountLabel, false, toWhere));
            }

            foreach (FreeTimeLineView give in plan.Gives)
            {
                lines.Add((give.Label, give.AmountLabel, true, toGain));
            }

            RectTransform receipt = Pieces.Receipt(_body, presenter.Text("ui.tiempo_libre.boleta"), plan.MonthLabel, lines,
                (presenter.Text("ui.tiempo_libre.total"), plan.Total.ToString(), true), plan.LimitNote.Length > 0 ? plan.LimitNote : null);
            RectTransform stamp = Pieces.ReceiptStamp(receipt, plan.MonthLabel.ToUpperInvariant(), false, clearTitle: true);
            if (moving)
            {
                Moves.StampHit(stamp, 0.6f);
            }

            Pieces.Section(_body, presenter.Text("ui.tiempo_libre.lo_que_hiciste"), plan.Used > 0 ? presenter.Text("ui.tiempo_libre.usaste_n", plan.Used) : null);
            if (plan.Spent.Count == 0)
            {
                UiFactory.Label(_body, plan.SpentEmpty, TextSize.Body, Theme.MutedInk);
            }

            foreach (FreeTimeSpentView spent in plan.Spent)
            {
                Pieces.FreeTimeCause(_body, spent.Icon, spent.Label, string.Join(" · ", spent.Items), -spent.Amount, "−" + spent.Amount);
            }

            DrawExplain(presenter, plan);
        }

        /// <summary>
        /// Lo primero que se ve: el mes en chico, el número grande en rosa con su reloj ("3 de 5"),
        /// por qué tienes esos y un reloj por cada uno (rosas los que quedan).
        /// </summary>
        private void DrawHero(LifePresenter presenter, FreeTimePlanView plan, bool moving)
        {
            RectTransform hero = UiFactory.Column(_body, "Tu tiempo este mes", 0, 18, Theme.Panel);
            hero.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 34, 38);
            UiFactory.Label(hero, plan.MonthLabel.ToUpperInvariant() + " · " + presenter.Text("ui.tiempo_libre.titulo").ToUpperInvariant(),
                TextSize.Note, Theme.FadedInk, FontStyles.Bold, Face.Mono);

            RectTransform big = UiFactory.Child(hero, "Número");
            HorizontalLayoutGroup bigLayout = big.gameObject.AddComponent<HorizontalLayoutGroup>();
            bigLayout.spacing = 22;
            bigLayout.childAlignment = TextAnchor.MiddleLeft;
            bigLayout.childControlWidth = true;
            bigLayout.childControlHeight = true;
            bigLayout.childForceExpandWidth = false;
            bigLayout.childForceExpandHeight = false;
            Icons.Place(big, Icons.FreeTime, 120, Theme.FreeTime);
            TextMeshProUGUI number = UiFactory.Label(big, plan.Left.ToString(), TextSize.Score, Theme.FreeTime, FontStyles.Bold, Face.Mono);
            number.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI of = UiFactory.Label(big, presenter.Text("ui.tiempo_libre.de_n", plan.Total), TextSize.Title, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            of.textWrappingMode = TextWrappingModes.NoWrap;
            if (moving && plan.Left > 0)
            {
                Moves.Count(number, plan.Total, plan.Left, n => decimal.Round(n).ToString("0"), 0.6f);
            }

            UiFactory.Label(hero, plan.Why, TextSize.Body, Theme.Ink);
            if (plan.Total > 0)
            {
                Pieces.FreeTimeClocks(hero, plan.Left, plan.Total, 56);
            }

            UiFactory.Label(hero, plan.Left > 0 ? presenter.Text("ui.tiempo_libre.vuelve") : presenter.Text("ui.tardes.no_quedan"),
                TextSize.Note, Theme.MutedInk);
            if (moving)
            {
                Moves.FadeIn(hero.gameObject, 0.3f);
            }
        }

        /// <summary>Qué es el tiempo libre, siempre al final de la hoja, en un papel chico con el reloj.</summary>
        private void DrawExplain(LifePresenter presenter, FreeTimePlanView plan)
        {
            RectTransform box = UiFactory.Column(_body, "Qué es", 0, 12, Theme.Card);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 28, 30);
            RectTransform head = UiFactory.Child(box, "Título");
            HorizontalLayoutGroup headLayout = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            headLayout.spacing = 16;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            headLayout.childControlWidth = true;
            headLayout.childControlHeight = true;
            headLayout.childForceExpandWidth = false;
            headLayout.childForceExpandHeight = false;
            Icons.Place(head, Icons.FreeTime, 48, Theme.FreeTime);
            UiFactory.Label(head, presenter.Text("ui.tiempo_libre.que_es_titulo"), TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(box, plan.Explain, TextSize.Note, Theme.MutedInk);
            UiFactory.Label(box, presenter.Text("ui.tiempo_libre.energia"), TextSize.Note, Theme.MutedInk);
        }

        // ─── A qué se va ───

        /// <summary>Tu mes repartido en una barra y cada causa con su frase, primero lo que se lleva y después lo que devuelve.</summary>
        private void DrawWhere(LifePresenter presenter, FreeTimePlanView plan, bool moving)
        {
            UiFactory.Label(_body, plan.Why, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            RectTransform bar = Pieces.FreeTimeMonthBar(_body, plan.Takes.Select(t => (t.Icon, -t.Amount)).ToList(), plan.Total,
                plan.BaseLabel + " · " + presenter.Text("ui.tiempo_libre.para_ti", plan.Total));
            if (moving)
            {
                Moves.FadeIn(bar.gameObject, 0.4f);
            }

            if (plan.Takes.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.tiempo_libre.se_lleva"), "−" + plan.Takes.Sum(t => -t.Amount));
                foreach (FreeTimeLineView take in plan.Takes)
                {
                    Pieces.FreeTimeCause(_body, take.Icon, take.Label, take.Detail, take.Amount, take.AmountLabel);
                }
            }

            Pieces.Section(_body, presenter.Text("ui.tiempo_libre.te_devuelve"), plan.Gives.Count > 0 ? "+" + plan.Gives.Sum(g => g.Amount) : null);
            if (plan.Gives.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.tiempo_libre.nada_devuelve"), TextSize.Body, Theme.MutedInk);
            }

            foreach (FreeTimeLineView give in plan.Gives)
            {
                Pieces.FreeTimeCause(_body, give.Icon, give.Label, give.Detail, give.Amount, give.AmountLabel + " " + presenter.Text("ui.tiempo_libre.al_mes"));
            }

            if (plan.LimitNote.Length > 0)
            {
                Note(plan.LimitNote);
            }

            Pieces.Button(_body, presenter.Text("ui.tiempo_libre.ir_a_ganar"), ButtonKind.Secondary, () => Open(Tab.Gain));
        }

        // ─── Ganar tiempo ───

        /// <summary>
        /// Lo que puedes pagar cada mes para tener más tiempo: una ficha por gasto, con su cuadro
        /// y cada opción en su fila (lo que devuelve en rosa, lo que cuesta al mes, lo que ganas y lo
        /// que pierdes). Tocar una opción abre su carta.
        /// </summary>
        private void DrawGain(LifePresenter presenter, FreeTimePlanView plan, bool moving)
        {
            if (_done != null)
            {
                DrawStamped(presenter, _done, moving);
            }

            UiFactory.Label(_body, presenter.Text("ui.tiempo_libre.ganar_titulo"), TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(_body, presenter.Text("ui.tiempo_libre.ganar_nota") + " " + presenter.Text("ui.tiempo_libre.tope_n", plan.Max), TextSize.Note, Theme.MutedInk);
            if (plan.Offers.Count == 0)
            {
                Note(plan.OffersEmpty);
                return;
            }

            foreach (FreeTimeOfferView offer in plan.Offers)
            {
                DrawOffer(presenter, offer);
            }
        }

        private void DrawOffer(LifePresenter presenter, FreeTimeOfferView offer)
        {
            BudgetItemView item = offer.Item;
            RectTransform card = Pieces.ShadowCard(_body, Theme.Card, Theme.StrongRule, Theme.Rule, 32, 14);
            RectTransform head = UiFactory.Child(card, "Gasto");
            HorizontalLayoutGroup headLayout = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            headLayout.spacing = 22;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            headLayout.childControlWidth = true;
            headLayout.childControlHeight = true;
            headLayout.childForceExpandWidth = false;
            headLayout.childForceExpandHeight = false;
            Pieces.IconTile(head, item.Icon.Length > 0 ? item.Icon : "•", 104, Theme.FreeTimeSoft);
            RectTransform words = UiFactory.Column(head, "Nombre", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, item.Label, TextSize.Subtitle, Theme.Ink, FontStyles.Bold);
            string now = item.PendingLabel.Length > 0 ? item.PendingLabel
                : item.CurrentLabel.Length > 0 ? presenter.Text("ui.tiempo_libre.hoy", item.CurrentLabel)
                : presenter.Text("ui.tiempo_libre.sin_elegir");
            UiFactory.Label(words, now, TextSize.Note, item.PendingLabel.Length > 0 ? Theme.YoursInk : Theme.MutedInk);

            foreach (BudgetOptionView option in item.Options)
            {
                DrawOption(presenter, offer, option, item.CanChange);
            }

            if (!item.CanChange && item.LockNote.Length > 0)
            {
                UiFactory.Label(card, item.LockNote, TextSize.Note, Theme.YoursInk);
            }

            void DrawOption(LifePresenter p, FreeTimeOfferView o, BudgetOptionView opt, bool canChange)
            {
                RectTransform row = UiFactory.Column(card, "Opción " + opt.Label, 0, 8, opt.Selected ? Theme.FreeTimeSoft : Theme.Option);
                row.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(28, 28, 22, 24);
                RectTransform line = UiFactory.Child(row, "Nombre y precio");
                HorizontalLayoutGroup lineLayout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
                lineLayout.spacing = 18;
                lineLayout.childAlignment = TextAnchor.MiddleLeft;
                lineLayout.childControlWidth = true;
                lineLayout.childControlHeight = true;
                lineLayout.childForceExpandWidth = false;
                lineLayout.childForceExpandHeight = false;
                TextMeshProUGUI name = UiFactory.Label(line, opt.Label, TextSize.Body, Theme.Ink, FontStyles.Bold);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                int gain = o.GainOf(opt.Id);
                if (gain > 0)
                {
                    Pieces.FreeTimeChip(line, "+" + gain, filled: opt.Selected);
                }

                TextMeshProUGUI price = UiFactory.Label(line, opt.PriceLabel, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
                price.textWrappingMode = TextWrappingModes.NoWrap;

                var marks = opt.Gains.Select(g => ("✓ " + g, true)).Concat(opt.Losses.Select(l => ("▲ " + l, false)));
                Pieces.Changes(row, marks);
                if (opt.Selected)
                {
                    UiFactory.Label(row, p.Text("ui.tiempo_libre.tienes"), TextSize.Note, Theme.FreeTime, FontStyles.Bold, Face.Mono);
                    return;
                }

                if (!canChange)
                {
                    row.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
                    return;
                }

                Image touch = row.GetComponent<Image>();
                UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    Sounds.Play(Sound.PageTurn);
                    OpenCard(o, opt);
                });
            }
        }

        /// <summary>La boleta timbrada de lo que activaste, arriba de todo.</summary>
        private void DrawStamped(LifePresenter presenter, BudgetReceiptView view, bool moving)
        {
            var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)>();
            if (view.LeaveLabel.Length > 0)
            {
                lines.Add((presenter.Text("ui.presupuesto.dejas") + ": " + view.LeaveLabel, string.Empty, false, null));
            }

            lines.Add((presenter.Text("ui.presupuesto.tomas") + ": " + view.TakeLabel, string.Empty, true, null));
            if (view.DifferenceLabel.Length > 0)
            {
                lines.Add((presenter.Text("ui.presupuesto.diferencia"), view.DifferenceLabel, view.Cheaper, null));
            }

            RectTransform receipt = Pieces.Receipt(_body, presenter.Text("ui.presupuesto.comprobante"), view.Title, lines, null, view.Effect.Length > 0 ? view.Effect : null);
            RectTransform stamp = Pieces.ReceiptStamp(receipt, view.StampLabel, false, clearTitle: true);
            if (moving)
            {
                Moves.StampHit(stamp, 0.25f);
            }

            UiFactory.Label(_body, view.FromNote, TextSize.Note, Theme.Ink);
        }

        // ─── La carta de activar ───

        /// <summary>
        /// La carta al centro (regla de cartas del 11-12): el fondo oscurecido y bloqueado, el
        /// cuadro del gasto, la opción, cuánto tiempo devuelve con el reloj rosa, cuánto cuesta al
        /// mes, lo que ganas (✓) y lo que pierdes (▲), y dos botones: activar o dejarlo.
        /// </summary>
        private void OpenCard(FreeTimeOfferView offer, BudgetOptionView option)
        {
            LifePresenter presenter = _presenter!;
            CloseCard();
            RectTransform shade = UiFactory.Overlay(_layer!, "Carta de ganar tiempo", Theme.Shade);
            _card = shade;
            // El fondo se toca y no pasa nada: la carta se cierra solo con sus botones.
            shade.GetComponent<Image>().raycastTarget = true;
            VerticalLayoutGroup shadeLayout = shade.gameObject.AddComponent<VerticalLayoutGroup>();
            shadeLayout.padding = new RectOffset(48, 48, 0, 0);
            shadeLayout.childAlignment = TextAnchor.MiddleCenter;
            shadeLayout.childControlWidth = true;
            shadeLayout.childControlHeight = true;
            shadeLayout.childForceExpandWidth = true;
            shadeLayout.childForceExpandHeight = false;

            RectTransform card = UiFactory.Column(shade, "Carta", 0, 20, Theme.Card);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 40, 44);

            RectTransform head = UiFactory.Child(card, "Cabeza");
            HorizontalLayoutGroup headLayout = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            headLayout.spacing = 22;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            headLayout.childControlWidth = true;
            headLayout.childControlHeight = true;
            headLayout.childForceExpandWidth = false;
            headLayout.childForceExpandHeight = false;
            Pieces.IconTile(head, offer.Item.Icon.Length > 0 ? offer.Item.Icon : "•", 120, Theme.FreeTimeSoft);
            RectTransform words = UiFactory.Column(head, "Qué es", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, offer.Item.Label.ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(words, option.Label, TextSize.Subtitle, Theme.Ink, FontStyles.Bold);

            RectTransform deal = UiFactory.Child(card, "Trato");
            HorizontalLayoutGroup dealLayout = deal.gameObject.AddComponent<HorizontalLayoutGroup>();
            dealLayout.spacing = 22;
            dealLayout.childAlignment = TextAnchor.MiddleLeft;
            dealLayout.childControlWidth = true;
            dealLayout.childControlHeight = true;
            dealLayout.childForceExpandWidth = false;
            dealLayout.childForceExpandHeight = false;
            int gain = offer.GainOf(option.Id);
            Pieces.FreeTimeChip(deal, "+" + gain + " " + presenter.Text("ui.tiempo_libre.al_mes"), filled: true, size: TextSize.Emphasis);
            TextMeshProUGUI price = UiFactory.Label(deal, option.PriceLabel + " " + presenter.Text("ui.tiempo_libre.al_mes"), TextSize.Emphasis, Theme.Ink, FontStyles.Bold, Face.Mono);
            price.textWrappingMode = TextWrappingModes.NoWrap;

            Pieces.Changes(card, option.Gains.Select(g => ("✓ " + g, true)).Concat(option.Losses.Select(l => ("▲ " + l, false))));
            UiFactory.Label(card, presenter.Text("ui.tiempo_libre.ganar_nota"), TextSize.Note, Theme.MutedInk);

            string id = option.Id;
            Pieces.Button(card, presenter.Text("ui.tiempo_libre.activar"), ButtonKind.Primary, () =>
            {
                Haptics.Light();
                _done = presenter.SetBudgetOption(id);
                CloseCard();
                Changed?.Invoke();
                Draw(true);
            });
            Pieces.Button(card, presenter.Text("ui.tiempo_libre.ahora_no"), ButtonKind.Secondary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseCard();
            });
            Moves.FadeIn(card.gameObject, 0.25f);
        }

        private void CloseCard()
        {
            if (_card != null)
            {
                Object.Destroy(_card.gameObject);
                _card = null;
            }
        }

        /// <summary>Una nota con el reloj sobre fondo apenas rosa (el tope, o por qué todavía no puedes ganar tiempo).</summary>
        private void Note(string text)
        {
            RectTransform note = UiFactory.Child(_body, "Nota");
            UiFactory.RoundedImage(note.gameObject, Theme.FreeTimeSoft).raycastTarget = false;
            HorizontalLayoutGroup layout = note.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 22, 22);
            layout.spacing = 18;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Icons.Place(note, Icons.FreeTime, 48, Theme.FreeTime);
            TextMeshProUGUI label = UiFactory.Label(note, text, TextSize.Note, Theme.Ink);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        private void Open(Tab tab)
        {
            Sounds.Play(Sound.PageTurn);
            _tab = tab;
            _done = null;
            Draw(false);
        }
    }
}

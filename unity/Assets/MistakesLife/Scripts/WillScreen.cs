#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu testamento (idea 18, bocetos A-D aprobados por Isaias el 12-12-2026, con las ideas 23 y 26). Se abre desde
    /// tu carpeta:
    /// A. El papel de tu testamento hoy: lo que dejarías, quién se queda con qué si murieras hoy (cara por cara) y el
    ///    anillo de lo que la ley te deja decidir. Firmado, la frase a mano.
    /// B. Elegir a quién, como carta al centro con el fondo oscurecido (regla de Isaias del 12-12-2026, como BitLife):
    ///    una carta por persona con su cara, lo que es verdad de su vida y cuánto recibiría hoy. Se desliza o se usan los
    ///    botones; el dado elige al azar; el juego recomienda una carta pero eliges lo que quieras. Con muchas opciones,
    ///    "Todas las opciones" las agrupa con una barra de cuánto recibiría cada una (no una lista de caras).
    /// C. Cómo firmarlo (notaría, escribanía o de puño y letra) con su costo; la firma misma es un momento en 3D.
    /// Solo dibuja lo que da el núcleo (LifePresenter.MyWill, WillChoices, WillForms).
    /// </summary>
    public sealed class WillScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private RectTransform? _shade;
        private PeoplePhotos? _photos;
        private System.Action _onBack = () => { };

        // Lo que vas eligiendo en la carta (paso 1: la parte libre; paso 2: las mejoras).
        private int _step;
        private int _card;
        private int? _freeTo;
        private string _foundation = string.Empty;
        private int? _betterTo;
        private bool _showAll;

        public WillScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre tu testamento (boceto A). <paramref name="onBack"/> vuelve a tu carpeta.</summary>
        public void Show(LifePresenter presenter, System.Action? onBack = null)
        {
            if (onBack != null)
            {
                _onBack = onBack;
            }

            WillView? view = presenter.MyWill();
            if (view == null)
            {
                Close();
                return;
            }

            CloseChooser();
            Open();
            Pieces.TopBar(_top, view.Title, () =>
            {
                Close();
                _onBack();
            });

            var lines = view.Items.Select(i => (i.Label, i.Amount, !i.Debt, (UnityEngine.Events.UnityAction?)null)).ToList();
            RectTransform paper = Pieces.Receipt(_body, view.Title, view.When, lines, (view.TotalLabel, view.TotalAmount, true), view.Quote.Length > 0 ? view.Quote : null);
            RectTransform stamp = Pieces.ReceiptStamp(paper, view.Stamp, false);
            Moves.StampHit(stamp, 0.35f);
            UiFactory.Label(_body, view.Lead, TextSize.Body, Theme.Ink);

            if (view.Shares.Count > 0)
            {
                // Idea 26: quién se queda con qué si murieras hoy, cara por cara, con su parte.
                Pieces.Section(_body, view.SharesTitle);
                foreach (WillShareView share in view.Shares)
                {
                    Texture? face = share.PersonId is int id ? Photos.Of(presenter, id) : null;
                    RectTransform row = Pieces.PersonRow(_body, face, false, share.Name + " · " + share.Percent, share.Amount + " · " + share.Note, -1f,
                        RowTone.Normal, null);
                    if (share.Chosen)
                    {
                        Pieces.MarkYours(row);
                    }
                }
            }

            // Lo que la ley te deja decidir: lo que reparte la ley, las mejoras y lo libre (lo tuyo en amarillo).
            Pieces.Section(_body, view.PartsTitle);
            var slices = new List<(float Share, Color Tint, string Label)>();
            int order = 0;
            foreach ((string label, float share, bool yours) in view.Parts)
            {
                slices.Add((share, Theme.WillPart(yours ? order++ : 0, yours), label + " · " + Mathf.RoundToInt(share * 100f) + " %"));
            }

            float decide = view.Parts.Where(p => p.Yours).Sum(p => p.Share);
            RingGraph ring = Pieces.Ring(_body, slices, Mathf.RoundToInt(decide * 100f) + " %", presenter.Text("ui.testamento.parte.libre").ToLowerInvariant());
            Moves.Run(ring.gameObject, 0.8f, t => ring.Shown = t, 0.1f);
            UiFactory.Label(_body, view.PartsNote, TextSize.Note, Theme.MutedInk);

            if (view.Note.Length > 0)
            {
                Pieces.Rule(_body);
                UiFactory.Label(_body, view.Note, TextSize.Body, Theme.Ink, FontStyles.Italic);
            }

            if (view.Action.Length > 0)
            {
                Pieces.Button(_body, view.Action, ButtonKind.Primary, () =>
                {
                    _step = 1;
                    _card = 0;
                    _freeTo = null;
                    _foundation = string.Empty;
                    _betterTo = null;
                    _showAll = false;
                    Sounds.Play(Sound.PageTurn);
                    ShowChooser(presenter);
                });
            }

            Done(_body);
        }

        /// <summary>Para las capturas: abre la carta de elegir del paso 1, en la carta recomendada.</summary>
        public void ShowChooserForCapture(LifePresenter presenter)
        {
            Show(presenter);
            _step = 1;
            _card = Mathf.Max(0, presenter.WillChoices(1, null, string.Empty).Recommended);
            ShowChooser(presenter);
        }

        /// <summary>
        /// Boceto B: la carta al centro, con el fondo oscurecido y bloqueado. Una persona o fundación a la vez: su cara,
        /// lo que es verdad de su vida (▲ a favor, ▼ en contra, nunca solo el color) y cuánto recibiría hoy (idea 26).
        /// </summary>
        private void ShowChooser(LifePresenter presenter)
        {
            WillChoiceView choices = presenter.WillChoices(_step, _freeTo, _foundation);
            if (_step == 2 && choices.Cards.Count == 0)
            {
                ShowForms(presenter);
                return;
            }

            RectTransform body = OpenShade();
            AppBrand brand = Theme.Will;
            TextMeshProUGUI kicker = UiFactory.Label(body, choices.StepLabel.Length > 0 ? presenter.Text("ui.testamento.titulo") + " · " + choices.StepLabel : presenter.Text("ui.testamento.titulo"),
                TextSize.Note, Theme.BrandInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
            kicker.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI question = UiFactory.Label(body, choices.Question, TextSize.Title, Theme.BrandInk, FontStyles.Normal, Face.Title);
            question.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI lead = UiFactory.Label(body, choices.Lead, TextSize.Body, Theme.BrandInk);
            lead.alignment = TextAlignmentOptions.Center;

            if (choices.Cards.Count == 0)
            {
                Pieces.Button(body, presenter.Text("ui.testamento.volver"), ButtonKind.Secondary, () => Show(presenter));
                Done(body);
                return;
            }

            _card = ((_card % choices.Cards.Count) + choices.Cards.Count) % choices.Cards.Count;
            WillCardView card = choices.Cards[_card];
            if (_card == choices.Recommended)
            {
                // El juego puede recomendar (quien más te quiere), pero eliges lo que quieras.
                TextMeshProUGUI tip = UiFactory.Label(body, presenter.Text("ui.testamento.recomendada"), TextSize.Note, Theme.Accent, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
                tip.alignment = TextAlignmentOptions.Center;
            }

            string good = presenter.Text("ui.testamento.a_favor");
            string bad = presenter.Text("ui.testamento.en_contra");
            var facts = card.Facts.Select(f => (f.Good ? good : bad, f.Text, f.Good ? 1 : -1)).ToList();
            var notes = new List<(string, bool)> { (card.TotalLabel + "  " + card.TotalAmount, true), (card.TotalNote, false) };
            Texture? face = card.PersonId is int person ? Photos.Of(presenter, person) : null;
            RectTransform paper = Pieces.PersonCard(body, brand, face, card.Name, card.Line, string.Empty, facts, string.Empty, notes, choices.Cards.Count - 1);
            Moves.FadeIn(paper.gameObject, 0.3f);
            CardSwipe swipe = paper.gameObject.AddComponent<CardSwipe>();
            swipe.Chosen = side =>
            {
                Sounds.Play(Sound.PageTurn);
                if (side == 0)
                {
                    _card++;
                    ShowChooser(presenter);
                    return;
                }

                Pick(presenter, card);
            };

            RectTransform buttons = UiFactory.Child(body, "Botones");
            HorizontalLayoutGroup row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 16;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            Pieces.AppButton(buttons, brand, "← " + presenter.Text("ui.testamento.otra"), false, () => swipe.Throw(0));
            Pieces.AppButton(buttons, brand, "✓ " + card.PickLabel, true, () => swipe.Throw(1));

            // El dado (de BitLife): una carta al azar. Solo cambia la carta que ves; eliges tú.
            Pieces.DiceButton(body, presenter.Text("ui.testamento.dado"), () =>
            {
                Sounds.Play(Sound.PencilTap);
                _card = Random.Range(0, choices.Cards.Count);
                ShowChooser(presenter);
            });

            if (choices.SkipLabel.Length > 0)
            {
                Pieces.Button(body, choices.SkipLabel, ButtonKind.Secondary, () =>
                {
                    _betterTo = null;
                    ShowForms(presenter);
                });
            }

            if (choices.Cards.Count > 3)
            {
                DrawAll(presenter, body, choices);
            }

            Pieces.Button(body, presenter.Text("ui.testamento.volver"), ButtonKind.Secondary, () => Show(presenter));
            Done(body);
        }

        /// <summary>
        /// Con muchas opciones: todas agrupadas (tu familia, otras personas, fundaciones), cada una con una barra de cuánto
        /// recibiría hoy (idea 26). Tocar una la pone arriba como carta. Se abre y se cierra.
        /// </summary>
        private void DrawAll(LifePresenter presenter, RectTransform body, WillChoiceView choices)
        {
            Pieces.Button(body, (_showAll ? "▲ " : "▼ ") + presenter.Text("ui.testamento.otras") + " · " + choices.Cards.Count, ButtonKind.Secondary, () =>
            {
                _showAll = !_showAll;
                ShowChooser(presenter);
            });
            if (!_showAll)
            {
                return;
            }

            RectTransform list = UiFactory.Column(body, "Todas", 28, 8, Theme.Paper);
            decimal max = 1;
            var amounts = new List<decimal>();
            foreach (WillCardView c in choices.Cards)
            {
                decimal amount = ParseMoney(c.TotalAmount);
                amounts.Add(amount);
                max = System.Math.Max(max, amount);
            }

            string?[] groups = { "familia", "otros", "fundaciones" };
            foreach (string? group in groups)
            {
                List<int> members = Enumerable.Range(0, choices.Cards.Count).Where(i => GroupOf(choices.Cards[i]) == group).ToList();
                if (members.Count == 0)
                {
                    continue;
                }

                UiFactory.Label(list, presenter.Text("ui.testamento.grupo." + group), TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
                foreach (int i in members)
                {
                    WillCardView c = choices.Cards[i];
                    int index = i;
                    RectTransform meter = Pieces.MeterRow(list, i == choices.Recommended ? c.Name + " · " + presenter.Text("ui.testamento.recomendada").ToLowerInvariant() : c.Name, c.TotalAmount, c.Line, string.Empty,
                        (float)(amounts[i] / max), i == _card ? RowTone.Good : RowTone.Normal, () =>
                        {
                            Sounds.Play(Sound.PencilTap);
                            _card = index;
                            _showAll = false;
                            ShowChooser(presenter);
                        });
                    if (i == _card)
                    {
                        Pieces.MarkYours(meter);
                    }
                }
            }
        }

        private static string GroupOf(WillCardView card) =>
            card.Foundation.Length > 0 ? "fundaciones" : card.IsHeir ? "familia" : "otros";

        /// <summary>El monto de una etiqueta de dinero ("$5.803.294") para el largo de la barra; 0 si no se entiende.</summary>
        private static decimal ParseMoney(string label)
        {
            string digits = new string(label.Where(char.IsDigit).ToArray());
            return decimal.TryParse(digits, out decimal value) ? value : 0;
        }

        private void Pick(LifePresenter presenter, WillCardView card)
        {
            if (_step == 1)
            {
                _freeTo = card.PersonId;
                _foundation = card.PersonId.HasValue ? string.Empty : card.Foundation;
                _step = 2;
                _card = 0;
                _showAll = false;
                ShowChooser(presenter);
                return;
            }

            _betterTo = card.PersonId;
            ShowForms(presenter);
        }

        /// <summary>Boceto C: cómo lo firmas, cada forma en su caja con su costo de hoy; "Dejarlo listo" lo agenda.</summary>
        private void ShowForms(LifePresenter presenter)
        {
            RectTransform body = OpenShade();
            TextMeshProUGUI question = UiFactory.Label(body, presenter.Text("ui.testamento.como_firmas"), TextSize.Title, Theme.BrandInk, FontStyles.Normal, Face.Title);
            question.alignment = TextAlignmentOptions.Center;
            foreach (WillFormView form in presenter.WillForms())
            {
                WillFormView chosen = form;
                var lines = new List<(string, string, bool, UnityEngine.Events.UnityAction?)> { (form.Note, form.Cost, false, null) };
                RectTransform paper = Pieces.Receipt(body, form.Label, null, lines, null, form.Affordable ? null : presenter.Text("ui.testamento.no_alcanza"));
                Pieces.ReceiptStamp(paper, presenter.Text("ui.testamento.timbre.por_firmar"), !form.Affordable);
                if (form.Affordable)
                {
                    Pieces.AppButton(body, Theme.Will, "✓ " + presenter.Text("ui.testamento.ir") + " · " + form.Label, true, () =>
                    {
                        if (presenter.PrepareWill(chosen.Id, _freeTo, _foundation, _betterTo))
                        {
                            Sounds.Play(Sound.PencilTap);
                            Show(presenter);
                        }
                    });
                }
            }

            Pieces.Button(body, presenter.Text("ui.testamento.volver"), ButtonKind.Secondary, () => Show(presenter));
            Done(body);
        }

        public void Close()
        {
            CloseChooser();
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                Sounds.Play(Sound.WoodKnock);
                _layer.gameObject.SetActive(false);
            }
        }

        private PeoplePhotos Photos => _photos ??= new PeoplePhotos(_parent);

        private void CloseChooser()
        {
            if (_shade != null)
            {
                Object.Destroy(_shade.gameObject);
                _shade = null;
            }
        }

        /// <summary>La capa oscura y bloqueada con su columna al centro (con scroll si no cabe).</summary>
        private RectTransform OpenShade()
        {
            CloseChooser();
            _shade = UiFactory.Overlay(_parent, "Tu testamento · elegir", Theme.WillShade);
            VerticalLayoutGroup page = _shade.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = true;
            RectTransform body = UiFactory.ScrollColumn(_shade, "Carta", 48, 22);
            ((RectTransform)body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            // Margen arriba para que el título no quede bajo la barra del celular.
            body.GetComponent<VerticalLayoutGroup>().padding.top = 120;
            return body;
        }

        private void Open()
        {
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Sounds.Play(Sound.PageTurn);
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
        }

        private static void Done(RectTransform body)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            if (body.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu testamento", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Tu testamento", 48, 22);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}

#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu presupuesto (D6-3b, forma A elegida por Isaias el 28-11-2026; bocetos
    /// https://claude.ai/artifact/38UzoQE8sp5jS5ydmwoUAK): se abre desde Tu dinero. Arriba, cuánto
    /// de tu sueldo se va; después, tus gastos por grupos (casa, comida, moverte, tú), cada uno con
    /// lo que pagas y, debajo, en verde lo que ganas y en rojo lo que pierdes con lo que elegiste.
    /// Al tocar un gasto se abren sus opciones lado a lado para comparar y elegir. Solo dibuja lo
    /// que da el núcleo (LifePresenter.Budget()): nada se inventa aquí.
    /// </summary>
    public sealed class BudgetScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private TextMeshProUGUI _closeLabel = null!;
        private LifePresenter? _presenter;

        // El gasto que estás comparando (null: la lista de tu mes).
        private string? _comparing;

        public BudgetScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _presenter = presenter;
            _comparing = null;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Redraw();
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Para las capturas: abre la hoja para comparar el primer gasto que tiene opciones.</summary>
        public void CompareFirstForCapture()
        {
            BudgetItemView? item = _presenter?.Budget()?.Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.Options.Count > 0);
            if (item != null)
            {
                _comparing = item.Id;
                Redraw();
            }
        }

        /// <summary>Arma una sola vez: fondo oscuro, la billetera abierta (verde) y adentro el papel con scroll.</summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu presupuesto", Theme.Shade);
            RectTransform wallet = UiFactory.Column(_layer, "Billetera abierta", 28, 20, Theme.Wallet);
            wallet.anchorMin = new Vector2(0.05f, 0.05f);
            wallet.anchorMax = new Vector2(0.95f, 0.95f);
            wallet.offsetMin = Vector2.zero;
            wallet.offsetMax = Vector2.zero;

            _body = UiFactory.ScrollColumn(wallet, "Papel del presupuesto", 40, 14);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Theme.Paper;
            Button close = UiFactory.MakeButton(wallet, string.Empty, Theme.Paper, Theme.PaperInk, Back);
            _closeLabel = close.GetComponentInChildren<TextMeshProUGUI>();
        }

        /// <summary>Desde la hoja para comparar vuelve a la lista; desde la lista, cierra.</summary>
        private void Back()
        {
            if (_comparing != null)
            {
                Sounds.Play(Sound.PageTurn);
                _comparing = null;
                Redraw();
                return;
            }

            Close();
        }

        private void Redraw()
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            BudgetView? budget = presenter.Budget();
            BudgetItemView? comparing = _comparing == null ? null : budget?.Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.Id == _comparing);
            _closeLabel.text = presenter.Text(comparing != null ? "ui.presupuesto.volver" : "ui.boton.cerrar");
            if (budget == null)
            {
                return;
            }

            if (comparing != null)
            {
                DrawCompare(presenter, comparing);
            }
            else
            {
                DrawMonth(presenter, budget);
            }
        }

        /// <summary>La lista de tu mes: lo que se va de tu sueldo y cada gasto por grupo.</summary>
        private void DrawMonth(LifePresenter presenter, BudgetView budget)
        {
            RectTransform head = Row(_body, "Título", 16);
            TextMeshProUGUI title = UiFactory.Label(head, presenter.Text("ui.presupuesto.titulo"), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (budget.IncomeLabel.Length > 0)
            {
                UiFactory.Label(head, budget.IncomeLabel, TextSize.Note, Theme.PaperMutedInk);
            }

            if (budget.SpentPercent >= 0)
            {
                // Cuánto de tu sueldo se va: la barra amarilla, roja si se pasa.
                RectTransform spent = Row(_body, "Gastas", 16);
                UiFactory.Label(spent, presenter.Text("ui.presupuesto.gastas"), TextSize.Body, Theme.PaperInk);
                RectTransform back = UiFactory.Child(spent, "Barra");
                back.gameObject.AddComponent<Image>().color = Theme.PaperBarBack;
                LayoutElement size = back.gameObject.AddComponent<LayoutElement>();
                size.flexibleWidth = 1;
                size.preferredHeight = 22;
                RectTransform fill = UiFactory.Child(back, "Relleno");
                fill.gameObject.AddComponent<Image>().color = budget.Short ? Theme.KeyInk : Theme.Accent;
                UiFactory.Stretch(fill);
                UiFactory.SetBar(fill, Mathf.Min(100, budget.SpentPercent));
                UiFactory.Label(spent, budget.SpentPercent + " %", TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            }
            else
            {
                UiFactory.Label(_body, presenter.Text("ui.presupuesto.sin_sueldo"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            foreach (BudgetGroupView group in budget.Groups)
            {
                Rule();
                UiFactory.Label(_body, group.Title.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
                foreach (BudgetItemView item in group.Items)
                {
                    DrawItem(item);
                }
            }

            Rule();
            RectTransform left = Row(_body, "Te queda", 16);
            TextMeshProUGUI leftTitle = UiFactory.Label(left, presenter.Text(budget.Short ? "ui.presupuesto.no_alcanza" : "ui.presupuesto.queda"), TextSize.Emphasis, Theme.PaperInk);
            leftTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(left, budget.LeftLabel, TextSize.Emphasis, budget.Short ? Theme.KeyInk : Theme.GoodPaperInk, FontStyles.Bold, Face.Mono);
        }

        /// <summary>Un gasto: su nombre y lo que pagas; si se cambia aquí, sus opciones y lo que ganas y pierdes con la tuya.</summary>
        private void DrawItem(BudgetItemView item)
        {
            RectTransform block = UiFactory.Column(_body, "Gasto", 0, 6);
            RectTransform row = Row(block, "Fila", 16);
            TextMeshProUGUI name = UiFactory.Label(row, item.Label, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI amount = UiFactory.Label(row, item.AmountLabel, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            amount.alignment = TextAlignmentOptions.TopRight;
            if (item.Note.Length > 0)
            {
                UiFactory.Label(block, item.Note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            if (item.Options.Count == 0)
            {
                return;
            }

            // Las opciones como fichas: la tuya en oscuro. Tocar cualquiera abre la hoja para comparar.
            RectTransform chips = Row(block, "Opciones", 10);
            foreach (BudgetOptionView option in item.Options)
            {
                Button chip = UiFactory.MakeButton(chips, option.Label, option.Selected ? Theme.PaperInk : Theme.PaperOption, option.Selected ? Theme.Paper : Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _comparing = item.Id;
                    Redraw();
                }, TextSize.Note, 0, 18);
                chip.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
            }

            BudgetOptionView? mine = item.Options.FirstOrDefault(o => o.Selected);
            if (mine != null)
            {
                GainsAndLosses(block, mine);
            }
        }

        /// <summary>La hoja para comparar: las opciones de un gasto lado a lado; tocar una la elige.</summary>
        private void DrawCompare(LifePresenter presenter, BudgetItemView item)
        {
            UiFactory.Label(_body, item.Label, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, presenter.Text("ui.presupuesto.comparar"), TextSize.Note, Theme.PaperMutedInk);
            foreach (BudgetOptionView option in item.Options)
            {
                // Cada opción en su papel: la tuya con borde amarillo.
                RectTransform card = UiFactory.Column(_body, "Opción", 24, 6, option.Selected ? Theme.Accent : Theme.PaperOption);
                RectTransform inner = UiFactory.Column(card, "Papel", 20, 6, Theme.Paper);
                RectTransform row = Row(inner, "Fila", 16);
                TextMeshProUGUI name = UiFactory.Label(row, option.Label, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(row, option.PriceLabel, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
                GainsAndLosses(inner, option);
                if (!option.Selected)
                {
                    string id = option.Id;
                    UiFactory.MakeButton(inner, presenter.Text("ui.presupuesto.quedarme", option.Label), Theme.Accent, Theme.AccentText, () =>
                    {
                        Sounds.Play(Sound.Register);
                        Haptics.Light();
                        presenter.SetBudgetOption(id);
                        _comparing = null;
                        Redraw();
                    }, TextSize.Body, 0, 18);
                }
            }
        }

        /// <summary>Lo que ganas (en verde, con +) y lo que pierdes (en rojo, con −) con esa opción.</summary>
        private static void GainsAndLosses(Transform parent, BudgetOptionView option)
        {
            foreach (string gain in option.Gains)
            {
                UiFactory.Label(parent, "+ " + gain, TextSize.Note, Theme.GoodPaperInk);
            }

            foreach (string loss in option.Losses)
            {
                UiFactory.Label(parent, "− " + loss, TextSize.Note, Theme.BadPaperInk);
            }
        }

        /// <summary>Una raya fina entre un grupo y otro.</summary>
        private void Rule()
        {
            RectTransform rule = UiFactory.Child(_body, "Raya");
            rule.gameObject.AddComponent<Image>().color = Theme.PaperRule;
            LayoutElement size = rule.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
        }

        /// <summary>Una fila horizontal que reparte a sus hijos de izquierda a derecha.</summary>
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
    }
}

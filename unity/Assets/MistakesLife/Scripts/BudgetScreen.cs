#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu presupuesto con vida (D15-3h2, bocetos aprobados por Isaias el 04-12-2026: "elegir
    /// pesa"). A pantalla completa, con la franja Pacífico. Tres hojas:
    /// 1) Tu presupuesto: el anillo de tu sueldo y cada gasto como una fila que solo muestra lo
    ///    que elegiste, lo que te da y lo que te quita. Aquí no se cambia nada.
    /// 2) La hoja de decisión de un gasto: sus opciones como fichas completas en papel.
    /// 3) El comprobante: lo que dejas, lo que tomas y la diferencia. Se lee, se confirma y recién
    ///    ahí se timbra ("Contratado" o "Decidido"), con su sonido.
    /// La regla de Isaias: cada cambio rige desde el mes siguiente y cada gasto se cambia una vez
    /// al mes. Solo dibuja lo que da el núcleo (LifePresenter.Budget()): nada se inventa aquí.
    /// </summary>
    public sealed class BudgetScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;

        // El gasto cuya decisión estás mirando (null: la lista de tu mes).
        private string? _item;

        // La opción cuyo comprobante estás leyendo antes de confirmar.
        private string? _option;

        // El comprobante ya timbrado, después de confirmar.
        private BudgetReceiptView? _done;

        public BudgetScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _presenter = presenter;
            _item = null;
            _option = null;
            _done = null;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw(true);
        }

        /// <summary>Se llama al cerrar: la mesa de Tu dinero, que quedó abajo, se pone al día.</summary>
        public System.Action? Closed { get; set; }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                _layer.gameObject.SetActive(false);
                Closed?.Invoke();
            }
        }

        /// <summary>Para las capturas: abre la hoja de decisión del primer gasto que se cambia aquí.</summary>
        public void CompareFirstForCapture()
        {
            BudgetItemView? item = FirstChoice();
            if (item != null)
            {
                _item = item.Id;
                Draw(false);
            }
        }

        /// <summary>Para las capturas: el comprobante ya timbrado de cambiar el primer gasto a otra opción.</summary>
        public void ReceiptForCapture()
        {
            BudgetItemView? item = FirstChoice();
            BudgetOptionView? other = item?.Options.FirstOrDefault(o => !o.Selected);
            if (item != null && other != null && item.CanChange)
            {
                _item = item.Id;
                _done = _presenter!.SetBudgetOption(other.Id);
                Draw(false);
            }
        }

        private BudgetItemView? FirstChoice() =>
            _presenter?.Budget()?.Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.Options.Count > 0 && i.CurrentLabel.Length > 0);

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu presupuesto", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Un paso atrás: del comprobante a la decisión, de la decisión a la lista, de la lista a cerrar.</summary>
        private void Back()
        {
            if (_done != null)
            {
                _done = null;
                _option = null;
                _item = null;
            }
            else if (_option != null)
            {
                _option = null;
            }
            else if (_item != null)
            {
                _item = null;
            }
            else
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
                return;
            }

            Sounds.Play(Sound.PageTurn);
            Draw(false);
        }

        private void Draw(bool moving)
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            BudgetView? budget = presenter.Budget();
            BudgetItemView? item = _item == null ? null : budget?.Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.Id == _item);
            Pieces.TopBar(_top, item != null ? item.Label : presenter.Text("ui.dinero.tu_presupuesto"), Back);
            if (budget == null)
            {
                return;
            }

            if (item == null)
            {
                DrawMonth(presenter, budget, moving);
            }
            else if (_done != null)
            {
                DrawReceipt(presenter, _done, true, moving);
            }
            else if (_option != null && presenter.PreviewBudgetOption(_option) is BudgetReceiptView preview)
            {
                DrawReceipt(presenter, preview, false, false);
            }
            else
            {
                DrawDecision(presenter, item);
            }

            // Cada hoja empieza arriba: se arma el largo de una vez y el scroll queda al principio.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            if (_body.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>Tu presupuesto: el anillo de tu sueldo y cada gasto por grupo. Tocar un gasto abre su decisión.</summary>
        private void DrawMonth(LifePresenter presenter, BudgetView budget, bool moving)
        {
            if (budget.Slices.Count > 0)
            {
                Pieces.BigNumber(_body, presenter.Text(budget.Short ? "ui.presupuesto.no_alcanza" : "ui.presupuesto.queda").ToUpperInvariant(),
                    budget.LeftLabel, budget.IncomeLabel, budget.Short ? RowTone.Bad : RowTone.Normal);
                var slices = budget.Slices.Select(s => ((float)s.Share, Theme.BudgetSlice(s.Id), s.Label)).ToList();
                RingGraph ring = Pieces.Ring(_body, slices, budget.SpentPercent + " %", presenter.Text("ui.presupuesto.gastas").ToLowerInvariant());
                if (moving)
                {
                    Moves.Run(ring.gameObject, 0.8f, t => ring.Shown = t, 0.1f);
                }
            }
            else
            {
                Pieces.BigNumber(_body, presenter.Text("ui.presupuesto.titulo").ToUpperInvariant(), budget.LeftLabel, presenter.Text("ui.presupuesto.sin_sueldo"), RowTone.Bad);
            }

            foreach (BudgetGroupView group in budget.Groups)
            {
                Pieces.Section(_body, group.Title, group.AmountLabel.Length > 0 ? group.AmountLabel : null);
                foreach (BudgetItemView item in group.Items)
                {
                    if (item.Options.Count == 0)
                    {
                        // Lo que se cambia en otra parte de tu vida: aquí solo se ve.
                        Pieces.ChoiceRow(_body, item.Icon, item.Label, item.AmountLabel, Enumerable.Empty<string>(), Enumerable.Empty<string>(), item.Note, null, null);
                        continue;
                    }

                    string id = item.Id;
                    string title = item.CurrentLabel.Length > 0 ? item.Label + ": " + item.CurrentLabel.ToLowerInvariant() : item.Label;
                    Pieces.ChoiceRow(_body, item.Icon, title, item.AmountLabel, item.Gains, item.Losses,
                        item.SinceLabel.Length > 0 ? item.SinceLabel : null,
                        item.PendingLabel.Length > 0 ? item.PendingLabel : null,
                        () =>
                        {
                            Sounds.Play(Sound.PageTurn);
                            _item = id;
                            Draw(false);
                        });
                }
            }
        }

        /// <summary>La hoja de decisión: lo que tienes hoy y cada opción como ficha completa.</summary>
        private void DrawDecision(LifePresenter presenter, BudgetItemView item)
        {
            if (item.CurrentLabel.Length > 0)
            {
                Pieces.BigNumber(_body, presenter.Text("ui.presupuesto.hoy_tienes").ToUpperInvariant(), item.AmountLabel,
                    item.ShareLabel.Length > 0 ? item.CurrentLabel + " · " + item.ShareLabel : item.CurrentLabel);
            }

            // La regla, siempre a la vista: si ya lo cambiaste este mes, se dice por qué no hay botones.
            UiFactory.Label(_body, item.CanChange ? presenter.Text("ui.presupuesto.comparar") : item.LockNote, TextSize.Note, item.CanChange ? Theme.MutedInk : Theme.YoursInk);

            foreach (BudgetOptionView option in item.Options)
            {
                string? tag = option.Selected ? presenter.Text("ui.presupuesto.lo_que_tienes")
                    : option.Pending ? item.PendingLabel
                    : null;
                var gains = option.Gains.ToList();
                var losses = option.Losses.ToList();
                if (option.YearLabel.Length > 0)
                {
                    // La diferencia en plata va primera en su lista: se le suma lo que significa al año.
                    if (gains.Count > 0 && gains[0].Contains("$"))
                    {
                        gains[0] += " · " + option.YearLabel;
                    }
                    else if (losses.Count > 0 && losses[0].Contains("$"))
                    {
                        losses[0] += " · " + option.YearLabel;
                    }
                }

                string id = option.Id;
                bool can = !option.Selected && item.CanChange;
                UnityAction? choose = null;
                if (can)
                {
                    choose = () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        _option = id;
                        Draw(false);
                    };
                }

                Pieces.OptionCard(_body, option.Label, option.PriceLabel, tag, gains, losses,
                    can ? presenter.Text("ui.presupuesto.cambiarme", option.Label.ToLowerInvariant()) : null, choose);
            }
        }

        /// <summary>
        /// El comprobante del cambio. Antes de confirmar se lee sin timbre, con el botón para
        /// confirmar y otro para volver; al confirmar cae el timbre con su sonido y queda "Listo".
        /// </summary>
        private void DrawReceipt(LifePresenter presenter, BudgetReceiptView view, bool stamped, bool moving)
        {
            var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)>();
            if (view.LeaveLabel.Length > 0)
            {
                // Lo que dejas y lo que tomas van sin color: no son plata que entra ni que sale.
                lines.Add((presenter.Text("ui.presupuesto.dejas") + ": " + view.LeaveLabel, string.Empty, false, null));
            }

            lines.Add((presenter.Text("ui.presupuesto.tomas") + ": " + view.TakeLabel, string.Empty, true, null));
            if (view.DifferenceLabel.Length > 0)
            {
                lines.Add((presenter.Text("ui.presupuesto.diferencia"), view.DifferenceLabel, view.Cheaper, null));
            }

            (string, string, bool)? total = view.LeftLabel.Length > 0
                ? (presenter.Text("ui.presupuesto.queda"), view.LeftLabel, !view.LeftLabel.StartsWith("-", System.StringComparison.Ordinal))
                : ((string, string, bool)?)null;
            RectTransform receipt = Pieces.Receipt(_body, presenter.Text("ui.presupuesto.comprobante"), view.Title, lines, total, view.Effect.Length > 0 ? view.Effect : null);
            UiFactory.Label(_body, view.FromNote, TextSize.Body, Theme.Ink);

            if (!stamped)
            {
                UiFactory.Label(_body, presenter.Text("ui.presupuesto.una_vez"), TextSize.Note, Theme.MutedInk);
                Pieces.Button(_body, presenter.Text("ui.presupuesto.confirmar"), ButtonKind.Primary, () =>
                {
                    Haptics.Light();
                    _done = presenter.SetBudgetOption(_option!);
                    _option = null;
                    Draw(true);
                });
                Pieces.Button(_body, presenter.Text("ui.presupuesto.no_cambiar"), ButtonKind.Secondary, Back);
                return;
            }

            RectTransform stamp = Pieces.ReceiptStamp(receipt, view.StampLabel, false);
            if (moving)
            {
                Moves.StampHit(stamp, 0.25f);
            }

            if (view.JournalNote.Length > 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.presupuesto.en_tu_diario", view.JournalNote), TextSize.Note, Theme.MutedInk);
            }

            Pieces.Button(_body, presenter.Text("ui.boton.listo"), ButtonKind.Primary, Back);
        }
    }
}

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
    /// Tu dinero con vida (27-12-2026, "Tu mesa", bocetos aprobados por Isaias:
    /// https://claude.ai/artifact/YMbbjYjSVC1dERJELYmFfE, ideas 1, 2, 4 y 5). Una pantalla que resume: arriba la mesa
    /// en 3D con tu sueldo, tus cuentas, tu chanchito y tu tarjeta; abajo tu mes, la propuesta y lo que puedes hacer
    /// (MoneyScreen.Table.cs). Lo corto se abre en una ventanita encima, sin salir (MoneyScreen.Sheets.cs). Dentro
    /// quedan dos páginas largas: tu liquidación de sueldo y tus escudos contra el robo. Regla de Isaias, nada se
    /// inventa: solo se dibuja lo que da el núcleo (LifePresenter.MoneyTable(), Money() y Payslip()).
    /// </summary>
    public sealed partial class MoneyScreen
    {
        private readonly Transform _parent;
        private readonly Transform _scene;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;
        private MoneyTablePhoto? _table;
        private bool _payslip;

        // D8-E2c: la página de tus escudos contra el robo.
        private bool _shields;

        /// <param name="scene">Dónde se arma la mesa en 3D (fuera del lienzo, que la achicaría).</param>
        public MoneyScreen(Transform parent, Transform scene)
        {
            _parent = parent;
            _scene = scene;
        }

        /// <summary>Abre tu banco (la cuenta o, si no tienes, los bancos para elegir).</summary>
        public System.Action<LifePresenter>? OpenBank { get; set; }

        /// <summary>Abre tu presupuesto (D6-3b): en qué se va tu sueldo y lo que ganas y pierdes con cada gasto.</summary>
        public System.Action<LifePresenter>? OpenBudget { get; set; }

        /// <summary>Abre tu banco directo en esa parte (<see cref="MoneyDoorView.Savings"/>, Cards o Loan).</summary>
        public System.Action<LifePresenter, string>? OpenBankAt { get; set; }

        /// <summary>Abre la app de empleo.</summary>
        public System.Action<LifePresenter>? OpenJobs { get; set; }

        /// <summary>Avisa si está abierta con la barra de abajo a la vista.</summary>
        public System.Action<bool>? Toggled { get; set; }

        /// <summary>Se llama cuando pediste algo, para que la vida se vuelva a dibujar con la carta.</summary>
        public System.Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre Tu dinero o, con <paramref name="payslip"/>, directo tu liquidación de sueldo.</summary>
        /// <param name="barRoom">Alto que se deja libre abajo para que se siga viendo la barra (0: tapa todo).</param>
        public void Show(LifePresenter presenter, bool payslip = false, float barRoom = 0f)
        {
            Ensure();
            CloseSheet();
            _presenter = presenter;
            _payslip = payslip && presenter.Payslip() != null;
            _payslipOnly = _payslip;
            _shields = false;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _layer.offsetMin = new Vector2(0f, barRoom);
            Toggled?.Invoke(barRoom > 0f);
            Draw(true);
        }

        // La liquidación se abrió sola (desde tu empresa): Volver la cierra, sin pasar por la mesa.
        private bool _payslipOnly;

        /// <summary>
        /// Se cerró el banco o el presupuesto que estaba encima: la mesa se pone al día. Si adentro pediste algo que
        /// detiene el tiempo, se cierra para vivirlo en su carta.
        /// </summary>
        public void Refresh()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_presenter!.Phase != LifePhase.Living)
            {
                Close();
                return;
            }

            Draw(false);
        }

        /// <summary>Para las capturas: abre tus escudos contra el robo.</summary>
        public void ShowShieldsForCapture()
        {
            _shields = true;
            Draw(true);
        }

        /// <summary>Para las capturas: baja hasta el final de Tu dinero (tu mes contra el anterior y lo que debes).</summary>
        public void ScrollToEnd()
        {
            Canvas.ForceUpdateCanvases();
            ScrollRect? scroll = _body.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = 0f;
            }
        }

        public void Close()
        {
            CloseSheet();
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                _layer.gameObject.SetActive(false);
                _table?.Clear();
                Toggled?.Invoke(false);
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu dinero", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        private void Draw(bool moving)
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            _table?.Clear();
            PayslipView? payslip = _payslip ? presenter.Payslip() : null;
            if (payslip != null)
            {
                Pieces.SoftTop(_top, presenter.Text("ui.liquidacion.tu"), () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    if (_payslipOnly)
                    {
                        Close();
                        return;
                    }

                    _payslip = false;
                    Draw(false);
                });
                DrawPayslip(_body, presenter, payslip);
                return;
            }

            ShieldsView? shields = _shields ? presenter.Shields() : null;
            if (shields != null)
            {
                Pieces.SoftTop(_top, presenter.Text("ui.noche.escudos.titulo"), () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _shields = false;
                    Draw(false);
                });
                DrawShields(presenter, shields, moving);
                return;
            }

            DrawTable(presenter, moving);
        }

        /// <summary>
        /// Tus escudos (pantalla G de la noche e idea 53): una ficha por escudo (el seguro del celular,
        /// el del banco y tus cuidados) con su precio al mes y si lo tienes; tus cuidados con ✓ o ×; y
        /// el recibo del año con lo que pagaste, lo que te devolvieron y su timbre "Lo usaste" o
        /// "Este año no lo usaste". Para cambiarlos se va a tu presupuesto.
        /// </summary>
        private void DrawShields(LifePresenter presenter, ShieldsView shields, bool moving)
        {
            UiFactory.Label(_body, presenter.Text("ui.noche.escudos.subtitulo"), TextSize.Body, Theme.MutedInk, FontStyles.Italic);
            for (int i = 0; i < shields.Shields.Count; i++)
            {
                ShieldView shield = shields.Shields[i];
                bool free = i == shields.Shields.Count - 1;
                RectTransform card = Pieces.ShieldCard(_body, shield.Icon, shield.Name, shield.Price, free ? string.Empty : presenter.Text("ui.noche.escudos.al_mes"),
                    shield.Detail, shield.Active, presenter.Text(shield.Active ? "ui.noche.escudos.lo_tienes" : "ui.noche.escudos.no_lo_tienes"));
                if (free && shields.Cares.Count > 0)
                {
                    Pieces.AbilityChips(card, shields.Cares.Select(c => (c.Text, c.Done ? 0 : 1)).ToList(), true);
                }

                if (moving)
                {
                    Moves.FadeIn(card.gameObject, 0.3f, 0.08f * i);
                }
            }

            var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)>
            {
                (presenter.Text("ui.noche.escudos.pagas"), shields.YearCost, false, null),
                (presenter.Text("ui.noche.escudos.te_salvo"), shields.Saved, true, null),
            };
            RectTransform receipt = Pieces.Receipt(_body, presenter.Text("ui.noche.escudos.este_ano") + " · " + shields.Year, null, lines, null, null);
            if (shields.Stamp.Length > 0)
            {
                RectTransform stamp = Pieces.ReceiptStamp(receipt, shields.Stamp, !shields.StampGood, true);
                if (moving)
                {
                    Moves.StampHit(stamp, 0.6f);
                }
            }

            if (OpenBudget != null)
            {
                Pieces.Button(_body, presenter.Text("ui.noche.escudos.cambiar"), ButtonKind.Secondary, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    OpenBudget!(presenter);
                });
            }
        }

        /// <summary>
        /// Tu liquidación de sueldo, como el papel que te da tu empresa: quién paga y a quién, el
        /// bruto, cada descuento de ley y el líquido, con la frase de cuánto se llevan los descuentos.
        /// También la dibuja el correo que la trae adjunta.
        /// </summary>
        public static void DrawPayslip(Transform parent, LifePresenter presenter, PayslipView payslip)
        {
            var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)>
            {
                (presenter.Text("ui.liquidacion.bruto"), payslip.GrossLabel, true, null),
            };
            lines.AddRange(payslip.Lines.Select(l => (l.Label, l.AmountLabel, l.IsIncome, (UnityAction?)null)));
            Pieces.Receipt(parent, payslip.Title, payslip.Heading, lines,
                (presenter.Text("ui.liquidacion.liquido"), payslip.NetLabel, true),
                payslip.DiscountsNote.Length > 0 ? payslip.DiscountsNote : null);

            // Tu sueldo frente al país (D15-3h4): la barra crece hasta donde llegas.
            if (payslip.CountryShare >= 0)
            {
                float share = (float)payslip.CountryShare;
                RectTransform fill = Pieces.CountryStanding(parent, payslip.CountryTitle, share, payslip.CountryLabel, payslip.CountrySource);
                Moves.Run(fill.gameObject, 0.7f, t => fill.anchorMax = new Vector2(share * t, 1f), 0.2f);
            }

            // Tú hace cinco años (idea 27): tu sueldo de entonces y el de hoy, ya descontada la inflación.
            if (payslip.PastLabel.Length > 0)
            {
                Pieces.Section(parent, presenter.Text("ui.liquidacion.antes.titulo", LifePresenter.PastYears));
                Pieces.Trend(parent, payslip.PastDirection, false, payslip.PastLabel, payslip.PastNote);
            }
        }
    }
}

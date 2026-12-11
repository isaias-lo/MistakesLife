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
    /// Tu dinero con las piezas y con vida (D15-3h, bocetos aprobados por Isaias el 03-12-2026:
    /// "la boleta del mes" más las ideas 1, 2, 4 y 5; y las ideas 21 a 24 aprobadas el 06-12-2026:
    /// tu colchón en meses, lo que se cobra el mes que viene, tu mes contra el anterior y tus deudas
    /// con cuenta regresiva). A pantalla completa, con la franja Pacífico:
    /// lo que tienes en grande, que sube contando cuando te pagaron; la línea de tus últimos meses
    /// con la causa del bajón; la boleta del mes en papel, con su timbre "Pagada" o "Atrasada";
    /// las puertas a tu banco y tu presupuesto; y lo que decides tú. Al tocar "Sueldo líquido" se
    /// abre tu liquidación de sueldo. Regla de Isaias, nada se inventa: solo se dibuja lo que da
    /// LifePresenter.Money() y LifePresenter.Payslip() (lo que el núcleo de verdad cobró y pagó).
    /// </summary>
    public sealed class MoneyScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;
        private bool _payslip;

        // D8-E2c: la página de tus escudos contra el robo.
        private bool _shields;

        public MoneyScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Abre tu banco (la cuenta o, si no tienes, los bancos para elegir).</summary>
        public System.Action<LifePresenter>? OpenBank { get; set; }

        /// <summary>Abre tu presupuesto (D6-3b): en qué se va tu sueldo y lo que ganas y pierdes con cada gasto.</summary>
        public System.Action<LifePresenter>? OpenBudget { get; set; }

        /// <summary>Se llama cuando pediste algo, para que la vida se vuelva a dibujar con la carta.</summary>
        public System.Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter) => Show(presenter, false);

        /// <summary>Abre Tu dinero o, con <paramref name="payslip"/>, directo tu liquidación de sueldo.</summary>
        public void Show(LifePresenter presenter, bool payslip)
        {
            Ensure();
            _presenter = presenter;
            _payslip = payslip && presenter.Payslip() != null;
            _shields = false;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw(true);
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
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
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
            PayslipView? payslip = _payslip ? presenter.Payslip() : null;
            if (payslip != null)
            {
                Pieces.TopBar(_top, presenter.Text("ui.liquidacion.tu"), () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _payslip = false;
                    Draw(false);
                });
                DrawPayslip(_body, presenter, payslip);
                return;
            }

            ShieldsView? shields = _shields ? presenter.Shields() : null;
            if (shields != null)
            {
                Pieces.TopBar(_top, presenter.Text("ui.noche.escudos.titulo"), () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _shields = false;
                    Draw(false);
                });
                DrawShields(presenter, shields, moving);
                return;
            }

            Pieces.TopBar(_top, presenter.Text("ui.dinero.titulo"), () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            DrawMoney(presenter, presenter.Money(), moving);
        }

        private void DrawMoney(LifePresenter presenter, MoneyView money, bool moving)
        {
            // Lo que tienes, en grande. Si te pagaron, sube contando desde lo que tenías antes.
            RectTransform big = Pieces.BigNumber(_body, presenter.Text(presenter.Header().Cash ? "ui.dinero.tienes_efectivo" : "ui.dinero.tienes").ToUpperInvariant(), money.BalanceLabel);
            if (money.LastIncomeLabel.Length > 0)
            {
                TextMeshProUGUI income = UiFactory.Label(big, money.LastIncomeLabel, TextSize.Note, Theme.Good, FontStyles.Bold, Face.Mono);
                if (moving)
                {
                    TextMeshProUGUI number = big.GetChild(1).GetComponent<TextMeshProUGUI>();
                    Moves.Count(number, money.Balance - money.LastIncome, money.Balance, presenter.MoneyText);
                    Moves.FadeIn(income.gameObject, 0.35f, 0.5f);
                }
            }

            DrawCushion(presenter, money, moving);
            DrawDue(money);

            // Tu plata en el tiempo: la línea se dibuja de izquierda a derecha al entrar.
            if (money.History.Count > 0)
            {
                int low = -1;
                for (int i = 0; i < money.History.Count; i++)
                {
                    if (money.History[i].Low)
                    {
                        low = i;
                    }
                }

                Pieces.Section(_body, presenter.Text("ui.dinero.linea", money.History.Count));
                MoneyPointView first = money.History[0];
                MoneyPointView last = money.History[money.History.Count - 1];
                LineGraph graph = Pieces.Graph(_body, money.History.Select(p => p.Height).ToList(), low,
                    first.Month + " · " + first.AmountLabel, last.Month + " · " + last.AmountLabel,
                    money.HistoryNote.Length > 0 ? money.HistoryNote : null);
                if (moving)
                {
                    Moves.Run(graph.gameObject, 0.8f, t => graph.Shown = t, 0.15f);
                }
            }

            // Tu mes contra el anterior (idea 22): la flecha y la frase con "más" o "menos".
            if (money.TrendLabel.Length > 0)
            {
                Pieces.Trend(_body, money.TrendDirection, true, money.TrendLabel, money.TrendNote.Length > 0 ? money.TrendNote : null);
            }

            // La boleta del mes, en papel, con su timbre.
            if (money.Lines.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.dinero.sin_movimientos"), TextSize.Body, Theme.MutedInk);
            }
            else
            {
                var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)>();
                foreach (MoneyLineView line in money.Lines)
                {
                    UnityAction? open = null;
                    if (money.HasPayslip && line.Id == "ui.dinero.sueldo")
                    {
                        // Tu sueldo se abre: la liquidación con cada descuento.
                        open = () =>
                        {
                            Sounds.Play(Sound.PageTurn);
                            _payslip = true;
                            Draw(false);
                        };
                    }

                    lines.Add((line.Label, line.AmountLabel, line.IsIncome, open));
                }

                (string, string, bool)? total = money.SpentLabel.Length > 0 ? (presenter.Text("ui.dinero.salio"), money.SpentLabel, false) : ((string, string, bool)?)null;
                RectTransform receipt = Pieces.Receipt(_body, money.MonthLabel, null, lines, total, money.DaysLabel.Length > 0 ? money.DaysLabel : null);
                if (money.StampLabel.Length > 0)
                {
                    RectTransform stamp = Pieces.ReceiptStamp(receipt, money.StampLabel, money.Stamp == MoneyView.StampLate);
                    if (moving)
                    {
                        Moves.StampHit(stamp, 0.9f);
                    }
                }
            }

            // Lo que debes (idea 23): cada deuda con su cuenta regresiva y la barra de lo pagado.
            if (money.DebtPlans.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.dinero.debes"), money.DebtPlans.Count.ToString());
                foreach (DebtPlanView debt in money.DebtPlans)
                {
                    RowTone tone = debt.Late ? RowTone.Bad : RowTone.Normal;
                    if (debt.PaidShare < 0)
                    {
                        Pieces.Row(_body, debt.Label, debt.BalanceLabel, debt.Plan, tone);
                        continue;
                    }

                    RectTransform row = Pieces.MeterRow(_body, debt.Label, debt.BalanceLabel, debt.Plan, debt.Left, (float)debt.PaidShare, tone, null);
                    if (moving)
                    {
                        GrowMeter(row, (float)debt.PaidShare, 0.4f);
                    }
                }
            }

            // Las puertas: tu banco y tu presupuesto, cada una con su dato.
            bool bank = presenter.Bank() != null && OpenBank != null;
            bool budget = money.BudgetNote.Length > 0 && OpenBudget != null;
            if (bank || budget)
            {
                Pieces.Section(_body, presenter.Text("ui.dinero.tu_plata"));
            }

            if (bank)
            {
                Pieces.Row(_body, presenter.Text("ui.dinero.banco"), "›", money.BankNote.Length > 0 ? money.BankNote : null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    OpenBank!(presenter);
                });
            }

            if (budget)
            {
                Pieces.Row(_body, presenter.Text("ui.dinero.tu_presupuesto"), "›", money.BudgetNote, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    OpenBudget!(presenter);
                });
            }

            // D8-E2c: tus escudos contra el robo (los dos seguros y tus cuidados).
            if (presenter.Shields() is ShieldsView shields)
            {
                int active = shields.Shields.Count(s => s.Active);
                Pieces.Row(_body, presenter.Text("ui.noche.escudos.titulo"), "›",
                    active + "/" + shields.Shields.Count + " · " + presenter.Text("ui.noche.escudos.subtitulo"), RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _shields = true;
                    Draw(true);
                });
            }

            DrawActions(presenter);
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
                    Close();
                    OpenBudget!(presenter);
                });
            }
        }

        /// <summary>
        /// Tu colchón (idea 21): cuántos meses vives sin sueldo con lo que tienes, con su palabra
        /// ("corto", "justo", "bien") y la barra que se llena a los seis meses que recomiendan.
        /// </summary>
        private void DrawCushion(LifePresenter presenter, MoneyView money, bool moving)
        {
            if (money.CushionLabel.Length == 0)
            {
                return;
            }

            RowTone tone = money.CushionLevel == MoneyView.CushionShort ? RowTone.Bad
                : money.CushionLevel == MoneyView.CushionFine ? RowTone.Good
                : RowTone.Normal;
            float share = (float)money.CushionShare;
            RectTransform row = Pieces.MeterRow(_body, presenter.Text("ui.dinero.colchon"), money.CushionLabel,
                presenter.Text("ui.dinero.colchon.nota"), money.CushionWord, share, tone, null);
            if (moving)
            {
                GrowMeter(row, share, 0.3f);
            }
        }

        /// <summary>
        /// Lo que se cobra el mes que viene (idea 24): el arriendo, las cuotas y las cuentas
        /// atrasadas, cada una con su monto, y al final si te alcanza o cuánto te falta. Sin días.
        /// </summary>
        private void DrawDue(MoneyView money)
        {
            if (money.Due.Count == 0)
            {
                return;
            }

            Pieces.Section(_body, money.DueTitle);
            foreach (MoneyLineView line in money.Due)
            {
                Pieces.Row(_body, line.Label, line.AmountLabel, line.Note.Length > 0 ? line.Note : null, line.Note.Length > 0 ? RowTone.Bad : RowTone.Normal);
            }

            UiFactory.Label(_body, money.DueNote, TextSize.Body, money.DueShort ? Theme.Bad : Theme.Good, FontStyles.Bold);
        }

        /// <summary>La barra de una fila con barra crece desde cero hasta su largo, una sola vez.</summary>
        private static void GrowMeter(RectTransform row, float share, float delay)
        {
            RectTransform? fill = row.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Relleno");
            if (fill == null || share <= 0f)
            {
                return;
            }

            Moves.Run(fill.gameObject, 0.6f, t => fill.anchorMax = new Vector2(share * t, 1f), delay);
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
                payslip.DaysNote.Length > 0 ? payslip.DaysNote : null);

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

        /// <summary>Lo que puedes decidir sobre tu plata: una fila por cada cosa; al tocarla se toma en la carta, como cualquier momento.</summary>
        private void DrawActions(LifePresenter presenter)
        {
            var actions = presenter.MoneyActions();
            if (actions.Count == 0)
            {
                return;
            }

            Pieces.Section(_body, presenter.Text("ui.dinero.decides_tu"), actions.Count.ToString());
            foreach (ActionView action in actions)
            {
                string eventId = action.EventId;
                bool opensBank = action.OpensBank && OpenBank != null;
                Pieces.Row(_body, action.Label, "›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (opensBank)
                    {
                        // Abrir tu cuenta: en vez de la carta, los bancos en sus tarjetas para elegir.
                        Close();
                        OpenBank!(presenter);
                        return;
                    }

                    if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                });
            }
        }
    }
}

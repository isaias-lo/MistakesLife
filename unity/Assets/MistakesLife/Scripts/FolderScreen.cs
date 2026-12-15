#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu carpeta de papeles (D15-5c, idea 19 aprobada por Isaias el 05-12-2026). A pantalla
    /// completa: la tapa de cartón con tu nombre, las pestañas (Todo, Trabajo, Estudios, Casa,
    /// Salud) y los papeles como hojas beige, del más nuevo al más viejo. Tocar un papel lo abre
    /// completo, escrito a máquina, y su timbre cae una vez. Se abre desde "Más".
    /// Solo dibuja lo que da el núcleo (LifePresenter.Folder y Paper): nada se inventa aquí.
    /// </summary>
    public sealed class FolderScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private int _tab;
        private PeoplePhotos? _photos;
        private WillScreen? _will;

        public FolderScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre la carpeta en la pestaña <paramref name="tab"/> (0 es Todo).</summary>
        public void Show(LifePresenter presenter, int tab = 0)
        {
            Open();
            _tab = tab;
            FolderView folder = presenter.Folder(null);
            string? group = tab > 0 && tab < folder.Groups.Count ? folder.Groups[tab] : null;
            if (group != null)
            {
                folder = presenter.Folder(group);
            }

            Pieces.TopBar(_top, folder.Title, Close);
            Pieces.FolderCover(_body, folder.Owner, folder.Title, folder.ExpiringLabel.Length > 0 ? folder.CountLabel + " · " + folder.ExpiringLabel : folder.CountLabel);
            Pieces.Tabs(_body, folder.GroupLabels, tab, picked =>
            {
                Sounds.Play(Sound.PageTurn);
                Show(presenter, picked);
            });

            if (presenter.MyWill() is WillView will)
            {
                // Tu testamento (idea 18): siempre arriba en tu carpeta, con su timbre (Sin testamento, Por firmar, Otorgado).
                int back = tab;
                RectTransform row = Pieces.Row(_body, will.Title, will.Stamp, presenter.Text("ui.testamento.abrir"), RowTone.Normal, () =>
                    ShowWill(presenter, back));
                Pieces.MarkYours(row);
            }

            if (folder.Papers.Count == 0)
            {
                UiFactory.Label(_body, folder.Empty, TextSize.Body, Theme.MutedInk);
            }
            else
            {
                UiFactory.Label(_body, presenter.Text("ui.carpeta.toca"), TextSize.Note, Theme.MutedInk);
            }

            int order = 0;
            foreach (PaperView paper in folder.Papers)
            {
                PaperView shown = paper;
                string line = paper.Line.Length > 0 ? paper.Line + " · " + paper.When : paper.When;
                if (paper.Expires.Length > 0)
                {
                    // Papeles que vencen (idea 29): la carpeta avisa con un mes de anticipación.
                    line = "▼ " + paper.Expires + " · " + line;
                }

                RectTransform slip = Pieces.PaperSlip(_body, IconOf(paper.Group), paper.Title, line, paper.GroupLabel, paper.Stamp, paper.Bad,
                    () => ShowPaper(presenter, shown.Index));

                // Los papeles salen de la carpeta uno tras otro, una sola vez (se apaga en Configuración).
                Moves.FadeIn(slip.gameObject, 0.3f, 0.06f * order++);
            }

            Done();
        }

        /// <summary>Abre tu testamento (idea 18) encima de la carpeta; al volver, la carpeta queda en la misma pestaña.</summary>
        public void ShowWill(LifePresenter presenter, int tab = 0)
        {
            _will ??= new WillScreen(_parent);
            _will.Show(presenter, () => Show(presenter, tab));
        }

        /// <summary>Para las capturas: la carta de elegir a quién (boceto B).</summary>
        public void ShowWillChooser(LifePresenter presenter)
        {
            _will ??= new WillScreen(_parent);
            _will.ShowChooserForCapture(presenter);
        }

        /// <summary>Abre un papel completo, con su timbre.</summary>
        public void ShowPaper(LifePresenter presenter, int index)
        {
            Open();
            PaperView paper = presenter.Paper(index);
            int tab = _tab;
            Pieces.TopBar(_top, paper.GroupLabel, () =>
            {
                Sounds.Play(Sound.PageTurn);
                Show(presenter, tab);
            });

            // La herencia (F2c-2) no es un papel de una hoja: se abre la ficha completa, con el sobre y el reparto.
            if (paper.Kind == MistakesLife.Core.Life.PaperRules.Inheritance && presenter.InheritanceSheet(presenter.PaperNumber(index)) is InheritanceView inheritance)
            {
                InheritancePaper.Draw(_body, presenter, inheritance, _photos ??= new PeoplePhotos(_parent));
                Done();
                return;
            }

            IEnumerable<string> lines = paper.Lines.Where(l => l.Value.Length > 0).Select(l => l.Label + ": " + l.Value);
            RectTransform record = Pieces.Record(_body, paper.Title, lines, paper.Note);
            if (paper.Signable && presenter.HasSignature)
            {
                // Tu firma al pie (idea 34), la misma en cada papel que firmaste.
                Pieces.SignatureLine(record, presenter.SignatureStrokes(), presenter.SignatureName, presenter.Text("ui.firma.linea"));
            }

            RectTransform stamp = Pieces.ReceiptStamp(record, paper.Stamp, paper.Bad);
            Moves.StampHit(stamp, 0.35f);
            if (paper.Expires.Length > 0)
            {
                UiFactory.Label(_body, "▼ " + paper.Expires, TextSize.Body, Theme.Bad, TMPro.FontStyles.Bold);
            }

            if (paper.Signable && !presenter.HasSignature)
            {
                DrawSignaturePad(presenter, index);
            }

            Done();
        }

        /// <summary>
        /// La primera vez que abres un papel que se firma (idea 34): el recuadro para trazar tu firma una
        /// vez, con "Guardar mi firma", "Borrar" y, siempre, "Firmar" para que vaya tu nombre a mano.
        /// </summary>
        private void DrawSignaturePad(LifePresenter presenter, int index)
        {
            Pieces.Section(_body, presenter.Text("ui.firma.titulo"));
            UiFactory.Label(_body, presenter.Text("ui.firma.traza"), TextSize.Body, Theme.Ink);
            SignatureInk pad = Pieces.SignaturePad(_body);
            TMPro.TextMeshProUGUI help = UiFactory.Label(_body, presenter.Text("ui.firma.o_toca"), TextSize.Note, Theme.MutedInk);
            Pieces.Button(_body, presenter.Text("ui.firma.guardar"), ButtonKind.Primary, () =>
            {
                if (presenter.SaveSignature(pad.Strokes()))
                {
                    Sounds.Play(Sound.PencilTap);
                    ShowPaper(presenter, index);
                    return;
                }

                help.text = presenter.Text("ui.firma.muy_corta");
                help.color = Theme.Bad;
            });
            Pieces.Button(_body, presenter.Text("ui.firma.firmar"), ButtonKind.Secondary, () =>
            {
                Sounds.Play(Sound.PencilTap);
                presenter.SignWithName();
                ShowPaper(presenter, index);
            });
            Pieces.Button(_body, presenter.Text("ui.firma.borrar"), ButtonKind.Secondary, () => pad.Clear());
        }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                Sounds.Play(Sound.WoodKnock);
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>El ícono de cada pestaña: el mismo de su sección del juego.</summary>
        private static string IconOf(string group)
        {
            switch (group)
            {
                case "trabajo":
                    return Icons.Work;
                case "estudios":
                    return Icons.Studies;
                case "casa":
                    return Icons.Home;
                case "dinero":
                    return Icons.Money;
                default:
                    return Icons.Health;
            }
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

        /// <summary>
        /// Baja el papel abierto hasta el texto pedido (por ejemplo, el título de una sección), para las capturas: así
        /// sale lo que se quiere mostrar aunque esté a mitad de la ficha.
        /// </summary>
        public void ScrollToTextForCapture(string text)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            ScrollRect? scroll = _body.GetComponentInParent<ScrollRect>();
            TMPro.TMP_Text? label = _body.GetComponentsInChildren<TMPro.TMP_Text>()
                .FirstOrDefault(t => string.Equals(t.text, text, System.StringComparison.OrdinalIgnoreCase));
            if (scroll == null || label == null || scroll.viewport == null)
            {
                return;
            }

            scroll.StopMovement();
            float top = -_body.InverseTransformPoint(label.rectTransform.position).y - label.rectTransform.rect.height;
            float room = Mathf.Max(0f, _body.rect.height - scroll.viewport.rect.height);
            _body.anchoredPosition = new Vector2(_body.anchoredPosition.x, Mathf.Clamp(top - 40f, 0f, room));
        }

        private void Done()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            if (_body.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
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

            _layer = UiFactory.Overlay(_parent, "Tu carpeta", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Papeles", 48, 22);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}

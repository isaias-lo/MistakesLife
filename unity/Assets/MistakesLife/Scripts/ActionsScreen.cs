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
    /// Lo que puedes hacer con el tiempo parado dentro de un grupo (D3), con la forma nueva
    /// (D15-3; Isaias, 29-11-2026: las acciones en filas, "me encanta"). Arriba la franja
    /// Pacífico con el nombre del grupo; primero cuántas tardes libres te quedan, en número
    /// grande; después cada cosa que puedes hacer en su fila, con lo que cuesta a la derecha y lo
    /// que trae abajo (verde lo bueno, rojo lo malo). Al tocar una se hace al tiro
    /// (<see cref="LifePresenter.DoAction"/>) y la misma pantalla cuenta qué pasó y qué cambió,
    /// sin avanzar el tiempo. Abajo, un botón para la pantalla de siempre del grupo (tu libreta,
    /// tu gente). La comparten todos los grupos. Todo lo que dice lo da el núcleo.
    /// </summary>
    public sealed class ActionsScreen
    {
        /// <summary>Un puntito del contador: amarillo si la tarde queda, gris si ya se usó.</summary>
        public static readonly Color DotLeft = Theme.Accent;

        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private RectTransform _footer = null!;
        private System.Action? _openGroup;

        public ActionsScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Se llama después de hacer algo, para que la pantalla principal muestre las barras nuevas.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Abre "Tu tiempo libre" al tocar el contador (lo pone la pantalla principal).</summary>
        public System.Action<LifePresenter>? OpenFreeTime { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>
        /// Abre el grupo. <paramref name="openGroup"/> es la pantalla de siempre del grupo (null si
        /// no tiene, como Salud) y <paramref name="openLabelKey"/> la clave del botón que la abre.
        /// </summary>
        public void Show(LifePresenter presenter, string group, string titleKey, System.Action? openGroup, string? openLabelKey)
        {
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _openGroup = openGroup;

            UiFactory.Clear(_top);
            Pieces.TopBar(_top, presenter.Text(titleKey), () =>
            {
                Sounds.Play(Sound.PageTurn);
                Close();
            });

            UiFactory.Clear(_footer);
            _footer.gameObject.SetActive(openGroup != null && openLabelKey != null);
            if (openGroup != null && openLabelKey != null)
            {
                Pieces.Button(_footer, presenter.Text(openLabelKey), ButtonKind.Secondary, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    _openGroup?.Invoke();
                });
            }

            DrawList(presenter, group);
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

            _layer = UiFactory.Overlay(_parent, "Que puedes hacer", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Acciones", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _footer = UiFactory.Column(_layer, "Abajo", 0, 0);
            _footer.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 8, 40);
        }

        /// <summary>Primero cuántas tardes te quedan, en número grande; después cada cosa que puedes hacer, en su fila.</summary>
        private void DrawList(LifePresenter presenter, string group)
        {
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            FreeTimeView? free = presenter.FreeTime();
            if (free != null)
            {
                Afternoons(presenter, free);
            }

            IReadOnlyList<DoableActionView> actions = presenter.Actions(group);
            Pieces.Section(_body, presenter.Text("ui.accion.titulo"), actions.Count > 0 ? actions.Count.ToString() : null);
            if (actions.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.accion.vacio"), TextSize.Body, Theme.MutedInk);
                return;
            }

            foreach (DoableActionView action in actions)
            {
                string id = action.Id;
                int? person = action.PersonId;
                Pieces.ActionRow(_body, action.Title, action.Cost, action.Why, action.Gives.Select(g => (g.Label, g.IsGood)), action.CanAfford, () =>
                {
                    ActionResultView result = presenter.DoAction(id, person);
                    Sounds.Play(Sound.PencilTap);
                    DrawResult(presenter, group, result);
                    Changed?.Invoke();
                }, action.FreeTimeCost);
            }
        }

        /// <summary>
        /// El resultado, al tiro: qué hiciste, un recorte con cuándo fue y qué pasó, lo que cambió
        /// de verdad y las tardes que te quedan. "Listo" vuelve a la lista del grupo.
        /// </summary>
        private void DrawResult(LifePresenter presenter, string group, ActionResultView result)
        {
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            UiFactory.Label(_body, result.Title, TextSize.Title, Theme.Ink, FontStyles.UpperCase, Face.Title);
            Pieces.Clipping(_body, presenter.Text("ui.accion.cuando", result.DateLabel), result.Text);
            Pieces.Changes(_body, result.Changes.Select(c => (c.Label, c.IsGood)));
            if (result.TiredNote != null)
            {
                // Sin energía, lo bueno rindió la mitad (12-12-2026): se dice, no se adivina.
                UiFactory.Label(_body, result.TiredNote, TextSize.Body, Theme.Accent);
            }

            Afternoons(presenter, result.FreeTime);
            Pieces.Button(_body, presenter.Text("ui.boton.listo"), ButtonKind.Primary, () => DrawList(presenter, group));
        }

        /// <summary>
        /// El tiempo libre que te queda este mes (12-12-2026): el reloj rosa con el número, la nota y
        /// un reloj por cada uno (rosas los que quedan). Se toca y abre "Tu tiempo libre".
        /// </summary>
        private void Afternoons(LifePresenter presenter, FreeTimeView free)
        {
            RectTransform box = UiFactory.Column(_body, "Tu tiempo libre", 0, 14, Theme.Panel);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 26, 28);
            UiFactory.Label(box, presenter.Text("ui.tardes.titulo").ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold, Face.Mono);
            RectTransform line = UiFactory.Child(box, "Cuánto te queda");
            HorizontalLayoutGroup layout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Pieces.FreeTimeChip(line, free.Left.ToString(), filled: free.Left > 0, size: TextSize.Title);
            TextMeshProUGUI label = UiFactory.Label(line, free.Label, TextSize.Body, Theme.Ink, FontStyles.Bold);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (free.Total > 0)
            {
                Pieces.FreeTimeClocks(box, free.Left, free.Total, 44);
            }

            UiFactory.Label(box, free.Note, TextSize.Note, Theme.MutedInk);
            if (OpenFreeTime != null)
            {
                Button button = box.gameObject.AddComponent<Button>();
                button.targetGraphic = box.GetComponent<Image>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => OpenFreeTime(presenter));
            }
        }

        /// <summary>Lo que cambia, en fichas: verdes lo bueno, rojas lo que cuesta. Si no caben en una fila, bajan a otra.</summary>
        public static void Chips(RectTransform parent, IReadOnlyList<ChangeView> changes)
        {
            if (changes.Count == 0)
            {
                return;
            }

            // De a dos por fila: así cada ficha tiene ancho para su texto sin achicar la letra.
            RectTransform? row = null;
            for (int i = 0; i < changes.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = UiFactory.Child(parent, "Fichas");
                    HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    layout.spacing = 14;
                    layout.childAlignment = TextAnchor.MiddleLeft;
                    layout.childControlWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandWidth = false;
                    layout.childForceExpandHeight = false;
                }

                ChangeView change = changes[i];
                RectTransform chip = UiFactory.Child(row!, change.Label);
                UiFactory.RoundedImage(chip.gameObject, change.IsGood ? Theme.GoodTint : Theme.BadTint);
                HorizontalLayoutGroup chipLayout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                chipLayout.padding = new RectOffset(22, 22, 10, 10);
                chipLayout.childControlWidth = true;
                chipLayout.childControlHeight = true;
                TextMeshProUGUI label = UiFactory.Label(chip, change.Label, TextSize.Note, change.IsGood ? Theme.GoodPaperInk : Theme.BadPaperInk, FontStyles.Bold);
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        /// <summary>
        /// El contador de tardes libres: "5 tardes libres en marzo", la nota de abajo y un puntito
        /// por cada tarde que deja tu horario (amarillos los que quedan). Lo usa también la
        /// pantalla principal, en su franja.
        /// </summary>
        public static RectTransform Counter(RectTransform parent, FreeTimeView free, string? note = null, bool dots = true)
        {
            RectTransform box = UiFactory.Column(parent, "Tardes libres", 0, 8, Theme.Card);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 26, 28);
            UiFactory.Label(box, free.Label, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(box, note ?? free.Note, TextSize.Note, Theme.MutedInk);
            if (dots && free.Total > 0)
            {
                Dots(box, free.Left, free.Total);
            }

            return box;
        }

        private static void Dots(RectTransform parent, int left, int total)
        {
            RectTransform row = UiFactory.Child(parent, "Puntitos");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12;
            layout.padding = new RectOffset(0, 0, 8, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            for (int i = 0; i < total; i++)
            {
                RectTransform dot = UiFactory.Child(row, "Tarde");
                Image image = dot.gameObject.AddComponent<Image>();
                image.sprite = Icons.Get(Icons.Disc);
                image.color = i < left ? DotLeft : Theme.DotUsed;
                LayoutElement size = dot.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 26;
                size.minHeight = size.preferredHeight = 26;
            }
        }
    }
}

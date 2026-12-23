#nullable enable

using System;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Pausa (boceto MA4 de la opción A, aprobada por Isaias el 14-12-2026; ideas 54 y 55): se abre con el botón
    /// Pausa de la tira de la fecha y ocupa toda la pantalla, sin franja azul. Primero tranquiliza (tu cara, tu
    /// vida y el timbre GUARDADA: al abrir Pausa la vida se guarda), después dos interruptores rápidos (sonido y
    /// menos movimiento) y tres puertas grandes: Configuración, Cómo se juega y Salir al menú del juego. Lo que
    /// es del juego vive aquí, aparte de lo que vives (Tu vida) y de tu historia. El tiempo de la vida no avanza.
    /// </summary>
    public sealed class PauseScreen
    {
        private readonly Transform _parent;
        private readonly PlayerPortrait _portrait;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;

        public PauseScreen(Transform parent, PlayerPortrait portrait)
        {
            _parent = parent;
            _portrait = portrait;
        }

        /// <summary>Guarda la vida (se llama al abrir Pausa, para que el timbre GUARDADA sea verdad).</summary>
        public Action? SaveLife { get; set; }

        public Action? OpenSettings { get; set; }

        public Action? OpenHelp { get; set; }

        public Action? ExitToMenu { get; set; }

        /// <summary>Terminar esta vida (21-12-2026): la vida ya terminó en el núcleo; la pantalla de atrás pasa al legado o al final.</summary>
        public Action? LifeEnded { get; set; }

        /// <summary>Si Pausa muestra la pregunta de terminar esta vida en vez de las puertas.</summary>
        private bool _askingEnd;

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            _presenter = presenter;
            _askingEnd = false;
            SaveLife?.Invoke();
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
        }

        /// <summary>Abre Pausa directo en la pregunta de terminar esta vida (para las capturas).</summary>
        public void ShowAskingEnd(LifePresenter presenter)
        {
            Show(presenter);
            _askingEnd = true;
            Draw();
        }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                Sounds.Play(Sound.WoodKnock);
                _layer.gameObject.SetActive(false);
            }
        }

        private void Draw()
        {
            if (_presenter == null)
            {
                return;
            }

            LifePresenter presenter = _presenter;
            UiFactory.Clear(_body);
            Top(presenter);
            if (_askingEnd)
            {
                AskEnd(presenter);
                LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
                return;
            }

            Saved(presenter);
            Quick(presenter);
            Door(Icons.Settings, presenter.Text("ui.config.titulo"), presenter.Text("ui.pausa.config_linea"), true, () =>
            {
                Close();
                OpenSettings?.Invoke();
            });
            Door(Icons.Help, presenter.Text("ui.inicio.como_jugar"), presenter.Text("ui.config.como_jugar_linea"), false, () =>
            {
                Close();
                OpenHelp?.Invoke();
            });
            Door(Icons.Menu, presenter.Text("ui.pausa.salir"), presenter.Text("ui.pausa.salir_linea"), false, () =>
            {
                Close();
                ExitToMenu?.Invoke();
            });
            EndDoor(presenter);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
        }

        /// <summary>
        /// Terminar esta vida (Isaias, 21-12-2026, como With Life): la última puerta, la más quieta. Con una
        /// decisión pendiente no se puede (primero se decide) y la puerta lo dice, apagada.
        /// </summary>
        private void EndDoor(LifePresenter presenter)
        {
            if (presenter.CanEndLife)
            {
                Door(Icons.History, presenter.Text("ui.pausa.terminar"), presenter.Text("ui.pausa.terminar_linea"), false, () =>
                {
                    _askingEnd = true;
                    Draw();
                });
                return;
            }

            UiFactory.Label(_body, presenter.Text("ui.pausa.terminar_bloqueado"), TextSize.Note, Theme.MutedInk);
        }

        /// <summary>
        /// La pregunta antes de terminar: qué pasa después (seguir con un hijo, empezar otra vida o volver al
        /// pasado), sin causa ni enfermedad. "Seguir viviendo" es el botón amarillo; terminar lleva borde rojo.
        /// </summary>
        private void AskEnd(LifePresenter presenter)
        {
            RectTransform paper = UiFactory.Column(_body, "Terminar", 40, 20, Theme.Paper);
            UiFactory.Label(paper, presenter.Text("ui.pausa.terminar_pregunta"), TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(paper, presenter.Text(presenter.Session.Heirs.Count > 0 || HasChildren(presenter)
                ? "ui.pausa.terminar_con_hijos" : "ui.pausa.terminar_sin_hijos"), TextSize.Body, Theme.PaperInk);
            UiFactory.Label(paper, presenter.Text("ui.pausa.terminar_pasado"), TextSize.Note, Theme.PaperMutedInk);
            Pieces.Button(_body, presenter.Text("ui.pausa.terminar_no"), ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PencilTap);
                _askingEnd = false;
                Draw();
            });
            Pieces.Button(_body, presenter.Text("ui.pausa.terminar_si"), ButtonKind.Urgent, () =>
            {
                presenter.EndLife();
                _askingEnd = false;
                Close();
                LifeEnded?.Invoke();
            });
        }

        private static bool HasChildren(LifePresenter presenter) =>
            presenter.Session.World.ChildrenOf(presenter.Session.World.PlayerId).Any(c => c.IsAlive);

        /// <summary>Arriba, compacto: "Pausa", la línea de que el tiempo no avanza y la X para cerrar.</summary>
        private void Top(LifePresenter presenter)
        {
            RectTransform row = Row(_body, "Arriba", 24);
            RectTransform words = UiFactory.Column(row, "Palabras", 0, 2);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, presenter.Text("ui.pausa.titulo"), TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(words, presenter.Text("ui.pausa.linea"), TextSize.Note, Theme.MutedInk);
            RectTransform close = UiFactory.Child(row, "Cerrar");
            Image back = UiFactory.RoundedImage(close.gameObject, Theme.Option);
            Button button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(Close);
            LayoutElement size = close.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = Pieces.ButtonHeight;
            size.minHeight = size.preferredHeight = Pieces.ButtonHeight;
            TextMeshProUGUI cross = UiFactory.Label(close, "×", TextSize.BigTitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(cross.rectTransform);
            cross.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Tu cara, quién eres y cuándo, con el timbre verde GUARDADA (idea 54).</summary>
        private void Saved(LifePresenter presenter)
        {
            LifeSnapshot snapshot = presenter.Snapshot();
            RectTransform card = Row(_body, "Guardada", 28);
            UiFactory.RoundedImage(card.gameObject, Theme.Card);
            card.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(32, 32, 28, 28);
            ProfileScreen.PortraitImage(card, _portrait.Texture, 132);
            RectTransform words = UiFactory.Column(card, "Palabras", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, presenter.Text("ui.pausa.guardada"), TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(words, presenter.Text("ui.inicio.continuar_detalle", snapshot.PlayerName, snapshot.AgeLabel, snapshot.Place, snapshot.DateLabel),
                TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            RectTransform stamp = Pieces.Stamp(card, presenter.Text("ui.config.timbre_guardada"), new Vector2(1f, 1f), new Vector2(-18f, 34f),
                Theme.PauseSaved, Theme.StampBack, Face.Mono);
            Moves.StampHit(stamp);
        }

        /// <summary>Dos interruptores a un toque, sin abrir la carpeta (idea 55): el sonido y menos movimiento.</summary>
        private void Quick(LifePresenter presenter)
        {
            RectTransform pair = Row(_body, "Rapidos", 24);
            pair.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            QuickSwitch(pair, presenter.Text("ui.pausa.sonido"), Settings.Volume > 0, presenter, on =>
            {
                Settings.Volume = on ? Settings.VolumeLevels.Length - 1 : 0;
                Sounds.Play(Sound.PencilTap);
            });
            QuickSwitch(pair, presenter.Text("ui.config.menos_movimiento"), Settings.LessMotion, presenter, on => Settings.LessMotion = on);
        }

        private void QuickSwitch(RectTransform parent, string title, bool on, LifePresenter presenter, Action<bool> changed)
        {
            RectTransform box = UiFactory.Column(parent, title, 32, 20, Theme.Paper);
            box.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(box, title, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            RectTransform line = Row(box, "Interruptor", 0);
            Pieces.SettingSwitch(line, on, presenter.Text("ui.config.si"), presenter.Text("ui.config.no"), value =>
            {
                changed(value);
                Draw();
            });
        }

        /// <summary>Una puerta grande: ícono, nombre y lo que hay adentro. Configuración va en papel, para que se vea primero.</summary>
        private void Door(string icon, string title, string line, bool paper, UnityEngine.Events.UnityAction open)
        {
            RectTransform door = Row(_body, title, 36);
            Image back = UiFactory.RoundedImage(door.gameObject, paper ? Theme.Paper : Theme.Card);
            door.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(40, 40, 36, 36);
            door.gameObject.AddComponent<LayoutElement>().minHeight = Pieces.ButtonHeight + 40;
            Button button = door.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                open();
            });
            Icons.Place(door, icon, 84f, paper ? Theme.PaperInk : Theme.Ink);
            RectTransform words = UiFactory.Column(door, "Palabras", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Emphasis, paper ? Theme.PaperInk : Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(words, line, TextSize.Note, paper ? Theme.PaperMutedInk : Theme.MutedInk);
        }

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

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Pausa", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;
            _body = UiFactory.ScrollColumn(_layer, "Pausa", 40, 28);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}

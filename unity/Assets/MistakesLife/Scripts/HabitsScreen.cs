#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tus costumbres, una por una (idea 39 de Vida ágil, de las instrucciones al asistente de Football
    /// Manager, aprobada por Isaias el 10-12-2026). A pantalla completa: cada momento de rutina que la
    /// costumbre decide por ti, con la cara de con quién pasa, lo que hace y cuántas veces, y un botón
    /// "Decido yo desde ahora" (o "Que lo decida mi costumbre" para volver). Se abre desde "Más" y desde
    /// la hoja de la costumbre del capítulo. Solo dibuja lo que da el núcleo (LifePresenter.YourHabits).
    /// </summary>
    public sealed class HabitsScreen
    {
        private readonly Transform _parent;
        private readonly Transform _owner;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private PeoplePhotos? _photos;

        public HabitsScreen(Transform parent, Transform owner)
        {
            _parent = parent;
            _owner = owner;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw(presenter);
        }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                Sounds.Play(Sound.WoodKnock);
                _layer.gameObject.SetActive(false);
            }
        }

        private void Draw(LifePresenter presenter)
        {
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            Pieces.TopBar(_top, presenter.Text("ui.costumbre.lista.titulo"), Close);
            UiFactory.Label(_body, presenter.Text("ui.costumbre.lista.nota"), TextSize.Body, Theme.MutedInk);

            var habits = presenter.YourHabits();
            if (habits.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.costumbre.lista.vacia"), TextSize.Body, Theme.MutedInk);
            }

            _photos ??= new PeoplePhotos(_owner);
            foreach (HabitItemView habit in habits)
            {
                string eventId = habit.EventId;
                bool yourself = habit.DecideYourself;
                Texture? face = habit.PersonId.HasValue ? _photos.Of(presenter, habit.PersonId.Value) : null;
                RectTransform words = Pieces.HabitItem(_body, face, habit.Choice, habit.TimesLabel, habit.LastLabel,
                    yourself ? presenter.Text("ui.costumbre.lista.timbre_yo") : null);
                Pieces.Button(words, presenter.Text(yourself ? "ui.costumbre.lista.vuelve" : "ui.costumbre.lista.decido_yo"), ButtonKind.Secondary, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    presenter.Session.SetDecideYourself(eventId, !yourself);
                    Draw(presenter);
                });
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tus costumbres", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Costumbres", 48, 22);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}

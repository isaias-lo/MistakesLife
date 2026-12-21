#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu infancia en un minuto" (Desde los 18, P4d; boceto aprobado por Isaias el 05-12-2026, ideas 17 a 19):
    /// al tomar tu vida en el último año del colegio, lo que el simulador vivió por ti. Arriba la cabecera
    /// Pacífico; un recuerdo por año con su foto en blanco y negro, que aparecen de a uno, una sola vez
    /// (con "Menos movimiento" están quietos); abajo el papel "Llegas a 4° medio con" y el botón para empezar,
    /// siempre a la vista. Solo dibuja lo que da el núcleo (LifePresenter.Childhood): nada se inventa aquí.
    /// </summary>
    public sealed class ChildhoodScreen
    {
        private readonly Transform _parent;
        private readonly Transform _studioOwner;
        private YearPhotos? _photos;
        private RectTransform? _layer;

        /// <param name="studioOwner">Dueño del estudio donde se sacan las fotos de cada año (lejos de la escena).</param>
        public ChildhoodScreen(Transform parent, Transform studioOwner)
        {
            _parent = parent;
            _studioOwner = studioOwner;
        }

        public bool IsOpen => _layer != null;

        /// <summary>Muestra la infancia; <paramref name="done"/> se llama al tocar "Empezar tu vida".</summary>
        public void Show(LifePresenter presenter, ChildhoodView childhood, System.Action done)
        {
            Close();
            _layer = UiFactory.Overlay(_parent, "Tu infancia en un minuto", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            Pieces.ChildhoodHeader(_layer, childhood.Range, childhood.Title);
            RectTransform body = UiFactory.ScrollColumn(_layer, "Recuerdos", 44, 30);
            ((RectTransform)body.parent!.parent!).GetComponent<Image>().color = Color.clear;

            int order = 0;
            foreach (LifeLineEntryView memory in childhood.Memories)
            {
                RowTone tone = memory.Kind == LifePresenter.LineError ? RowTone.Bad : memory.Kind == LifePresenter.LineGood ? RowTone.Good : RowTone.Normal;
                Texture? photo = null;
                if (memory.Photo != null && memory.Photo.Scene != null)
                {
                    _photos ??= new YearPhotos(_studioOwner);
                    photo = _photos.Get(memory.Photo);
                }

                RectTransform row = Pieces.ChildhoodMemory(body, AgeOf(presenter, memory.Age), memory.Age.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    memory.Age == 0 ? presenter.Text("ui.infancia.al_nacer") : memory.Age == 1 ? presenter.Text("ui.infancia.ano") : presenter.Text("ui.infancia.anos"),
                    memory.Text, memory.Tag, tone, photo);
                // Idea 17: los recuerdos pasan solos, uno tras otro, una sola vez (se apaga con Menos movimiento).
                Moves.FadeIn(row.gameObject, 0.35f, Mathf.Min(0.25f * order++, 4f));
            }

            if (!childhood.Alive)
            {
                UiFactory.Label(body, presenter.Text("ui.infancia.termino"), TextSize.Emphasis, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            }
            else if (childhood.Arrival.Count > 0)
            {
                Pieces.ChildhoodArrival(body, childhood.ArrivalTitle, childhood.Arrival);
            }

            // El botón siempre a la vista, abajo: se puede empezar sin esperar los recuerdos.
            RectTransform bottom = UiFactory.Column(_layer, "Empezar", 36, 0);
            Pieces.Button(bottom, childhood.Alive ? childhood.Start : presenter.Text("ui.infancia.seguir"), ButtonKind.Primary, () =>
            {
                Close();
                done();
            });

            LayoutRebuilder.ForceRebuildLayoutImmediate(_layer);
        }

        /// <summary>"Al nacer", "1 año", "7 años".</summary>
        private static string AgeOf(LifePresenter presenter, int age) =>
            age == 0 ? presenter.Text("ui.infancia.al_nacer") : age == 1 ? presenter.Text("ui.edad.un_ano") : presenter.Text("ui.edad.anos", age);

        /// <summary>Lleva la lista hasta abajo (las capturas automáticas lo usan para mostrar "Llegas con").</summary>
        public void ScrollToEndForCapture()
        {
            if (_layer != null && _layer.GetComponentInChildren<ScrollRect>() is ScrollRect scroll)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 0f;
            }
        }

        public void Close()
        {
            if (_layer != null)
            {
                Object.Destroy(_layer.gameObject);
                _layer = null;
                _photos?.Clear();
            }
        }
    }
}

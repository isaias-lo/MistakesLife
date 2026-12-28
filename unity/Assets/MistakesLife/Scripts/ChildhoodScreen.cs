#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tus 17 años" (Desde los 18; rediseño aprobado por Isaias el 27-12-2026): lo que el simulador vivió por
    /// ti, un momento por pantalla. Avanza solo cuando el jugador toca (nada exige rapidez), se puede volver
    /// tocando a la izquierda y saltar cuando quiera. Al final, el carnet con que llega al último año del
    /// colegio. Solo dibuja lo que da el núcleo (LifePresenter.Childhood): nada se inventa aquí.
    /// </summary>
    public sealed class ChildhoodScreen
    {
        /// <summary>Qué parte del alto ocupa la foto (la de abajo la tapa el bloque).</summary>
        private const float PhotoFrom = 0.443f;

        /// <summary>Qué parte del ancho, a la izquierda de la foto, vuelve al momento anterior.</summary>
        private const float BackWidth = 0.3f;

        private readonly Transform _parent;
        private readonly Transform _studioOwner;
        private YearPhotos? _places;
        private PeoplePhotos? _faces;
        private RectTransform? _layer;
        private RectTransform? _page;
        private LifePresenter _presenter = null!;
        private ChildhoodView _childhood = null!;
        private System.Action _done = () => { };
        private int _step;

        /// <param name="studioOwner">Dueño del estudio donde se sacan las fotos (lejos de la escena).</param>
        public ChildhoodScreen(Transform parent, Transform studioOwner)
        {
            _parent = parent;
            _studioOwner = studioOwner;
        }

        public bool IsOpen => _layer != null;

        /// <summary>Muestra la infancia desde el primer momento; <paramref name="done"/> se llama al tocar "Empezar tu vida".</summary>
        public void Show(LifePresenter presenter, ChildhoodView childhood, System.Action done)
        {
            Close();
            _presenter = presenter;
            _childhood = childhood;
            _done = done;
            _layer = UiFactory.Overlay(_parent, "Tus 17 años", Theme.ChildhoodPhotoBack);
            Go(0);
        }

        /// <summary>Va a un momento; pasado el último, al carnet.</summary>
        private void Go(int step)
        {
            int before = _step < step && _step < _childhood.Steps.Count ? _childhood.Steps[_step].Age : 0;
            _step = Mathf.Clamp(step, 0, _childhood.Steps.Count);
            if (_page != null)
            {
                _page.gameObject.SetActive(false);
                Object.Destroy(_page.gameObject);
            }

            _page = UiFactory.Child(_layer!, "Página");
            UiFactory.Stretch(_page);
            if (_step < _childhood.Steps.Count)
            {
                ShowStep(_childhood.Steps[_step], before);
            }
            else
            {
                ShowArrival();
            }

            Pieces.ChildhoodProgress(_page, _step, _childhood.Steps.Count + 1);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_page);
        }

        private void ShowStep(ChildhoodStepView step, int ageBefore)
        {
            RawImage photo = Pieces.ChildhoodPhoto(_page!, PhotoOf(step), 0.5f, PhotoFrom);
            Moves.FadeIn(photo.gameObject, 0.4f);

            // Tocar la foto también avanza; a la izquierda, vuelve.
            Pieces.TouchArea(_page!, new Vector2(BackWidth, PhotoFrom), Vector2.one, Next);
            Pieces.TouchArea(_page!, new Vector2(0f, PhotoFrom), new Vector2(BackWidth, 1f), Back);

            _faces ??= new PeoplePhotos(_studioOwner);
            var faces = new List<Texture>();
            var names = new List<string>();
            foreach (HomeMemberView person in step.People)
            {
                faces.Add(_faces.Of(person));
                names.Add(NameOf(step, person));
            }

            Pieces.ChildhoodBlock(_page!, step, ageBefore, _step % 2 == 0, faces, names, _presenter.Text("ui.infancia.seguir"), Next);
            Pieces.ChildhoodSkip(_page!, _presenter.Text("ui.infancia.saltar"), () => Go(_childhood.Steps.Count));
        }

        /// <summary>Al nacer, por lo que es tuyo ("tu mamá"); después, por su nombre.</summary>
        private string NameOf(ChildhoodStepView step, HomeMemberView person) =>
            step.Kind == ChildhoodStepView.Birth && person.Relation.Length > 0
                ? string.Format(System.Globalization.CultureInfo.InvariantCulture, _presenter.Text("ui.infancia.tu"), person.Relation.ToLowerInvariant())
                : person.Name.Split(' ')[0];

        private Texture PhotoOf(ChildhoodStepView step)
        {
            _places ??= new YearPhotos(_studioOwner, 1080, 1240, Theme.ChildhoodPhotoBack, 0.25f) { ShowMark = false };
            if (step.Photo?.Scene != null)
            {
                return _places.Get(step.Photo);
            }

            // Sin un lugar que mostrar, tú a esa edad, con algo de ese momento.
            return _places.GetFigure(step.You, step.ObjectId);
        }

        /// <summary>El final: el carnet, lo que viene y el botón para empezar, siempre a la vista.</summary>
        private void ShowArrival()
        {
            Image back = _page!.gameObject.AddComponent<Image>();
            back.color = Theme.Brand;
            VerticalLayoutGroup layout = _page.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 85, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ChildhoodCarnetView carnet = _childhood.Carnet;
            RectTransform body = UiFactory.ScrollColumn(_page, "Carnet", 44, 52);
            body.parent!.parent!.GetComponent<Image>().color = Color.clear;
            Color ink = Theme.ChildhoodInk(ChildhoodStepView.Birth, false);
            if (_childhood.Alive)
            {
                UiFactory.Label(body, carnet.Title, TextSize.Cover, ink, FontStyles.Normal, Face.Title);
                _faces ??= new PeoplePhotos(_studioOwner);
                Moves.FadeIn(Pieces.ChildhoodCarnet(body, carnet, _faces.Of(carnet.You), carnet.HomeFace == null ? null : _faces.Of(carnet.HomeFace)).gameObject, 0.4f);
                RectTransform next = UiFactory.Column(body, "Lo que viene", 0, 0);
                next.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(11, 11, 70, 0);
                // La negrita de lo que viene la pone la frase misma.
                UiFactory.Label(next, carnet.NextTitle + "\n" + carnet.Next, TextSize.BigTitle, ink).richText = true;
            }
            else
            {
                UiFactory.Label(body, _presenter.Text("ui.infancia.termino"), TextSize.Cover, ink, FontStyles.Normal, Face.Title);
            }

            RectTransform bottom = UiFactory.Column(_page, "Empezar", 44, 0);
            bottom.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 28, 60);
            Pieces.CoverButton(bottom, _presenter.Text(_childhood.Alive ? "ui.infancia.empezar" : "ui.infancia.seguir"), true, () =>
            {
                Close();
                _done();
            });
        }

        private void Next()
        {
            Sounds.Play(Sound.PageTurn);
            Go(_step + 1);
        }

        private void Back()
        {
            if (_step > 0)
            {
                Sounds.Play(Sound.PageTurn);
                Go(_step - 1);
            }
        }

        /// <summary>
        /// Va al primer momento de un tipo (ver ChildhoodStepView), o al carnet con null, para las capturas.
        /// Devuelve si esa infancia lo tiene.
        /// </summary>
        public bool GoForCapture(string? kind)
        {
            for (int i = 0; kind != null && i < _childhood.Steps.Count; i++)
            {
                if (_childhood.Steps[i].Kind == kind)
                {
                    Go(i);
                    return true;
                }
            }

            Go(_childhood.Steps.Count);
            return kind == null;
        }

        public void Close()
        {
            if (_layer != null)
            {
                Object.Destroy(_layer.gameObject);
                _layer = null;
                _page = null;
                _step = 0;
                _places?.Clear();
                _faces?.Clear();
            }
        }
    }
}

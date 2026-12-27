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
    /// Estudios y Trabajo, cada uno en una sola pantalla (D16c, bocetos aprobados por Isaias el 27-12-2026): arriba el
    /// lugar en 3D con la gente real (tu sala, tu aula o tu pega), que se gira y se toca; abajo, el resumen de lo tuyo
    /// (<c>PlaceScreen.Studies.cs</c> y <c>PlaceScreen.Work.cs</c>). Tocar a alguien abre su ventanita, la misma de Tu
    /// gente. La barra de grupos se queda a la vista. Todo lo que dice lo da el núcleo; aquí solo se dibuja.
    /// </summary>
    public sealed partial class PlaceScreen
    {
        /// <summary>Alto de la hoja de Estudios si no hay nada que estudiar.</summary>
        private const float IdleSheet = 520f;

        /// <summary>Alto mínimo del lugar en 3D: en Trabajo, menos, porque arriba va tu empresa.</summary>
        private const float StudiesHole = 600f;
        private const float WorkHole = 470f;

        private readonly Transform _parent;
        private readonly HomeScene _home;
        private RectTransform? _layer;
        private readonly PeoplePhotos _photos;
        private RectTransform _top = null!;
        private TextMeshProUGUI _hint = null!;
        private RectTransform _hole = null!;
        private LayoutElement _sheetSize = null!;
        private LayoutElement _holeSize = null!;
        private RectTransform _body = null!;

        private LifePresenter? _presenter;
        private string _group = "estudios";
        private PlaceView? _place;
        private SceneView _previousView;
        private RectTransform? _previousFocus;

        public PlaceScreen(Transform parent, HomeScene home)
        {
            _parent = parent;
            _home = home;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>Se hizo algo con el tiempo parado: la vida se vuelve a dibujar.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Se pidió un momento (pedir un aumento, proponer algo): se cierra el lugar para decidirlo en su carta.</summary>
        public System.Action? Requested { get; set; }

        /// <summary>Se abrió o se cerró el lugar (la vida esconde o muestra su hoja).</summary>
        public System.Action<bool>? Toggled { get; set; }

        /// <summary>La lista de siempre del grupo (el curso o el equipo).</summary>
        public System.Action<string>? OpenList { get; set; }

        /// <summary>Tu libreta de notas.</summary>
        public System.Action? OpenNotebook { get; set; }

        /// <summary>Tus ramos con preguntas (estudiar de verdad, D5a).</summary>
        public System.Action? OpenStudy { get; set; }

        /// <summary>Lo demás que puedes hacer en el grupo con el tiempo parado (D3).</summary>
        public System.Action<string>? OpenOthers { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Si ese grupo tiene un lugar que se toca ahora.</summary>
        public static bool Has(LifePresenter presenter, string group) => presenter.Place(group) != null;

        /// <summary>Alto que se deja libre abajo para la barra de grupos (0: el lugar tapa todo).</summary>
        private float _barRoom;

        /// <summary>Abre el lugar de un grupo ("estudios" o "trabajo").</summary>
        /// <param name="barRoom">Alto que se deja libre abajo para que se siga viendo la barra de grupos.</param>
        public void Show(LifePresenter presenter, string group, float barRoom = 0f)
        {
            PlaceView? place = presenter.Place(group);
            if (place == null)
            {
                return;
            }

            Ensure();
            _presenter = presenter;
            _group = group;
            _subject = null;
            _partner = 0;
            _barRoom = barRoom;
            _layer!.offsetMin = new Vector2(0f, barRoom);
            if (!IsOpen)
            {
                _previousView = _home.View;
                _previousFocus = _home.Focus;
            }

            _layer.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _home.Focus = _hole;
            _home.View = SceneView.Place;
            Toggled?.Invoke(true);
            Draw(place);
            Sounds.Play(Sound.PageTurn);
        }

        /// <summary>Cierra el lugar y la escena vuelve a lo que se veía antes.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _layer!.gameObject.SetActive(false);
            _photos.Clear();
            _home.Focus = _previousFocus;
            _home.View = _previousView;
            Toggled?.Invoke(false);
        }

        /// <summary>Vuelve a dibujar el lugar (después de hacer algo, o si la vida cambió debajo).</summary>
        public void Redraw()
        {
            if (!IsOpen || _presenter == null)
            {
                return;
            }

            PlaceView? place = _presenter.Place(_group);
            if (place == null)
            {
                Close();
                return;
            }

            Draw(place);
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Lugar", Color.clear);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // Arriba: la franja Pacífico con Volver y el nombre del lugar.
            _top = UiFactory.Column(_layer, "Arriba", 0, 0);

            // El hueco: la escena se ve aquí; tocar sin arrastrar elige lo que está ahí, arrastrar gira.
            _hole = UiFactory.Child(_layer, "Hueco del lugar");
            LayoutElement hole = _hole.gameObject.AddComponent<LayoutElement>();
            hole.flexibleHeight = 1;
            hole.minHeight = StudiesHole;
            _holeSize = hole;
            OrbitPad pad = OrbitPad.AddTo(_hole, _home);
            pad.Tapped = Tapped;

            RectTransform hintRow = UiFactory.Child(_hole, "Ayuda");
            // Abajo del hueco: arriba se montaba sobre los nombres de la gente.
            hintRow.anchorMin = new Vector2(0.5f, 0f);
            hintRow.anchorMax = new Vector2(0.5f, 0f);
            hintRow.pivot = new Vector2(0.5f, 0f);
            hintRow.anchoredPosition = new Vector2(0f, 24f);
            UiFactory.RoundedImage(hintRow.gameObject, Theme.OverSceneHint).raycastTarget = false;
            HorizontalLayoutGroup hintLayout = hintRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hintLayout.padding = new RectOffset(28, 28, 12, 12);
            hintLayout.childControlWidth = true;
            hintLayout.childControlHeight = true;
            hintRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            hintRow.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _hint = UiFactory.Label(hintRow, string.Empty, TextSize.Note, Theme.Ink, FontStyles.Bold);
            _hint.textWrappingMode = TextWrappingModes.NoWrap;

            // Abajo, sobre el fondo de noche: lo que viene y lo que se puede hacer con lo que tocaste.
            RectTransform sheet = UiFactory.Column(_layer, "Hoja del lugar", 0, 0, Theme.Background);
            _sheetSize = sheet.gameObject.AddComponent<LayoutElement>();
            _sheetSize.preferredHeight = IdleSheet;
            _body = UiFactory.ScrollColumn(sheet, "Lo que tocaste", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        private void Draw(PlaceView place)
        {
            LifePresenter presenter = _presenter!;
            _place = place;
            _home.ShowPlace(place);
            _photos.Trim();
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            if (_group == "estudios" && presenter.StudiesHome(_subject) is StudiesHomeView home)
            {
                _holeSize.minHeight = StudiesHole;
                _hint.text = presenter.Text(place.Id == "lugar.sala_u" ? "ui.sala.toca.aula" : "ui.sala.toca.sala");
                _sheetSize.preferredHeight = home.Focus != null ? StudiesSheet : IdleSheet;
                DrawStudies(place, home);
                return;
            }

            if (_group == "trabajo" && presenter.WorkHome() is WorkHomeView work)
            {
                _holeSize.minHeight = WorkHole;
                _hint.text = presenter.Text("ui.trabajo.toca");
                _sheetSize.preferredHeight = WorkSheet;
                DrawWork(place, work);
            }
        }

        /// <summary>La cabecera de las dos: volver, el nombre y tu tiempo libre, que se toca.</summary>
        private void SoftHead(string title, FreeTimeView? free)
        {
            LifePresenter presenter = _presenter!;
            Pieces.SoftTop(_top, title, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            }, free == null ? null : presenter.Text("ui.gente.mes", free.Left, presenter.Text("ui.mes." + presenter.Session.World.Date.Month)), OpenFreeTime == null ? (UnityEngine.Events.UnityAction?)null : () =>
            {
                Sounds.Play(Sound.PageTurn);
                OpenFreeTime();
            }, overScene: true);
        }

        /// <summary>Se tocó la escena: una persona abre lo suyo; una cosa, su pantalla.</summary>
        private void Tapped(Vector2 screenPoint)
        {
            string? id = _home.Pick(screenPoint);
            if (id == null)
            {
                return;
            }

            if (id.StartsWith(PlaceBuilder.PersonPrefix, System.StringComparison.Ordinal)
                && int.TryParse(id.Substring(PlaceBuilder.PersonPrefix.Length), out int person))
            {
                Select(person);
            }
            else
            {
                Touch(id);
            }
        }

        /// <summary>Elige a alguien como si se hubiera tocado (para las capturas).</summary>
        public void SelectForCapture(int personId) => Select(personId);

        private void Select(int personId)
        {
            if (_group == "estudios")
            {
                TouchClassmate(personId);
                return;
            }

            TouchWorker(personId);
        }

        private void Touch(string thingId)
        {
            if (_place == null || !HasThing(_place, thingId))
            {
                return;
            }

            Sounds.Play(Sound.PageTurn);
            switch (thingId)
            {
                case PlaceView.Notebook:
                    OpenNotebook?.Invoke();
                    break;
                case PlaceView.Board:
                    OpenStudy?.Invoke();
                    break;
                case PlaceView.Agenda:
                    StartTask();
                    break;
            }
        }

        private static bool HasThing(PlaceView place, string id)
        {
            foreach (PlaceThingView thing in place.Things)
            {
                if (thing.Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Door(System.Action onTap)
        {
            Sounds.Play(Sound.PencilTap);
            onTap();
        }
    }
}

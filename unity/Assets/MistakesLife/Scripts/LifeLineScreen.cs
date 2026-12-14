#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La línea de tu vida (D15-5d, idea 15 aprobada por Isaias el 05-12-2026). A pantalla
    /// completa: tus hitos por edad sobre una línea que baja, con lo que volvió de tu pasado
    /// marcado con su palabra. Tocar un año abre su capítulo (los meses de tu diario como
    /// recortes). Cada año trae su foto en 3D: el momento que más lo marcó, con su gente (D15-6g,
    /// idea 26, YearPhotos). Abajo, el diario completo de siempre. Se abre desde "Más → Tu historia".
    /// Solo dibuja lo que da el núcleo (LifePresenter.LifeLine y Chapter): nada se inventa aquí.
    /// </summary>
    public sealed class LifeLineScreen
    {
        private readonly Transform _parent;
        private readonly Transform _studioOwner;
        private YearPhotos? _photos;

        /// <summary>Las fotos de tu casa por fuera (el año que la pusiste en arriendo).</summary>
        private HousingPhotos? _housePhotos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;

        /// <param name="studioOwner">Dueño del estudio donde se sacan las fotos de cada año (lejos de la escena).</param>
        public LifeLineScreen(Transform parent, Transform studioOwner)
        {
            _parent = parent;
            _studioOwner = studioOwner;
        }

        /// <summary>Lo que se hace al tocar "Leer el diario completo".</summary>
        public System.Action? OpenJournal { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Open();
            LifeLineView line = presenter.LifeLine();
            Pieces.TopBar(_top, line.Title, Close);
            UiFactory.Label(_body, line.Range, TextSize.Note, Theme.MutedInk, TMPro.FontStyles.UpperCase, Face.Mono);
            UiFactory.Label(_body, line.Hint, TextSize.Note, Theme.MutedInk);

            // Las paradas van pegadas, para que la línea baje sin cortes.
            RectTransform stops = UiFactory.Column(_body, "Paradas", 0, 0);
            int order = 0;
            foreach (LifeLineEntryView entry in line.Entries)
            {
                int year = entry.Year;
                RowTone tone = entry.Kind == LifePresenter.LineError ? RowTone.Bad : entry.Kind == LifePresenter.LineGood ? RowTone.Good : RowTone.Normal;
                RectTransform stop = Pieces.LifeStop(stops, entry.AgeLabel, entry.Text, entry.Tag, entry.Detail, tone,
                    entry.Kind == LifePresenter.LineMilestone, () => ShowYear(presenter, year), out RectTransform words);

                // El sello de la app donde pasó (idea 14 de los logos): "Conociste a Dani" con el de Flechazo.
                string? seal = entry.App == null ? null : AppLogos.ForApp(entry.App.AppId, entry.App.Brand);
                if (seal != null)
                {
                    Pieces.AppSeal(words, seal).SetAsFirstSibling();
                }

                // La foto de ese año (idea 26): el momento que más lo marcó, en 3D, con su gente.
                if (entry.Photo != null)
                {
                    Pieces.YearPhoto(words, PhotoOf(entry.Photo), entry.Photo.Caption);
                }

                // Las paradas aparecen de arriba abajo, una sola vez (se apaga en Configuración).
                Moves.FadeIn(stop.gameObject, 0.25f, Mathf.Min(0.04f * order++, 1.2f));
            }

            if (OpenJournal != null)
            {
                Pieces.Button(_body, presenter.Text("ui.vida_linea.diario"), ButtonKind.Secondary, () =>
                {
                    Close();
                    OpenJournal();
                });
            }

            Done();
        }

        /// <summary>El capítulo de un año: su título, la edad y cada mes con algo, como recortes.</summary>
        public void ShowYear(LifePresenter presenter, int year)
        {
            Open();
            ChapterView chapter = presenter.Chapter(year);
            Pieces.TopBar(_top, presenter.Text("ui.vida_linea.titulo"), () =>
            {
                Sounds.Play(Sound.PageTurn);
                Show(presenter);
            });
            UiFactory.Label(_body, chapter.AgeLabel, TextSize.Note, Theme.MutedInk, TMPro.FontStyles.UpperCase, Face.Mono);
            UiFactory.Label(_body, chapter.Title, TextSize.Title, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            YearPhotoView? photo = presenter.YearPhoto(year);
            if (photo != null)
            {
                Pieces.YearPhoto(_body, PhotoOf(photo), photo.Caption);
            }

            foreach (ChapterMonthView month in chapter.Months)
            {
                RectTransform clipping = Pieces.Clipping(_body, month.Month, string.Join(" ", month.Lines));
                // Los sellos de las apps donde pasó algo ese mes (idea 14 de los logos).
                List<string> seals = month.Apps.Select(a => AppLogos.ForApp(a.AppId, a.Brand)).Where(l => l != null).Select(l => l!).ToList();
                if (seals.Count > 0)
                {
                    Pieces.AppSeals(clipping, seals);
                }
            }

            Done();
        }

        /// <summary>
        /// La foto de un año: el lugar con su gente (YearPhotos), o tu casa por fuera con el letrero del
        /// arriendo (idea 9 de D7b-3b-2, HousingPhotos).
        /// </summary>
        private Texture PhotoOf(YearPhotoView photo)
        {
            if (photo.House is HousePhotoView house)
            {
                _housePhotos ??= new HousingPhotos(_studioOwner);
                return _housePhotos.Get(house.TypeId, house.FormId, house.Class, house.Sign);
            }

            _photos ??= new YearPhotos(_studioOwner);
            return _photos.Get(photo);
        }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                Sounds.Play(Sound.WoodKnock);
                _layer.gameObject.SetActive(false);
                _photos?.Clear();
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

            _layer = UiFactory.Overlay(_parent, "La linea de tu vida", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Linea", 48, 22);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}

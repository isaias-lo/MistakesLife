#nullable enable

using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu gente te muestra el camino (B3, bocetos 1A a 1C aprobados por Isaias el 27-12-2026): la primera vez, alguien
    /// de tu gente te habla en un globo, la escena se oscurece y queda a la vista la barra con el botón que te
    /// dice. Se puede seguir sin tocarlo: nada queda trancado. Cada guía sale una sola vez por teléfono.
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>La cuenta de la primera vez que gastas tiempo libre ("9 → 8").</summary>
        private const string SpentGuide = "gasto";

        /// <summary>Cuánto sobresale el reloj de la barra: el globo queda por encima.</summary>
        private const float GuideGap = 150f;

        private GuideView? _guide;
        private RectTransform? _guideLayer;
        private RectTransform? _spentLayer;

        /// <summary>Tu tiempo libre antes de lo último que hiciste, para contar el gasto; -1 si no se sabe.</summary>
        private int _freeTimeBefore = -1;

        /// <summary>La guía que toca hoy, si la pantalla está tranquila. En las capturas solo sale si se pide.</summary>
        private void DrawGuide(LifePresenter presenter, LifeSnapshot life)
        {
            _freeTimeBefore = presenter.FreeTime()?.Left ?? -1;
            if (!_capturing)
            {
                ShowGuide(presenter, Normal(life) && Tutorial.AlreadySeen && _barSheet == null ? presenter.Guide(Settings.GuideSeen) : null);
            }
        }

        private void ShowGuide(LifePresenter presenter, GuideView? guide)
        {
            CloseGuideLayer(ref _guideLayer);
            bool changed = _guide?.BarId != guide?.BarId;
            _guide = guide;
            if (changed)
            {
                // El botón destacado y la noticia de quien te habla.
                DrawGroups(presenter);
                DrawSheet(presenter, presenter.Snapshot());
                FitSheet();
            }

            if (guide == null)
            {
                return;
            }

            // El velo tapa todo menos la barra, que sigue tocable.
            _guideLayer = UiFactory.Overlay(_safe, "Guía", Theme.PopupShade);
            _guideLayer.offsetMin = new Vector2(_guideLayer.offsetMin.x, GroupBarHeight);
            _habitPhotos ??= new PeoplePhotos(transform);
            RectTransform bubble = Pieces.GuideBubble(_guideLayer, _habitPhotos.Of(presenter, guide.PersonId), guide.Name, guide.Text, GuideGap, guide.BarId == BarButtonView.FreeTime ? 0.5f : 0.9f);
            Pieces.SoftButton(bubble, presenter.Text("ui.guia.cerrar"), false, () =>
            {
                Sounds.Play(Sound.PencilTap);
                GuideDone();
            });
            if (guide.BarId == BarButtonView.FreeTime)
            {
                // El reloj sobresale de la barra: se vuelve a dibujar entero, encima del velo.
                Pieces.GuideClock(_guideLayer, presenter.FreeTime()!.Left, OpenGuided);
            }
        }

        /// <summary>Se tocó el botón que te mostraron: se abre su ventanita. El plan con esa persona sale primero en Tiempo libre.</summary>
        private void OpenGuided()
        {
            Sounds.Play(Sound.PencilTap);
            OpenLeisure();
        }

        /// <summary>La guía ya cumplió: se recuerda en el teléfono y se quita el velo.</summary>
        private GuideView? GuideDone()
        {
            GuideView? guide = _guide;
            if (guide != null)
            {
                Settings.SetGuideSeen(guide.BarId);
                ShowGuide(_presenter!, null);
            }

            return guide;
        }

        /// <summary>La primera vez que gastas tiempo libre: cuánto tenías, cuánto te queda y que vuelve el próximo mes.</summary>
        private void CountSpent(LifePresenter presenter)
        {
            int left = presenter.FreeTime()?.Left ?? -1;
            int before = _freeTimeBefore;
            _freeTimeBefore = left;
            if (!_capturing && left >= 0 && before > left && !Settings.GuideSeen(SpentGuide))
            {
                Settings.SetGuideSeen(SpentGuide);
                ShowSpent(presenter, before, left);
            }
        }

        private void ShowSpent(LifePresenter presenter, int before, int left)
        {
            CloseGuideLayer(ref _spentLayer);
            _spentLayer = UiFactory.Overlay(_safe, "Gasto de tiempo libre", Theme.PopupShade);
            RectTransform card = Pieces.SpentCard(_spentLayer, before, left, presenter.Text("ui.guia.gasto", before - left), presenter.Text("ui.guia.gasto.linea"));
            Pieces.SoftButton(card, presenter.Text("ui.guia.entendido"), true, () =>
            {
                Sounds.Play(Sound.PencilTap);
                CloseGuideLayer(ref _spentLayer);
            }, strong: true);
        }

        /// <summary>Lo que pasó se abre después de contar el gasto: esta tarjeta vuelve a quedar encima.</summary>
        private void KeepSpentOnTop()
        {
            if (_spentLayer != null)
            {
                _spentLayer.SetAsLastSibling();
            }
        }

        private static void CloseGuideLayer(ref RectTransform? layer)
        {
            if (layer == null)
            {
                return;
            }

            GameObject old = layer.gameObject;
            layer = null;
            old.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>Para las capturas: la guía de Tiempo libre o de Ciudad, o la cuenta del primer gasto. Devuelve si había una.</summary>
        public bool OpenGuideForCapture(string what)
        {
            LifePresenter presenter = _presenter!;
            if (what == SpentGuide)
            {
                int left = presenter.FreeTime()?.Left ?? 1;
                ShowSpent(presenter, left + 1, left);
                return true;
            }

            GuideView? guide = presenter.Guide(id => id != what);
            ShowGuide(presenter, guide);
            return guide != null;
        }
    }
}

#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La portada del menú con tu casa en vivo (idea 74): mientras está abierta se esconde la pantalla de la vida
    /// y el 3D se centra en el hueco que deja el menú.
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>Lo que se escondió para la portada, para mostrarlo tal cual al volver.</summary>
        private readonly List<GameObject> _behindCover = new List<GameObject>();

        /// <summary>La portada de quien todavía no tiene una vida, para las capturas.</summary>
        public void OpenEmptyMenuForCapture()
        {
            _menu!.Cover = () => null;
            _menu.ShowMenu();
        }

        private Texture PhotoForCover(CoverView cover)
        {
            _portrait.Show(cover.You);
            return _portrait.Texture;
        }

        private Texture2D? _settingsPhoto;

        /// <summary>
        /// La foto de Configuración: el lugar donde estás, sacada al abrirla (idea 82). Sin una vida, el barrio de la portada.
        /// </summary>
        private Texture? PhotoForSettings()
        {
            if (_presenter == null)
            {
                return Resources.Load<Texture2D>("Menu/arriba");
            }

            if (_settingsPhoto != null)
            {
                DestroyImmediate(_settingsPhoto);
            }

            // De cerca, con tu gente llenando la foto, como en la portada.
            bool close = _home.CloseUp;
            _home.CloseUp = true;
            _settingsPhoto = _home.RenderToTexture(920, 654);
            _home.CloseUp = close;
            return _settingsPhoto;
        }

        private void ShowHomeOnCover(RectTransform layer, RectTransform hole)
        {
            foreach (Transform child in _safe)
            {
                if (child != layer && child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(false);
                    _behindCover.Add(child.gameObject);
                }
            }

            _home.Focus = hole;
            _home.CloseUp = true;
        }

        private void HideHomeOnCover()
        {
            foreach (GameObject hidden in _behindCover)
            {
                if (hidden != null)
                {
                    hidden.SetActive(true);
                }
            }

            _behindCover.Clear();
            _home.Focus = _focus;
            _home.CloseUp = false;
        }
    }
}

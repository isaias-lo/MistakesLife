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
        }
    }
}

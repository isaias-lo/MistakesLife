#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las fotos carnet de tu gente (D15-3; Isaias, 29-11-2026): el busto de cada persona, con su
    /// misma cara y cuerpo del 3D, sobre un fondo liso. Cada foto se saca una sola vez (y de nuevo
    /// cuando la persona cumple años) y solo de quienes se están mostrando, para no gastar de más.
    /// </summary>
    public sealed class PeoplePhotos
    {
        /// <summary>Ancho y alto de cada foto: 3 por 4, como una foto carnet.</summary>
        private const int CarnetWidth = 192;

        private const int CarnetHeight = 256;

        /// <summary>Cuántas fotos se guardan antes de botarlas todas y empezar de nuevo.</summary>
        private const int MaxKept = 60;

        /// <summary>Lejos de todo y de los otros retratos (ver <see cref="PlayerPortrait"/>).</summary>
        private static readonly Vector3 Studio = new Vector3(0f, -660f, 0f);

        /// <summary>Cuánto se separa el estudio de cada pantalla, para que una figura nunca salga en la foto de otra.</summary>
        private const float StudioGap = 40f;

        /// <summary>Cuántos lugares distintos hay; después se repiten (cada figura se apaga al sacarle la foto).</summary>
        private const int Studios = 12;

        private static int _studios;

        private readonly Transform _owner;
        private readonly Vector3 _studio;
        private readonly Dictionary<string, RenderTexture> _photos = new Dictionary<string, RenderTexture>();
        private readonly Color? _background;
        private readonly int _width;
        private readonly int _height;
        private PlayerPortrait? _camera;

        /// <param name="owner">Dueño de la cámara y la figura: al destruirlo se va todo.</param>
        public PeoplePhotos(Transform owner)
            : this(owner, null, CarnetWidth, CarnetHeight)
        {
        }

        /// <param name="owner">Dueño de la cámara y la figura: al destruirlo se va todo.</param>
        /// <param name="background">El fondo de las fotos (transparente para recortar a la persona); null, el de siempre.</param>
        /// <param name="width">Ancho de cada foto, en pixeles.</param>
        /// <param name="height">Alto de cada foto (3 por 4 con el ancho: la cámara encuadra igual).</param>
        public PeoplePhotos(Transform owner, Color? background, int width, int height)
        {
            _owner = owner;
            _background = background;
            _width = width;
            _height = height;
            // Cada pantalla con fotos (Tu gente, Estudios, el lugar) tiene su propio estudio.
            // Los lugares se turnan: si se alejaran sin fin, a miles de metros las figuras se deforman
            // y las caras salen "pixeladas" (los números del 3D pierden decimales lejos del centro).
            _studio = Studio + new Vector3(StudioGap * (_studios % Studios), 0f, 0f);
            _studios++;
        }

        /// <summary>La foto carnet de esa persona; null si no existe.</summary>
        public Texture? Of(LifePresenter presenter, int personId)
        {
            HomeMemberView? figure = presenter.PersonFigure(personId);
            return figure == null ? null : Of(figure);
        }

        /// <summary>
        /// La foto carnet de una figura que da el núcleo, aunque todavía no sea nadie del mundo (un
        /// perfil de Flechazo trae su figura con su cara).
        /// </summary>
        public Texture Of(HomeMemberView figure)
        {
            // La foto se vuelve a sacar si cambia el gesto (D15-5g): cómo está contigo.
            string key = figure.Id + "|" + figure.AgeInYears + "|" + figure.Expression;
            if (_photos.TryGetValue(key, out RenderTexture? photo) && photo != null)
            {
                return photo;
            }

            if (_camera == null)
            {
                _camera = new PlayerPortrait(_owner, _studio);
                if (_background.HasValue)
                {
                    _camera.Background = _background.Value;
                }
            }

            photo = new RenderTexture(_width, _height, 16, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Foto carnet" };
            _camera.ShootInto(figure, photo);
            _photos[key] = photo;
            return photo;
        }

        /// <summary>
        /// Si ya hay muchas fotos guardadas, las bota. Se llama antes de dibujar una página, nunca
        /// a la mitad: las fotos que ya están puestas en la pantalla no se pueden botar.
        /// </summary>
        public void Trim()
        {
            if (_photos.Count >= MaxKept)
            {
                Clear();
            }
        }

        /// <summary>Bota todas las fotos (al cerrar Tu gente).</summary>
        public void Clear()
        {
            foreach (RenderTexture photo in _photos.Values)
            {
                if (photo != null)
                {
                    photo.Release();
                    Object.Destroy(photo);
                }
            }

            _photos.Clear();
        }
    }
}

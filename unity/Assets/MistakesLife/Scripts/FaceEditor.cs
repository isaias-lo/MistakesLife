#nullable enable

using System;
using System.Collections.Generic;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoreFace = MistakesLife.Core.Characters.Face;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Armar tu cara pieza por pieza al empezar una vida (acuerdo con Isaias del 28-11-2026, "La gente
    /// y su cara" en docs/diseno-juego.md; bocetos: la cara grande arriba, las pestañas Piel, Pelo,
    /// Ojos, Nariz, Boca, Cara, Barba y Lentes, y abajo "Al azar" y "Listo"). Cada toque suena y la
    /// cara cambia altiro. La cara se ve de adulto (25 años): así se entiende cómo vas a ser.
    /// Al terminar, el núcleo la guarda y arma a tus papás para que calcen con ella
    /// (<see cref="MistakesLife.Core.Game.LifeSession.ChooseFace"/>).
    /// </summary>
    public sealed class FaceEditor
    {
        /// <summary>Edad con que se ve la cara mientras se arma.</summary>
        public const int PreviewAge = 25;

        /// <summary>Lugar propio de la foto, lejos del retrato de la cabecera.</summary>
        private static readonly Vector3 Studio = new Vector3(0f, -540f, 0f);

        private static readonly string[] Tabs = { "piel", "pelo", "ojos", "nariz", "boca", "cara", "barba", "lentes" };

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;
        private PlayerPortrait? _portrait;
        private LifePresenter? _life;
        private CoreFace _face = new CoreFace();
        private string _tab = "piel";
        private int _rolls;
        private RectTransform? _options;
        private RectTransform? _tabs;
        private Action? _done;

        public FaceEditor(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
        }

        public bool IsOpen => _layer != null;

        /// <summary>
        /// Abre el editor para la vida <paramref name="life"/>. Parte de la cara que heredó de sus
        /// papás. <paramref name="done"/> se llama al tocar "Listo"; <paramref name="back"/>, al volver.
        /// </summary>
        public void Show(LifePresenter life, Action done, Action back, string tab = "piel")
        {
            Close();
            _life = life;
            _done = done;
            _face = life.Session.FaceOf(life.Session.World.Player).Copy();
            _tab = Array.IndexOf(Tabs, tab) >= 0 ? tab : "piel";

            _layer = UiFactory.Overlay(_parent, "Armar tu cara", Theme.Background);
            RectTransform page = UiFactory.Column(_layer, "Pagina", 40, 18);
            UiFactory.Stretch(page);

            UiFactory.Label(page, Text("ui.cara.titulo"), TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);

            _portrait ??= new PlayerPortrait(_parent, Studio);
            RectTransform photoRow = UiFactory.Child(page, "Foto");
            HorizontalLayoutGroup row = photoRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            // La fila manda el tamaño del retrato (si no, queda del tamaño por omisión, 100 px).
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            ProfileScreen.PortraitImage(photoRow, _portrait.Texture, 420);
            photoRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 430;

            _tabs = Grid(page, "Pestanas", 4, 64, 1000f);
            RectTransform scroll = UiFactory.ScrollColumn(page, "Opciones", 28, 16);
            _options = scroll;

            RectTransform buttons = UiFactory.Child(page, "Botones");
            HorizontalLayoutGroup bottom = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            bottom.spacing = 16;
            bottom.childControlWidth = true;
            bottom.childControlHeight = true;
            bottom.childForceExpandWidth = true;
            // Sin esto la fila de botones se estira y le quita el alto a las opciones.
            bottom.childForceExpandHeight = false;
            buttons.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0;
            UiFactory.MakeButton(buttons, Text("ui.cara.volver"), Theme.Card, Theme.MutedInk, () => { Sounds.Play(Sound.PageTurn); Close(); back(); }, TextSize.Note, UiFactory.MinButtonHeight, 20);
            UiFactory.MakeButton(buttons, Text("ui.cara.azar"), Theme.Option, Theme.Ink, Randomize, TextSize.Note, UiFactory.MinButtonHeight, 20);
            UiFactory.MakeButton(buttons, Text("ui.cara.listo"), Theme.Accent, Theme.AccentText, Finish, TextSize.Note, UiFactory.MinButtonHeight, 20);

            DrawTabs();
            DrawOptions();
            Photograph();
        }

        public void Close()
        {
            if (_layer != null)
            {
                UnityEngine.Object.Destroy(_layer.gameObject);
                _layer = null;
            }
        }

        /// <summary>"Al azar": una cara entera como las de la gente del país; después se cambia lo que se quiera.</summary>
        private void Randomize()
        {
            if (_life == null)
            {
                return;
            }

            Sounds.Play(Sound.PageTurn);
            _rolls++;
            _face = _life.Session.RandomFace(_rolls);
            DrawOptions();
            Photograph();
        }

        /// <summary>"Listo": el núcleo guarda la cara (y arma a los papás para que calcen) y empieza la vida.</summary>
        private void Finish()
        {
            if (_life == null)
            {
                return;
            }

            Sounds.Play(Sound.WoodKnock);
            if (_life.Session.CanChooseFace)
            {
                _life.Session.ChooseFace(_face);
            }
            else
            {
                _life.Session.ChooseFaceStyle(_face.HairStyle, _face.Beard, _face.GlassesChoice);
            }

            Close();
            _done?.Invoke();
        }

        private void DrawTabs()
        {
            if (_tabs == null)
            {
                return;
            }

            UiFactory.Clear(_tabs);
            foreach (string tab in Tabs)
            {
                bool on = tab == _tab;
                string id = tab;
                UiFactory.MakeButton(_tabs, Text("ui.cara.pestana." + tab), on ? Theme.Accent : Theme.Option, on ? Theme.AccentText : Theme.Ink,
                    () =>
                    {
                        Sounds.Play(Sound.PencilTap);
                        _tab = id;
                        DrawTabs();
                        DrawOptions();
                    }, TextSize.Note, 60, 8);
            }
        }

        /// <summary>Las opciones de la pestaña elegida: muestras de color o botones con nombre.</summary>
        private void DrawOptions()
        {
            if (_options == null)
            {
                return;
            }

            UiFactory.Clear(_options);
            bool woman = _life != null && _life.Session.World.Player.Sex == Sex.Female;
            switch (_tab)
            {
                case "piel":
                    Section("ui.cara.tono");
                    Swatches(6, i => PersonBuilder.SkinColor(i * 20), i => Mathf.RoundToInt(_face.SkinTone / 20f) == i, i => _face.SkinTone = i * 20);
                    break;
                case "pelo":
                    Section("ui.cara.peinado");
                    Choices(new[] { HairStyle.Short, HairStyle.Buzzed, HairStyle.Long, HairStyle.Bun, HairStyle.Bald }, s => "ui.cara.peinado." + s.ToString().ToLowerInvariant(), s => _face.HairStyle == s, s => _face.HairStyle = s);
                    Section("ui.cara.color_pelo");
                    Swatches(5, i => PersonBuilder.HairSwatch((HairColor)i), i => (int)_face.Hair == i, i => _face.SetHair((HairColor)i));
                    break;
                case "ojos":
                    Section("ui.cara.color_ojos");
                    Swatches(4, i => PersonBuilder.IrisSwatch((EyeColor)i), i => (int)_face.Eyes == i, i => _face.SetEyes((EyeColor)i));
                    Section("ui.cara.tamano_ojos");
                    Levels(new[] { 20, 50, 80 }, "ui.cara.ojos", () => _face.EyeSize, v => _face.EyeSize = v);
                    Section("ui.cara.cejas");
                    Choices(new[] { false, true }, b => b ? "ui.cara.cejas.gruesas" : "ui.cara.cejas.finas", b => _face.ThickBrows == b, b => _face.ThickBrows = b);
                    break;
                case "nariz":
                    Section("ui.cara.nariz");
                    Levels(new[] { 20, 50, 80 }, "ui.cara.nariz", () => _face.Nose, v => _face.Nose = v);
                    break;
                case "boca":
                    Section("ui.cara.labios");
                    Levels(new[] { 15, 50, 85 }, "ui.cara.labios", () => _face.Lips, v => _face.Lips = v);
                    break;
                case "cara":
                    Section("ui.cara.ancho");
                    Levels(new[] { 20, 50, 80 }, "ui.cara.ancho", () => _face.Width, v => _face.Width = v);
                    Section("ui.cara.menton");
                    Levels(new[] { 20, 50, 80 }, "ui.cara.menton", () => _face.Chin, v => _face.Chin = v);
                    Section("ui.cara.pomulos");
                    Levels(new[] { 20, 50, 80 }, "ui.cara.pomulos", () => _face.Cheekbones, v => _face.Cheekbones = v);
                    break;
                case "barba":
                    Section("ui.cara.barba");
                    if (woman)
                    {
                        UiFactory.Label(_options, Text("ui.cara.barba_nota"), TextSize.Note, Theme.MutedInk).textWrappingMode = TextWrappingModes.Normal;
                    }

                    Choices(new[] { BeardStyle.None, BeardStyle.Mustache, BeardStyle.Short, BeardStyle.Full }, b => "ui.cara.barba." + b.ToString().ToLowerInvariant(), b => _face.Beard == b, b => _face.Beard = b);
                    break;
                case "lentes":
                    Section("ui.cara.lentes");
                    Choices(new bool?[] { null, true, false }, g => g == null ? "ui.cara.lentes.vista" : g.Value ? "ui.cara.lentes.si" : "ui.cara.lentes.no", g => _face.GlassesChoice == g, g => _face.GlassesChoice = g);
                    UiFactory.Label(_options, Text("ui.cara.lentes_nota"), TextSize.Note, Theme.MutedInk).textWrappingMode = TextWrappingModes.Normal;
                    break;
            }
        }

        private void Section(string key)
        {
            if (_options != null)
            {
                UiFactory.Label(_options, Text(key), TextSize.Note, Theme.MutedInk, FontStyles.Bold);
            }
        }

        /// <summary>Muestras de color: un cuadrado por opción, con borde amarillo en la elegida.</summary>
        private void Swatches(int count, Func<int, Color> color, Func<int, bool> chosen, Action<int> choose)
        {
            RectTransform grid = Grid(_options!, "Colores", 6, 120);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                RectTransform cell = UiFactory.Child(grid, "Muestra");
                Image ring = UiFactory.RoundedImage(cell.gameObject, chosen(i) ? Theme.Accent : Theme.Card);
                Button button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = ring;
                button.onClick.AddListener(() => Pick(() => choose(index)));
                RectTransform inside = UiFactory.Child(cell, "Color");
                UiFactory.Stretch(inside);
                inside.offsetMin = new Vector2(10f, 10f);
                inside.offsetMax = new Vector2(-10f, -10f);
                UiFactory.RoundedImage(inside.gameObject, color(i)).raycastTarget = false;
            }
        }

        /// <summary>Botones con nombre (peinado, barba, lentes...), el elegido en amarillo.</summary>
        private void Choices<T>(IReadOnlyList<T> values, Func<T, string> key, Func<T, bool> chosen, Action<T> choose)
        {
            RectTransform grid = Grid(_options!, "Opciones", 3, 96);
            foreach (T value in values)
            {
                T v = value;
                bool on = chosen(v);
                UiFactory.MakeButton(grid, Text(key(v)), on ? Theme.Accent : Theme.Option, on ? Theme.AccentText : Theme.Ink, () => Pick(() => choose(v)), TextSize.Note, 80, 10);
            }
        }

        /// <summary>Tres niveles (poco, normal, mucho) de un rasgo de 0 a 100; queda elegido el más cercano.</summary>
        private void Levels(int[] levels, string key, Func<int> current, Action<int> set)
        {
            int now = current();
            int nearest = levels[0];
            foreach (int level in levels)
            {
                if (Math.Abs(level - now) < Math.Abs(nearest - now))
                {
                    nearest = level;
                }
            }

            string[] names = { ".poco", ".normal", ".mucho" };
            var options = new List<int>(levels);
            Choices(options, v => key + names[options.IndexOf(v)], v => v == nearest, set);
        }

        private void Pick(Action change)
        {
            Sounds.Play(Sound.PencilTap);
            change();
            DrawOptions();
            Photograph();
        }

        /// <summary>Saca la foto de la cara como se ve de adulto.</summary>
        private void Photograph()
        {
            if (_portrait == null || _life == null)
            {
                return;
            }

            Character player = _life.Session.World.Player;
            bool woman = player.Sex == Sex.Female;
            var preview = new HomeMemberView(player.Id, string.Empty, string.Empty, PreviewAge, LifeStage.Adult, woman, false)
            {
                Face = _face,
            };
            _portrait.Show(preview, true);
        }

        /// <summary>Una grilla de celdas iguales que se acomodan al ancho.</summary>
        private static RectTransform Grid(Transform parent, string name, int columns, float height, float room = 944f)
        {
            RectTransform rect = UiFactory.Child(parent, name);
            GridLayoutGroup grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.spacing = new Vector2(12f, 12f);
            // Ancho útil (1080 menos los márgenes de la página y de la tarjeta), repartido entre las columnas.
            float width = (room - (12f * (columns - 1))) / columns;
            grid.cellSize = new Vector2(width, height);
            return rect;
        }

        private string Text(string key) => _content.Text(key, PlayerLanguage.Of(_content));
    }
}

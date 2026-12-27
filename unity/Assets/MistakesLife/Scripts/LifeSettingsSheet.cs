#nullable enable

using System;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Los ajustes de esta vida (boceto 3B aprobado por Isaias el 27-12-2026): la tuerca de Tu historia abre esta
    /// ventanita, que reemplaza a la pantalla de Pausa. El tiempo ya está quieto mientras no toques "Vivir", así que
    /// no hace falta pausarlo. Tiene solo cuatro cosas: el sonido, guardar y salir, más ajustes y terminar esta vida.
    /// </summary>
    public sealed class LifeSettingsSheet
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private LifePresenter? _presenter;

        /// <summary>Si muestra la pregunta de terminar esta vida en vez de las filas.</summary>
        private bool _askingEnd;

        public LifeSettingsSheet(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Guarda la vida (al abrir la ventanita y otra vez al salir).</summary>
        public Action? SaveLife { get; set; }

        public Action? OpenSettings { get; set; }

        public Action? ExitToMenu { get; set; }

        /// <summary>Terminar esta vida (21-12-2026): la vida ya terminó en el núcleo; la pantalla de atrás pasa al legado o al final.</summary>
        public Action? LifeEnded { get; set; }

        public bool IsOpen => _layer != null;

        public void Show(LifePresenter presenter, bool askingEnd = false)
        {
            _presenter = presenter;
            _askingEnd = askingEnd;
            SaveLife?.Invoke();
            Draw();
        }

        public void Close()
        {
            if (_layer == null)
            {
                return;
            }

            GameObject old = _layer.gameObject;
            _layer = null;
            old.SetActive(false);
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(old);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(old);
            }
        }

        private void Draw()
        {
            Close();
            LifePresenter presenter = _presenter!;
            _layer = Pieces.HalfSheet(_parent, "Ajustes de esta vida", Close, out RectTransform body);
            _layer.SetAsLastSibling();
            if (_askingEnd)
            {
                AskEnd(body, presenter);
                return;
            }

            UiFactory.Label(body, presenter.Text("ui.ajustes.titulo"), TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            RectTransform sound = Pieces.EmojiRow(body, "🔊", presenter.Text("ui.pausa.sonido"), null, Theme.Ink, null);
            Pieces.SettingSwitch(sound, Settings.SoundOn, presenter.Text("ui.config.si"), presenter.Text("ui.config.no"), on =>
            {
                Settings.SoundOn = on;
                Sounds.Play(Sound.PencilTap);
                Draw();
            });
            Pieces.EmojiRow(body, "💾", presenter.Text("ui.ajustes.salir"), presenter.Text("ui.ajustes.salir_linea"), Theme.Ink, () =>
            {
                Sounds.Play(Sound.PageTurn);
                SaveLife?.Invoke();
                Close();
                ExitToMenu?.Invoke();
            });
            Pieces.EmojiRow(body, "💡", presenter.Text("ui.ajustes.mas"), presenter.Text("ui.ajustes.mas_linea"), Theme.Ink, () =>
            {
                Sounds.Play(Sound.PageTurn);
                Close();
                OpenSettings?.Invoke();
            });

            // Con una decisión pendiente no se puede terminar: primero se decide, y la fila lo dice.
            bool canEnd = presenter.CanEndLife;
            Pieces.EmojiRow(body, "💔", presenter.Text("ui.pausa.terminar"), presenter.Text(canEnd ? "ui.ajustes.terminar_linea" : "ui.pausa.terminar_bloqueado"),
                canEnd ? Theme.Bad : Theme.MutedInk, canEnd ? () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    _askingEnd = true;
                    Draw();
                }
                : (UnityEngine.Events.UnityAction?)null);
        }

        /// <summary>
        /// La pregunta antes de terminar: qué pasa después (seguir con un hijo, empezar otra vida o volver al
        /// pasado), sin causa ni enfermedad. "Seguir viviendo" es el botón amarillo; terminar lleva borde rojo.
        /// </summary>
        private void AskEnd(RectTransform body, LifePresenter presenter)
        {
            UiFactory.Label(body, presenter.Text("ui.pausa.terminar_pregunta"), TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(body, presenter.Text(presenter.Session.Heirs.Count > 0 || HasChildren(presenter)
                ? "ui.pausa.terminar_con_hijos" : "ui.pausa.terminar_sin_hijos"), TextSize.Body, Theme.Ink);
            UiFactory.Label(body, presenter.Text("ui.pausa.terminar_pasado"), TextSize.Note, Theme.MutedInk);
            Pieces.Button(body, presenter.Text("ui.pausa.terminar_no"), ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PencilTap);
                _askingEnd = false;
                Draw();
            });
            Pieces.Button(body, presenter.Text("ui.pausa.terminar_si"), ButtonKind.Urgent, () =>
            {
                presenter.EndLife();
                _askingEnd = false;
                Close();
                LifeEnded?.Invoke();
            });
        }

        private static bool HasChildren(LifePresenter presenter) =>
            presenter.Session.World.ChildrenOf(presenter.Session.World.PlayerId).Any(c => c.IsAlive);
    }
}

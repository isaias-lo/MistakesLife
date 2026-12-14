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
    /// Los avisos que bajan (D15-5b, idea 13 aprobada por Isaias el 05-12-2026): después de que
    /// pasa el tiempo, cada app con algo nuevo baja un aviso arriba de la pantalla, como un celular
    /// de verdad: la franja con el color de su app, su nombre escrito (el color nunca va solo), de
    /// quién viene y qué dice. Bajan como mucho tres; si hay más, el último dice cuántas apps
    /// faltan. No se van solos (nada exige rapidez): se quedan hasta que los tocas, los cierras o
    /// llegan avisos nuevos. Tocar uno abre esa app en eso; lo que no tocas sigue sin leer en
    /// el celular. Reemplaza al aviso del banco (D6-1c), que ahora es uno más de la pila.
    /// Si una app trae varias cosas (varios mensajes de distinta gente, varios correos o
    /// movimientos), bajan juntas en un solo aviso agrupado (D15-6e, idea 31, Pieces.NoticeGroup).
    /// Solo dibuja lo que da el núcleo (LifePresenter.TakeNotices()).
    /// </summary>
    public sealed class NoticeStack
    {
        private readonly Transform _parent;
        private RectTransform? _stack;

        public NoticeStack(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Abre la app de un aviso (la pone LifeScreen: el celular o tu banco).</summary>
        public System.Action<NoticeView>? Open { get; set; }

        /// <summary>Abre el celular (para el aviso de "y N apps más").</summary>
        public System.Action? OpenPhone { get; set; }

        /// <summary>La foto carnet de una persona (para el resumen de tu costumbre, idea 44); la pone LifeScreen.</summary>
        public System.Func<int, Texture?>? Face { get; set; }

        /// <summary>
        /// Muestra lo nuevo desde el último aviso, en lugar de los de antes. Si no hay nada nuevo,
        /// los que estaban se quedan (la pantalla se vuelve a dibujar seguido, sin que pase el tiempo).
        /// </summary>
        public void Show(LifePresenter presenter)
        {
            IReadOnlyList<NoticeView> notices = presenter.TakeNotices();
            if (notices.Count == 0)
            {
                return;
            }

            Close();

            _stack = UiFactory.Column(_parent, "Avisos que bajan", 0, 12);
            _stack.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _stack.anchorMin = new Vector2(0.04f, 1f);
            _stack.anchorMax = new Vector2(0.96f, 1f);
            _stack.pivot = new Vector2(0.5f, 1f);
            _stack.anchoredPosition = new Vector2(0f, -24f);
            _stack.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            bool more = notices.Count > LifePresenter.MaxNotices;
            int shown = more ? LifePresenter.MaxNotices - 1 : notices.Count;
            bool bank = false;
            for (int i = 0; i < shown; i++)
            {
                NoticeView notice = notices[i];
                bank |= notice.AppId == AppView.BankAppId;
                // Cada aviso bajo el sello de su app (idea 13 de los logos): su logo en vez de su nombre.
                string? logoId = AppLogos.ForApp(notice.AppId, notice.Brand);
                RectTransform card = notice.IsGroup
                    ? Pieces.NoticeGroup(_stack, Theme.App(notice.AppId), notice.AppName, notice.CountLabel,
                        notice.Lines.Select(l => l.From).ToList(), notice.Lines.Select(l => l.Text).ToList(), notice.More,
                        presenter.Text("ui.aviso.cerrar"), () => Tapped(notice), CloseOne,
                        Face == null || notice.Lines.All(l => l.PersonId == null) ? null
                            : notice.Lines.Select(l => l.PersonId.HasValue ? Face(l.PersonId.Value) : null).ToList(), logoId)
                    : Pieces.Notice(_stack, Theme.App(notice.AppId), notice.AppName, notice.From, notice.Text,
                        presenter.Text("ui.aviso.cerrar"), () => Tapped(notice), CloseOne, logoId);
                Moves.FadeIn(card.gameObject, 0.3f, 0.12f * i);
            }

            if (more)
            {
                RectTransform rest = Pieces.Notice(_stack, Theme.App(string.Empty), presenter.Text("ui.grupo.celular"), string.Empty,
                    presenter.Text("ui.aviso.mas_apps", notices.Count - shown), presenter.Text("ui.aviso.cerrar"), () =>
                    {
                        Close();
                        OpenPhone?.Invoke();
                    }, CloseOne);
                Moves.FadeIn(rest.gameObject, 0.3f, 0.12f * shown);
            }

            _stack.SetAsLastSibling();
            // Suena la app del aviso de más arriba (idea 11 de los logos); el banco siempre gana, por la plata.
            // Cada app se puede callar en Configuración ("Sonido de cada app"): el aviso escrito baja igual.
            string sounding = bank ? AppView.BankAppId : notices[0].AppId;
            if (Settings.AppSounds(sounding))
            {
                Sounds.Play(bank ? Sound.Register : Sounds.ForApp(sounding));
            }
        }

        /// <summary>Quita todos los avisos.</summary>
        public void Close()
        {
            if (_stack != null)
            {
                Object.Destroy(_stack.gameObject);
                _stack = null;
            }
        }

        private void Tapped(NoticeView notice)
        {
            Close();
            Open?.Invoke(notice);
        }

        /// <summary>Cierra un aviso: si era el último, se va la pila.</summary>
        private void CloseOne(RectTransform card)
        {
            card.gameObject.SetActive(false);
            Object.Destroy(card.gameObject);
            if (_stack != null && _stack.childCount <= 1)
            {
                Close();
            }
        }
    }
}

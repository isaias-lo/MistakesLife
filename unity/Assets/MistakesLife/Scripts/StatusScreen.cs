#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Lo que te mueve (D15-5, ideas 11 y 18, aprobadas por Isaias el 05-12-2026). A pantalla
    /// completa, con la franja Pacífico. Cada estado es una ficha de expediente en papel: de qué
    /// decisión viene, cuánto lleva (en meses o años, nunca días), cómo se va y lo que te hace.
    /// Se abre de dos formas:
    /// 1) Tocando una ficha de la pantalla principal: esa ficha primero y después las demás.
    /// 2) Tocando una barra: cuánto cambió este mes y solo lo que mueve esa barra.
    /// Solo dibuja lo que da el núcleo (LifePresenter.Statuses()): nada se inventa aquí.
    /// </summary>
    public sealed class StatusScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;

        public StatusScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre tu salud (el agotamiento que pide ver a un médico, idea 33).</summary>
        public System.Action<LifePresenter>? OpenHealth { get; set; }

        /// <summary>Abre todo lo que te mueve, con <paramref name="first"/> (si hay) arriba.</summary>
        public void Show(LifePresenter presenter, string? first)
        {
            Open();
            Pieces.TopBar(_top, presenter.Text("ui.estados.titulo"), Close);
            IReadOnlyList<StatusView> statuses = presenter.Statuses();
            IEnumerable<StatusView> ordered = statuses.Where(s => s.Id == first).Concat(statuses.Where(s => s.Id != first));
            int delay = 0;
            foreach (StatusView status in ordered)
            {
                Card(presenter, status, delay++);
            }

            Done();
        }

        /// <summary>Abre lo que mueve una barra: cuánto cambió este mes y cada cosa que la sube o la baja.</summary>
        public void ShowBar(LifePresenter presenter, LifeBarView bar)
        {
            Open();
            Pieces.TopBar(_top, presenter.Text("ui.estados.de_la_barra", presenter.Text("ui.estados.corto." + bar.Id)), Close);
            Pieces.BigNumber(_body, bar.Label.ToUpperInvariant(), bar.Value.ToString(), bar.ChangeLabel.Length > 0 ? bar.ChangeLabel : null,
                bar.Change < 0 ? RowTone.Bad : RowTone.Normal);
            IReadOnlyList<StatusView> statuses = presenter.StatusesOf(bar.Id);
            if (statuses.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.estados.ninguno"), TextSize.Body, Theme.MutedInk);
            }

            int delay = 0;
            foreach (StatusView status in statuses)
            {
                Card(presenter, status, delay++);
            }

            Done();
        }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                Sounds.Play(Sound.WoodKnock);
                _layer.gameObject.SetActive(false);
            }
        }

        private void Card(LifePresenter presenter, StatusView status, int order)
        {
            var lines = new List<(string, string)>
            {
                (presenter.Text("ui.estados.viene_de"), status.Cause),
                (presenter.Text("ui.estados.lleva"), status.Since),
                (presenter.Text("ui.estados.se_va"), status.Ends),
            };
            RectTransform card = Pieces.StatusCard(_body, status.Title, lines, presenter.Text("ui.estados.te_hace"), status.Effects,
                presenter.Text("ui.estados.ficha"));

            // Las fichas entran una tras otra, una sola vez (se apaga en Configuración).
            Moves.FadeIn(card.gameObject, 0.3f, 0.08f * order);

            // Un estado que se agrava (idea 33): lo que viene si sigue, y si ya se agravó, la puerta al médico.
            if (status.StageNote.Length > 0)
            {
                UiFactory.Label(_body, (status.SeeDoctor ? "▼ " : string.Empty) + status.StageNote, TextSize.Body,
                    status.SeeDoctor ? Theme.Bad : Theme.MutedInk, status.SeeDoctor ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal);
            }

            if (status.SeeDoctor && OpenHealth != null)
            {
                Pieces.Row(_body, presenter.Text("ui.estados.cansancio.pedir_hora"), "›", null, RowTone.Bad, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    OpenHealth(presenter);
                });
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

            _layer = UiFactory.Overlay(_parent, "Lo que te mueve", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Fichas", 48, 24);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}

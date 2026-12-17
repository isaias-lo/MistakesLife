#nullable enable

using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El aviso antes de un momento difícil (Configuración > Momentos difíciles, boceto CF4): si "Avisarme antes" está
    /// encendido, antes de una muerte, un asalto o un diagnóstico grave sale una carta tranquila al centro que dice de
    /// qué habla y, si "Mostrar línea de ayuda" está encendido, la línea gratis del país. El momento no se salta (es
    /// parte de la vida): "Seguir" lo muestra. Nada parpadea ni suena fuerte.
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>El momento difícil que ya se avisó (su id y cuándo pasa), para no avisar dos veces.</summary>
        private string? _warnedKey;

        /// <summary>Si hay que avisar antes de este momento: muestra la carta y devuelve true (el momento espera).</summary>
        private bool DrawDifficultWarning(LifePresenter presenter, EventView pending)
        {
            string key = pending.EventId + "|" + pending.When;
            if (pending.Difficult == null || !Settings.WarnDifficult || _warnedKey == key)
            {
                return false;
            }

            CloseMomentCard();
            RectTransform layer = UiFactory.Overlay(_safe, "Aviso de momento difícil", Theme.MomentShade);
            _momentLayer = layer;
            VerticalLayoutGroup center = layer.gameObject.AddComponent<VerticalLayoutGroup>();
            center.padding = new RectOffset(64, 64, 120, 120);
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = true;
            center.childForceExpandHeight = false;

            RectTransform card = UiFactory.Column(layer, "Carta", 0, 22, Theme.Paper);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 44, 44);
            card.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0f;
            UiFactory.Label(card, presenter.Text("ui.dificil.titulo"), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(card, pending.Difficult, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            UiFactory.Label(card, presenter.Text("ui.dificil.nota"), TextSize.Body, Theme.PaperMutedInk);
            if (Settings.ShowHelpLine && pending.HelpLine != null)
            {
                RectTransform help = UiFactory.Column(card, "Linea de ayuda", 0, 6, Theme.PaperOption);
                help.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(32, 32, 22, 24);
                UiFactory.Label(help, presenter.Text("ui.dificil.si_te_pasa"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
                UiFactory.Label(help, pending.HelpLine, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            }

            Pieces.Button(card, presenter.Text("ui.dificil.seguir"), ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                _warnedKey = key;
                CloseMomentCard();
                DrawEventCard(presenter, presenter.Snapshot());
            });
            return true;
        }
    }
}

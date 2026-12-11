using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Las decisiones chicas en carta (D15-7, ideas 17 y 32 aprobadas por Isaias el 06-12-2026, de
    /// Reigns): no detienen el tiempo; al cerrar el mes llegan juntas y las respondes deslizando la
    /// carta o con sus dos botones. Al pie, puntos con lo que toca cada una, sin decir si sube o baja.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Si toca responder las cartas ahora: hay cartas, ningún momento esperando y el mes recién se
        /// cerró. Un momento a mitad de mes se vive primero; las cartas esperan al cierre.
        /// </summary>
        public bool CardsDue =>
            Session.World.Player.IsAlive && Session.Pending == null && Session.Cards.Count > 0
            && (Session.World.Date.IsFirstWeekOfMonth || Session.PeriodJustClosed);

        /// <summary>Las cartas que esperan respuesta, en el orden en que llegaron.</summary>
        public IReadOnlyList<DecisionCardView> DecisionCards()
        {
            var cards = new List<DecisionCardView>();
            foreach (PendingEvent card in Session.Cards)
            {
                if (!Session.Content.TryGetEvent(card.EventId, out EventDefinition? definition) || definition == null)
                {
                    continue;
                }

                IReadOnlyList<string> touches = CardTouches.Of(definition);
                string when = string.Format(CultureInfo.InvariantCulture, T("ui.carta.cuando"), T("ui.mes." + card.Date.Month), AgeLabel(Session.World.Player, card.Date));
                MomentSceneView? scene = definition.Place == null ? null : SceneOf(definition.Place, EventSystem.PersonOf(Session.World, card), null);
                cards.Add(new DecisionCardView(EventOf(card), when, touches, touches.Select(t => T("ui.carta.toca." + t)).ToList(), scene));
            }

            return cards;
        }

        /// <summary>
        /// Responde la carta en esa posición de <see cref="DecisionCards"/>: la opción 0 es la de la
        /// izquierda (deslizar a la izquierda) y la 1 la de la derecha.
        /// </summary>
        public void ChooseCard(int cardPosition, int optionPosition)
        {
            IReadOnlyList<PendingEvent> cards = Session.Cards;
            if (cardPosition < 0 || cardPosition >= cards.Count)
            {
                throw new System.ArgumentOutOfRangeException(nameof(cardPosition), $"Hay {cards.Count} cartas.");
            }

            IReadOnlyList<int> options = cards[cardPosition].AvailableOptions;
            if (optionPosition < 0 || optionPosition >= options.Count)
            {
                throw new System.ArgumentOutOfRangeException(nameof(optionPosition), $"La carta tiene {options.Count} opciones.");
            }

            Session.ChooseCard(cardPosition, options[optionPosition]);
        }

        /// <summary>"2 de 4 decisiones": la carta que vas respondiendo de las que trajo el mes.</summary>
        public string DecisionCardCount(int number, int total) =>
            string.Format(CultureInfo.InvariantCulture, T(total == 1 ? "ui.carta.una" : "ui.carta.de"), number, total);
    }
}

using MistakesLife.Core.Characters;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Los chats fijados de Mensajito (rediseño de las apps del 27-12-2026): arriba de la lista,
    /// como en las apps de verdad. Sin tocar nada, quedan fijados tu mamá, tu papá y tu pareja;
    /// el jugador fija o suelta a quien quiera. Se guarda como marcas del jugador
    /// (<c>mensajito.fijado.&lt;id&gt;</c> y <c>mensajito.suelto.&lt;id&gt;</c>), sin cambiar el guardado.
    /// </summary>
    public static class ChatPins
    {
        public const string PinnedFlag = "mensajito.fijado.";
        public const string UnpinnedFlag = "mensajito.suelto.";

        /// <summary>Si el chat con esa persona va arriba, en "Fijados".</summary>
        public static bool IsPinned(Character player, Character other)
        {
            string id = other.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (player.HasFlag(PinnedFlag + id))
            {
                return true;
            }

            return !player.HasFlag(UnpinnedFlag + id) && IsPinnedByDefault(player, other);
        }

        /// <summary>Tu mamá, tu papá y tu pareja: los que casi todos tienen fijados.</summary>
        public static bool IsPinnedByDefault(Character player, Character other) =>
            player.IsChildOf(other.Id) || player.PartnerId == other.Id;

        /// <summary>Fija (o suelta) el chat con esa persona.</summary>
        public static void Pin(Character player, Character other, bool pin)
        {
            string id = other.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            player.ClearFlag(PinnedFlag + id);
            player.ClearFlag(UnpinnedFlag + id);
            if (pin != IsPinnedByDefault(player, other))
            {
                player.SetFlag((pin ? PinnedFlag : UnpinnedFlag) + id);
            }
        }
    }
}

using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Pedir matrimonio (JD2a, pedido de Isaias del 27-12-2026): lo pide el jugador con un botón, elige
    /// el anillo, cómo y dónde, y su pareja contesta por lo que de verdad siente. Nada es un dado parejo:
    /// pesa cuánto te quiere, cuánto confía, lo que te guarda y si alguna vez hablaron del futuro.
    /// Los pesos son una estimación del juego (no hay un estudio que los dé).
    /// </summary>
    public static class ProposalRules
    {
        /// <summary>Todas las marcas de la pareja de ahora empiezan así: se borran cuando la pareja termina.</summary>
        public const string CoupleFlagPrefix = "pareja.";

        /// <summary>Conversaron de casarse o de un futuro juntos (la acción "Conversar del futuro").</summary>
        public const string TalkedFlag = "pareja.hablaron_futuro";

        /// <summary>Dijo que sí: están comprometidos y falta hacerlo oficial.</summary>
        public const string EngagedFlag = "pareja.comprometidos";

        /// <summary>El anillo que eligió: "pareja.pedida.anillo.plata", ".oro" o ".sin".</summary>
        public const string RingFlagPrefix = "pareja.pedida.anillo.";

        /// <summary>Se lo pide frente a la familia (si no, a solas).</summary>
        public const string InPublicFlag = "pareja.pedida.con_familia";

        /// <summary>Ya le había dicho "todavía no" o "no".</summary>
        public const string AskedBeforeFlag = "pareja.ya_pidio";

        /// <summary>Dónde se casan o firman la unión civil.</summary>
        public const string RegistryPlace = "lugar.registro_civil";

        public const string AnswerFlagPrefix = "pareja.respuesta.";
        public const string ReasonFlagPrefix = "pareja.razon.";

        public const string Yes = "si";
        public const string NotYet = "todavia_no";
        public const string No = "no";

        /// <summary>Por qué no dijo que sí, de lo más grave a lo más simple.</summary>
        public static readonly string[] Reasons = { "rencor", "carino", "confianza", "futuro", "pronto" };

        /// <summary>Desde este puntaje dice que sí.</summary>
        public const double YesFrom = 60;

        /// <summary>Desde este puntaje (y bajo el sí) dice "todavía no"; más abajo, "no".</summary>
        public const double NotYetFrom = 35;

        /// <summary>Cuánto puede mover la respuesta el ánimo de ese día, para arriba o para abajo.</summary>
        public const double MoodSwing = 6;

        /// <summary>El puntaje de la respuesta sin el ánimo del día: lo que la ficha de tu pareja deja ver.</summary>
        public static double Score(World world, Character player, Character partner)
        {
            Relationship feels = RelationshipRules.Feelings(world, partner, player);
            double score = feels.Affection * 0.55 + feels.Trust * 0.35 - feels.Resentment * 0.8;
            score += player.HasFlag(TalkedFlag) ? 10 : -12;
            if (player.HasFlag(RingFlagPrefix + "oro"))
            {
                score += 4;
            }
            else if (player.HasFlag(RingFlagPrefix + "plata"))
            {
                score += 2;
            }

            if (player.HasFlag(InPublicFlag))
            {
                // Frente a todos: a quien le gusta la gente le encanta; a quien no, lo incomoda.
                score += partner.Personality.Extraversion >= 50 ? 4 : -8;
            }

            return score;
        }

        /// <summary>Lo que más pesa en contra hoy, o null si nada: "rencor", "carino", "confianza", "futuro".</summary>
        public static string? WhatHoldsBack(World world, Character player, Character partner)
        {
            Relationship feels = RelationshipRules.Feelings(world, partner, player);
            if (feels.Resentment >= 20)
            {
                return "rencor";
            }

            if (feels.Affection < 60)
            {
                return "carino";
            }

            if (feels.Trust < 50)
            {
                return "confianza";
            }

            return player.HasFlag(TalkedFlag) ? null : "futuro";
        }

        /// <summary>
        /// Se lo pide a su pareja: queda la respuesta en una marca ("pareja.respuesta.si"), y si no fue que
        /// sí, por qué ("pareja.razon.futuro"). Devuelve la respuesta.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si no tiene pareja viva.</exception>
        public static string Ask(World world, Character player)
        {
            if (!player.PartnerId.HasValue || !world.TryGetCharacter(player.PartnerId.Value, out Character? partner) || !partner.IsAlive)
            {
                throw new InvalidOperationException("Para pedir matrimonio hay que tener pareja.");
            }

            GameRandom mood = world.Random.Fork("pedida." + partner.Id + "." + world.Date.TotalWeeks);
            double score = Score(world, player, partner) + (mood.NextDouble() * 2 - 1) * MoodSwing;
            string answer = score >= YesFrom ? Yes : score >= NotYetFrom ? NotYet : No;
            ClearAnswer(player);
            player.SetFlag(AnswerFlagPrefix + answer);
            if (answer != Yes)
            {
                player.SetFlag(ReasonFlagPrefix + (WhatHoldsBack(world, player, partner) ?? "pronto"));
                player.SetFlag(AskedBeforeFlag);
            }

            return answer;
        }

        /// <summary>Por qué no dijo que sí la última vez ("futuro"...), o null si no hay una respuesta a la vista.</summary>
        public static string? LastReason(Character player) => Reasons.FirstOrDefault(r => player.HasFlag(ReasonFlagPrefix + r));

        /// <summary>Se cierra la pedida: se guardan el anillo, el lugar y la respuesta (quedan en el historial y el diario).</summary>
        public static void Close(Character player)
        {
            ClearAnswer(player);
            Clear(player, "pareja.pedida.");
        }

        /// <summary>Terminó la pareja (o murió uno): lo que era solo de ellos dos ya no vale con la que venga.</summary>
        internal static void ForgetCouple(Character player)
        {
            Clear(player, CoupleFlagPrefix);
            player.WeddingDate = null;
        }

        /// <summary>Ya se casaron o lo suspendieron: lo que anotaron en el formulario (la unión, los bienes y la fiesta) ya se usó.</summary>
        public static void ClosePlans(Character player)
        {
            Clear(player, "pareja.union.");
            Clear(player, PropertyRegimeRules.ChosenFlagPrefix);
            Clear(player, "pareja.fiesta.");
        }

        private static void ClearAnswer(Character player)
        {
            Clear(player, AnswerFlagPrefix);
            Clear(player, ReasonFlagPrefix);
        }

        private static void Clear(Character player, string prefix)
        {
            foreach (string flag in player.Flags.Where(f => f.StartsWith(prefix, StringComparison.Ordinal)).ToList())
            {
                player.ClearFlag(flag);
            }
        }
    }
}

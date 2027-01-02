using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Mensajito con vida (rediseño de las apps del celular, bocetos aprobados el 27-12-2026):
    /// chats fijados y archivados, fotos y notas de voz, respuestas cortas que dicen qué cambian,
    /// el dado, "escribiendo…" y el visto ✓✓ (idea 11).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Un chat donde nadie escribe hace más de un año pasa a "Archivados" (si no está fijado ni hay nada sin leer).</summary>
        public const int ChatArchiveWeeks = 52;

        /// <summary>Palabras por segundo de una nota de voz (se habla a unas 2,5 palabras por segundo).</summary>
        private const double VoiceWordsPerSecond = 2.5;

        /// <summary>"jugador.felicidad += 2": lo que una respuesta le cambia al jugador y se puede decir con una palabra.</summary>
        private static readonly Regex StatScript = new Regex(@"^\s*jugador\.(felicidad|energia)\s*([+-])=\s*(\d+)\s*$", RegexOptions.CultureInvariant);

        /// <summary>Fija (o suelta) el chat con esa persona: va arriba de la lista.</summary>
        public void PinChat(int otherId, bool pin) => Session.PinChat(otherId, pin);

        /// <summary>Lo que se ve del último mensaje en la lista: "Foto · ¿salimos?" o "Nota de voz · 0:14".</summary>
        private string ChatPreview(Character player, int otherId, ChatMessage message)
        {
            string text = ChatText(player, otherId, message);
            ChatDefinition? definition = message.FromPlayer ? null : Session.Content.Chat(message.TextKey);
            if (definition?.Format == ChatDefinition.FormatVoice)
            {
                return Text("ui.mensajito.nota_de_voz", VoiceLength(text));
            }

            return definition?.Format == ChatDefinition.FormatPhoto ? Text("ui.mensajito.foto_con", text) : text;
        }

        /// <summary>Una burbuja con su visto, su nota de voz o su foto.</summary>
        private ChatBubbleView ChatBubble(Character player, Character other, ChatMessage message, IReadOnlyList<ChatMessage> all, int index)
        {
            World world = Session.World;
            string text = ChatText(player, other.Id, message);
            var bubble = new ChatBubbleView(text, message.FromPlayer, WhenLabel(world.Date.WeeksSince(message.Date)));
            if (message.FromPlayer)
            {
                // Lo leyó si contestó después, o desde la semana siguiente (todos miran el celular).
                bool answered = false;
                for (int i = index + 1; i < all.Count; i++)
                {
                    answered |= !all[i].FromPlayer;
                }

                bubble.Seen = answered || world.Date.WeeksSince(message.Date) >= 1;
                return bubble;
            }

            bubble.Receipt = ChatReceipt(player, message);
            ChatDefinition? definition = Session.Content.Chat(message.TextKey);
            if (definition?.Format == ChatDefinition.FormatVoice)
            {
                bubble.IsVoice = true;
                bubble.VoiceLength = VoiceLength(text);
            }
            else if (definition?.Format == ChatDefinition.FormatPhoto && definition.Photo != null && Session.Content.MapPlace(definition.Photo) is MapPlaceDefinition place)
            {
                int yearsAgo = Math.Max(0, world.Date.Year - message.Date.Year);
                bubble.Photo = new OutingView(place.Id, place.Shape, T(place.Id), MemberYearsAgo(other, false, yearsAgo), null);
            }

            return bubble;
        }

        /// <summary>"0:14": lo que dura decir ese texto en voz alta.</summary>
        internal static string VoiceLength(string text)
        {
            int words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
            int seconds = Math.Max(3, (int)Math.Ceiling(words / VoiceWordsPerSecond) + 1);
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", seconds / 60, seconds % 60);
        }

        /// <summary>Lo que se ve del chat abierto además de los mensajes: el estado, lo que cambia cada respuesta, el dado y el visto.</summary>
        private void FillChatLife(ChatView view, Character player, Character other, Chat? chat, ChatDefinition? awaiting, bool waitingAnswer)
        {
            World world = Session.World;
            view.Alive = other.IsAlive;
            view.Pinned = ChatPins.IsPinned(player, other);
            if (other.IsAlive)
            {
                ChatMessage? lastTheirs = chat?.Messages.LastOrDefault(m => !m.FromPlayer);
                view.Typing = waitingAnswer;
                view.Status = waitingAnswer ? T("ui.mensajito.escribiendo")
                    : lastTheirs == null ? string.Empty
                    : Text("ui.mensajito.activo", WhenLabel(world.Date.WeeksSince(lastTheirs.Date)).ToLower(CultureInfo.CurrentCulture));
            }

            if (awaiting == null)
            {
                return;
            }

            string who = ChatWho(player, other);
            view.ReplyOptions = awaiting.Replies.Select(r => new ChatReplyOptionView(T(r.Id), ChatEffects(who, r))).ToList();
            int count = awaiting.Replies.Count;
            long roll = (world.Date.TotalWeeks * 31L) + (other.Id * 17L) + (chat?.Messages.Count ?? 0);
            view.DiceReply = (int)(Math.Abs(roll) % count);

            if (awaiting.IfIgnored != null)
            {
                int net = Net(awaiting.IfIgnored);
                if (net != 0)
                {
                    view.IgnoreWarning = Text("ui.mensajito.si_no_contestas", who, ChatSystem.ReplyWeeks);
                    view.IgnoreEffect = new GroupEffectView(who, net > 0);
                }
            }
        }

        /// <summary>Cómo se nombra a esa persona en lo que cambia: "Mamá", o su nombre.</summary>
        private string ChatWho(Character player, Character other)
        {
            string relation = ContactRelation(player, other);
            return relation == T("ui.relacion.madre") || relation == T("ui.relacion.padre") ? relation : other.FirstName;
        }

        /// <summary>Lo que cambia una respuesta: lo que siente esa persona y, si la respuesta lo dice, tu ánimo o tu energía.</summary>
        private List<GroupEffectView> ChatEffects(string who, ChatReplyDefinition reply)
        {
            var effects = new List<GroupEffectView>();
            int net = Net(reply);
            if (net != 0)
            {
                effects.Add(new GroupEffectView(who, net > 0));
            }

            foreach (string script in reply.Scripts)
            {
                Match match = StatScript.Match(script);
                if (match.Success && match.Groups[3].Value != "0")
                {
                    string stat = match.Groups[1].Value == "felicidad" ? T("ui.grupo.animo") : T("ui.grupo.energia");
                    effects.Add(new GroupEffectView(stat, match.Groups[2].Value == "+"));
                }
            }

            return effects;
        }

        private static int Net(ChatFeelingsDefinition feelings) =>
            feelings.Affection + feelings.Trust + feelings.Respect - feelings.Resentment;

        /// <summary>Las dos caras de la foto del grupo de tu familia: quien escribió lo último y alguien más del grupo.</summary>
        private static IReadOnlyList<int> GroupFaceIds(World world, Character player, int lastAuthorId)
        {
            var ids = new List<int>();
            if (lastAuthorId != player.Id)
            {
                ids.Add(lastAuthorId);
            }

            ids.AddRange(FamilyGroupRules.Members(world, player).Select(m => m.Id).Where(id => !ids.Contains(id)));
            return ids.Take(2).ToList();
        }
    }
}

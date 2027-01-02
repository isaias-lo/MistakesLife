using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una conversación de Mensajito abierta: con quién, los mensajes (del más antiguo al
    /// más nuevo) y, si la persona espera respuesta, lo que el jugador puede contestar
    /// (con <see cref="LifePresenter.ReplyChat"/>, por su posición en <see cref="Replies"/>).
    /// </summary>
    public sealed class ChatView
    {
        public ChatView(int otherId, string name, string relation, bool isFemale, IReadOnlyList<ChatBubbleView> messages, IReadOnlyList<string> replies, bool replyAfterEvent = false,
            IReadOnlyList<ChatOpenerView>? openers = null, bool waitingAnswer = false, bool leftOnRead = false)
        {
            OtherId = otherId;
            Name = name;
            Relation = relation;
            IsFemale = isFemale;
            Messages = messages;
            Replies = replies;
            ReplyAfterEvent = replyAfterEvent;
            Openers = openers ?? new List<ChatOpenerView>();
            WaitingAnswer = waitingAnswer;
            LeftOnRead = leftOnRead;
        }

        public int OtherId { get; }

        public string Name { get; }

        public string Relation { get; }

        public bool IsFemale { get; }

        public IReadOnlyList<ChatBubbleView> Messages { get; }

        /// <summary>Las respuestas posibles; vacía si no hay nada que contestar.</summary>
        public IReadOnlyList<string> Replies { get; }

        /// <summary>Si hay algo que contestar o escribir, pero primero hay que decidir el evento que está pasando.</summary>
        public bool ReplyAfterEvent { get; }

        /// <summary>Lo que el jugador le puede escribir primero (vacío si esa persona espera que le contestes, o si ya le escribiste).</summary>
        public IReadOnlyList<ChatOpenerView> Openers { get; }

        /// <summary>El jugador le escribió y todavía no le contesta (contesta la semana siguiente).</summary>
        public bool WaitingAnswer { get; }

        /// <summary>El jugador le escribió y lo dejó en visto.</summary>
        public bool LeftOnRead { get; }

        /// <summary>
        /// Lo que se ve bajo su nombre (idea 11): "escribiendo…" si te va a contestar lo que le
        /// escribiste, o "visto esta semana"; vacío si ya no está.
        /// </summary>
        public string Status { get; internal set; } = string.Empty;

        /// <summary>Si está escribiendo (el estado va en verde).</summary>
        public bool Typing { get; internal set; }

        /// <summary>Las respuestas de <see cref="Replies"/> con lo que cambia cada una ("▲ Mamá"), en el mismo orden.</summary>
        public IReadOnlyList<ChatReplyOptionView> ReplyOptions { get; internal set; } = new List<ChatReplyOptionView>();

        /// <summary>La respuesta del dado (su posición en <see cref="Replies"/>), o -1 si no hay que responder.</summary>
        public int DiceReply { get; internal set; } = -1;

        /// <summary>
        /// Si esperan tu respuesta y no contestar tiene consecuencia: "Si no contestas en 2
        /// semanas, Mamá lo nota". Vacío si no.
        /// </summary>
        public string IgnoreWarning { get; internal set; } = string.Empty;

        /// <summary>Lo que cambia si la dejas en visto ("▼ Mamá"), o null.</summary>
        public GroupEffectView? IgnoreEffect { get; internal set; }

        /// <summary>Si el chat está fijado arriba de la lista.</summary>
        public bool Pinned { get; internal set; }

        /// <summary>Si la persona vive (si no, no hay estado ni se puede fijar).</summary>
        public bool Alive { get; internal set; } = true;
    }
}

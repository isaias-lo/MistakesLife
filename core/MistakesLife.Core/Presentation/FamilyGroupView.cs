using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El grupo "Familia" de Mensajito abierto (idea 34, boceto A): quiénes están, el mensaje fijado, los mensajes del más
    /// viejo al más nuevo y lo que el jugador puede hacer ahora: contestar o votar, dejarlo en visto, o pedir cambiar el
    /// fin de semana.
    /// </summary>
    public sealed class FamilyGroupView
    {
        public FamilyGroupView(string name, string membersLabel, IReadOnlyList<GroupPersonView> members, GroupPinView? pinned,
            IReadOnlyList<GroupBubbleView> messages, IReadOnlyList<GroupReplyView> replies, GroupReplyView? leaveOnRead, bool isPoll,
            IReadOnlyList<ChatOpenerView> requests, string requestNote, bool afterEvent)
        {
            Name = name;
            MembersLabel = membersLabel;
            Members = members;
            Pinned = pinned;
            Messages = messages;
            Replies = replies;
            LeaveOnRead = leaveOnRead;
            IsPoll = isPoll;
            Requests = requests;
            RequestNote = requestNote;
            AfterEvent = afterEvent;
        }

        public string Name { get; }

        /// <summary>"Emma, Matías, Rodrigo y tú".</summary>
        public string MembersLabel { get; }

        /// <summary>Los demás, sin el jugador.</summary>
        public IReadOnlyList<GroupPersonView> Members { get; }

        public GroupPinView? Pinned { get; }

        public IReadOnlyList<GroupBubbleView> Messages { get; }

        /// <summary>Lo que puede contestar, por posición (<see cref="LifePresenter.ReplyFamilyGroup"/>). Vacía si nadie espera.</summary>
        public IReadOnlyList<GroupReplyView> Replies { get; }

        /// <summary>Dejarlo en visto y lo que cambia, o null si nadie espera respuesta.</summary>
        public GroupReplyView? LeaveOnRead { get; }

        /// <summary>Si lo que espera respuesta es una encuesta.</summary>
        public bool IsPoll { get; }

        /// <summary>Los motivos para pedir cambiar el fin de semana (<see cref="LifePresenter.AskWeekendSwap"/>).</summary>
        public IReadOnlyList<ChatOpenerView> Requests { get; }

        public string RequestNote { get; }

        /// <summary>Si hay algo que hacer aquí, pero antes hay que decidir lo que está pasando.</summary>
        public bool AfterEvent { get; }
    }
}

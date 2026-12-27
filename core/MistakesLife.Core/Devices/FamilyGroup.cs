using System;
using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// El grupo "Familia" de Mensajito del jugador (idea 34, boceto A elegido por Isaias el 27-12-2026): los mensajes, el
    /// que espera su respuesta y el mensaje fijado. Quién está en el grupo no se guarda: sale de su familia de hoy
    /// (<see cref="FamilyGroupRules.Members"/>).
    /// </summary>
    public sealed class FamilyGroup
    {
        /// <summary>Cuántos mensajes guarda; al pasarse se borran los más viejos.</summary>
        public const int MaxMessages = 24;

        private readonly List<GroupMessage> _messages = new List<GroupMessage>();
        private readonly SortedDictionary<string, GroupSent> _sent = new SortedDictionary<string, GroupSent>(StringComparer.Ordinal);

        public FamilyGroup(int journalCursor)
        {
            JournalCursor = journalCursor;
        }

        /// <summary>Hasta qué línea del diario ya se revisó.</summary>
        public int JournalCursor { get; internal set; }

        public IReadOnlyList<GroupMessage> Messages => _messages;

        public int Unread { get; internal set; }

        /// <summary>El mensaje (su id) que espera la respuesta del jugador, o null.</summary>
        public string? Awaiting { get; internal set; }

        /// <summary>Quién espera la respuesta.</summary>
        public int AwaitingFrom { get; internal set; }

        public GameDate AwaitingSince { get; internal set; }

        /// <summary>Si el jugador ya leyó el mensaje que espera respuesta (después pueden llegar otros sin leer).</summary>
        public bool AwaitingSeen { get; internal set; }

        /// <summary>Cuándo escribió alguien por última vez algo que pide respuesta (para no llenar el mes de mensajes).</summary>
        public GameDate? LastAsked { get; internal set; }

        /// <summary>El mensaje fijado (id de <see cref="Content.GroupMessageDefinition"/>), o null.</summary>
        public string? Pinned { get; internal set; }

        public int PinnedBy { get; internal set; }

        /// <summary>Desde cuándo rige el último cambio de fin de semana que te aceptaron, o null si nunca.</summary>
        public GameDate? SwappedOn { get; internal set; }

        /// <summary>Cuándo pidió el jugador el último cambio, se lo aceptaran o no.</summary>
        public GameDate? AskedSwapOn { get; internal set; }

        /// <summary>Qué mensajes han llegado, cuántas veces y cuándo.</summary>
        public IReadOnlyDictionary<string, GroupSent> Sent => _sent;

        internal void Add(GroupMessage message)
        {
            _messages.Add(message);
            if (_messages.Count > MaxMessages)
            {
                _messages.RemoveAt(0);
            }
        }

        internal void SetSent(string id, GroupSent sent) => _sent[id] = sent;

        internal void CountSent(string id, GameDate date) =>
            _sent[id] = new GroupSent((_sent.TryGetValue(id, out GroupSent? before) ? before.Times : 0) + 1, date.TotalWeeks);
    }
}

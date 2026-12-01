using System.Collections.Generic;
using MistakesLife.Core.Devices;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un match de Flechazo: con quién, en qué van, la conversación y lo que puedes hacer.</summary>
    public sealed class FlechazoMatchView
    {
        public FlechazoMatchView(int index, int personId, string name, FlechazoMatchStage stage, string status, bool isNew,
            IReadOnlyList<FlechazoLineView> lines, IReadOnlyList<string> replies, bool canWrite, bool canInvite, HomeMemberView figure)
        {
            Index = index;
            PersonId = personId;
            Name = name;
            Stage = stage;
            Status = status;
            IsNew = isNew;
            Lines = lines;
            Replies = replies;
            CanWrite = canWrite;
            CanInvite = canInvite;
            Figure = figure;
        }

        /// <summary>Su número entre tus matches (para escribir, contestar o invitar).</summary>
        public int Index { get; }

        /// <summary>La persona, para abrir su ficha en Tu gente.</summary>
        public int PersonId { get; }

        /// <summary>"Valentina, 27".</summary>
        public string Name { get; }

        public FlechazoMatchStage Stage { get; }

        /// <summary>En qué van: "Te escribió · esta semana", "Primera cita: un café, la próxima semana".</summary>
        public string Status { get; }

        /// <summary>Si hay algo nuevo que no has visto.</summary>
        public bool IsNew { get; }

        /// <summary>La conversación.</summary>
        public IReadOnlyList<FlechazoLineView> Lines { get; }

        /// <summary>Si te preguntó algo, lo que puedes contestar (en orden); si no, vacía.</summary>
        public IReadOnlyList<string> Replies { get; }

        /// <summary>Si nadie ha escrito y puedes escribirle tú.</summary>
        public bool CanWrite { get; }

        /// <summary>Si ya puedes invitarla a una cita.</summary>
        public bool CanInvite { get; }

        /// <summary>Si la conversación sigue abierta (no se enfrió, no dijo que no y no se conocieron aún).</summary>
        public bool Open => Stage == FlechazoMatchStage.New || Stage == FlechazoMatchStage.Talking
            || Stage == FlechazoMatchStage.Invited || Stage == FlechazoMatchStage.DateSet;

        /// <summary>Su figura, para su foto.</summary>
        public HomeMemberView Figure { get; }
    }
}

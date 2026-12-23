namespace MistakesLife.Core.Presentation
{
    /// <summary>Una persona en el árbol de tu familia (pantallas de tu familia, ideas 1 y 32).</summary>
    public sealed class FamilyNodeView
    {
        public FamilyNodeView(int personId, string name, string relation, string note, bool blood, bool livesWithYou, bool isAlive, bool isYou, string stage = "", string stageKey = "")
        {
            PersonId = personId;
            Name = name;
            Relation = relation;
            Note = note;
            Blood = blood;
            LivesWithYou = livesWithYou;
            IsAlive = isAlive;
            IsYou = isYou;
            Stage = stage;
            StageKey = stageKey;
        }

        public int PersonId { get; }

        /// <summary>Solo el nombre de pila ("Rosa", o "Tú" para el jugador).</summary>
        public string Name { get; }

        /// <summary>Qué es tuyo ("tu abuela", "pareja de tu mamá").</summary>
        public string Relation { get; }

        /// <summary>Una línea corta: dónde vive si no vive contigo, o a qué edad tuya murió.</summary>
        public string Note { get; }

        /// <summary>Si es de tu sangre (línea llena); si no, llegó a tu familia (línea punteada, idea 32).</summary>
        public bool Blood { get; }

        /// <summary>Si vive contigo ahora.</summary>
        public bool LivesWithYou { get; }

        public bool IsAlive { get; }

        public bool IsYou { get; }

        /// <summary>
        /// Con un hermano o hermanastro vivo, en qué punto están (idea 33): "Compiten", "Se toleran" o "Aliados";
        /// vacío con el resto.
        /// </summary>
        public string Stage { get; }

        /// <summary>La clave del punto ('compiten', 'se_toleran', 'aliados'), para su color en la pantalla; vacía con el resto.</summary>
        public string StageKey { get; }
    }
}

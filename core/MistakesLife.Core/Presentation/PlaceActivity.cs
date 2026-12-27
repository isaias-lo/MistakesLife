namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que hace una persona en tu sala o tu aula cuando la miras (D16b). Lo elige <see cref="ClassActivityRules"/>.</summary>
    public enum PlaceActivity
    {
        /// <summary>De pie, sin hacer nada en especial.</summary>
        Around,

        /// <summary>Explica la materia junto a la pizarra.</summary>
        Teach,

        /// <summary>Escucha a quien hace la clase.</summary>
        Listen,

        /// <summary>Toma apuntes.</summary>
        Write,

        /// <summary>Tiene la mano levantada.</summary>
        HandUp,

        /// <summary>Conversa con quien se sienta al lado.</summary>
        Talk,
    }
}

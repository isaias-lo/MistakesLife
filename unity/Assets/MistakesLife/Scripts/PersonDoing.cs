#nullable enable

namespace MistakesLife.Unity
{
    /// <summary>Las posturas con movimiento que sabe hacer una persona de la escena (ver <see cref="PersonPoses"/>).</summary>
    public enum PersonDoing
    {
        /// <summary>De pie, respirando y mirando alrededor.</summary>
        Stand,

        /// <summary>De pie, conversando con las manos.</summary>
        Talk,

        /// <summary>De pie, mirando el celular.</summary>
        Phone,

        /// <summary>De pie frente a la cocina, revolviendo la olla.</summary>
        Cook,

        /// <summary>En el sillón, viendo tele.</summary>
        WatchTv,

        /// <summary>En una silla, leyendo.</summary>
        Read,

        /// <summary>En una silla, escribiendo en el escritorio.</summary>
        StudyDesk,

        /// <summary>En el suelo con las piernas cruzadas, escribiendo en la mesa baja.</summary>
        StudyFloor,

        /// <summary>En el suelo, jugando.</summary>
        Play,

        /// <summary>De pie junto a la pizarra, explicando: la muestra con la mano y le habla al curso.</summary>
        Teach,

        /// <summary>En una silla, con los brazos sobre la mesa, escuchando.</summary>
        Listen,

        /// <summary>En una silla, con la mano levantada.</summary>
        HandUp,

        /// <summary>En una silla, conversando con quien está al lado.</summary>
        SitTalk,
    }
}

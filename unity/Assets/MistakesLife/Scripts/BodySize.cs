#nullable enable

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las medidas de un cuerpo que usan las posturas (<see cref="PersonPoses"/>), en metros de un cuerpo de
    /// 1,70 m. Salen de sus huesos: así la mano de un niño llega al cuaderno igual que la de un adulto.
    /// </summary>
    public readonly struct BodySize
    {
        /// <summary>Un adulto, para cuando el cuerpo no trae alguno de sus huesos.</summary>
        public static readonly BodySize Adult = new BodySize(0.92f, 1.37f, 0.355f, 0.245f, 0.255f);

        public BodySize(float hip, float shoulder, float torso, float upperArm, float forearm)
        {
            Hip = hip;
            Shoulder = shoulder;
            Torso = torso;
            UpperArm = upperArm;
            Forearm = forearm;
        }

        /// <summary>Altura de la articulación de la cadera.</summary>
        public float Hip { get; }

        /// <summary>Altura del hombro.</summary>
        public float Shoulder { get; }

        /// <summary>De donde se dobla la espalda al hombro.</summary>
        public float Torso { get; }

        /// <summary>Del hombro al codo.</summary>
        public float UpperArm { get; }

        /// <summary>Del codo a la muñeca.</summary>
        public float Forearm { get; }
    }
}

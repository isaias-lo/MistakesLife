#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Cómo está puesto un cuerpo en un instante: cuánto gira cada hueso y dónde queda la cadera. Todo
    /// se mide como lo ve la propia persona (x hacia su izquierda, y hacia arriba, y mira hacia -z), en
    /// grados y en metros de un cuerpo de 1,70 m: <see cref="PersonMotion"/> lo lleva a cada estatura.
    /// Para una pierna o un brazo que cuelga, girar en x positivo lo lleva hacia adelante; para la
    /// espalda y el cuello, girar en x negativo los inclina hacia adelante.
    /// </summary>
    public sealed class BodyPose
    {
        public const int Spine = 0;
        public const int Chest = 1;
        public const int Neck = 2;
        public const int LeftArm = 3;
        public const int LeftForearm = 4;
        public const int LeftHand = 5;
        public const int RightArm = 6;
        public const int RightForearm = 7;
        public const int RightHand = 8;
        public const int LeftThigh = 9;
        public const int LeftShin = 10;
        public const int LeftFoot = 11;
        public const int RightThigh = 12;
        public const int RightShin = 13;
        public const int RightFoot = 14;

        /// <summary>El nombre de cada hueso en los cuerpos de Blender (HUESOS en tools/blender/gente.py), en el orden de arriba.</summary>
        public static readonly string[] BoneNames =
        {
            "Columna", "Pecho", "Cuello",
            "BrazoIzq", "AntebrazoIzq", "ManoIzq",
            "BrazoDer", "AntebrazoDer", "ManoDer",
            "MusloIzq", "PiernaIzq", "PieIzq",
            "MusloDer", "PiernaDer", "PieDer",
        };

        /// <summary>El hueso del que cuelga todo el cuerpo.</summary>
        public const string HipsBone = "Caderas";

        /// <summary>Cuánto gira cada hueso, en grados (x, y, z).</summary>
        public readonly Vector3[] Turns = new Vector3[BoneNames.Length];

        /// <summary>Cuánto se corre la cadera desde donde está parada la persona.</summary>
        public Vector3 Hips;

        public void Clear()
        {
            for (int i = 0; i < Turns.Length; i++)
            {
                Turns[i] = Vector3.zero;
            }

            Hips = Vector3.zero;
        }
    }
}

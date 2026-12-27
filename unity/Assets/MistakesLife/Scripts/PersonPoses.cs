#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Cómo se mueve la gente de la escena (D16b, idea 1 "La casa se mueve sola"): para cada cosa que
    /// hace, dónde va cada hueso en cada instante. Son movimientos lentos que se repiten sin saltos;
    /// nada parpadea. Aquí solo hay números: quién hace qué lo dice el núcleo (HomeActivityRules).
    /// </summary>
    public static class PersonPoses
    {
        /// <summary>Altura de la articulación de la cadera en el cuerpo de 1,70 m.</summary>
        private const float HipJoint = 0.92f;

        /// <summary>De la articulación de la cadera al asiento, sentado.</summary>
        private const float Buttock = 0.11f;

        private const float LegLength = 0.83f;

        /// <summary>
        /// Llena <paramref name="pose"/> con la postura en el segundo <paramref name="t"/>.
        /// <paramref name="seat"/> es la altura del asiento medida en un cuerpo de 1,70 m,
        /// <paramref name="table"/> la de la mesa donde escribe, y <paramref name="look"/> cuántos grados gira la cabeza hacia lo que mira (la tele).
        /// </summary>
        public static void Sample(PersonDoing doing, float t, float seat, float table, float look, BodyPose pose)
        {
            pose.Clear();
            Vector3[] turns = pose.Turns;
            float breath = Mathf.Sin(t * 1.5f);
            turns[BodyPose.Chest].x = breath * 0.9f;

            switch (doing)
            {
                case PersonDoing.Talk:
                    Standing(pose, t);
                    // Habla un rato con las manos y luego escucha.
                    float talking = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sin(t * 0.55f) * 1.6f) + 0.6f));
                    turns[BodyPose.RightArm] = new Vector3(8f + (talking * 14f), 0f, -6f - (talking * 6f));
                    turns[BodyPose.RightForearm] = new Vector3(14f + (talking * (66f + (14f * Mathf.Sin(t * 2.7f)))), talking * -12f * Mathf.Sin(t * 1.9f), 0f);
                    turns[BodyPose.LeftForearm] = new Vector3(14f + (talking * (28f + (10f * Mathf.Sin((t * 2.1f) + 1f)))), 0f, 0f);
                    turns[BodyPose.Neck] = new Vector3(talking * 3f * Mathf.Sin(t * 2.7f), look + (8f * Mathf.Sin(t * 0.4f)), 0f);
                    break;

                case PersonDoing.Phone:
                    Standing(pose, t);
                    turns[BodyPose.Chest].x -= 5f;
                    turns[BodyPose.RightArm] = new Vector3(26f, 0f, 4f);
                    turns[BodyPose.RightForearm] = new Vector3(94f + (1.5f * Mathf.Sin(t * 0.9f)), -26f, 0f);
                    turns[BodyPose.LeftArm] = new Vector3(20f, 0f, -2f);
                    turns[BodyPose.LeftForearm] = new Vector3(88f, 34f + (4f * Tapping(t)), 0f);
                    turns[BodyPose.Neck] = new Vector3(-26f + (2f * Mathf.Sin(t * 0.6f)), 0f, 0f);
                    break;

                case PersonDoing.Cook:
                    Standing(pose, t);
                    turns[BodyPose.Spine].x = -5f;
                    turns[BodyPose.Chest].x -= 5f;
                    // La mano derecha da vueltas con la cuchara; la izquierda afirma la olla.
                    turns[BodyPose.RightArm] = new Vector3(30f + (5f * Mathf.Sin(t * 2.4f)), 0f, -4f);
                    turns[BodyPose.RightForearm] = new Vector3(66f, -14f + (9f * Mathf.Cos(t * 2.4f)), 0f);
                    turns[BodyPose.LeftArm] = new Vector3(24f, 0f, 6f);
                    turns[BodyPose.LeftForearm] = new Vector3(62f, 12f, 0f);
                    turns[BodyPose.Neck] = new Vector3(-20f + (4f * Mathf.Sin(t * 0.5f)), 10f * Mathf.Sin(t * 0.33f), 0f);
                    break;

                case PersonDoing.WatchTv:
                    Sitting(pose, seat);
                    turns[BodyPose.Spine] = new Vector3(6f, look * 0.12f, 0f);
                    turns[BodyPose.Chest].y = look * 0.18f;
                    turns[BodyPose.LeftArm] = new Vector3(16f, 0f, 4f);
                    turns[BodyPose.LeftForearm] = new Vector3(58f, 22f, 0f);
                    turns[BodyPose.RightArm] = new Vector3(16f, 0f, -4f);
                    turns[BodyPose.RightForearm] = new Vector3(58f + (3f * Mathf.Sin(t * 0.7f)), -22f, 0f);
                    turns[BodyPose.Neck] = new Vector3(3f * Mathf.Sin(t * 0.8f), (look * 0.7f) + (4f * Mathf.Sin(t * 0.31f)), 2f * Mathf.Sin(t * 0.43f));
                    break;

                case PersonDoing.Read:
                    Sitting(pose, seat);
                    turns[BodyPose.Chest].x -= 6f;
                    // Cada tanto la mano derecha pasa la página.
                    float page = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.7f)), 12f);
                    turns[BodyPose.LeftArm] = new Vector3(30f, 0f, 2f);
                    turns[BodyPose.LeftForearm] = new Vector3(72f, 26f, 0f);
                    turns[BodyPose.RightArm] = new Vector3(30f + (page * 6f), 0f, -2f);
                    turns[BodyPose.RightForearm] = new Vector3(72f + (page * 10f), -26f - (page * 16f), 0f);
                    turns[BodyPose.Neck] = new Vector3(-24f, 7f * Mathf.Sin(t * 0.7f), 0f);
                    break;

                case PersonDoing.StudyDesk:
                    Sitting(pose, seat);
                    Writing(pose, t, table);
                    break;

                case PersonDoing.StudyFloor:
                    CrossLegged(pose);
                    Writing(pose, t, table);
                    break;

                case PersonDoing.Play:
                    CrossLegged(pose);
                    turns[BodyPose.Spine].x = -10f + (4f * Mathf.Sin(t * 0.8f));
                    turns[BodyPose.Chest].x -= 8f;
                    turns[BodyPose.LeftArm] = new Vector3(34f + (14f * Mathf.Sin(t * 1.7f)), 0f, 6f);
                    turns[BodyPose.LeftForearm] = new Vector3(34f + (12f * Mathf.Sin((t * 1.7f) + 0.6f)), 14f, 0f);
                    turns[BodyPose.RightArm] = new Vector3(36f + (16f * Mathf.Sin((t * 1.3f) + 2f)), 0f, -6f);
                    turns[BodyPose.RightForearm] = new Vector3(34f + (14f * Mathf.Sin((t * 1.3f) + 2.6f)), -14f, 0f);
                    turns[BodyPose.Neck] = new Vector3(-14f, 14f * Mathf.Sin(t * 0.6f), 0f);
                    break;

                default:
                    Standing(pose, t);
                    break;
            }
        }

        /// <summary>De pie: cambia el peso de una pierna a la otra sin mover los zapatos, y mira alrededor.</summary>
        private static void Standing(BodyPose pose, float t)
        {
            Vector3[] turns = pose.Turns;
            float shift = 0.022f * Mathf.Sin(t * 0.45f);
            pose.Hips = new Vector3(shift, 0f, 0f);
            // Las piernas se inclinan lo justo para que los pies queden donde estaban.
            float lean = -Mathf.Asin(shift / LegLength) * Mathf.Rad2Deg;
            turns[BodyPose.LeftThigh].z = lean;
            turns[BodyPose.RightThigh].z = lean;
            turns[BodyPose.LeftFoot].z = -lean;
            turns[BodyPose.RightFoot].z = -lean;
            turns[BodyPose.Spine].z = shift * 60f;
            turns[BodyPose.LeftArm] = new Vector3(3f + (1.5f * Mathf.Sin(t * 0.9f)), 0f, 1f);
            turns[BodyPose.LeftForearm] = new Vector3(14f, 0f, 0f);
            turns[BodyPose.RightArm] = new Vector3(3f - (1.5f * Mathf.Sin(t * 0.9f)), 0f, -1f);
            turns[BodyPose.RightForearm] = new Vector3(14f, 0f, 0f);
            turns[BodyPose.Neck] = new Vector3(2f * Mathf.Sin(t * 0.5f), (13f * Mathf.Sin(t * 0.37f)) + (7f * Mathf.Sin(t * 0.83f)), 0f);
        }

        /// <summary>Sentado: los muslos hacia adelante y las piernas colgando hasta el suelo.</summary>
        private static void Sitting(BodyPose pose, float seat)
        {
            Vector3[] turns = pose.Turns;
            pose.Hips = new Vector3(0f, seat + Buttock - HipJoint, 0f);
            turns[BodyPose.LeftThigh] = new Vector3(86f, -6f, 0f);
            turns[BodyPose.RightThigh] = new Vector3(86f, 6f, 0f);
            turns[BodyPose.LeftShin].x = -84f;
            turns[BodyPose.RightShin].x = -84f;
        }

        /// <summary>En el suelo, con las piernas cruzadas.</summary>
        private static void CrossLegged(BodyPose pose)
        {
            Vector3[] turns = pose.Turns;
            pose.Hips = new Vector3(0f, Buttock + 0.02f - HipJoint, 0f);
            turns[BodyPose.LeftThigh] = new Vector3(84f, -42f, 0f);
            turns[BodyPose.RightThigh] = new Vector3(84f, 42f, 0f);
            turns[BodyPose.LeftShin] = new Vector3(-118f, -86f, 0f);
            turns[BodyPose.RightShin] = new Vector3(-122f, 86f, 0f);
        }

        /// <summary>Escribir: el cuerpo sobre el cuaderno, las manos en la mesa y la derecha avanzando de a poco.</summary>
        private static void Writing(BodyPose pose, float t, float table)
        {
            Vector3[] turns = pose.Turns;
            float line = Mathf.Sin(t * 0.8f);
            turns[BodyPose.Spine].x = -8f;
            turns[BodyPose.Chest].x -= 8f;
            Reach(pose, BodyPose.LeftArm, 0.30f, table);
            Reach(pose, BodyPose.RightArm, 0.32f, table);
            turns[BodyPose.LeftForearm].y = 30f;
            turns[BodyPose.RightForearm].y = -22f + (7f * line) + (1.4f * Mathf.Sin(t * 6.1f));
            turns[BodyPose.Neck] = new Vector3(-20f, 5f * line, 0f);
        }

        /// <summary>
        /// Dobla el hombro y el codo para que la mano llegue <paramref name="forward"/> metros adelante
        /// del cuerpo, a la altura <paramref name="height"/> (en un cuerpo de 1,70 m).
        /// </summary>
        private static void Reach(BodyPose pose, int arm, float forward, float height)
        {
            // Dónde queda el hombro con el cuerpo inclinado, y qué tan inclinado va.
            float lean = pose.Turns[BodyPose.Spine].x + pose.Turns[BodyPose.Chest].x;
            float shoulderForward = -Mathf.Sin(lean * Mathf.Deg2Rad) * TorsoLength;
            float down = ShoulderHeight + pose.Hips.y - height;
            float ahead = forward - shoulderForward;
            float distance = Mathf.Clamp(Mathf.Sqrt((down * down) + (ahead * ahead)), 0.12f, UpperArm + Forearm - 0.01f);
            float aim = Mathf.Atan2(ahead, down) * Mathf.Rad2Deg;
            float atShoulder = Mathf.Acos(Mathf.Clamp(((UpperArm * UpperArm) + (distance * distance) - (Forearm * Forearm)) / (2f * UpperArm * distance), -1f, 1f)) * Mathf.Rad2Deg;
            float atElbow = Mathf.Acos(Mathf.Clamp(((UpperArm * UpperArm) + (Forearm * Forearm) - (distance * distance)) / (2f * UpperArm * Forearm), -1f, 1f)) * Mathf.Rad2Deg;
            pose.Turns[arm].x = aim - atShoulder - lean;
            pose.Turns[arm + 1].x = 180f - atElbow;
        }

        // Medidas del cuerpo de 1,70 m (P en tools/blender/gente.py): hombro, brazo y del codo al medio de la mano.
        private const float ShoulderHeight = 1.39f;
        private const float TorsoLength = 0.38f;
        private const float UpperArm = 0.254f;
        private const float Forearm = 0.34f;

        /// <summary>El dedo que toca la pantalla: unos toques y una pausa (de 0 a 1).</summary>
        private static float Tapping(float t) => Mathf.Max(0f, Mathf.Sin(t * 5f)) * Mathf.Clamp01(Mathf.Sin(t * 0.7f) + 0.4f);
    }
}

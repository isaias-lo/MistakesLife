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
        /// <summary>De la articulación de la cadera al asiento, sentado.</summary>
        private const float Buttock = 0.11f;

        /// <summary>Del asiento a la parte de arriba del muslo, donde descansa la mano.</summary>
        private const float ThighTop = 0.175f;

        /// <summary>De la articulación de la rodilla al suelo, arrodillado.</summary>
        private const float Knee = 0.06f;

        private const float LegLength = 0.83f;

        /// <summary>
        /// Llena <paramref name="pose"/> con la postura en el segundo <paramref name="t"/>.
        /// <paramref name="seat"/> es la altura del asiento medida en un cuerpo de 1,70 m, <paramref name="size"/> las medidas de ese cuerpo,
        /// <paramref name="table"/> la de la mesa donde escribe, y <paramref name="look"/> cuántos grados gira la cabeza hacia lo que mira (la tele).
        /// </summary>
        public static void Sample(PersonDoing doing, float t, float seat, float table, float look, BodySize size, BodyPose pose)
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
                    turns[BodyPose.RightArm] = new Vector3(17f, 0f, 4f);
                    turns[BodyPose.RightForearm] = new Vector3(88f + (1.5f * Mathf.Sin(t * 0.9f)), -26f, 0f);
                    turns[BodyPose.LeftArm] = new Vector3(12f, 0f, -2f);
                    turns[BodyPose.LeftForearm] = new Vector3(84f, 34f + (4f * Tapping(t)), 0f);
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
                    Sitting(pose, seat, size);
                    turns[BodyPose.Spine] = new Vector3(6f, look * 0.12f, 0f);
                    turns[BodyPose.Chest].y = look * 0.18f;
                    // Las manos descansan sobre los muslos.
                    Reach(pose, BodyPose.LeftArm, 0.27f, seat + ThighTop, size);
                    Reach(pose, BodyPose.RightArm, 0.25f + (0.01f * Mathf.Sin(t * 0.7f)), seat + ThighTop, size);
                    turns[BodyPose.LeftForearm].y = 14f;
                    turns[BodyPose.RightForearm].y = -14f;
                    turns[BodyPose.Neck] = new Vector3(3f * Mathf.Sin(t * 0.8f), (look * 0.7f) + (4f * Mathf.Sin(t * 0.31f)), 2f * Mathf.Sin(t * 0.43f));
                    break;

                case PersonDoing.Read:
                    Sitting(pose, seat, size);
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
                    Sitting(pose, seat, size);
                    Writing(pose, t, table, size);
                    break;

                case PersonDoing.StudyFloor:
                    Kneeling(pose, table, size);
                    Writing(pose, t, table, size);
                    break;

                case PersonDoing.Play:
                    CrossLegged(pose, size);
                    turns[BodyPose.Spine].x = -10f + (4f * Mathf.Sin(t * 0.8f));
                    turns[BodyPose.Chest].x -= 8f;
                    turns[BodyPose.LeftArm] = new Vector3(34f + (14f * Mathf.Sin(t * 1.7f)), 0f, 6f);
                    turns[BodyPose.LeftForearm] = new Vector3(34f + (12f * Mathf.Sin((t * 1.7f) + 0.6f)), 14f, 0f);
                    turns[BodyPose.RightArm] = new Vector3(36f + (16f * Mathf.Sin((t * 1.3f) + 2f)), 0f, -6f);
                    turns[BodyPose.RightForearm] = new Vector3(34f + (14f * Mathf.Sin((t * 1.3f) + 2.6f)), -14f, 0f);
                    turns[BodyPose.Neck] = new Vector3(-14f, 14f * Mathf.Sin(t * 0.6f), 0f);
                    break;

                case PersonDoing.Rest:
                    // Quien lo pone lo acuesta entero: aquí va derecho, con los brazos al lado y la cabeza que cae a un costado.
                    turns[BodyPose.Chest].x = breath * 1.6f;
                    turns[BodyPose.LeftArm] = new Vector3(2f, 0f, 1f);
                    turns[BodyPose.RightArm] = new Vector3(2f, 0f, -1f);
                    turns[BodyPose.Neck] = new Vector3(4f, 16f + (6f * Mathf.Sin(t * 0.21f)), 0f);
                    break;

                case PersonDoing.Teach:
                    Standing(pose, t);
                    // Un rato muestra la pizarra con la derecha y la mira; después baja el brazo y le habla al curso.
                    float showing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sin(t * 0.42f) * 1.8f) + 0.7f));
                    turns[BodyPose.RightArm] = new Vector3(8f + (showing * 6f), showing * -10f, -5f - (showing * (84f + (4f * Mathf.Sin(t * 1.3f)))));
                    turns[BodyPose.RightForearm] = new Vector3(50f - (showing * 32f), 0f, 0f);
                    turns[BodyPose.LeftArm] = new Vector3(12f, 0f, 2f);
                    turns[BodyPose.LeftForearm] = new Vector3(58f + (12f * Mathf.Sin(t * 2.3f)), 14f + (8f * Mathf.Sin(t * 1.7f)), 0f);
                    turns[BodyPose.Neck] = new Vector3(2f * Mathf.Sin(t * 2.3f), look + (showing * 18f) + (12f * Mathf.Sin(t * 0.5f)), 0f);
                    break;

                case PersonDoing.Listen:
                    Sitting(pose, seat, size);
                    turns[BodyPose.Spine].x = -9f;
                    turns[BodyPose.Chest].x -= 7f;
                    ArmsOnTable(pose, table, size);
                    turns[BodyPose.Neck] = new Vector3(12f + (3f * Mathf.Sin(t * 0.9f)), look + (6f * Mathf.Sin(t * 0.33f)), 5f * Mathf.Sin(t * 0.21f));
                    break;

                case PersonDoing.HandUp:
                    Sitting(pose, seat, size);
                    turns[BodyPose.Spine].z = 3f;
                    ArmsOnTable(pose, table, size);
                    // La mano arriba se mueve apenas, como quien espera que le den la palabra.
                    turns[BodyPose.RightArm] = new Vector3(164f + (3f * Mathf.Sin(t * 1.1f)), 0f, -8f);
                    turns[BodyPose.RightForearm] = new Vector3(14f + (5f * Mathf.Sin(t * 1.9f)), 0f, 0f);
                    turns[BodyPose.Neck] = new Vector3(6f + (2f * Mathf.Sin(t * 0.8f)), look + (4f * Mathf.Sin(t * 0.4f)), 0f);
                    break;

                case PersonDoing.SitTalk:
                    Sitting(pose, seat, size);
                    // Las piernas quedan bajo la mesa: se gira la espalda y la cabeza hacia la otra persona.
                    float telling = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sin(t * 0.6f) * 1.6f) + 0.5f));
                    turns[BodyPose.Spine] = new Vector3(-8f, look * 0.22f, 0f);
                    turns[BodyPose.Chest].y = look * 0.22f;
                    ArmsOnTable(pose, table, size);
                    turns[BodyPose.RightForearm].x += telling * (22f + (12f * Mathf.Sin(t * 2.6f)));
                    turns[BodyPose.Neck] = new Vector3(telling * 3f * Mathf.Sin(t * 2.6f), (look * 0.5f) + (6f * Mathf.Sin(t * 0.45f)), 4f * Mathf.Sin(t * 0.7f));
                    break;

                case PersonDoing.Type:
                    Sitting(pose, seat, size);
                    turns[BodyPose.Spine].x = -4f;
                    turns[BodyPose.Chest].x -= 3f;
                    Reach(pose, BodyPose.LeftArm, 0.42f, table + 0.05f, size);
                    Reach(pose, BodyPose.RightArm, 0.42f, table + 0.05f, size);
                    // Teclea un rato y para a mirar la pantalla.
                    turns[BodyPose.LeftForearm].y = 16f + (3f * Mathf.Sin(t * 1.9f));
                    turns[BodyPose.RightForearm].y = -16f + (3f * Mathf.Sin((t * 1.6f) + 1f));
                    turns[BodyPose.LeftHand].x = 5f * Tapping(t);
                    turns[BodyPose.RightHand].x = 5f * Tapping(t + 0.3f);
                    turns[BodyPose.Neck] = new Vector3(-7f + (3f * Mathf.Sin(t * 0.4f)), 8f * Mathf.Sin(t * 0.29f), 0f);
                    break;

                case PersonDoing.Attend:
                    Standing(pose, t);
                    turns[BodyPose.Spine].x = -4f;
                    turns[BodyPose.Chest].x -= 4f;
                    // La izquierda descansa en el mesón; la derecha va y viene.
                    Reach(pose, BodyPose.LeftArm, 0.34f, table + 0.04f, size);
                    Reach(pose, BodyPose.RightArm, 0.38f + (0.05f * Mathf.Sin(t * 0.9f)), table + 0.08f + (0.03f * Mathf.Sin(t * 1.8f)), size);
                    turns[BodyPose.LeftForearm].y = 10f;
                    turns[BodyPose.RightForearm].y = -8f + (12f * Mathf.Sin(t * 0.6f));
                    turns[BodyPose.Neck] = new Vector3(-10f + (8f * Mathf.Sin(t * 0.45f)), look + (12f * Mathf.Sin(t * 0.31f)), 0f);
                    break;

                case PersonDoing.Arrange:
                    Standing(pose, t);
                    turns[BodyPose.Spine].x = -6f;
                    turns[BodyPose.Chest].x -= 6f;
                    Reach(pose, BodyPose.LeftArm, 0.42f + (0.04f * Mathf.Sin(t * 1.1f)), table + (0.03f * Mathf.Sin(t * 1.4f)), size);
                    Reach(pose, BodyPose.RightArm, 0.42f + (0.04f * Mathf.Sin((t * 1.1f) + 2f)), table + (0.03f * Mathf.Sin((t * 1.4f) + 2f)), size);
                    turns[BodyPose.LeftForearm].y = 6f + (12f * Mathf.Sin(t * 0.8f));
                    turns[BodyPose.RightForearm].y = -6f + (12f * Mathf.Sin(t * 0.8f));
                    turns[BodyPose.Neck] = new Vector3(-16f + (3f * Mathf.Sin(t * 0.7f)), 12f * Mathf.Sin(t * 0.8f), 0f);
                    break;

                case PersonDoing.Check:
                    Standing(pose, t);
                    turns[BodyPose.Chest].x -= 4f;
                    // La izquierda sostiene la tabla; la derecha anota y cada tanto baja.
                    float noting = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sin(t * 0.5f) * 1.8f) + 0.9f));
                    turns[BodyPose.LeftArm] = new Vector3(12f, 0f, 1f);
                    turns[BodyPose.LeftForearm] = new Vector3(90f, 36f, 0f);
                    turns[BodyPose.RightArm] = new Vector3(6f + (noting * 24f), 0f, -3f);
                    turns[BodyPose.RightForearm] = new Vector3(20f + (noting * 68f), noting * (-26f + (3f * Mathf.Sin(t * 5.3f))), 0f);
                    turns[BodyPose.Neck] = new Vector3(-20f + ((1f - noting) * 16f), (1f - noting) * 22f * Mathf.Sin(t * 0.25f), 0f);
                    break;

                case PersonDoing.Tray:
                    Standing(pose, t);
                    // La bandeja sobre la palma derecha, a la altura del pecho, y la otra mano la afirma.
                    turns[BodyPose.RightArm] = new Vector3(14f + (1.5f * breath), 0f, -8f);
                    turns[BodyPose.RightForearm] = new Vector3(82f - (1.5f * breath), -4f, 0f);
                    turns[BodyPose.LeftArm] = new Vector3(8f, 0f, 3f);
                    turns[BodyPose.LeftForearm] = new Vector3(24f + (4f * Mathf.Sin(t * 0.8f)), 4f, 0f);
                    break;

                case PersonDoing.Shovel:
                    // Todo el cuerpo baja y sube con la pala; los brazos casi no cambian, así la pala no se suelta de las manos.
                    float scoop = 0.5f + (0.5f * Mathf.Sin(t * 1.5f));
                    pose.Hips = new Vector3(0f, -0.05f - (0.03f * scoop), 0.05f);
                    turns[BodyPose.LeftThigh].x = 30f;
                    turns[BodyPose.LeftShin].x = -34f;
                    turns[BodyPose.LeftFoot].x = 4f;
                    turns[BodyPose.RightThigh].x = -8f;
                    turns[BodyPose.RightShin].x = -22f;
                    turns[BodyPose.RightFoot].x = 26f;
                    turns[BodyPose.Spine] = new Vector3(-16f - (12f * scoop), 10f - (10f * scoop), 0f);
                    turns[BodyPose.Chest].x -= 10f;
                    turns[BodyPose.RightArm] = new Vector3(20f, 0f, -14f);
                    turns[BodyPose.RightForearm] = new Vector3(78f, -30f, 0f);
                    turns[BodyPose.LeftArm] = new Vector3(38f, 0f, -4f);
                    turns[BodyPose.LeftForearm] = new Vector3(14f, 12f, 0f);
                    turns[BodyPose.Neck].x = -8f + (6f * scoop);
                    break;

                case PersonDoing.Plaster:
                    Standing(pose, t);
                    // La llana sube y baja por el muro.
                    float stroke = Mathf.Sin(t * 1.2f);
                    Reach(pose, BodyPose.RightArm, 0.44f, 1.28f + (0.14f * stroke), size);
                    turns[BodyPose.RightForearm].y = -6f;
                    turns[BodyPose.LeftArm] = new Vector3(10f, 0f, 3f);
                    turns[BodyPose.LeftForearm] = new Vector3(46f, 8f, 0f);
                    turns[BodyPose.Neck] = new Vector3(5f * stroke, -8f, 0f);
                    break;

                case PersonDoing.Walk:
                    Walking(pose, t);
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

        /// <summary>Cuántos pasos dobles por segundo da quien camina, y cuánto abre las piernas (en grados).</summary>
        private const float StridesPerSecond = 0.9f;
        private const float StrideAngle = 22f;

        /// <summary>Lo que avanza por segundo quien camina, en un cuerpo de 1,70 m: lo justo para que el pie apoyado no resbale.</summary>
        public static readonly float WalkSpeed = 4f * LegLength * Mathf.Sin(StrideAngle * Mathf.Deg2Rad) * StridesPerSecond;

        /// <summary>
        /// Caminar: cada pierna va atrás apoyada y vuelve adelante doblando la rodilla; los brazos van al revés que
        /// las piernas y la cadera sube y baja sola, para que el pie apoyado quede siempre en el suelo.
        /// </summary>
        private static void Walking(BodyPose pose, float t)
        {
            Vector3[] turns = pose.Turns;
            float phase = t * StridesPerSecond * 2f * Mathf.PI;
            float left = Stepping(turns, BodyPose.LeftThigh, phase);
            float right = Stepping(turns, BodyPose.RightThigh, phase + Mathf.PI);
            pose.Hips = new Vector3(0.012f * Mathf.Cos(phase), Mathf.Max(left, right) - LegLength, 0f);
            float swing = Mathf.Sin(phase);
            turns[BodyPose.Spine] = new Vector3(-3f, 4f * swing, 0f);
            turns[BodyPose.Chest].y = -7f * swing;
            turns[BodyPose.LeftArm] = new Vector3(2f - (19f * swing), 0f, 1f);
            turns[BodyPose.LeftForearm].x = 20f - (9f * swing);
            turns[BodyPose.RightArm] = new Vector3(2f + (19f * swing), 0f, -1f);
            turns[BodyPose.RightForearm].x = 20f + (9f * swing);
            turns[BodyPose.Neck] = new Vector3(1.5f * Mathf.Sin(phase * 2f), 3f * swing + (7f * Mathf.Sin(t * 0.4f)), 0f);
        }

        /// <summary>Una pierna del paso en ese instante. Devuelve cuánto baja desde la cadera al tobillo.</summary>
        private static float Stepping(Vector3[] turns, int thigh, float phase)
        {
            float forward = StrideAngle * Mathf.Sin(phase);
            // Vuelve por el aire mientras el muslo va hacia adelante: ahí dobla la rodilla.
            float lifted = Mathf.Max(0f, Mathf.Cos(phase));
            float bend = 4f + (48f * lifted * lifted);
            turns[thigh].x = forward + (10f * lifted);
            turns[thigh + 1].x = -bend;
            // El pie apoyado queda plano; el que va en el aire cuelga un poco.
            turns[thigh + 2].x = -(turns[thigh].x - bend) * (1f - (0.55f * lifted));
            float half = LegLength / 2f;
            return (half * Mathf.Cos(turns[thigh].x * Mathf.Deg2Rad)) + (half * Mathf.Cos((turns[thigh].x - bend) * Mathf.Deg2Rad));
        }

        /// <summary>Sentado: los muslos hacia adelante y las piernas colgando hasta el suelo.</summary>
        private static void Sitting(BodyPose pose, float seat, BodySize size)
        {
            Vector3[] turns = pose.Turns;
            pose.Hips = new Vector3(0f, seat + Buttock - size.Hip, 0f);
            turns[BodyPose.LeftThigh] = new Vector3(86f, -6f, 0f);
            turns[BodyPose.RightThigh] = new Vector3(86f, 6f, 0f);
            turns[BodyPose.LeftShin].x = -84f;
            turns[BodyPose.RightShin].x = -84f;
        }

        /// <summary>En el suelo, con las piernas cruzadas.</summary>
        private static void CrossLegged(BodyPose pose, BodySize size)
        {
            Vector3[] turns = pose.Turns;
            pose.Hips = new Vector3(0f, Buttock + 0.02f - size.Hip, 0f);
            turns[BodyPose.LeftThigh] = new Vector3(84f, -42f, 0f);
            turns[BodyPose.RightThigh] = new Vector3(84f, 42f, 0f);
            turns[BodyPose.LeftShin] = new Vector3(-118f, -86f, 0f);
            turns[BodyPose.RightShin] = new Vector3(-122f, 86f, 0f);
        }

        /// <summary>
        /// De rodillas frente a una mesa baja: más parado o más sentado en los talones según la altura de la mesa,
        /// para que los hombros queden sobre el cuaderno (un niño chico sentado en el suelo tendría la mesa en la cara).
        /// </summary>
        private static void Kneeling(BodyPose pose, float table, BodySize size)
        {
            float thigh = size.Hip * 0.45f;
            float hip = Mathf.Clamp(table + 0.30f - (size.Shoulder - size.Hip), Knee + (thigh * 0.45f), Knee + (thigh * 0.98f));
            float forward = Mathf.Acos((hip - Knee) / thigh) * Mathf.Rad2Deg;
            Vector3[] turns = pose.Turns;
            pose.Hips = new Vector3(0f, hip - size.Hip, 0f);
            turns[BodyPose.LeftThigh] = new Vector3(forward, -5f, 0f);
            turns[BodyPose.RightThigh] = new Vector3(forward, 5f, 0f);
            // Las piernas van por el suelo hacia atrás, con el empeine apoyado.
            turns[BodyPose.LeftShin].x = -88f - forward;
            turns[BodyPose.RightShin].x = -88f - forward;
            turns[BodyPose.LeftFoot].x = -72f;
            turns[BodyPose.RightFoot].x = -72f;
        }

        /// <summary>Los dos antebrazos descansan sobre la mesa, uno hacia el otro.</summary>
        private static void ArmsOnTable(BodyPose pose, float table, BodySize size)
        {
            Reach(pose, BodyPose.LeftArm, 0.43f, table + 0.02f, size);
            Reach(pose, BodyPose.RightArm, 0.45f, table + 0.02f, size);
            pose.Turns[BodyPose.LeftForearm].y = 38f;
            pose.Turns[BodyPose.RightForearm].y = -38f;
        }

        /// <summary>Escribir: el cuerpo sobre el cuaderno, las manos en la mesa y la derecha avanzando de a poco.</summary>
        private static void Writing(BodyPose pose, float t, float table, BodySize size)
        {
            Vector3[] turns = pose.Turns;
            float line = Mathf.Sin(t * 0.8f);
            turns[BodyPose.Spine].x = -8f;
            turns[BodyPose.Chest].x -= 8f;
            Reach(pose, BodyPose.LeftArm, 0.34f, table, size);
            Reach(pose, BodyPose.RightArm, 0.36f, table, size);
            turns[BodyPose.LeftForearm].y = 30f;
            turns[BodyPose.RightForearm].y = -22f + (7f * line) + (1.4f * Mathf.Sin(t * 6.1f));
            turns[BodyPose.Neck] = new Vector3(-20f, 5f * line, 0f);
        }

        /// <summary>
        /// Dobla el hombro y el codo para que la mano llegue <paramref name="forward"/> metros adelante
        /// del cuerpo, a la altura <paramref name="height"/> (en un cuerpo de 1,70 m).
        /// </summary>
        private static void Reach(BodyPose pose, int arm, float forward, float height, BodySize size)
        {
            // Dónde queda el hombro con el cuerpo inclinado, y qué tan inclinado va.
            float lean = pose.Turns[BodyPose.Spine].x + pose.Turns[BodyPose.Chest].x;
            float shoulderForward = -Mathf.Sin(lean * Mathf.Deg2Rad) * size.Torso;
            float down = size.Shoulder + pose.Hips.y - height;
            float ahead = forward - shoulderForward;
            float upper = size.UpperArm;
            float lower = size.Forearm + ToPalm;
            float distance = Mathf.Clamp(Mathf.Sqrt((down * down) + (ahead * ahead)), 0.12f, upper + lower - 0.01f);
            float aim = Mathf.Atan2(ahead, down) * Mathf.Rad2Deg;
            float atShoulder = Mathf.Acos(Mathf.Clamp(((upper * upper) + (distance * distance) - (lower * lower)) / (2f * upper * distance), -1f, 1f)) * Mathf.Rad2Deg;
            float atElbow = Mathf.Acos(Mathf.Clamp(((upper * upper) + (lower * lower) - (distance * distance)) / (2f * upper * lower), -1f, 1f)) * Mathf.Rad2Deg;
            pose.Turns[arm].x = aim - atShoulder - lean;
            pose.Turns[arm + 1].x = 180f - atElbow;
        }

        /// <summary>De la muñeca al medio de la palma.</summary>
        private const float ToPalm = 0.07f;

        /// <summary>El dedo que toca la pantalla: unos toques y una pausa (de 0 a 1).</summary>
        private static float Tapping(float t) => Mathf.Max(0f, Mathf.Sin(t * 5f)) * Mathf.Clamp01(Mathf.Sin(t * 0.7f) + 0.4f);
    }
}

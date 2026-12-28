#nullable enable

using System.Collections.Generic;
using System.Globalization;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Pone a la gente de tu casa donde hace lo suyo (D16b): quien cocina, frente a la cocina; quien ve
    /// tele, en el sillón mirándola; quien estudia, en el escritorio o en la mesa baja; el resto, en el
    /// medio de la pieza. Qué hace cada uno lo dice el núcleo (<see cref="HomeMemberView.Activity"/>).
    /// </summary>
    public static class HomePeople
    {
        private const float SofaSeat = 0.40f;
        private const float ChairSeat = 0.45f;
        private const float DeskTop = 0.82f;
        private const float LowTableTop = 0.46f;
        private const float StoveTop = 0.93f;

        /// <summary>La altura de la espalda de quien está acostado, hasta dónde llega su cabeza y el medio de la cama de adulto.</summary>
        private const float BedTop = 0.585f;
        private const float PillowTop = 0.92f;
        private const float AdultBed = 0.3f;

        /// <summary>Lo más que se gira la cabeza sin que se vea forzado.</summary>
        private const float MaxLook = 65f;

        /// <summary>La luz tibia del velador, para que en penumbra se vea la cara de quien está en cama.</summary>
        private static void BedLamp(Transform bed)
        {
            Light lamp = new GameObject("Luz del velador").AddComponent<Light>();
            lamp.transform.SetParent(bed, false);
            lamp.transform.localPosition = new Vector3(1.36f, 1.15f, 0.75f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.78f, 0.52f);
            lamp.range = 3.2f;
            lamp.intensity = 1.1f;
            lamp.shadows = LightShadows.None;
        }

        public static void Build(ShapeKit kit, HomeView home, Anchors anchors)
        {
            IReadOnlyList<HomeMemberView> members = home.Members;
            var center = new List<int>();
            int onSofa = 0;
            int onFloor = 0;
            bool desk = home.PlayerStage == LifeStage.Child || home.PlayerStage == LifeStage.Teen;

            // Primero los que tienen un mueble; después el resto se reparte el medio de la pieza.
            for (int i = 0; i < members.Count; i++)
            {
                HomeMemberView member = members[i];
                switch (member.Activity)
                {
                    case HomeActivity.Cook when home.HasKitchen:
                        Transform stove = anchors["ancla.cocina"];
                        Models.Put(kit, stove, "gente.olla", new Vector3(0.20f, StoveTop, -0.04f), 0f);
                        Person(kit, member, i, stove, new Vector3(0.06f, 0f, -0.55f), 180f, new PersonStance(PersonDoing.Cook));
                        break;

                    case HomeActivity.WatchTv when home.HasSofa && onSofa < 2:
                    case HomeActivity.Read when home.HasSofa && onSofa < 2 && !SofaTaken(members):
                        Transform sofa = anchors["ancla.sillon"];
                        var seat = new Vector3(0.02f, 0f, onSofa == 0 ? 0.42f : -0.42f);
                        onSofa++;
                        bool reads = member.Activity == HomeActivity.Read;
                        float look = reads ? 0f : LookAt(sofa, seat, 90f, anchors["ancla.tele"].position);
                        Person(kit, member, i, sofa, seat, 90f, new PersonStance(reads ? PersonDoing.Read : PersonDoing.WatchTv, SofaSeat, 0f, look));
                        break;

                    case HomeActivity.Study when desk && member.IsPlayer:
                        Transform table = anchors["ancla.escritorio"];
                        Models.Put(kit, table, "mueble.silla", new Vector3(0f, 0f, -0.50f), 180f);
                        Models.Put(kit, table, "gente.cuaderno", new Vector3(0f, 0.80f, -0.12f), 180f);
                        Person(kit, member, i, table, new Vector3(0f, 0f, -0.46f), 180f, new PersonStance(PersonDoing.StudyDesk, ChairSeat, DeskTop));
                        break;

                    case HomeActivity.Study when onFloor < 2:
                        // En el suelo, del otro lado de la mesa baja: así se le ve la cara.
                        Transform low = anchors["ancla.mesa"];
                        float side = onFloor == 0 ? -0.32f : 0.34f;
                        onFloor++;
                        Models.Put(kit, low, "gente.cuaderno", new Vector3(side, 0.44f, 0.27f), 0f);
                        Person(kit, member, i, low, new Vector3(side, 0f, 0.60f), 0f, new PersonStance(PersonDoing.StudyFloor, 0f, LowTableTop));
                        break;

                    case HomeActivity.Rest when home.PlayerStage != LifeStage.Baby:
                        // En cama, boca arriba y con la cabeza en la almohada; la frazada le llega al pecho.
                        Transform bed = anchors["ancla.cama"];
                        float across = desk ? 0f : AdultBed;
                        Models.Put(kit, bed, "gente.frazada", new Vector3(across, 0f, 0f), 0f);
                        Person(kit, member, i, bed, new Vector3(across, BedTop, PillowTop - (float)member.Height), Quaternion.Euler(90f, 0f, 0f), new PersonStance(PersonDoing.Rest));
                        BedLamp(bed);
                        break;

                    default:
                        center.Add(i);
                        break;
                }
            }

            InTheMiddle(kit, members, center, anchors["ancla.gente"]);
        }

        /// <summary>Si el sillón se llena con quienes ven tele: entonces quien lee va a una silla.</summary>
        private static bool SofaTaken(IReadOnlyList<HomeMemberView> members)
        {
            int watching = 0;
            foreach (HomeMemberView member in members)
            {
                watching += member.Activity == HomeActivity.WatchTv ? 1 : 0;
            }

            return watching >= 2;
        }

        /// <summary>Los que están en el medio de la pieza, en zigzag para que ninguno tape a otro; quien conversa mira al más cercano.</summary>
        private static void InTheMiddle(ShapeKit kit, IReadOnlyList<HomeMemberView> members, List<int> center, Transform anchor)
        {
            // Quien juega en el suelo va donde el tabique no lo tapa: al medio, o a la izquierda si son dos.
            int playing = center.FindIndex(i => members[i].Activity == HomeActivity.Play);
            if (playing >= 0)
            {
                int who = center[playing];
                center.RemoveAt(playing);
                center.Insert(center.Count >= 2 ? 1 : 0, who);
            }

            var spots = new Vector3[center.Count];
            // De a tres o más, un poco a la izquierda: a la derecha empieza el tabique de los dormitorios.
            float shift = center.Count > 2 ? -0.15f : 0f;
            for (int k = 0; k < center.Count; k++)
            {
                spots[k] = new Vector3(((k - ((center.Count - 1) / 2f)) * Spacing) + shift, 0f, k % 2 == 0 ? -0.9f : 0f);
            }

            for (int k = 0; k < center.Count; k++)
            {
                HomeMemberView member = members[center[k]];
                float turn = FaceCamera;
                PersonStance stance;
                switch (member.Activity)
                {
                    case HomeActivity.Talk:
                        // El cuerpo queda a medias entre la cámara y la otra persona; la cabeza la mira.
                        float toward = 0f;
                        if (center.Count > 1)
                        {
                            Vector3 other = spots[k == 0 ? 1 : k - 1];
                            toward = Mathf.Clamp(Mathf.DeltaAngle(turn, Facing(other - spots[k])), -110f, 110f);
                        }

                        turn += toward * 0.55f;
                        stance = new PersonStance(PersonDoing.Talk, look: toward * 0.3f);
                        break;

                    case HomeActivity.Phone:
                        stance = new PersonStance(PersonDoing.Phone);
                        break;

                    case HomeActivity.Read:
                        Models.Put(kit, anchor, "mueble.silla", spots[k] + Turned(turn, new Vector3(0f, 0f, 0.03f)), turn);
                        stance = new PersonStance(PersonDoing.Read, ChairSeat);
                        break;

                    case HomeActivity.Play:
                        Models.Put(kit, anchor, "gente.cubos", spots[k] + Turned(turn, new Vector3(0f, 0f, -0.42f)), turn);
                        stance = new PersonStance(PersonDoing.Play);
                        break;

                    default:
                        stance = PersonStance.Standing;
                        break;
                }

                Person(kit, member, center[k], anchor, spots[k], turn, stance);
            }
        }

        /// <summary>Cuánto se separan los que están en el medio.</summary>
        private const float Spacing = 0.78f;

        /// <summary>El giro con que una persona mira a la cámara de la pieza (el mismo de siempre).</summary>
        private const float FaceCamera = -30f;

        private static Vector3 Turned(float turn, Vector3 offset) => Quaternion.Euler(0f, turn, 0f) * offset;

        /// <summary>El giro con que una persona (que mira hacia -z) queda mirando en esa dirección.</summary>
        private static float Facing(Vector3 direction) => Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;

        /// <summary>Cuánto gira la cabeza quien está en <paramref name="spot"/> para mirar un punto de la casa.</summary>
        private static float LookAt(Transform anchor, Vector3 spot, float turn, Vector3 target)
        {
            Vector3 direction = anchor.InverseTransformPoint(target) - spot;
            return Mathf.Clamp(Mathf.DeltaAngle(turn, Facing(direction)), -MaxLook, MaxLook);
        }

        /// <summary>
        /// La persona dentro de "familia.&lt;id&gt;", para poder tocarla y destacarla cuando un momento pasa con ella.
        /// </summary>
        private static void Person(ShapeKit kit, HomeMemberView member, int index, Transform anchor, Vector3 at, float turn, PersonStance stance) =>
            Person(kit, member, index, anchor, at, Quaternion.Euler(0f, turn, 0f), stance);

        private static void Person(ShapeKit kit, HomeMemberView member, int index, Transform anchor, Vector3 at, Quaternion turn, PersonStance stance)
        {
            var holder = new GameObject(RoomBuilder.FamilyPrefix + member.Id.ToString(CultureInfo.InvariantCulture));
            holder.transform.SetParent(anchor, false);
            Transform previous = kit.Parent;
            kit.Parent = holder.transform;
            try
            {
                RoomBuilder.Person(kit, member, at, index, turn, stance);
            }
            finally
            {
                kit.Parent = previous;
            }
        }
    }
}

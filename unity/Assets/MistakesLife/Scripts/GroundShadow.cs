#nullable enable

using System;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La sombra de contacto (D16b-3): una mancha suave en el piso bajo cada mueble y cada persona de la
    /// casa, para que se vean apoyados y no flotando. La sombra del sol es otra: la calcula Unity.
    /// </summary>
    public static class GroundShadow
    {
        /// <summary>Lo que empieza más arriba que esto (la tele, un cuadro) no toca el piso y no lleva sombra.</summary>
        private const float TouchesFloor = 0.12f;

        /// <summary>Un poco sobre el piso, para que no se mezcle con él.</summary>
        private const float Height = 0.006f;

        /// <summary>Cuánto se sale la sombra del borde del mueble, en metros.</summary>
        private const float Spread = 0.14f;

        /// <summary>El ancho de la sombra de una persona, en metros.</summary>
        private const float PersonWidth = 0.62f;

        /// <summary>
        /// Pone las sombras de la pieza. <paramref name="first"/> es el primer hijo de esta vez: los de
        /// antes pueden seguir ahí hasta el final del cuadro, porque Unity los borra después.
        /// </summary>
        public static void Build(ShapeKit kit, Transform room, int first)
        {
            Shader? shader = Resources.Load<Shader>("Shaders/SombraDePiso");
            if (shader == null || !RoomBuilder.Measure(room, "Piso", out Bounds floor))
            {
                return;
            }

            int last = room.childCount;
            var holder = new GameObject("Sombras de contacto").transform;
            holder.SetParent(room, false);

            var underFurniture = new Material(shader);
            underFurniture.SetFloat("_Strength", 0.38f);
            underFurniture.SetFloat("_Soft", 0.35f);
            kit.Track(underFurniture);

            var underPeople = new Material(shader);
            underPeople.SetFloat("_Strength", 0.42f);
            underPeople.SetFloat("_Soft", 1f);
            kit.Track(underPeople);

            for (int i = first; i < last; i++)
            {
                Look(kit, room, holder, room.GetChild(i), floor, underFurniture, underPeople);
            }
        }

        /// <summary>Busca muebles y personas hacia adentro; al encontrar uno no sigue con sus partes.</summary>
        private static void Look(ShapeKit kit, Transform room, Transform holder, Transform item, Bounds floor, Material furniture, Material people)
        {
            if (item.name.StartsWith(RoomBuilder.FamilyPrefix, StringComparison.Ordinal))
            {
                if (RoomBuilder.Measure(room, item, string.Empty, out Bounds body))
                {
                    Add(kit, holder, floor, body.center, PersonWidth, PersonWidth, people);
                }

                return;
            }

            if (item.name.StartsWith("mueble.", StringComparison.Ordinal))
            {
                if (RoomBuilder.Measure(room, item, string.Empty, out Bounds size) && size.min.y < TouchesFloor)
                {
                    Add(kit, holder, floor, size.center, size.size.x + (Spread * 2f), size.size.z + (Spread * 2f), furniture);
                }

                return;
            }

            for (int i = 0; i < item.childCount; i++)
            {
                Look(kit, room, holder, item.GetChild(i), floor, furniture, people);
            }
        }

        private static void Add(ShapeKit kit, Transform holder, Bounds floor, Vector3 center, float width, float depth, Material material)
        {
            // Se corta en el borde del piso: si no, junto a un muro escondido la sombra se veía sobre el cielo.
            float left = Mathf.Max(center.x - (width / 2f), floor.min.x);
            float right = Mathf.Min(center.x + (width / 2f), floor.max.x);
            float front = Mathf.Max(center.z - (depth / 2f), floor.min.z);
            float back = Mathf.Min(center.z + (depth / 2f), floor.max.z);
            if (right <= left || back <= front)
            {
                return;
            }

            Transform previous = kit.Parent;
            kit.Parent = holder;
            GameObject shadow = kit.Shape(PrimitiveType.Quad, "Sombra", new Vector3((left + right) / 2f, Height, (front + back) / 2f), new Vector3(right - left, back - front, 1f), material);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Renderer renderer = shadow.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            kit.Parent = previous;
        }
    }
}

#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Un modelo por id (docs/archivo/diseno-app.md, sección 7). Para cada objeto de la maqueta
    /// (un mueble como "mueble.mesa" o un objeto de escena como "escena.casa.diploma")
    /// se busca primero un modelo en Resources/Modelos/&lt;id&gt;.prefab. Si existe, se usa ese;
    /// si no, se dibuja la forma simple de reserva. Así se cambia cómo se ve un objeto
    /// arrastrando un modelo con ese nombre, sin tocar código.
    /// </summary>
    public static class Models
    {
        /// <summary>Modelos ya buscados (también los que no existen, para no buscarlos de nuevo).</summary>
        private static readonly Dictionary<string, GameObject?> Found = new Dictionary<string, GameObject?>();

        /// <summary>
        /// Pone el objeto <paramref name="id"/> en el ancla. Si no hay modelo, <paramref name="fallback"/>
        /// dibuja la forma simple con <paramref name="kit"/>, en posiciones medidas desde el ancla.
        /// <paramref name="modelId"/> sirve cuando el objeto se toca con un id común (la pizarra)
        /// pero se ve distinto según el lugar ("sala.pizarra" o "aula.pizarra").
        /// </summary>
        public static GameObject Place(ShapeKit kit, Transform anchor, string id, Action<ShapeKit> fallback, string? modelId = null)
        {
            var holder = new GameObject(id);
            holder.transform.SetParent(anchor, false);

            GameObject? model = Find(modelId ?? id);
            if (model != null)
            {
                GameObject copy = Object.Instantiate(model, holder.transform, false);
                copy.name = id + " (modelo)";
                Surfaces.Dress(copy);
                return holder;
            }

            Transform previous = kit.Parent;
            kit.Parent = holder.transform;
            try
            {
                fallback(kit);
            }
            finally
            {
                kit.Parent = previous;
            }

            return holder;
        }

        /// <summary>Pone algo que se usa (la olla, la silla, el cuaderno) junto a un ancla. Si falta su modelo, no va: no hay forma simple de reserva.</summary>
        public static void Put(ShapeKit kit, Transform anchor, string id, Vector3 at, float turn)
        {
            if (Find(id) == null)
            {
                return;
            }

            GameObject thing = Place(kit, anchor, id, _ => { });
            thing.transform.localPosition = at;
            thing.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        }

        /// <summary>
        /// Pinta un modelo ya puesto: los materiales que se llaman "pintura_..." (el muro de una casa,
        /// la carrocería de un auto) toman <paramref name="color"/>. Así un solo modelo de Blender sirve
        /// para casas y autos de distintos colores. Si se dibujó la forma simple, no cambia nada.
        /// </summary>
        public static void Paint(GameObject placed, Color color)
        {
            foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>())
            {
                foreach (Material material in renderer.materials)
                {
                    if (material.name.StartsWith("pintura", StringComparison.OrdinalIgnoreCase))
                    {
                        material.color = color;
                    }
                }
            }
        }

        /// <summary>El modelo del id, o null si nadie lo ha hecho todavía.</summary>
        public static GameObject? Find(string id)
        {
            if (!Found.TryGetValue(id, out GameObject? model))
            {
                model = Resources.Load<GameObject>("Modelos/" + id);
                Found[id] = model;
            }

            return model;
        }
    }
}

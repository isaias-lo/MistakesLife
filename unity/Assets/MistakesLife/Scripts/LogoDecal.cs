#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El logo de una app pegado en un objeto del mundo 3D (idea 9 de los logos, aprobada por Isaias el
    /// 07-12-2026: "lo que se puede ver, se ve en 3D"): el logo de tu banco impreso en tus tarjetas, el de
    /// Mercado en la pantalla de la junta. Es el mismo logo del celular (cuadro redondeado con su símbolo,
    /// <see cref="AppLogos"/>), dibujado con dos láminas finísimas, sin modelos ni texturas nuevas.
    /// </summary>
    public static class LogoDecal
    {
        /// <summary>Cuánto se separa cada lámina de la superficie (metros), para que no parpadee con ella.</summary>
        private const float Lift = 0.0004f;

        /// <summary>
        /// Pone el logo <paramref name="logoId"/> ("banco.chile.tapp") de <paramref name="size"/> metros
        /// de lado, en <paramref name="position"/> (medidas locales de <paramref name="parent"/>), girado
        /// con <paramref name="rotation"/> (<see cref="OnTable"/> si está sobre una mesa; sin girar mira a
        /// la cámara). No hace nada si ese logo no existe.
        /// </summary>
        public static GameObject? Place(Transform parent, string? logoId, Vector3 position, Quaternion rotation, float size)
        {
            if (string.IsNullOrEmpty(logoId) || !AppLogos.Has(logoId!))
            {
                return null;
            }

            var decal = new GameObject("Logo " + logoId);
            decal.transform.SetParent(parent, false);
            decal.transform.localPosition = position;
            decal.transform.localRotation = rotation;

            // El cuadro redondeado: el mismo sprite de las piezas de la interfaz, con esquinas del 22 %
            // del lado como en el celular. Sus esquinas miden fijo, así que se arma grande y se achica.
            Sprite rounded = UiFactory.Rounded;
            float corner = rounded.border.x / rounded.pixelsPerUnit;
            float tileSize = corner / CornerShare;
            SpriteRenderer tile = Layer(decal.transform, "Cuadro", rounded, Theme.AppLogoTile(logoId!), Lift, 0);
            tile.drawMode = SpriteDrawMode.Sliced;
            tile.size = new Vector2(tileSize, tileSize);
            tile.transform.localScale = Vector3.one * (size / tileSize);

            Sprite? symbol = Icons.Get("logo." + logoId);
            if (symbol != null)
            {
                float symbolSize = symbol.rect.width / symbol.pixelsPerUnit;
                SpriteRenderer ink = Layer(decal.transform, "Símbolo", symbol, Theme.AppLogoInk(logoId!), Lift * 2f, 1);
                ink.transform.localScale = Vector3.one * (size / symbolSize);
            }

            return decal;
        }

        /// <summary>Lo que miden las esquinas del cuadro respecto de su lado (regla común de los logos: 22 %).</summary>
        private const float CornerShare = 0.22f;

        /// <summary>
        /// La rotación de un logo impreso sobre algo que está en la mesa, girado <paramref name="yaw"/> grados
        /// como el objeto: mira hacia arriba y se lee desde el borde de la mesa que da a la cámara.
        /// </summary>
        public static Quaternion OnTable(float yaw) => Quaternion.Euler(90f, yaw + 180f, 0f);

        private static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, Color color, float lift, int order)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, false);
            // Las láminas se apilan hacia donde mira el logo (su -z local, el frente de un sprite).
            layer.transform.localPosition = new Vector3(0f, 0f, -lift);
            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }
    }
}

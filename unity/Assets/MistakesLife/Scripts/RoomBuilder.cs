#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Arma la pieza de la casa: muros y piso según el nivel del hogar, los muebles en sus
    /// anclas (<see cref="Anchors"/>) y una figura por persona. Cada mueble tiene un id
    /// ("mueble.mesa"...) y se puede reemplazar por un modelo (<see cref="Models"/>).
    /// </summary>
    public static class RoomBuilder
    {
        /// <summary>Nombre del lugar: las anclas editables van en Resources/Lugares/pieza.prefab.</summary>
        public const string Place = "pieza";

        /// <summary>Ids de lo que se puede arrendar (economia.vivienda en los paquetes de país).</summary>
        public const string RentedRoom = "vivienda.pieza";
        public const string RentedFlat = "vivienda.departamento";
        public const string RentedHouse = "vivienda.casa";

        /// <summary>El ancho de la pieza en la casa de la familia crece con el nivel del hogar (de 6 a 10 metros).</summary>
        public static float Width(int level) => 6f + (level / 25f);

        /// <summary>
        /// El ancho de lo que se ve: en la casa de la familia, según el nivel del hogar; si
        /// arrienda, según lo que arrendó (la pieza es lo más chico, la casa lo más amplio).
        /// </summary>
        public static float Width(HomeView home) => home.HousingTypeId switch
        {
            RentedRoom => 6f,
            RentedFlat => 7f,
            RentedHouse => 9f,
            _ => Width(home.HouseholdLevel),
        };

        private const float Depth = 5f;

        /// <summary>
        /// Dónde va cada cosa si nadie movió las anclas. Las del muro lateral y la ventana
        /// dependen del ancho de la pieza; las demás son fijas.
        /// </summary>
        public static IReadOnlyDictionary<string, Vector3> DefaultAnchors(int level) => DefaultAnchors(Width(level));

        /// <summary>Las anclas de siempre para una pieza de ese ancho.</summary>
        public static IReadOnlyDictionary<string, Vector3> DefaultAnchors(float width)
        {
            return new Dictionary<string, Vector3>
            {
                ["ancla.cama"] = new Vector3(-2.4f, 0f, 1.4f),
                ["ancla.escritorio"] = new Vector3(-0.8f, 0f, 2.1f),
                ["ancla.mesa"] = new Vector3(1.6f, 0f, 0.9f),
                ["ancla.sillon"] = new Vector3(2.6f, 0f, -0.4f),
                ["ancla.tele"] = new Vector3(0.4f, 0.9f, 2.35f),
                ["ancla.planta"] = new Vector3(2.8f, 0f, 2.0f),
                ["ancla.alfombra"] = new Vector3(0.6f, 0f, -0.6f),
                ["ancla.cuadro_izquierda"] = new Vector3(-1.0f, 1.85f, 2.44f),
                ["ancla.cuadro_derecha"] = new Vector3(0.4f, 1.95f, 2.44f),
                ["ancla.ventana"] = new Vector3(width / 4f, 0f, Depth / 2f),
                ["ancla.muro_lateral"] = new Vector3(-width / 2f, 0f, -0.2f),
                ["ancla.puerta"] = new Vector3(-width / 2f, 0f, -Depth / 4f),
                ["ancla.mochila"] = new Vector3(-1.45f, 0f, 0.3f),
                ["ancla.piso"] = new Vector3(0f, 0f, -1.6f),
                ["ancla.mecedora"] = new Vector3(2.6f, 0f, -1.7f),
                // Cocina americana contra el muro del fondo, entre la cama y la tele (departamento y casa).
                ["ancla.cocina"] = new Vector3(-0.75f, 0f, 2.15f),
                // Ropero de la pieza arrendada, en el rincón donde otras casas tienen la planta.
                ["ancla.ropero"] = new Vector3(2.5f, 0f, 1.95f),
                // Dónde se para la familia (el centro de la fila en zigzag de BuildPeople).
                ["ancla.gente"] = Vector3.zero,
            };
        }

        /// <summary>
        /// Crea las anclas de la pieza: las del interior de la vivienda que arrienda si tiene modelo
        /// (D7a-5e), o las de siempre (o las movidas en el editor).
        /// </summary>
        public static Anchors CreateAnchors(Transform room, HomeView home) =>
            Anchors.Create(room, Place, DefaultAnchors(Width(home)), Interior(home));

        /// <summary>Cómo empieza el id del interior de una vivienda: "interior.depto_block".</summary>
        public const string InteriorPrefix = "interior.";

        /// <summary>
        /// El interior hecho en Blender de la vivienda con aviso que arrienda el jugador
        /// (tools/blender/interiores.py), o null si vive con su familia o no hay modelo.
        /// </summary>
        public static GameObject? Interior(HomeView home)
        {
            const string Dwelling = "vivienda.";
            string? id = home.DwellingId;
            if (id == null || !id.StartsWith(Dwelling, System.StringComparison.Ordinal))
            {
                return null;
            }

            return Models.Find(InteriorPrefix + id.Substring(Dwelling.Length));
        }

        /// <summary>
        /// Cómo encuadrar la pieza: con el interior de una vivienda, el centro de sus pisos (también
        /// el de la terraza, el patio o el segundo piso) y cuánto alejar la cámara para que quepa
        /// entera. La pieza de siempre no se mueve ni se aleja.
        /// </summary>
        public static (Vector3 Shift, float Zoom) Frame(Transform room, HomeView home)
        {
            if (Interior(home) == null)
            {
                return (Vector3.zero, 1f);
            }

            if (!Measure(room, "Piso", out Bounds floors))
            {
                return (Vector3.zero, 1f);
            }

            // Lo que cabía antes: una pieza de 7,5 × 5,5 m. Lo que sobra aleja la cámara (hasta el doble).
            float upstairs = Mathf.Max(0f, floors.max.y - 0.2f);
            float zoom = Mathf.Clamp(Mathf.Max(floors.size.x / 7.5f, floors.size.z / 5.5f, 1f + (upstairs / 5f)), 1f, 2f);
            return (new Vector3(floors.center.x, upstairs / 2f, floors.center.z), zoom);
        }

        /// <summary>
        /// Lo que ocupan, medido desde <paramref name="room"/>, las formas de su interior cuyo nombre empieza
        /// así (con un nombre vacío, todas). Falso si no hay ninguna.
        /// </summary>
        public static bool Measure(Transform room, string prefix, out Bounds bounds) => Measure(room, room, prefix, out bounds);

        /// <summary>Lo mismo, solo para las formas dentro de <paramref name="item"/>.</summary>
        public static bool Measure(Transform room, Transform item, string prefix, out Bounds bounds)
        {
            // Con las mallas y no con los Renderer: la pieza puede estar escondida (se ve otra vista).
            bounds = default;
            bool any = false;
            foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>(true))
            {
                Add(room, filter.transform, filter.sharedMesh, prefix, ref bounds, ref any);
            }

            foreach (SkinnedMeshRenderer body in item.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Add(room, body.transform, body.sharedMesh, prefix, ref bounds, ref any);
            }

            return any;
        }

        private static void Add(Transform room, Transform shape, Mesh? mesh, string prefix, ref Bounds bounds, ref bool any)
        {
            if (mesh == null || !shape.name.StartsWith(prefix, System.StringComparison.Ordinal))
            {
                return;
            }

            Vector3 min = mesh.bounds.min;
            Vector3 max = mesh.bounds.max;
            for (int corner = 0; corner < 8; corner++)
            {
                var local = new Vector3((corner & 1) == 0 ? min.x : max.x, (corner & 2) == 0 ? min.y : max.y, (corner & 4) == 0 ? min.z : max.z);
                Vector3 point = room.InverseTransformPoint(shape.TransformPoint(local));
                if (any)
                {
                    bounds.Encapsulate(point);
                }
                else
                {
                    bounds = new Bounds(point, Vector3.zero);
                    any = true;
                }
            }
        }

        /// <summary>Lo que trae el interior de Blender que no es de la casa: el comedor con sus sillas (es del dueño).</summary>
        private static readonly string[] Movable = { "Cubierta del comedor", "Pata del comedor", "Asiento", "Respaldo", "Pata de silla" };

        /// <summary>
        /// Vacía el interior para mostrarlo en venta (D7b-1b): esconde los muebles que trae el modelo
        /// (el comedor), y deja lo que se queda con la casa (cocina, baño, closets, ventanas).
        /// </summary>
        public static void EmptyForSale(Transform root)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (string name in Movable)
                {
                    if (item.name.StartsWith(name, System.StringComparison.Ordinal))
                    {
                        item.gameObject.SetActive(false);
                        break;
                    }
                }
            }
        }

        public static void BuildRoom(ShapeKit kit, HomeView home, Anchors anchors)
        {
            GameObject? interior = Interior(home);
            if (interior != null)
            {
                // La vivienda por dentro, con sus muros, ventanas, puerta, cocina y baño: los
                // muebles que cambian con la vida (cama, mesa, sillón...) van en sus anclas.
                GameObject copy = Object.Instantiate(interior, kit.Parent, false);
                copy.name = InteriorPrefix + "modelo";
                Surfaces.Dress(copy);
                return;
            }

            int level = home.HouseholdLevel;
            float width = Width(home);
            (Color floor, Color wall) = Colors(home);

            kit.Box("Piso", new Vector3(0f, -0.05f, 0f), new Vector3(width, 0.1f, Depth), floor);
            kit.Box("Muro del fondo", new Vector3(0f, 1.3f, (Depth / 2f) + 0.05f), new Vector3(width, 2.6f, 0.1f), wall);
            kit.Box("Muro lateral", new Vector3((-width / 2f) - 0.05f, 1.3f, 0f), new Vector3(0.1f, 2.6f, Depth + 0.2f), wall * 0.92f);

            Models.Place(kit, anchors["ancla.ventana"], "mueble.ventana", k =>
                k.Box("Ventana", new Vector3(0f, 1.6f, -0.01f), new Vector3(1.4f, 0.9f, 0.04f), new Color(0.62f, 0.80f, 0.92f)));
            Models.Place(kit, anchors["ancla.puerta"], "mueble.puerta", k =>
                k.Box("Puerta", new Vector3(0.01f, 1.0f, 0f), new Vector3(0.04f, 2.0f, 0.9f), Palette.DarkWood));

            if (home.HousingTypeId == RentedHouse || (home.HousingTypeId == null && level >= 50))
            {
                Models.Place(kit, anchors["ancla.alfombra"], "mueble.alfombra", k =>
                    k.Box("Alfombra", new Vector3(0f, 0.01f, 0f), new Vector3(2.4f, 0.02f, 1.6f), new Color(0.70f, 0.42f, 0.36f)));
            }
        }

        /// <summary>
        /// Piso y muros: en la casa de la familia según el nivel del hogar; la pieza arrendada
        /// con muro gastado y piso flotante gris, el departamento blanco con piso claro y la casa
        /// arrendada con muros cálidos y piso de madera.
        /// </summary>
        private static (Color floor, Color wall) Colors(HomeView home)
        {
            switch (home.HousingTypeId)
            {
                case RentedRoom:
                    return (new Color(0.58f, 0.58f, 0.57f), new Color(0.80f, 0.74f, 0.66f));
                case RentedFlat:
                    return (new Color(0.76f, 0.66f, 0.52f), new Color(0.92f, 0.91f, 0.87f));
                case RentedHouse:
                    return (new Color(0.62f, 0.46f, 0.31f), new Color(0.90f, 0.82f, 0.66f));
            }

            int level = home.HouseholdLevel;
            Color floor = level < 35 ? new Color(0.62f, 0.62f, 0.60f) : new Color(0.66f, 0.50f, 0.34f);
            Color wall = level < 35 ? new Color(0.86f, 0.74f, 0.60f) : level < 65 ? new Color(0.86f, 0.80f, 0.68f) : new Color(0.90f, 0.88f, 0.82f);
            return (floor, wall);
        }

        public static void BuildFurniture(ShapeKit kit, HomeView home, Anchors anchors)
        {
            int level = home.HouseholdLevel;
            Transform bed = anchors["ancla.cama"];

            // Rincón del jugador según su etapa.
            switch (home.PlayerStage)
            {
                case LifeStage.Baby:
                    Models.Place(kit, bed, "mueble.cuna", k =>
                    {
                        k.Box("Cuna", new Vector3(0f, 0.35f, 0.2f), new Vector3(1.0f, 0.7f, 0.6f), new Color(0.95f, 0.92f, 0.85f));
                        k.Box("Colchon de la cuna", new Vector3(0f, 0.55f, 0.2f), new Vector3(0.9f, 0.1f, 0.5f), new Color(0.75f, 0.85f, 0.95f));
                    });
                    break;
                case LifeStage.Child:
                case LifeStage.Teen:
                    Models.Place(kit, bed, "mueble.cama", k =>
                        k.Box("Cama", new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 1.9f), new Color(0.40f, 0.55f, 0.75f)));
                    Models.Place(kit, anchors["ancla.escritorio"], "mueble.escritorio", k =>
                        k.Box("Escritorio", new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.6f), Palette.Wood));
                    break;
                default:
                    // De adulto, otro adulto en la casa es la pareja: cama de dos plazas.
                    bool couple = false;
                    foreach (HomeMemberView member in home.Members)
                    {
                        couple |= !member.IsPlayer && member.Stage >= LifeStage.Adult;
                    }

                    Models.Place(kit, bed, couple ? "mueble.cama_doble" : "mueble.cama_adulto", k =>
                        k.Box("Cama", new Vector3(0.3f, 0.25f, 0f), new Vector3(couple ? 1.6f : 0.9f, 0.5f, 1.9f), new Color(0.55f, 0.45f, 0.62f)));
                    break;
            }

            // Comedor: siempre hay una mesa.
            Models.Place(kit, anchors["ancla.mesa"], "mueble.mesa", k =>
            {
                k.Box("Mesa", new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.08f, 0.9f), Palette.Wood);
                k.Box("Pata de la mesa", new Vector3(0f, 0.2f, 0f), new Vector3(0.12f, 0.4f, 0.12f), Palette.DarkWood);
            });

            string? rented = home.HousingTypeId;
            bool sofa = home.HasSofa;
            bool tv = home.HasTv;
            bool plant = rented == RentedHouse || (rented == null && level >= 60);

            if (sofa)
            {
                // A un costado, a lo largo: delante de la familia tapaba medio cuerpo a la cámara.
                Models.Place(kit, anchors["ancla.sillon"], "mueble.sillon", k =>
                    k.Box("Sillon", new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.6f, 1.6f), new Color(0.35f, 0.45f, 0.40f)));
            }

            if (tv)
            {
                Models.Place(kit, anchors["ancla.tele"], "mueble.tele", k =>
                    k.Box("Tele", Vector3.zero, new Vector3(1.2f, 0.7f, 0.06f), Palette.Screen));
            }

            if (plant)
            {
                Models.Place(kit, anchors["ancla.planta"], "mueble.planta", k =>
                {
                    k.Box("Macetero", new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.5f, 0.4f), new Color(0.60f, 0.38f, 0.26f));
                    k.Ball("Planta", new Vector3(0f, 0.8f, 0f), 0.7f, new Color(0.30f, 0.55f, 0.30f));
                });
            }

            if (home.HasKitchen)
            {
                // La cocina a gas: la tuya si vives por tu cuenta, o la de tu familia (su casa tenía ahí un hueco).
                Models.Place(kit, anchors["ancla.cocina"], "mueble.cocina", k =>
                {
                    k.Box("Mueble de cocina", new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.55f), new Color(0.88f, 0.88f, 0.86f));
                    k.Box("Cubierta de la cocina", new Vector3(0f, 0.91f, 0f), new Vector3(0.94f, 0.04f, 0.58f), new Color(0.32f, 0.32f, 0.34f));
                    k.Shape(PrimitiveType.Cylinder, "Quemador", new Vector3(-0.2f, 0.935f, 0f), new Vector3(0.18f, 0.01f, 0.18f), Palette.Screen);
                    k.Shape(PrimitiveType.Cylinder, "Quemador", new Vector3(0.2f, 0.935f, 0f), new Vector3(0.18f, 0.01f, 0.18f), Palette.Screen);
                });
            }

            if (rented == RentedRoom)
            {
                // La pieza arrendada: lo tuyo cabe en un ropero.
                Models.Place(kit, anchors["ancla.ropero"], "mueble.ropero", k =>
                {
                    k.Box("Ropero", new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 1.8f, 0.5f), Palette.Wood);
                    k.Box("Puerta del ropero", new Vector3(0f, 0.9f, -0.26f), new Vector3(0.02f, 1.7f, 0.02f), Palette.DarkWood);
                });
            }
        }

        public static void BuildPeople(ShapeKit kit, IReadOnlyList<HomeMemberView> members) =>
            BuildPeople(kit, members, Vector3.zero);

        /// <summary>Igual, con la familia parada alrededor de <paramref name="center"/> (el ancla.gente del interior).</summary>
        public static void BuildPeople(ShapeKit kit, IReadOnlyList<HomeMemberView> members, Vector3 center)
        {
            // En zigzag (una fila adelante y otra atrás) para que, vistos en diagonal
            // desde la cámara, nadie quede tapando a otro.
            float spacing = 1.0f;
            float start = -((members.Count - 1) * spacing) / 2f;
            for (int i = 0; i < members.Count; i++)
            {
                HomeMemberView member = members[i];
                float z = i % 2 == 0 ? -0.9f : 0.0f;
                Vector3 position = center + new Vector3(start + (i * spacing), 0f, z);

                // Cada persona de la casa va dentro de "familia.<id>", para que la escena pueda
                // destacarla cuando un momento pasa con ella (D5c3). No se toca: la casa se toca por sus cosas.
                var holder = new GameObject(FamilyPrefix + member.Id);
                holder.transform.SetParent(kit.Parent, false);
                Transform previous = kit.Parent;
                kit.Parent = holder.transform;
                try
                {
                    Person(kit, member, position, i);
                }
                finally
                {
                    kit.Parent = previous;
                }
            }
        }

        /// <summary>Cómo empieza el nombre del objeto de una persona de la casa: "familia.1234".</summary>
        public const string FamilyPrefix = "familia.";

        /// <summary>
        /// Una figura estilo juguete de madera (docs/archivo/diseno-app.md, sección 4): cuerpo de una
        /// pieza, cabeza redonda con la cara pintada (ojos de punto, mejillas y una boca que
        /// sonríe, queda seria o se pone triste según su felicidad), pelo como casco y, en la
        /// vejez, pelo gris, lentes y, desde los 80, bastón. El jugador va de amarillo y, si
        /// <paramref name="markerSize"/> es mayor que 0, con un círculo a sus pies y una bolita
        /// sobre la cabeza.
        /// </summary>
        public static void Person(ShapeKit kit, HomeMemberView member, Vector3 feet, int index, float markerSize = 0.7f) =>
            Person(kit, member, feet, index, FaceTurn, null, markerSize);

        /// <summary>Igual, pero mirando hacia donde se diga y haciendo algo (<see cref="HomePeople"/>).</summary>
        public static void Person(ShapeKit kit, HomeMemberView member, Vector3 feet, int index, Quaternion turn, PersonStance? stance, float markerSize = 0.7f)
        {
            float height = member.Stage switch
            {
                LifeStage.Baby => 0.45f,
                LifeStage.Child => 0.95f,
                LifeStage.Teen => 1.45f,
                LifeStage.Elder => 1.5f,
                _ => 1.65f,
            };

            Color[] shirts =
            {
                new Color(0.85f, 0.45f, 0.40f), new Color(0.35f, 0.55f, 0.80f), new Color(0.50f, 0.70f, 0.45f),
                new Color(0.60f, 0.45f, 0.75f), new Color(0.45f, 0.65f, 0.70f),
            };
            Color shirt = shirts[index % shirts.Length];

            // Con las piezas de Blender: una persona con su cara, a su estatura (B8).
            float? crown = PersonBuilder.Build(kit, member, feet, turn, member.IsPlayer ? Palette.Player.color : shirt, stance);
            if (crown.HasValue)
            {
                float realHeight = (float)member.Height;
                if (member.AgeInYears >= CaneFromAge && (stance == null || stance.OnFoot))
                {
                    Cane(kit, null, feet, realHeight, realHeight * 0.28f);
                }

                if (member.IsPlayer && stance?.Doing == PersonDoing.Rest)
                {
                    // Acostado, la marca va sobre su cabeza y no a los pies de la cama.
                    PlayerMarks(kit, feet + (turn * new Vector3(0f, realHeight * 0.93f, 0f)), realHeight, 0.30f, 0f);
                }
                else if (member.IsPlayer)
                {
                    PlayerMarks(kit, feet, realHeight, crown.Value, markerSize);
                }

                return;
            }
            // Cada persona con su color de pelo (fijo según su id); en la vejez, gris.
            Color[] hairs =
            {
                new Color(0.25f, 0.18f, 0.12f), new Color(0.12f, 0.10f, 0.09f), new Color(0.45f, 0.28f, 0.16f),
                new Color(0.62f, 0.48f, 0.32f), new Color(0.38f, 0.16f, 0.10f),
            };
            Color hair = member.Stage == LifeStage.Elder ? new Color(0.76f, 0.76f, 0.76f) : hairs[Mathf.Abs(member.Id) % hairs.Length];

            // Como un juguete: mientras más chico, más grande la cabeza.
            float head = height * (member.Stage switch
            {
                LifeStage.Baby => 0.34f,
                LifeStage.Child => 0.30f,
                LifeStage.Teen => 0.25f,
                _ => 0.22f,
            });
            float body = height - head;
            Vector3 torsoSize = new Vector3(body * 0.45f, body / 2f, body * 0.45f);
            GameObject torso = member.IsPlayer
                ? kit.Shape(PrimitiveType.Capsule, member.Name, feet + new Vector3(0f, body / 2f, 0f), torsoSize, Palette.Player)
                : kit.Shape(PrimitiveType.Capsule, member.Name, feet + new Vector3(0f, body / 2f, 0f), torsoSize, shirt);
            Vector3 center = feet + new Vector3(0f, body + (head / 2f), 0f);
            kit.Ball("Cabeza", center, head, Palette.Skin).transform.SetParent(torso.transform, true);

            // Pelo como casco: cubre arriba y atrás de la cabeza y deja la cara libre.
            float hairSize = member.IsFemale ? head * 1.12f : head * 1.06f;
            // Va arriba y hacia atrás, para no bajar hasta los ojos (sobre todo en los niños).
            GameObject helmet = kit.Shape(PrimitiveType.Sphere, "Pelo", center + new Vector3(0f, head * 0.20f, head * 0.16f), new Vector3(hairSize, hairSize * 0.80f, hairSize * 0.96f), hair);
            helmet.transform.SetParent(torso.transform, true);

            Face(kit, torso.transform, member, center, head);

            if (member.Stage == LifeStage.Elder && member.AgeInYears >= CaneFromAge)
            {
                Cane(kit, torso.transform, feet, height, body * 0.36f);
            }

            if (member.IsPlayer)
            {
                PlayerMarks(kit, feet, height, body + (head * 0.70f) + (hairSize * 0.40f), markerSize);
            }
        }

        /// <summary>Bastón de madera oscura al lado, con su mango.</summary>
        private static void Cane(ShapeKit kit, Transform? parent, Vector3 feet, float height, float side)
        {
            float cane = height * 0.55f;
            Vector3 at = feet + new Vector3(side, 0f, -side * 0.22f);
            GameObject stick = kit.Shape(PrimitiveType.Cylinder, "Baston", at + new Vector3(0f, cane / 2f, 0f), new Vector3(0.035f, cane / 2f, 0.035f), Palette.DarkWood);
            GameObject handle = kit.Box("Mango del baston", at + new Vector3(-0.04f, cane, 0f), new Vector3(0.12f, 0.035f, 0.035f), Palette.DarkWood);
            if (parent != null)
            {
                stick.transform.SetParent(parent, true);
                handle.transform.SetParent(parent, true);
            }
        }

        /// <summary>
        /// El jugador va con un círculo a sus pies (si <paramref name="markerSize"/> es mayor que 0) y una
        /// bolita amarilla justo sobre la cabeza, proporcional a la estatura: se ve aunque un mueble tape
        /// el piso, sin quedar flotando lejos de la cabeza.
        /// </summary>
        private static void PlayerMarks(ShapeKit kit, Vector3 feet, float height, float top, float markerSize)
        {
            Material marker = Palette.PlayerMark;
            if (markerSize > 0f)
            {
                kit.Shape(PrimitiveType.Cylinder, "Marca del jugador", feet + new Vector3(0f, 0.02f, 0f), new Vector3(markerSize, 0.01f, markerSize), marker);
            }

            float dot = Mathf.Max(0.16f, height * 0.12f);
            kit.Ball("Marca sobre la cabeza", feet + new Vector3(0f, top + (height * 0.06f) + (dot / 2f), 0f), dot, marker);
        }

        /// <summary>Desde esta edad la figura usa bastón.</summary>
        private const int CaneFromAge = 80;

        /// <summary>
        /// La cara se pinta mirando hacia la cámara de la pieza y del trabajo (que miran desde
        /// adelante y un poco a la derecha), para que se vea sin girar a nadie.
        /// </summary>
        private static readonly Quaternion FaceTurn = Quaternion.Euler(0f, -30f, 0f);

        private static readonly Color Paint = new Color(0.12f, 0.10f, 0.10f);
        private static readonly Color Cheek = new Color(0.93f, 0.55f, 0.55f);

        /// <summary>La cara pintada: ojos de punto, mejillas, boca según el ánimo y, en la vejez, lentes.</summary>
        private static void Face(ShapeKit kit, Transform parent, HomeMemberView member, Vector3 center, float head)
        {
            float r = head / 2f;
            Vector3 At(float x, float y, float z) => center + (FaceTurn * new Vector3(x * r, y * r, z * r));
            void Part(GameObject part, Quaternion tilt)
            {
                part.transform.rotation = FaceTurn * tilt;
                part.transform.SetParent(parent, true);
            }

            float eye = head * 0.12f;
            Part(kit.Ball("Ojo izquierdo", At(-0.34f, 0.22f, -0.90f), eye, Paint), Quaternion.identity);
            Part(kit.Ball("Ojo derecho", At(0.34f, 0.22f, -0.90f), eye, Paint), Quaternion.identity);
            Vector3 cheek = new Vector3(head * 0.17f, head * 0.10f, head * 0.05f);
            Part(kit.Shape(PrimitiveType.Sphere, "Mejilla izquierda", At(-0.54f, -0.02f, -0.82f), cheek, Cheek), Quaternion.identity);
            Part(kit.Shape(PrimitiveType.Sphere, "Mejilla derecha", At(0.54f, -0.02f, -0.82f), cheek, Cheek), Quaternion.identity);

            // La boca son dos trazos: con las puntas arriba sonríe, abajo está triste, rectos queda seria.
            float tilt = member.Mood * 18f;
            Vector3 stroke = new Vector3(head * 0.17f, head * 0.045f, head * 0.03f);
            Part(kit.Box("Boca izquierda", At(-0.15f, -0.16f, -0.96f), stroke, Paint), Quaternion.Euler(0f, 0f, -tilt));
            Part(kit.Box("Boca derecha", At(0.15f, -0.16f, -0.96f), stroke, Paint), Quaternion.Euler(0f, 0f, tilt));

            if (member.Stage == LifeStage.Elder)
            {
                // Lentes: el marco de arriba sobre los ojos y las patillas hacia atrás.
                Part(kit.Box("Lentes", At(0f, 0.40f, -0.88f), new Vector3(head * 0.78f, head * 0.04f, head * 0.04f), Paint), Quaternion.identity);
                Part(kit.Box("Patilla izquierda", At(-0.90f, 0.38f, -0.30f), new Vector3(head * 0.03f, head * 0.03f, head * 0.5f), Paint), Quaternion.identity);
                Part(kit.Box("Patilla derecha", At(0.90f, 0.38f, -0.30f), new Vector3(head * 0.03f, head * 0.03f, head * 0.5f), Paint), Quaternion.identity);
            }
        }
    }
}

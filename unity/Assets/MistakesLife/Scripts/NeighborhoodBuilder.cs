#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Arma una cuadra de barrio estilo maqueta: calle con veredas, casas de colores con reja
    /// (como en una villa de Puente Alto), el colegio, el almacén, una plaza y el paradero.
    /// La casa del jugador se marca, y un camino amarillo lleva adonde va esa semana.
    /// El jugador y su familia aparecen con su edad; vecinos y autos cambian de una vida a otra.
    /// El nivel del hogar decide cómo son las casas (techo de zinc o de tejas, uno o dos pisos).
    /// Cada edificio va en su ancla ("ancla.colegio"...) y se puede reemplazar por un modelo
    /// (<see cref="Models"/>): barrio.casa_humilde, barrio.casa_media, barrio.casa_acomodada,
    /// barrio.colegio, barrio.almacen, barrio.plaza, barrio.paradero, barrio.arbol y barrio.auto.
    /// </summary>
    public static class NeighborhoodBuilder
    {
        private const float StreetZ = 0f;
        private const float NorthRowZ = 7f;
        private const float SouthRowZ = -7f;
        private const float PlayerHouseX = -4f;

        /// <summary>Nombre del lugar: las anclas editables van en Resources/Lugares/barrio.prefab.</summary>
        public const string Place = "barrio";

        /// <summary>Las casas del norte, de izquierda a derecha; la del jugador es la tercera.</summary>
        private static readonly float[] NorthHouses = { -16f, -10f, PlayerHouseX, 2f, 8f, 14f };

        private const string PlayerHouse = "ancla.casa_3";

        /// <summary>Objeto de escena de las noticias: escombros en la calle después de un terremoto.</summary>
        private const string Rubble = "escena.barrio.escombros";

        /// <summary>Dónde va cada edificio si nadie movió las anclas.</summary>
        public static IReadOnlyDictionary<string, Vector3> DefaultAnchors()
        {
            var anchors = new Dictionary<string, Vector3>();
            for (int i = 0; i < NorthHouses.Length; i++)
            {
                anchors[$"ancla.casa_{i + 1}"] = new Vector3(NorthHouses[i], 0f, NorthRowZ);
            }

            anchors["ancla.colegio"] = new Vector3(-11f, 0f, SouthRowZ);
            anchors["ancla.almacen"] = new Vector3(-2f, 0f, SouthRowZ);
            anchors["ancla.plaza"] = new Vector3(9f, 0f, SouthRowZ);
            anchors["ancla.paradero"] = new Vector3(4f, 0f, -3.4f);
            return anchors;
        }

        private static readonly Color[] HouseColors =
        {
            new Color(0.95f, 0.78f, 0.55f), new Color(0.70f, 0.85f, 0.78f), new Color(0.93f, 0.62f, 0.55f),
            new Color(0.78f, 0.80f, 0.92f), new Color(0.96f, 0.90f, 0.62f),
        };

        public static void Build(ShapeKit kit, HomeView home, DailyPlace place)
        {
            int level = home.HouseholdLevel;
            StreetView? street = home.Street;
            Anchors anchors = Anchors.Create(kit.Parent, Place, DefaultAnchors());
            Ground(kit, street);

            // Dónde queda tu casa (su centro en la fila del norte) y la plaza, si esta calle tiene.
            Vector3 house = anchors[PlayerHouse].localPosition;
            Vector3? plaza = anchors["ancla.plaza"].localPosition;
            Models.Place(kit, anchors["ancla.colegio"], "barrio.colegio", School);
            Models.Place(kit, anchors["ancla.paradero"], "barrio.paradero", BusStop);
            if (street == null)
            {
                // La calle de siempre: una fila de casas según el nivel del hogar; la del jugador al medio.
                for (int i = 0; i < NorthHouses.Length; i++)
                {
                    string anchor = $"ancla.casa_{i + 1}";
                    House(kit, anchors[anchor], level, HouseColors[i % HouseColors.Length], anchor == PlayerHouse);
                }

                // Al sur: colegio, almacén, plaza y paradero.
                Models.Place(kit, anchors["ancla.almacen"], "barrio.almacen", Store);
                Models.Place(kit, anchors["ancla.plaza"], "barrio.plaza", Plaza);
            }
            else
            {
                // La calle de tu comuna (D7a-5d): sus casas y edificios, y lo que hay al frente.
                house = StreetHouses(kit, street);
                plaza = StreetFront(kit, street);
            }

            // "Vas aquí": en el patio del colegio o en el paradero, según adonde va esa semana.
            if (place != DailyPlace.Home)
            {
                Vector3 goal = Destination(anchors, place);
                kit.Shape(PrimitiveType.Cylinder, "Vas aqui", new Vector3(goal.x, place == DailyPlace.School ? 0.06f : 0.1f, goal.z), new Vector3(1.4f, 0.02f, 1.4f), Palette.PlayerMark);
            }

            Path(kit, anchors, place, house);
            if (home.SceneObjects.Contains(Rubble))
            {
                // Hubo un terremoto hace poco: escombros en la vereda y la calle.
                Models.Place(kit, Spot(kit, "Lugar de los escombros", new Vector3(-1.2f, 0f, 3.8f)), Rubble, RubblePile);
                Models.Place(kit, Spot(kit, "Lugar de los escombros", new Vector3(6.5f, 0f, 3.2f)), Rubble, RubblePile);
            }

            // Lo que cambia de una vida a otra y con los años: quién está en la calle y qué autos hay.
            int seed = Seed(home);
            People(kit, anchors, home, place, seed, house, plaza);
            Cars(kit, level, seed);
        }

        /// <summary>Desde dónde se llena la calle de la comuna, hasta dónde, y el espacio entre una casa y la siguiente.</summary>
        private const float StreetLeft = -21f;
        private const float StreetRight = 22f;
        private const float StreetGap = 0.8f;

        /// <summary>Dónde empieza lo que hay al frente: a la derecha del colegio.</summary>
        private const float FrontLeft = -5.5f;

        /// <summary>
        /// Las casas y edificios de tu vereda (D7a-5d), en fila de izquierda a derecha según lo que mide
        /// cada modelo. Las viviendas de los avisos (vivienda.*) traen su propia vereda: se ponen al borde
        /// de la calle. Devuelve dónde quedó tu casa (su centro, en la línea de las casas).
        /// </summary>
        private static Vector3 StreetHouses(ShapeKit kit, StreetView street)
        {
            Vector3 mine = new Vector3(PlayerHouseX, 0f, NorthRowZ);
            float cursor = StreetLeft;
            for (int i = 0; i < street.Houses.Count; i++)
            {
                string id = street.Houses[i];
                Transform spot = Spot(kit, "Lugar de la casa", new Vector3(0f, 0f, NorthRowZ));
                GameObject placed = StreetHouse(kit, spot, id, HouseColors[i % HouseColors.Length]);
                Bounds bounds = BoundsIn(placed, kit.Parent);
                var move = new Vector3(cursor - bounds.min.x, 0f, id.StartsWith("vivienda.", System.StringComparison.Ordinal) ? StreetZ + 2.5f - bounds.min.z : 0f);
                spot.localPosition += move;
                bounds.center += move;
                cursor = bounds.max.x + StreetGap;

                if (i == street.PlayerHouse)
                {
                    mine = new Vector3(bounds.center.x, 0f, NorthRowZ);
                    PlayerMarks(kit, bounds);
                }

                if (cursor > StreetRight && i >= street.PlayerHouse)
                {
                    break;
                }
            }

            return mine;
        }

        /// <summary>Una casa de la calle de la comuna: las del barrio (barrio.casa_*) con su color, o una vivienda de los avisos.</summary>
        private static GameObject StreetHouse(ShapeKit kit, Transform spot, string id, Color wall)
        {
            switch (id)
            {
                case "barrio.casa_humilde":
                    return House(kit, spot, 20, wall, false);
                case "barrio.casa_media":
                    return House(kit, spot, 45, wall, false);
                case "barrio.casa_acomodada":
                    return House(kit, spot, 70, wall, false);
                default:
                    // Reserva mínima si falta el modelo de Blender: un volumen del tamaño de una casa.
                    return Models.Place(kit, spot, id, k => k.Box("Casa", new Vector3(0f, 1.4f, 3f), new Vector3(8f, 2.8f, 6f), wall));
            }
        }

        /// <summary>
        /// Lo que hay en la vereda del frente, a la derecha del colegio (D7a-5d): el almacén, la feria,
        /// la plaza, el metro, el supermercado o el mall de tu comuna. Devuelve dónde quedó la plaza, si hay.
        /// </summary>
        private static Vector3? StreetFront(ShapeKit kit, StreetView street)
        {
            Vector3? plaza = null;
            float cursor = FrontLeft;
            foreach (string id in street.Front)
            {
                Transform spot = Spot(kit, "Lugar del frente", new Vector3(0f, 0f, SouthRowZ));
                GameObject placed = id switch
                {
                    "barrio.almacen" => Models.Place(kit, spot, id, Store),
                    "barrio.plaza" => Models.Place(kit, spot, id, Plaza),
                    _ => Models.Place(kit, spot, id, k => k.Box("Local", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 5f), new Color(0.90f, 0.89f, 0.85f))),
                };
                Bounds bounds = BoundsIn(placed, kit.Parent);
                spot.localPosition += new Vector3(cursor - bounds.min.x, 0f, 0f);
                cursor += bounds.size.x + StreetGap;
                if (id == "barrio.plaza")
                {
                    plaza = spot.localPosition;
                }
            }

            return plaza;
        }

        /// <summary>
        /// Lo que ocupa un modelo ya puesto, medido en el barrio. Se calcula con las mallas (no con
        /// Renderer.bounds), así sirve aunque el barrio esté escondido en ese momento.
        /// </summary>
        private static Bounds BoundsIn(GameObject placed, Transform root)
        {
            bool any = false;
            var bounds = new Bounds(root.InverseTransformPoint(placed.transform.position), Vector3.zero);
            foreach (MeshFilter filter in placed.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                Vector3 min = mesh.bounds.min;
                Vector3 max = mesh.bounds.max;
                for (int corner = 0; corner < 8; corner++)
                {
                    var local = new Vector3((corner & 1) == 0 ? min.x : max.x, (corner & 2) == 0 ? min.y : max.y, (corner & 4) == 0 ? min.z : max.z);
                    Vector3 point = root.InverseTransformPoint(filter.transform.TransformPoint(local));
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

            return bounds;
        }

        /// <summary>
        /// La marca de tu casa en la calle de la comuna: el círculo en la vereda y el alfiler amarillo.
        /// En un edificio alto el alfiler va en la vereda, frente a la entrada, para que se vea.
        /// </summary>
        private static void PlayerMarks(ShapeKit kit, Bounds house)
        {
            float x = house.center.x;
            kit.Shape(PrimitiveType.Cylinder, "Tu casa", new Vector3(x, 0.1f, StreetZ + 3.1f), new Vector3(1.4f, 0.02f, 1.4f), Palette.PlayerMark);
            bool tall = house.size.y > 12f;
            float foot = tall ? 0.1f : house.max.y;
            float z = tall ? StreetZ + 3.1f : house.center.z;
            float pole = tall ? 4f : 1.6f;
            kit.Box("Alfiler", new Vector3(x, foot + (pole / 2f), z), new Vector3(0.12f, pole, 0.12f), Palette.PlayerMark);
            kit.Ball("Alfiler", new Vector3(x, foot + pole + 0.3f, z), 0.9f, Palette.PlayerMark);
        }

        /// <summary>
        /// Número fijo por vida (sale del id del jugador y del nivel del hogar) para variar
        /// el barrio sin azar: la misma vida siempre se ve igual, otra vida se ve distinta.
        /// No es azar de la simulación, solo decoración.
        /// </summary>
        private static int Seed(HomeView home)
        {
            int playerId = home.Members.Count > 0 ? home.Members[0].Id : 0;
            return unchecked((playerId * 7919) + (home.HouseholdLevel * 31) + home.CommuneId.Length);
        }

        private static int Pick(int seed, int salt, int count)
        {
            int mixed = unchecked((seed * 73856093) ^ (salt * 19349663));
            return (mixed & 0x7fffffff) % count;
        }

        /// <summary>
        /// El jugador (con su tamaño según la edad) está donde va esa semana o frente a su casa; su familia conversa
        /// frente a la casa. Además unos vecinos caminan por las veredas y conversan, alguien espera la micro, hay
        /// niños jugando en la plaza y, en horario de clases, un recreo en el patio del colegio.
        /// </summary>
        private static void People(ShapeKit kit, Anchors anchors, HomeView home, DailyPlace place, int seed, Vector3 house, Vector3? plazaSpot)
        {
            // Antejardín: en fila, separados, para que nadie tape a otro desde la cámara. Conversan de a dos.
            Vector3 door = house + new Vector3(-1.5f, 0f, -3.0f);
            int inRow = 0;
            int together = home.Members.Count(m => !m.IsPlayer || place == DailyPlace.Home);
            for (int i = 0; i < home.Members.Count; i++)
            {
                HomeMemberView member = home.Members[i];
                if (member.IsPlayer && place != DailyPlace.Home)
                {
                    // Parado sobre el círculo de "vas aquí", donde termina el camino.
                    Pose(kit, member, Destination(anchors, place), i, 0f, PersonStance.Standing);
                    continue;
                }

                Vector3 feet = door + new Vector3(inRow * 1.2f, 0f, 0f);
                bool alone = inRow == together - 1 && inRow % 2 == 0;
                (float turn, PersonStance stance) = alone ? (0f, Waiting(member)) : Chatting(inRow % 2 == 0, member);
                Pose(kit, member, feet, i, turn, stance);
                inRow++;
            }

            // Uno o dos vecinos caminan por cada vereda, cada uno por su lado para no chocar.
            int walkers = 2 + Pick(seed, 1, 3);
            for (int n = 0; n < walkers; n++)
            {
                bool north = n % 2 == 0;
                float lane = n < 2 ? 2.72f : 3.18f;
                Walker(kit, new Vector3(0f, 0.08f, north ? StreetZ + lane : StreetZ - lane), WalkerKinds[Pick(seed, 30 + n, WalkerKinds.Length)], n, Pick(seed, 20 + n, 100) / 100f);
            }

            // Dos vecinos conversan en la vereda del frente, lejos del paradero.
            float[] corners = { -18f, -12.5f, -7.5f, 10f, 14.5f };
            float corner = corners[Pick(seed, 10, corners.Length)];
            Neighbor(kit, new Vector3(corner, 0.08f, StreetZ - 3.5f), 0, 5, Chatting(true, null));
            Neighbor(kit, new Vector3(corner + 0.85f, 0.08f, StreetZ - 3.5f), 3, 6, Chatting(false, null));

            // Alguien espera la micro, sentado en la banca del paradero y mirando a la calle.
            if (Models.Find("barrio.paradero") != null)
            {
                Vector3 stop = anchors["ancla.paradero"].localPosition;
                Neighbor(kit, stop + new Vector3(-0.5f, 0f, -0.12f), Pick(seed, 45, 2) == 0 ? 3 : 0, 7, (180f, new PersonStance(PersonDoing.WatchTv, 0.48f)));
            }

            // Plaza (si la calle tiene): dos niños jugando en el pasto y una persona grande que los cuida.
            if (plazaSpot.HasValue)
            {
                Vector3 plaza = plazaSpot.Value;
                Neighbor(kit, plaza + new Vector3(0.4f, 0.04f, 2.1f), 3, 8, (FaceKids, PersonStance.Standing));
                Neighbor(kit, plaza + new Vector3(-1.5f, 0.04f, 0.5f), 1, 9, (-60f, new PersonStance(PersonDoing.Play)));
                Neighbor(kit, plaza + new Vector3(-0.6f, 0.04f, 0.7f), 1, 10, (60f, new PersonStance(PersonDoing.Play)));
            }

            if (place == DailyPlace.School)
            {
                Vector3 school = anchors["ancla.colegio"].localPosition;
                for (int k = 0; k < 4; k++)
                {
                    float x = -3.0f + ((k / 2) * 4.2f) + ((k % 2) * 0.85f);
                    Neighbor(kit, school + new Vector3(x, 0.04f, 3.4f), 1, 11 + k, Chatting(k % 2 == 0, null));
                }
            }
        }

        /// <summary>Quiénes salen a caminar solos: adultos, adolescentes y personas mayores.</summary>
        private static readonly int[] WalkerKinds = { 0, 2, 3, 0 };

        /// <summary>Hasta dónde llegan los que caminan por la vereda.</summary>
        private const float WalkEnd = 20f;

        private const float FaceKids = 35f;

        /// <summary>Lo que hace una de dos personas que conversan lado a lado: el cuerpo a medias hacia la otra y la cabeza mirándola.</summary>
        private static (float Turn, PersonStance Stance) Chatting(bool left, HomeMemberView? member)
        {
            if (member != null && member.AgeInYears < 3)
            {
                return (0f, PersonStance.Standing);
            }

            float side = left ? -1f : 1f;
            return (side * 50f, new PersonStance(PersonDoing.Talk, look: side * 25f));
        }

        /// <summary>Quien está sin nadie al lado: mira su celular si ya tiene edad.</summary>
        private static PersonStance Waiting(HomeMemberView member) =>
            member.AgeInYears >= 13 ? new PersonStance(PersonDoing.Phone) : PersonStance.Standing;

        private static void Pose(ShapeKit kit, HomeMemberView member, Vector3 feet, int index, float turn, PersonStance stance) =>
            RoomBuilder.Person(kit, member, feet, index, Quaternion.Euler(0f, turn, 0f), stance, markerSize: 1.2f);

        private static void Neighbor(ShapeKit kit, Vector3 feet, int kind, int index, (float Turn, PersonStance Stance) doing) =>
            Pose(kit, Someone(kind, index), feet, index + 1, doing.Turn, doing.Stance);

        /// <summary>Un vecino que camina de ida y vuelta por la vereda.</summary>
        private static void Walker(ShapeKit kit, Vector3 at, int kind, int index, float part)
        {
            HomeMemberView person = Someone(kind, index);
            GameObject walker = PlaceBuilder.Named(kit, "Vecino que camina", k => Pose(k, person, Vector3.zero, index + 1, 0f, new PersonStance(PersonDoing.Walk)));
            walker.transform.localPosition = at;
            PersonWalk.Attach(walker, -WalkEnd, WalkEnd, (float)person.Height, part);
        }

        /// <summary>Un vecino: 0 adulto, 1 niño, 2 adolescente, 3 persona mayor.</summary>
        private static HomeMemberView Someone(int kind, int index)
        {
            (int age, LifeStage stage) = kind switch
            {
                1 => (8, LifeStage.Child),
                2 => (15, LifeStage.Teen),
                3 => (72, LifeStage.Elder),
                _ => (40, LifeStage.Adult),
            };
            return new HomeMemberView(-100 - index, string.Empty, string.Empty, age, stage, index % 2 == 0, false);
        }

        /// <summary>Autos estacionados junto a las veredas; en barrios de más nivel hay más.</summary>
        private static void Cars(ShapeKit kit, int level, int seed)
        {
            Color[] paint =
            {
                new Color(0.75f, 0.20f, 0.20f), new Color(0.85f, 0.85f, 0.85f), new Color(0.20f, 0.30f, 0.55f),
                new Color(0.25f, 0.25f, 0.27f), new Color(0.60f, 0.62f, 0.30f),
            };
            float[] slots = { -18f, -13f, -8.5f, -1f, 5.5f, 10.5f, 16f };
            int count = 1 + (level / 30) + Pick(seed, 50, 2);
            for (int c = 0; c < count && c < slots.Length; c++)
            {
                float x = slots[(Pick(seed, 60, slots.Length) + (c * 3)) % slots.Length];
                // Se estaciona solo en el lado norte: al otro lado va la ciclovía o el auto que pasa.
                float z = StreetZ + 1.6f;
                Color color = paint[Pick(seed, 70 + c, paint.Length)];
                GameObject car = Models.Place(kit, Spot(kit, "Lugar del auto", new Vector3(x, 0f, z)), "barrio.auto", k => Car(k, color));
                Models.Paint(car, color);
            }

            // Uno que pasa cada tanto por el lado libre de la calle, en cualquiera de los dos sentidos.
            bool right = Pick(seed, 80, 2) == 0;
            Color passing = paint[Pick(seed, 81, paint.Length)];
            Transform lane = Spot(kit, "Auto que pasa", new Vector3(0f, 0f, StreetZ - 0.6f));
            lane.localRotation = Quaternion.Euler(0f, right ? 0f : 180f, 0f);
            Models.Paint(Models.Place(kit, lane, "barrio.auto", k => Car(k, passing)), passing);
            StreetCar.Attach(lane.gameObject, right ? -34f : 34f, right ? 34f : -34f, 2.5f);
        }

        /// <summary>Un punto suelto (sin ancla editable) para poner un modelo: autos y árboles.</summary>
        /// <summary>Un montón de ladrillos y trozos de muro caídos.</summary>
        private static void RubblePile(ShapeKit kit)
        {
            Color[] tones = { new Color(0.62f, 0.60f, 0.58f), new Color(0.72f, 0.40f, 0.30f), new Color(0.55f, 0.53f, 0.50f) };
            for (int i = 0; i < 7; i++)
            {
                float x = ((i * 37) % 9 - 4) * 0.12f;
                float z = ((i * 53) % 7 - 3) * 0.12f;
                float y = i < 4 ? 0.09f : 0.24f;
                GameObject piece = kit.Box("Escombro", new Vector3(x, y, z), new Vector3(0.36f, 0.18f, 0.22f), tones[i % tones.Length]);
                piece.transform.localRotation = Quaternion.Euler(i * 11f, i * 47f, i * 7f);
            }

            GameObject wall = kit.Box("Trozo de muro", new Vector3(0.7f, 0.12f, 0.1f), new Vector3(0.9f, 0.08f, 0.5f), new Color(0.80f, 0.76f, 0.70f));
            wall.transform.localRotation = Quaternion.Euler(0f, 25f, 12f);
        }

        private static Transform Spot(ShapeKit kit, string name, Vector3 at)
        {
            Transform spot = new GameObject(name).transform;
            spot.SetParent(kit.Parent, false);
            spot.localPosition = at;
            return spot;
        }

        private static void Car(ShapeKit kit, Color paint)
        {
            Color tire = new Color(0.10f, 0.10f, 0.11f);
            kit.Box("Auto", new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 0.6f, 1.5f), paint);
            kit.Box("Cabina", new Vector3(-0.2f, 1.05f, 0f), new Vector3(1.7f, 0.5f, 1.4f), new Color(0.62f, 0.80f, 0.92f));
            kit.Box("Ruedas", new Vector3(-1.0f, 0.22f, 0f), new Vector3(0.5f, 0.44f, 1.6f), tire);
            kit.Box("Ruedas", new Vector3(1.0f, 0.22f, 0f), new Vector3(0.5f, 0.44f, 1.6f), tire);
        }

        /// <summary>Adonde va el jugador esa semana (fin del camino amarillo): el patio del colegio o el paradero.</summary>
        private static Vector3 Destination(Anchors anchors, DailyPlace place) =>
            place == DailyPlace.School
                ? anchors["ancla.colegio"].localPosition + new Vector3(0f, 0.04f, 3.6f)
                : anchors["ancla.paradero"].localPosition + new Vector3(0f, 0.08f, 0f);

        /// <summary>El pasto de los sitios: verde apagado, como el que se riega poco.</summary>
        private static readonly Color Grass = new Color(0.50f, 0.58f, 0.36f);

        private static void Ground(ShapeKit kit, StreetView? street)
        {
            // Con la calle de la comuna el suelo llega más atrás y a los lados: los edificios son grandes.
            if (street == null)
            {
                kit.Box("Pasto", new Vector3(0f, -0.06f, 0f), new Vector3(44f, 0.1f, 32f), Grass);
            }
            else
            {
                kit.Box("Pasto", new Vector3(0f, -0.06f, 14f), new Vector3(72f, 0.1f, 60f), Grass);
            }

            float wide = street == null ? 44f : 72f;
            kit.Box("Calle", new Vector3(0f, 0f, StreetZ), new Vector3(wide, 0.02f, 5f), new Color(0.32f, 0.32f, 0.34f));
            kit.Box("Vereda norte", new Vector3(0f, 0.04f, StreetZ + 3.1f), new Vector3(wide, 0.08f, 1.2f), new Color(0.80f, 0.78f, 0.74f));
            kit.Box("Vereda sur", new Vector3(0f, 0.04f, StreetZ - 3.1f), new Vector3(wide, 0.08f, 1.2f), new Color(0.80f, 0.78f, 0.74f));
            for (float x = -20f; x <= 20f; x += 4f)
            {
                kit.Box("Linea", new Vector3(x, 0.02f, StreetZ), new Vector3(1.6f, 0.01f, 0.15f), new Color(0.95f, 0.95f, 0.90f));
            }

            if (street != null && street.BikeLane)
            {
                // Ciclovía pintada al borde sur de la calle, con su línea de separación.
                kit.Box("Ciclovia", new Vector3(0f, 0.015f, StreetZ - 2.0f), new Vector3(wide, 0.012f, 0.9f), new Color(0.55f, 0.24f, 0.20f));
                kit.Box("Linea de la ciclovia", new Vector3(0f, 0.02f, StreetZ - 1.5f), new Vector3(wide, 0.012f, 0.1f), new Color(0.95f, 0.95f, 0.90f));
            }

            // Árboles de la vereda: tres en la calle de siempre; en la de la comuna, los que diga.
            float[] trees = { -15.5f, -6.5f, 2.5f, 11.5f, 19.5f };
            int count = street == null ? 3 : Mathf.Clamp(street.Trees, 0, trees.Length);
            for (int i = 0; i < count; i++)
            {
                // El mismo modelo, girado y de otro porte: en la calle no hay dos árboles iguales.
                Transform spot = Spot(kit, "Lugar del arbol", new Vector3(trees[i], 0f, StreetZ + 3.4f));
                spot.localRotation = Quaternion.Euler(0f, i * 137f, 0f);
                spot.localScale = new Vector3(1f, 1f + (0.09f * ((i * 2) % 3)), 1f) * (0.95f + (0.08f * (i % 3)));
                Tree(kit, spot);
            }
        }

        /// <summary>
        /// Una casa: hogares humildes con techo plano de zinc y un piso; hogares acomodados
        /// con dos pisos, techo de tejas y antejardín. Todas con reja, como es común en Chile.
        /// El modelo depende del nivel: barrio.casa_humilde, barrio.casa_media o barrio.casa_acomodada.
        /// La marca amarilla de la casa del jugador va aparte, así queda aunque se cambie el modelo.
        /// </summary>
        private static GameObject House(ShapeKit kit, Transform anchor, int level, Color wall, bool isPlayer)
        {
            bool twoStories = level >= 60;
            float height = twoStories ? 4.6f : 2.5f;
            float width = level >= 35 ? 4.4f : 3.6f;
            const float depth = 4f;
            string id = level < 35 ? "barrio.casa_humilde" : level < 60 ? "barrio.casa_media" : "barrio.casa_acomodada";

            GameObject house = Models.Place(kit, anchor, id, k =>
            {
                k.Box("Casa", new Vector3(0f, height / 2f, 0f), new Vector3(width, height, depth), wall);
                k.Box("Puerta", new Vector3(-0.8f, 1.0f, (-depth / 2f) - 0.02f), new Vector3(0.8f, 2.0f, 0.06f), Palette.DarkWood);
                k.Box("Ventana", new Vector3(0.8f, 1.4f, (-depth / 2f) - 0.02f), new Vector3(1.1f, 0.8f, 0.06f), new Color(0.62f, 0.80f, 0.92f));

                Color roofColor = isPlayer ? Palette.Player.color : level < 35 ? new Color(0.62f, 0.64f, 0.66f) : new Color(0.66f, 0.32f, 0.24f);
                if (level < 35)
                {
                    k.Box("Techo de zinc", new Vector3(0f, height + 0.08f, 0f), new Vector3(width + 0.4f, 0.16f, depth + 0.4f), roofColor);
                }
                else
                {
                    // Techo a dos aguas: un cubo girado 45° del que solo se ve la mitad de arriba.
                    GameObject roof = k.Box("Techo de tejas", new Vector3(0f, height, 0f), new Vector3(width + 0.3f, depth * 0.72f, depth * 0.72f), roofColor);
                    roof.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                }

                // Reja y antejardín hacia la calle.
                k.Box("Reja", new Vector3(0f, 0.55f, (-depth / 2f) - 1.6f), new Vector3(width + 1.2f, 1.1f, 0.06f), new Color(0.25f, 0.25f, 0.27f));
                if (level >= 60)
                {
                    k.Box("Antejardin", new Vector3(0f, 0.02f, (-depth / 2f) - 0.8f), new Vector3(width + 1.0f, 0.04f, 1.4f), new Color(0.45f, 0.65f, 0.40f));
                }
            });
            Models.Paint(house, wall);

            if (isPlayer)
            {
                Vector3 at = anchor.localPosition;
                float fenceZ = at.z - (depth / 2f) - 1.6f;
                kit.Shape(PrimitiveType.Cylinder, "Tu casa", new Vector3(at.x, 0.05f, fenceZ - 0.9f), new Vector3(1.4f, 0.02f, 1.4f), Palette.PlayerMark);

                // Alfiler amarillo sobre el techo: se ve desde lejos cuál es tu casa.
                float top = height + (level < 35 ? 0.2f : (depth * 0.36f));
                kit.Box("Alfiler", new Vector3(at.x, top + 0.8f, at.z), new Vector3(0.12f, 1.6f, 0.12f), Palette.PlayerMark);
                kit.Ball("Alfiler", new Vector3(at.x, top + 1.9f, at.z), 0.9f, Palette.PlayerMark);
            }

            return house;
        }

        private static void School(ShapeKit kit)
        {
            kit.Box("Colegio", new Vector3(0f, 1.6f, 0f), new Vector3(9f, 3.2f, 5f), new Color(0.92f, 0.86f, 0.70f));
            kit.Box("Franja del colegio", new Vector3(0f, 2.6f, 2.52f), new Vector3(9f, 0.5f, 0.06f), new Color(0.25f, 0.40f, 0.65f));
            kit.Box("Patio", new Vector3(0f, 0.02f, 3.6f), new Vector3(9f, 0.04f, 2.2f), new Color(0.75f, 0.72f, 0.66f));
        }

        private static void Store(ShapeKit kit)
        {
            kit.Box("Almacen", new Vector3(0f, 1.3f, 0f), new Vector3(4f, 2.6f, 4f), new Color(0.96f, 0.95f, 0.90f));
            kit.Box("Letrero del almacen", new Vector3(0f, 2.2f, 2.02f), new Vector3(3.6f, 0.5f, 0.06f), new Color(0.80f, 0.20f, 0.20f));
        }

        private static void Plaza(ShapeKit kit)
        {
            kit.Box("Plaza", new Vector3(0f, 0.02f, 0f), new Vector3(9f, 0.04f, 7f), new Color(0.45f, 0.66f, 0.40f));
            kit.Box("Banca", new Vector3(0f, 0.25f, 2.6f), new Vector3(1.8f, 0.5f, 0.5f), new Color(0.55f, 0.40f, 0.28f));
            Tree(kit, Spot(kit, "Lugar del arbol", new Vector3(-3f, 0f, -0.6f)));
            Tree(kit, Spot(kit, "Lugar del arbol", new Vector3(1.5f, 0f, -0.6f)));
            Tree(kit, Spot(kit, "Lugar del arbol", new Vector3(2.4f, 0f, 1.8f)));
        }

        private static void BusStop(ShapeKit kit)
        {
            kit.Box("Poste del paradero", new Vector3(-0.9f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 0.1f), new Color(0.30f, 0.30f, 0.32f));
            kit.Box("Poste del paradero", new Vector3(0.9f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 0.1f), new Color(0.30f, 0.30f, 0.32f));
            kit.Box("Techo del paradero", new Vector3(0f, 2.25f, 0f), new Vector3(2.4f, 0.1f, 1.0f), new Color(0.85f, 0.30f, 0.25f));
        }

        private static void Tree(ShapeKit kit, Transform spot)
        {
            Models.Place(kit, spot, "barrio.arbol", k =>
            {
                k.Box("Tronco", new Vector3(0f, 0.8f, 0f), new Vector3(0.25f, 1.6f, 0.25f), new Color(0.45f, 0.32f, 0.22f));
                k.Ball("Copa", new Vector3(0f, 2.1f, 0f), 1.6f, new Color(0.32f, 0.55f, 0.32f));
            });
        }

        /// <summary>Puntos amarillos desde la casa del jugador hasta adonde va esa semana.</summary>
        private static void Path(ShapeKit kit, Anchors anchors, DailyPlace place, Vector3 house)
        {
            if (place == DailyPlace.Home)
            {
                return;
            }

            Vector3 start = house + new Vector3(0f, 0.1f, -4f);
            Vector3 end = Destination(anchors, place) + new Vector3(0f, 0.06f, 0f);
            end.y = 0.1f;

            // Baja a la vereda, cruza la calle y sigue por la vereda sur hasta el destino.
            Dots(kit, start, new Vector3(start.x, 0.1f, StreetZ + 3.1f));
            Dots(kit, new Vector3(start.x, 0.1f, StreetZ + 3.1f), new Vector3(start.x, 0.1f, StreetZ - 3.1f));
            Dots(kit, new Vector3(start.x, 0.1f, StreetZ - 3.1f), new Vector3(end.x, 0.1f, StreetZ - 3.1f));
            Dots(kit, new Vector3(end.x, 0.1f, StreetZ - 3.1f), end);
        }

        private static void Dots(ShapeKit kit, Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 0.9f));
            for (int i = 0; i <= count; i++)
            {
                kit.Ball("Camino", Vector3.Lerp(from, to, i / (float)count), 0.3f, Palette.PlayerMark);
            }
        }
    }
}

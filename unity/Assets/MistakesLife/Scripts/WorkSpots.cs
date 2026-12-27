#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Dónde trabaja cada persona en cada lugar de trabajo y qué hace ahí (D16b): sentada tecleando, atendiendo la
    /// caja, acomodando ropa, llevando una bandeja, echando arena... Aquí solo hay medidas;
    /// <see cref="OfficeBuilder"/> pone a la gente. Quien trabaja en un escritorio mira hacia la cámara.
    /// </summary>
    public static class WorkSpots
    {
        public const string Player = "ancla.jugador";
        public const string Boss = "ancla.jefe";
        public const string Agenda = "ancla.agenda";

        /// <summary>El puesto de un colega, desde el 1.</summary>
        public static string Mate(int number) => "ancla.colega_" + number;

        /// <summary>El lugar de quien no tiene puesto: de pie, adelante, desde el 1.</summary>
        public static string OnFoot(int number) => "ancla.de_pie_" + number;

        /// <summary>Cuántos caben de pie adelante.</summary>
        public const int StandingSpots = 5;

        private const float OfficeSeat = 0.49f;
        private const float DeskTop = 0.75f;

        /// <summary>El giro con que se mira a la cámara del lugar.</summary>
        private const float FaceCamera = -30f;

        /// <summary>Los puestos con mueble de este lugar, por el nombre de su ancla.</summary>
        public static IReadOnlyDictionary<string, WorkSpot> For(string place)
        {
            var spots = new Dictionary<string, WorkSpot>
            {
                [Boss] = At(3.0f, -2.2f, FaceCamera, PersonDoing.Check),
                // Los que están de pie conversan de a dos; si sobra alguien, mira su celular.
                [OnFoot(1)] = At(-3.0f, -2.35f, -62f, PersonDoing.Talk, look: -20f),
                [OnFoot(2)] = At(-2.1f, -2.6f, 22f, PersonDoing.Talk, look: 28f),
                [OnFoot(3)] = At(-0.7f, -2.5f, -62f, PersonDoing.Talk, look: -20f),
                [OnFoot(4)] = At(0.2f, -2.75f, 22f, PersonDoing.Talk, look: 28f),
                [OnFoot(5)] = At(1.6f, -2.6f, FaceCamera, PersonDoing.Phone),
            };

            switch (place)
            {
                case "oficina_abierta":
                    // Mesas de tres puestos: las sillas quedan al fondo de cada mesa.
                    spots[Player] = Typing(-1.5f, 1.92f);
                    spots[Mate(1)] = Typing(0.2f, 1.92f);
                    spots[Mate(2)] = Typing(1.9f, -0.08f);
                    spots[Mate(3)] = Typing(-1.5f, -0.08f);
                    spots[Mate(4)] = Typing(1.9f, 1.92f);
                    spots[Mate(5)] = Typing(0.2f, -0.08f);
                    break;
                case "oficina_cubiculos":
                    spots[Player] = Typing(-2.2f, 1.18f);
                    spots[Mate(1)] = Typing(0.4f, 1.18f);
                    spots[Mate(2)] = Typing(0.4f, -1.02f);
                    spots[Mate(3)] = Typing(-2.2f, -1.02f);
                    break;
                case "consulta":
                    // El jugador lee la ficha de quien viene; el sillón de enfrente espera.
                    spots[Player] = At(-1.36f, 0.2f, -75f, PersonDoing.Read, seat: 0.46f);
                    spots[Mate(1)] = At(1.3f, 2.1f, FaceCamera, PersonDoing.Check);
                    break;
                case "local":
                    spots[Player] = At(1.1f, 1.2f, -8f, PersonDoing.Attend, table: 1.0f);
                    spots[Mate(1)] = At(-0.9f, 1.2f, -20f, PersonDoing.Attend, table: 0.98f);
                    break;
                case "tienda":
                    spots[Player] = At(-1.4f, 0.12f, 0f, PersonDoing.Arrange, table: 1.12f);
                    spots[Mate(1)] = At(2.55f, 1.95f, -8f, PersonDoing.Attend, table: 1.05f);
                    spots[Mate(2)] = At(0.7f, -0.9f, FaceCamera, PersonDoing.Stand);
                    spots[Mate(3)] = At(0.6f, 1.3f, FaceCamera, PersonDoing.Check);
                    break;
                case "restoran":
                    spots[Player] = At(0.1f, 0.5f, FaceCamera, PersonDoing.Tray);
                    spots[Mate(1)] = At(-2.5f, 2.76f, -10f, PersonDoing.Attend, table: 1.15f);
                    spots[Mate(2)] = At(1.4f, 1.42f, 0f, PersonDoing.Arrange, table: 0.8f);
                    spots[Mate(3)] = At(-2.5f, -1.4f, FaceCamera, PersonDoing.Check);
                    break;
                case "obra":
                    spots[Player] = At(0.55f, 0.75f, -50f, PersonDoing.Shovel, helmet: true);
                    spots[Mate(1)] = At(-0.55f, -1.5f, FaceCamera, PersonDoing.Check, helmet: true);
                    spots[Mate(2)] = At(-0.75f, 1.98f, 180f, PersonDoing.Plaster, helmet: true);
                    spots[Mate(3)] = At(-2.6f, 0.35f, 0f, PersonDoing.Arrange, table: 0.72f, helmet: true);
                    foreach (string name in new[] { Boss, OnFoot(1), OnFoot(2), OnFoot(3), OnFoot(4), OnFoot(5) })
                    {
                        spots[name].Stance.Helmet = true;
                    }

                    break;
                default:
                    spots[Player] = Typing(-0.6f, 1.97f);
                    spots[Mate(1)] = At(1.7f, 1.9f, FaceCamera, PersonDoing.Check);
                    break;
            }

            return spots;
        }

        /// <summary>Dónde va la agenda del jugador: sobre un mueble de su lugar, a mano y a la vista.</summary>
        public static Vector3 AgendaAt(string place) => place switch
        {
            "oficina_abierta" => new Vector3(-1.00f, 0.775f, 1.45f),
            "oficina_cubiculos" => new Vector3(2.60f, 1.225f, 2.58f),
            "consulta" => new Vector3(-0.20f, 0.515f, 0.32f),
            "local" => new Vector3(0.40f, 1.005f, 0.60f),
            "tienda" => new Vector3(2.98f, 1.055f, 1.36f),
            "restoran" => new Vector3(-1.75f, 1.175f, 2.15f),
            "obra" => new Vector3(-2.75f, 0.685f, -0.42f),
            _ => new Vector3(-1.05f, 0.775f, 1.42f),
        };

        private static WorkSpot Typing(float x, float z) => At(x, z, 0f, PersonDoing.Type, OfficeSeat, DeskTop);

        private static WorkSpot At(float x, float z, float turn, PersonDoing doing, float seat = 0f, float table = 0f, float look = 0f, bool helmet = false) =>
            new WorkSpot(new Vector3(x, 0f, z), turn, new PersonStance(doing, seat, table, look) { Helmet = helmet });
    }
}

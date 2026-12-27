#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Arma el lugar de una sección que se toca (D5c, boceto BEstudios y BTrabajo): tu sala del
    /// colegio o tu aula de la u con tu curso y tu profe, o tu pega con tu equipo y tu jefa.
    /// Cada persona va dentro de un objeto "persona.&lt;id&gt;" y cada cosa que se toca dentro de
    /// "lugar.cosa.*", para que <see cref="HomeScene.Pick"/> sepa qué se tocó. Como en la casa,
    /// cada mueble tiene su ancla (Resources/Lugares/sala.prefab o aula.prefab) y su id para
    /// cambiarlo por un modelo ("sala.pupitre", "aula.pupitre"...).
    /// </summary>
    public static class PlaceBuilder
    {
        /// <summary>Cómo empieza el nombre del objeto de una persona: "persona.1234".</summary>
        public const string PersonPrefix = "persona.";

        private const float Width = 8f;
        private const float Depth = 6f;

        /// <summary>Los puestos de la sala: 3 filas de 4, mirando a la pizarra del muro izquierdo.</summary>
        private const int Seats = 12;

        /// <summary>Tu puesto: al medio, para que se vea rodeado de tu curso.</summary>
        private const int PlayerSeat = 4;

        public static void Build(ShapeKit kit, PlaceView place)
        {
            if (place.Workplace != null)
            {
                OfficeBuilder.Build(kit, place.Workplace, place);
                return;
            }

            Classroom(kit, place);
        }

        /// <summary>Dibuja algo dentro de un objeto con nombre (su id), para poder tocarlo.</summary>
        public static GameObject Named(ShapeKit kit, string id, Action<ShapeKit> draw)
        {
            var holder = new GameObject(id);
            holder.transform.SetParent(kit.Parent, false);
            Transform previous = kit.Parent;
            kit.Parent = holder.transform;
            try
            {
                draw(kit);
            }
            finally
            {
                kit.Parent = previous;
            }

            return holder;
        }

        /// <summary>Dónde va cada cosa de la sala si nadie movió las anclas.</summary>
        public static IReadOnlyDictionary<string, Vector3> DefaultAnchors()
        {
            var anchors = new Dictionary<string, Vector3>
            {
                ["ancla.ventana"] = new Vector3(1.0f, 0f, Depth / 2f),
                ["ancla.pizarra"] = new Vector3((-Width / 2f) + 0.03f, 0f, 0.2f),
                ["ancla.escritorio_profe"] = new Vector3(-2.9f, 0f, -1.7f),
                ["ancla.profe"] = new Vector3(-3.2f, 0f, 1.0f),
            };

            float[] columns = { -1.4f, 0.4f, 2.2f };
            float[] rows = { 2.0f, 0.7f, -0.6f, -1.9f };
            int seat = 1;
            foreach (float z in rows)
            {
                foreach (float x in columns)
                {
                    anchors[$"ancla.puesto_{seat}"] = new Vector3(x, 0f, z);
                    seat++;
                }
            }

            return anchors;
        }

        /// <summary>
        /// La sala (colegio) o el aula (u): piso, dos muros con ventana, la pizarra en el muro
        /// izquierdo, el escritorio y la figura de quien hace clases, y los pupitres con tu curso.
        /// En el colegio es cálida (madera, pizarra verde); en la u, más sobria (gris, pizarra blanca).
        /// </summary>
        private static void Classroom(ShapeKit kit, PlaceView place)
        {
            bool university = place.Id == "lugar.sala_u";
            string name = university ? "aula" : "sala";
            Anchors anchors = Anchors.Create(kit.Parent, name, DefaultAnchors());

            Color floor = university ? new Color(0.60f, 0.61f, 0.63f) : new Color(0.70f, 0.55f, 0.38f);
            Color wall = university ? new Color(0.88f, 0.88f, 0.86f) : new Color(0.93f, 0.89f, 0.80f);
            Color desk = university ? new Color(0.86f, 0.85f, 0.82f) : new Color(0.79f, 0.65f, 0.48f);
            Color chair = university ? new Color(0.26f, 0.28f, 0.32f) : new Color(0.36f, 0.42f, 0.55f);
            Color board = university ? new Color(0.96f, 0.96f, 0.94f) : new Color(0.20f, 0.36f, 0.28f);

            kit.Box("Piso", new Vector3(0f, -0.05f, 0f), new Vector3(Width, 0.1f, Depth), floor);
            kit.Box("Muro del fondo", new Vector3(0f, 1.4f, (Depth / 2f) + 0.05f), new Vector3(Width, 2.8f, 0.1f), wall);
            kit.Box("Muro lateral", new Vector3((-Width / 2f) - 0.05f, 1.4f, 0f), new Vector3(0.1f, 2.8f, Depth + 0.2f), wall * 0.92f);
            Models.Place(kit, anchors["ancla.ventana"], name + ".ventana", k =>
                k.Box("Ventana", new Vector3(0f, 1.7f, -0.01f), new Vector3(3.6f, 1.0f, 0.04f), new Color(0.62f, 0.80f, 0.92f)));

            // La pizarra se toca (si viene una prueba, ahí está escrita).
            Models.Place(kit, anchors["ancla.pizarra"], PlaceView.Board, k =>
            {
                k.Box("Marco de la pizarra", new Vector3(0.02f, 1.55f, 0f), new Vector3(0.05f, 1.25f, 3.1f), Palette.DarkWood);
                k.Box("Pizarra", new Vector3(0.05f, 1.55f, 0f), new Vector3(0.03f, 1.1f, 2.9f), board);
            }, name + ".pizarra");

            Models.Place(kit, anchors["ancla.escritorio_profe"], name + ".escritorio_profe", k =>
            {
                k.Box("Cubierta", new Vector3(0f, 0.76f, 0f), new Vector3(1.4f, 0.07f, 0.75f), Palette.Wood);
                k.Box("Frente", new Vector3(0.62f, 0.38f, 0f), new Vector3(0.06f, 0.72f, 0.7f), Palette.DarkWood);
            });

            if (place.Lead != null)
            {
                PlacePersonView teacher = place.Lead;
                Vector3 feet = anchors["ancla.profe"].localPosition;
                Named(kit, PersonPrefix + teacher.Id, k =>
                    RoomBuilder.Person(k, teacher.Figure, feet, 0, Quaternion.Euler(0f, FaceClass, 0f), new PersonStance(PersonDoing.Teach)));
            }

            bool notebook = place.Things.Any(t => t.Id == PlaceView.Notebook);
            IReadOnlyDictionary<int, PlacePersonView> seated = SeatPlan(place);
            for (int seat = 1; seat <= Seats; seat++)
            {
                Transform anchor = anchors[$"ancla.puesto_{seat}"];
                Models.Place(kit, anchor, name + ".pupitre", k =>
                {
                    k.Box("Cubierta del pupitre", new Vector3(0f, 0.72f, 0f), new Vector3(0.85f, 0.05f, 0.6f), desk);
                    k.Box("Pata del pupitre", new Vector3(0f, 0.36f, 0f), new Vector3(0.08f, 0.7f, 0.5f), chair);
                    k.Box("Silla", new Vector3(0.6f, 0.42f, 0f), new Vector3(0.42f, 0.05f, 0.42f), chair);
                    k.Box("Respaldo", new Vector3(0.82f, 0.68f, 0f), new Vector3(0.05f, 0.5f, 0.42f), chair);
                });

                // Cada uno en su silla, mirando a la pizarra (que está a la izquierda) o a quien le conversa.
                if (seat == PlayerSeat + 1)
                {
                    PersonAtDesk(kit, anchor, place.Player, 0, place.PlayerActivity, LookBack);
                    if (notebook)
                    {
                        Vector3 top = anchor.localPosition + new Vector3(-0.08f, DeskTop + 0.02f, 0.22f);
                        Named(kit, PlaceView.Notebook, k =>
                            k.Box("Libreta", top, new Vector3(0.3f, 0.04f, 0.22f), new Color(0.17f, 0.29f, 0.48f)));
                    }
                }
                else if (seated.TryGetValue(seat, out PlacePersonView? mate))
                {
                    // El puesto de más atrás de cada pareja mira hacia la cámara; el de más adelante, hacia el fondo.
                    float side = seat == FriendSeat || seat == ChatSeats[0] ? LookFront : LookBack;
                    Named(kit, PersonPrefix + mate.Id, k => PersonAtDesk(k, anchor, mate.Figure, seat, mate.Activity, side));
                }
            }
        }

        /// <summary>El puesto al lado del tuyo: ahí se sienta quien te conversa (o quien más quieres).</summary>
        private const int FriendSeat = 2;

        /// <summary>Los dos puestos, uno al lado del otro, de la otra pareja que conversa.</summary>
        private static readonly int[] ChatSeats = { 9, 12 };

        private const float ChairSeat = 0.45f;
        private const float DeskTop = 0.72f;

        /// <summary>El giro de quien hace la clase: hacia el curso, un poco hacia la cámara, con la pizarra a su derecha.</summary>
        private const float FaceClass = -62f;

        /// <summary>El giro con que se mira a la pizarra desde un puesto.</summary>
        private const float FaceBoard = 90f;

        /// <summary>Cuántos grados gira quien le conversa a la persona del lado de la cámara, y quien le conversa a la del fondo.</summary>
        private const float LookFront = -80f;
        private const float LookBack = 80f;

        /// <summary>Quién se sienta en cada puesto: las parejas que conversan, juntas; el resto, en orden.</summary>
        private static IReadOnlyDictionary<int, PlacePersonView> SeatPlan(PlaceView place)
        {
            var plan = new Dictionary<int, PlacePersonView>();
            var waiting = place.People.ToList();
            List<PlacePersonView> talking = waiting.Where(p => p.Activity == PlaceActivity.Talk).ToList();
            if (place.PlayerActivity == PlaceActivity.Talk && talking.Count > 0)
            {
                plan[FriendSeat] = talking[0];
                talking.RemoveAt(0);
            }

            for (int i = 0; i < talking.Count && i < ChatSeats.Length; i++)
            {
                plan[ChatSeats[i]] = talking[i];
            }

            waiting.RemoveAll(p => plan.ContainsValue(p));
            foreach (int seat in Enumerable.Range(1, Seats).OrderByDescending(s => s == FriendSeat))
            {
                if (waiting.Count > 0 && seat != PlayerSeat + 1 && !plan.ContainsKey(seat))
                {
                    plan[seat] = waiting[0];
                    waiting.RemoveAt(0);
                }
            }

            return plan;
        }

        /// <summary>Una persona sentada en su pupitre, con su cuaderno si toma apuntes.</summary>
        private static void PersonAtDesk(ShapeKit kit, Transform anchor, HomeMemberView member, int index, PlaceActivity activity, float side)
        {
            PersonDoing doing = activity switch
            {
                PlaceActivity.Write => PersonDoing.StudyDesk,
                PlaceActivity.HandUp => PersonDoing.HandUp,
                PlaceActivity.Talk => PersonDoing.SitTalk,
                _ => PersonDoing.Listen,
            };
            if (doing == PersonDoing.StudyDesk)
            {
                Models.Put(kit, anchor, "gente.cuaderno", new Vector3(0.12f, DeskTop, 0f), FaceBoard);
            }

            float look = doing == PersonDoing.SitTalk ? side : 0f;
            RoomBuilder.Person(kit, member, anchor.localPosition + new Vector3(0.53f, 0f, 0f), index, Quaternion.Euler(0f, FaceBoard, 0f), new PersonStance(doing, ChairSeat, DeskTop + 0.02f, look), markerSize: 0f);
        }
    }
}

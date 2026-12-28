#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Arma el lugar de trabajo del jugador estilo maqueta. El tipo de lugar lo dice el
    /// paquete de la carrera (<see cref="WorkplaceView.Kind"/>); aquí solo se dibuja:
    /// oficina abierta, oficina con cubículos, consulta, oficina común, los lugares de los
    /// oficios (tienda, restorán y obra) o, sin título ni oficio, un local de atención. Un título que paga más se nota en un lugar más cuidado.
    /// Cada tipo de lugar tiene sus anclas (Resources/Lugares/&lt;lugar&gt;.prefab) y cada mueble
    /// su id ("oficina_abierta.mesa", "trabajo.planta"...) para cambiarlo por un modelo.
    /// </summary>
    public static class OfficeBuilder
    {
        private const float Width = 8f;
        private const float Depth = 6f;

        private static readonly Color Desk = new Color(0.82f, 0.78f, 0.70f);
        private static readonly Color Chair = new Color(0.22f, 0.24f, 0.28f);
        private static readonly Color Paper = new Color(0.97f, 0.97f, 0.95f);
        private static readonly Color Cabinet = new Color(0.50f, 0.52f, 0.55f);

        /// <summary>Los lugares de trabajo, por el nombre de su archivo de anclas.</summary>
        public static readonly string[] Places = { "oficina_abierta", "oficina_cubiculos", "consulta", "oficina", "local", "tienda", "restoran", "obra" };

        /// <summary>Qué lugar se dibuja para este trabajo.</summary>
        public static string PlaceOf(WorkplaceView work) => work.Kind switch
        {
            "lugar_trabajo.oficina_abierta" => "oficina_abierta",
            "lugar_trabajo.oficina_cubiculos" => "oficina_cubiculos",
            "lugar_trabajo.consulta" => "consulta",
            "lugar_trabajo.tienda" => "tienda",
            "lugar_trabajo.restoran" => "restoran",
            "lugar_trabajo.obra" => "obra",
            _ => work.CareerId == null ? "local" : "oficina",
        };

        /// <summary>Dónde va cada cosa en cada lugar si nadie movió las anclas.</summary>
        public static IReadOnlyDictionary<string, Vector3> DefaultAnchors(string place)
        {
            var anchors = new Dictionary<string, Vector3>
            {
                ["ancla.ventana"] = new Vector3(1.4f, 0f, Depth / 2f),
                ["ancla.planta"] = new Vector3(3.5f, 0f, 1.5f),
                ["ancla.letrero"] = new Vector3(-2.3f, 2.0f, (Depth / 2f) - 0.03f),
            };

            switch (place)
            {
                case "oficina_abierta":
                    anchors["ancla.fila_1"] = new Vector3(0.2f, 0f, 1.2f);
                    anchors["ancla.fila_2"] = new Vector3(0.2f, 0f, -0.8f);
                    anchors["ancla.pizarra"] = new Vector3((-Width / 2f) + 0.02f, 0f, 0.3f);
                    anchors["ancla.puf"] = new Vector3(3.2f, 0f, -1.3f);
                    anchors["ancla.pantalla_extra"] = new Vector3(-0.75f, 1.05f, 0.9f);
                    anchors["ancla.rincon"] = new Vector3(-2.6f, 0f, 1.95f);
                    break;
                case "oficina_cubiculos":
                    anchors["ancla.cubiculo_1"] = new Vector3(-1.8f, 0f, 1.0f);
                    anchors["ancla.cubiculo_2"] = new Vector3(0.8f, 0f, 1.0f);
                    anchors["ancla.cubiculo_3"] = new Vector3(-1.8f, 0f, -1.2f);
                    anchors["ancla.cubiculo_4"] = new Vector3(0.8f, 0f, -1.2f);
                    anchors["ancla.archivadores"] = new Vector3(2.05f, 0f, 2.6f);
                    anchors["ancla.pantalla_extra"] = new Vector3(-1.45f, 1.0f, 0.32f);
                    anchors["ancla.rincon"] = new Vector3(-3.45f, 0f, 2.3f);
                    break;
                case "consulta":
                    anchors["ancla.alfombra"] = Vector3.zero;
                    anchors["ancla.sillon_terapeuta"] = new Vector3(-1.4f, 0f, 0.2f);
                    anchors["ancla.sillon_paciente"] = new Vector3(1.4f, 0f, 0.2f);
                    anchors["ancla.mesa_centro"] = new Vector3(0f, 0f, 0.2f);
                    anchors["ancla.divan"] = new Vector3(-2.6f, 0f, 2.0f);
                    anchors["ancla.libreria"] = new Vector3(2.4f, 0f, 2.7f);
                    anchors["ancla.titulo"] = new Vector3(-0.6f, 1.8f, (Depth / 2f) - 0.01f);
                    break;
                case "local":
                    anchors["ancla.mostrador"] = new Vector3(0f, 0f, 0.6f);
                    anchors["ancla.estantes"] = new Vector3(-0.4f, 0f, 2.75f);
                    break;
                case "tienda":
                    anchors["ancla.vitrina"] = new Vector3(0f, 0f, (Depth / 2f) - 0.35f);
                    anchors["ancla.percheros"] = new Vector3(-1.6f, 0f, 0.6f);
                    anchors["ancla.caja"] = new Vector3(2.4f, 0f, 1.4f);
                    break;
                case "restoran":
                    anchors["ancla.barra"] = new Vector3(-2.2f, 0f, 2.3f);
                    anchors["ancla.mesa_1"] = new Vector3(-1.2f, 0f, 0.2f);
                    anchors["ancla.mesa_2"] = new Vector3(1.4f, 0f, 0.6f);
                    anchors["ancla.mesa_3"] = new Vector3(0.6f, 0f, -1.7f);
                    break;
                case "obra":
                    anchors["ancla.andamio"] = new Vector3(-1.4f, 0f, 2.2f);
                    anchors["ancla.betonera"] = new Vector3(2.2f, 0f, 1.2f);
                    anchors["ancla.arena"] = new Vector3(1.35f, 0f, 0.5f);
                    anchors["ancla.ladrillos"] = new Vector3(-2.6f, 0f, -0.4f);
                    break;
                default:
                    anchors["ancla.escritorio"] = new Vector3(-0.6f, 0f, 1.2f);
                    anchors["ancla.archivador"] = new Vector3(2.4f, 0f, 2.6f);
                    anchors["ancla.pantalla_extra"] = new Vector3(-1.35f, 1.05f, 0.9f);
                    anchors["ancla.rincon"] = new Vector3(-0.6f, 0f, 1.2f);
                    break;
            }

            // La gente, cada una en su puesto.
            foreach (KeyValuePair<string, WorkSpot> spot in WorkSpots.For(place))
            {
                anchors[spot.Key] = spot.Value.Feet;
            }

            anchors[WorkSpots.Agenda] = WorkSpots.AgendaAt(place);
            return anchors;
        }

        public static void Build(ShapeKit kit, WorkplaceView work) => Build(kit, work, null);

        /// <summary>
        /// Arma el lugar de trabajo. Con <paramref name="section"/> (D5c, tu pega que se toca), los
        /// colegas son tu equipo de verdad, cada uno con su id para tocarlo, y tu jefa o jefe
        /// está de pie en su ancla (ancla.jefe).
        /// </summary>
        public static void Build(ShapeKit kit, WorkplaceView work, PlaceView? section)
        {
            string place = PlaceOf(work);
            Anchors anchors = Anchors.Create(kit.Parent, place, DefaultAnchors(place));
            bool nice = work.SalaryRelative >= 2.5;
            Shell(kit, anchors, nice);
            FaceTheCamera(anchors, place);

            switch (place)
            {
                case "oficina_abierta":
                    OpenOffice(kit, anchors, work, section);
                    break;
                case "oficina_cubiculos":
                    Cubicles(kit, anchors, work, section);
                    break;
                case "consulta":
                    Practice(kit, anchors, work, section);
                    break;
                case "local":
                    Counter(kit, anchors, work, section);
                    break;
                case "tienda":
                    Shop(kit, anchors, work, section);
                    break;
                case "restoran":
                    Restaurant(kit, anchors, work, section);
                    break;
                case "obra":
                    Site(kit, anchors, work, section);
                    break;
                default:
                    PlainOffice(kit, anchors, work, section);
                    break;
            }

            if (nice)
            {
                Models.Place(kit, anchors["ancla.planta"], "trabajo.planta", Plant);
            }

            Sign(kit, anchors, work.CompanySizeId);
        }

        /// <summary>
        /// Da vuelta los escritorios (D16b): los modelos nacieron con la silla hacia adelante y la gente quedaba de
        /// espaldas. Así la pantalla queda de espaldas a la cámara y se le ve la cara a quien trabaja.
        /// </summary>
        private static void FaceTheCamera(Anchors anchors, string place)
        {
            string[] desks = place switch
            {
                "oficina_abierta" => new[] { "ancla.fila_1", "ancla.fila_2", "ancla.pantalla_extra" },
                "oficina_cubiculos" => new[] { "ancla.cubiculo_1", "ancla.cubiculo_2", "ancla.cubiculo_3", "ancla.cubiculo_4", "ancla.pantalla_extra" },
                "oficina" => new[] { "ancla.escritorio", "ancla.pantalla_extra" },
                _ => new string[0],
            };
            foreach (string desk in desks)
            {
                anchors[desk].localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        /// <summary>
        /// El letrero con el nombre de la empresa en el muro del fondo: chico y simple en una
        /// mediana, más grande y con un logo de color en una grande. Las chicas no tienen.
        /// </summary>
        private static void Sign(ShapeKit kit, Anchors anchors, string? sizeId)
        {
            bool big = sizeId == "empresa.tamano.grande";
            if (!big && sizeId != "empresa.tamano.mediana")
            {
                return;
            }

            // A la altura de los ojos de la cámara (más arriba lo corta la foto). Una placa oscura,
            // el "nombre" en barras claras y, en una grande, un logo de color. Sin amarillo: es del jugador.
            Models.Place(kit, anchors["ancla.letrero"], big ? "trabajo.letrero_grande" : "trabajo.letrero_mediano", k =>
            {
                float width = big ? 1.8f : 1.2f;
                k.Box("Letrero", Vector3.zero, new Vector3(width, 0.45f, 0.04f), new Color(0.20f, 0.22f, 0.26f));
                float lettersLeft = big ? -0.35f : -0.45f;
                float lettersWidth = width - (big ? 0.6f : 0.25f);
                k.Box("Nombre del letrero", new Vector3(lettersLeft + (lettersWidth / 2f), 0.06f, -0.03f), new Vector3(lettersWidth, 0.1f, 0.02f), new Color(0.93f, 0.93f, 0.90f));
                k.Box("Nombre del letrero", new Vector3(lettersLeft + (lettersWidth * 0.35f), -0.1f, -0.03f), new Vector3(lettersWidth * 0.7f, 0.07f, 0.02f), new Color(0.75f, 0.77f, 0.80f));
                if (big)
                {
                    k.Box("Logo", new Vector3((-width / 2f) + 0.28f, 0f, -0.03f), new Vector3(0.32f, 0.32f, 0.02f), new Color(0.90f, 0.42f, 0.25f));
                }
            });
        }

        /// <summary>Piso, dos muros y una ventana; más luz y madera si el título paga bien.</summary>
        private static void Shell(ShapeKit kit, Anchors anchors, bool nice)
        {
            Color floor = nice ? new Color(0.66f, 0.52f, 0.38f) : new Color(0.55f, 0.57f, 0.60f);
            Color wall = nice ? new Color(0.93f, 0.92f, 0.88f) : new Color(0.84f, 0.84f, 0.80f);
            kit.Box("Piso", new Vector3(0f, -0.05f, 0f), new Vector3(Width, 0.1f, Depth), floor);
            kit.Box("Muro del fondo", new Vector3(0f, 1.4f, (Depth / 2f) + 0.05f), new Vector3(Width, 2.8f, 0.1f), wall);
            kit.Box("Muro lateral", new Vector3((-Width / 2f) - 0.05f, 1.4f, 0f), new Vector3(0.1f, 2.8f, Depth + 0.2f), wall * 0.92f);
            Models.Place(kit, anchors["ancla.ventana"], nice ? "trabajo.ventana_grande" : "trabajo.ventana", k =>
                k.Box("Ventana", new Vector3(0f, 1.7f, -0.01f), new Vector3(nice ? 3.2f : 1.6f, 1.0f, 0.04f), new Color(0.62f, 0.80f, 0.92f)));
        }

        /// <summary>Ingeniería de software y parecidas: mesas largas compartidas, pantallas y una pizarra.</summary>
        private static void OpenOffice(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            // En una microempresa basta una mesa: 6 puestos para 2 personas se ve como oficina vacía.
            int rows = IsMicro(work) ? 1 : 2;
            for (int row = 1; row <= rows; row++)
            {
                Models.Place(kit, anchors[$"ancla.fila_{row}"], "oficina_abierta.mesa", k =>
                {
                    k.Box("Mesa compartida", new Vector3(0f, 0.72f, 0f), new Vector3(5.2f, 0.06f, 1.0f), Desk);
                    for (int seat = 0; seat < 3; seat++)
                    {
                        float x = -1.7f + (seat * 1.7f);
                        k.Box("Pantalla", new Vector3(x, 1.05f, 0.3f), new Vector3(0.7f, 0.42f, 0.04f), Palette.Screen);
                        k.Box("Silla", new Vector3(x, 0.45f, -0.75f), new Vector3(0.5f, 0.1f, 0.5f), Chair);
                    }
                });
            }

            Models.Place(kit, anchors["ancla.pizarra"], "oficina_abierta.pizarra", k =>
                k.Box("Pizarra", new Vector3(0f, 1.5f, 0f), new Vector3(0.04f, 1.1f, 2.0f), Color.white));
            Models.Place(kit, anchors["ancla.puf"], "oficina_abierta.puf", k =>
                k.Ball("Puf", new Vector3(0f, 0.3f, 0f), 0.7f, new Color(0.90f, 0.55f, 0.30f)));

            Player(kit, anchors, work, place);
            SecondScreen(kit, anchors, work.Rank);
            if (work.Rank >= 3)
            {
                // Rincón propio en la punta de la mesa: vidrio entre las dos filas y una planta junto al muro.
                Models.Place(kit, anchors["ancla.rincon"], "oficina_abierta.rincon", k =>
                {
                    Glass(k, new Vector3(0f, 0.9f, 0f), new Vector3(0.05f, 1.8f, 0.9f));
                    Plant(k, new Vector3(-0.9f, 0f, 0f));
                });
            }

            Colleagues(kit, anchors, work, 3, place);
        }

        /// <summary>Contabilidad y parecidas: cubículos con paneles, papeles y archivadores.</summary>
        private static void Cubicles(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Color panel = new Color(0.55f, 0.62f, 0.70f);
            int cubicles = IsMicro(work) ? 2 : 4;
            for (int i = 1; i <= cubicles; i++)
            {
                Models.Place(kit, anchors[$"ancla.cubiculo_{i}"], "oficina_cubiculos.cubiculo", k =>
                {
                    k.Box("Panel", new Vector3(0f, 0.65f, 0.85f), new Vector3(2.2f, 1.3f, 0.06f), panel);
                    k.Box("Panel", new Vector3(-1.1f, 0.65f, 0.2f), new Vector3(0.06f, 1.3f, 1.3f), panel);
                    k.Box("Escritorio", new Vector3(0f, 0.72f, 0.5f), new Vector3(2.0f, 0.06f, 0.6f), Desk);
                    k.Box("Pantalla", new Vector3(0.4f, 1.0f, 0.65f), new Vector3(0.6f, 0.38f, 0.04f), Palette.Screen);
                    k.Box("Papeles", new Vector3(-0.5f, 0.8f, 0.45f), new Vector3(0.4f, 0.1f, 0.3f), Paper);
                });
                // La silla mira hacia -z y el cubículo está dado vuelta.
                Models.Put(kit, anchors[$"ancla.cubiculo_{i}"], "trabajo.silla", new Vector3(0.4f, 0f, -0.22f), 180f);
            }

            Models.Place(kit, anchors["ancla.archivadores"], "trabajo.archivadores", k =>
            {
                for (int i = 0; i < 3; i++)
                {
                    k.Box("Archivador", new Vector3(i * 0.55f, 0.6f, 0f), new Vector3(0.5f, 1.2f, 0.6f), Cabinet);
                }
            });

            Player(kit, anchors, work, place);
            SecondScreen(kit, anchors, work.Rank);
            if (work.Rank >= 3)
            {
                // Cubículo de esquina, con su planta junto al muro (sin vidrio: tapaba a quien trabaja).
                Models.Place(kit, anchors["ancla.rincon"], "trabajo.planta", Plant);
            }

            Colleagues(kit, anchors, work, 2, place);
        }

        /// <summary>Psicología y parecidas: dos sillones frente a frente, diván, libros y el título en la pared.</summary>
        private static void Practice(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Color armchair = new Color(0.45f, 0.35f, 0.50f);
            Models.Place(kit, anchors["ancla.alfombra"], "consulta.alfombra", k =>
                k.Box("Alfombra", new Vector3(0f, 0.01f, 0f), new Vector3(3.6f, 0.02f, 2.6f), new Color(0.78f, 0.62f, 0.48f)));
            Models.Place(kit, anchors["ancla.sillon_terapeuta"], "consulta.sillon_terapeuta", k =>
                k.Box("Sillon del terapeuta", new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.9f), armchair));
            Models.Place(kit, anchors["ancla.sillon_paciente"], "consulta.sillon_paciente", k =>
                k.Box("Sillon del paciente", new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.9f), armchair * 1.1f));
            Models.Place(kit, anchors["ancla.mesa_centro"], "consulta.mesa_centro", k =>
            {
                k.Box("Mesa de centro", new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.5f), new Color(0.55f, 0.40f, 0.28f));
                k.Box("Pañuelos", new Vector3(0f, 0.55f, 0f), new Vector3(0.25f, 0.12f, 0.15f), Paper);
            });
            Models.Place(kit, anchors["ancla.divan"], "consulta.divan", k =>
                k.Box("Divan", new Vector3(0f, 0.3f, 0f), new Vector3(1.8f, 0.6f, 0.8f), new Color(0.35f, 0.45f, 0.40f)));
            Models.Place(kit, anchors["ancla.libreria"], "consulta.libreria", k =>
            {
                k.Box("Libreria", new Vector3(0f, 1.0f, 0f), new Vector3(1.8f, 2.0f, 0.4f), new Color(0.50f, 0.36f, 0.24f));
                for (int i = 0; i < 4; i++)
                {
                    Color book = i % 2 == 0 ? new Color(0.70f, 0.30f, 0.28f) : new Color(0.28f, 0.42f, 0.62f);
                    k.Box("Libros", new Vector3(-0.6f + (i * 0.4f), 0.5f + ((i % 2) * 0.7f), -0.25f), new Vector3(0.32f, 0.35f, 0.1f), book);
                }
            });
            Models.Place(kit, anchors["ancla.titulo"], "consulta.titulo", k =>
                k.Box("Titulo enmarcado", Vector3.zero, new Vector3(0.6f, 0.45f, 0.04f), new Color(0.95f, 0.90f, 0.75f)));

            Player(kit, anchors, work, place);
            Colleagues(kit, anchors, work, 1, place);
        }

        /// <summary>Con título pero sin tipo de lugar en su paquete: un escritorio y un archivador.</summary>
        private static void PlainOffice(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Models.Place(kit, anchors["ancla.escritorio"], "oficina.escritorio", k =>
            {
                k.Box("Escritorio", new Vector3(0f, 0.72f, 0f), new Vector3(2.0f, 0.06f, 0.9f), Desk);
                k.Box("Pantalla", new Vector3(0f, 1.05f, 0.3f), new Vector3(0.7f, 0.42f, 0.04f), Palette.Screen);
                k.Box("Silla", new Vector3(0f, 0.45f, -0.8f), new Vector3(0.5f, 0.1f, 0.5f), Chair);
            });
            Models.Place(kit, anchors["ancla.archivador"], "trabajo.archivador", k =>
                k.Box("Archivador", new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 1.2f, 0.6f), Cabinet));
            Player(kit, anchors, work, place);
            SecondScreen(kit, anchors, work.Rank);
            if (work.Rank >= 3)
            {
                // Oficina propia: vidrio a los dos lados del escritorio, sin tocarlo, y una planta en la esquina.
                Models.Place(kit, anchors["ancla.rincon"], "oficina.rincon", k =>
                {
                    Glass(k, new Vector3(-1.5f, 0.6f, 0f), new Vector3(0.05f, 1.2f, 1.8f));
                    Glass(k, new Vector3(1.7f, 0.6f, 0f), new Vector3(0.05f, 1.2f, 1.8f));
                    Plant(k, new Vector3(-2.1f, 0f, 1.4f));
                });
            }

            Colleagues(kit, anchors, work, 1, place);
        }

        /// <summary>Sin título: un local de atención con mostrador, estantes y caja.</summary>
        private static void Counter(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Models.Place(kit, anchors["ancla.mostrador"], "local.mostrador", k =>
            {
                k.Box("Mostrador", new Vector3(0f, 0.5f, 0f), new Vector3(4.0f, 1.0f, 0.8f), new Color(0.75f, 0.30f, 0.25f));
                k.Box("Caja", new Vector3(1.2f, 1.12f, 0f), new Vector3(0.5f, 0.25f, 0.4f), Palette.Screen);
            });
            Models.Place(kit, anchors["ancla.estantes"], "local.estantes", k =>
            {
                for (int shelf = 0; shelf < 3; shelf++)
                {
                    float y = 0.5f + (shelf * 0.7f);
                    k.Box("Estante", new Vector3(0f, y, 0f), new Vector3(5.0f, 0.06f, 0.4f), new Color(0.60f, 0.46f, 0.32f));
                    for (int item = 0; item < 6; item++)
                    {
                        // Sin amarillo: ese color es solo de la marca del jugador.
                        Color product = item % 3 == 0 ? new Color(0.85f, 0.35f, 0.45f) : item % 3 == 1 ? new Color(0.35f, 0.60f, 0.85f) : new Color(0.55f, 0.75f, 0.40f);
                        k.Box("Producto", new Vector3(-2.0f + (item * 0.8f), y + 0.18f, 0f), new Vector3(0.35f, 0.3f, 0.3f), product);
                    }
                }
            });

            Player(kit, anchors, work, place);
            Colleagues(kit, anchors, work, 1, place);
        }

        /// <summary>Vendedor: una tienda del mall con vitrina, percheros con ropa y la caja.</summary>
        private static void Shop(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Models.Place(kit, anchors["ancla.vitrina"], "tienda.vitrina", k =>
            {
                k.Box("Vitrina", new Vector3(0f, 1.2f, 0f), new Vector3(4.6f, 1.8f, 0.05f), new Color(0.70f, 0.84f, 0.92f));
                k.Box("Marco de la vitrina", new Vector3(0f, 2.15f, 0f), new Vector3(4.7f, 0.1f, 0.12f), new Color(0.25f, 0.26f, 0.30f));
                // Un maniquí con ropa del mes.
                k.Box("Maniqui", new Vector3(-1.2f, 0.9f, -0.25f), new Vector3(0.35f, 1.0f, 0.22f), new Color(0.32f, 0.45f, 0.62f));
                k.Ball("Cabeza del maniqui", new Vector3(-1.2f, 1.55f, -0.25f), 0.24f, new Color(0.90f, 0.88f, 0.84f));
                k.Box("Cartel de oferta", new Vector3(1.4f, 1.5f, -0.04f), new Vector3(0.8f, 0.45f, 0.02f), new Color(0.85f, 0.25f, 0.25f));
            });
            Models.Place(kit, anchors["ancla.percheros"], "tienda.percheros", k =>
            {
                for (int rack = 0; rack < 2; rack++)
                {
                    float z = rack * -1.1f;
                    k.Box("Barra del perchero", new Vector3(0f, 1.25f, z), new Vector3(1.6f, 0.04f, 0.04f), new Color(0.40f, 0.42f, 0.45f));
                    k.Box("Pata del perchero", new Vector3(-0.78f, 0.62f, z), new Vector3(0.04f, 1.25f, 0.04f), new Color(0.40f, 0.42f, 0.45f));
                    k.Box("Pata del perchero", new Vector3(0.78f, 0.62f, z), new Vector3(0.04f, 1.25f, 0.04f), new Color(0.40f, 0.42f, 0.45f));
                    for (int item = 0; item < 5; item++)
                    {
                        Color cloth = item % 3 == 0 ? new Color(0.20f, 0.30f, 0.50f) : item % 3 == 1 ? new Color(0.80f, 0.80f, 0.78f) : new Color(0.55f, 0.25f, 0.30f);
                        k.Box("Prenda", new Vector3(-0.6f + (item * 0.3f), 0.95f, z), new Vector3(0.08f, 0.55f, 0.4f), cloth);
                    }
                }
            });
            Models.Place(kit, anchors["ancla.caja"], "tienda.caja", k =>
            {
                k.Box("Meson de la caja", new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1.0f, 0.6f), new Color(0.88f, 0.87f, 0.84f));
                k.Box("Caja registradora", new Vector3(0.3f, 1.12f, 0f), new Vector3(0.45f, 0.25f, 0.35f), Palette.Screen);
                k.Box("Bolsas", new Vector3(-0.45f, 1.1f, 0f), new Vector3(0.35f, 0.2f, 0.25f), new Color(0.95f, 0.95f, 0.93f));
            });

            Player(kit, anchors, work, place);
            Colleagues(kit, anchors, work, 3, place);
        }

        /// <summary>Garzón: un salón con barra, mesas puestas y la ventanilla de la cocina.</summary>
        private static void Restaurant(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Color wood = new Color(0.52f, 0.36f, 0.24f);
            Color cloth = new Color(0.95f, 0.94f, 0.90f);
            Models.Place(kit, anchors["ancla.barra"], "restoran.barra", k =>
            {
                k.Box("Barra", new Vector3(0f, 0.55f, 0f), new Vector3(2.8f, 1.1f, 0.6f), wood);
                k.Box("Cubierta de la barra", new Vector3(0f, 1.12f, 0f), new Vector3(2.9f, 0.05f, 0.7f), new Color(0.25f, 0.22f, 0.20f));
                k.Box("Ventanilla de la cocina", new Vector3(0.4f, 1.7f, 0.6f), new Vector3(1.4f, 0.6f, 0.04f), new Color(0.95f, 0.80f, 0.55f));
                for (int i = 0; i < 4; i++)
                {
                    k.Box("Botella", new Vector3(-1.1f + (i * 0.25f), 1.3f, 0.1f), new Vector3(0.08f, 0.3f, 0.08f), i % 2 == 0 ? new Color(0.30f, 0.45f, 0.30f) : new Color(0.50f, 0.25f, 0.20f));
                }
            });
            int tables = IsMicro(work) ? 2 : 3;
            for (int i = 1; i <= tables; i++)
            {
                Models.Place(kit, anchors[$"ancla.mesa_{i}"], "restoran.mesa", k =>
                {
                    k.Box("Mesa", new Vector3(0f, 0.72f, 0f), new Vector3(1.1f, 0.05f, 1.1f), cloth);
                    k.Box("Pata de la mesa", new Vector3(0f, 0.36f, 0f), new Vector3(0.1f, 0.72f, 0.1f), wood);
                    k.Box("Silla", new Vector3(-0.8f, 0.45f, 0f), new Vector3(0.45f, 0.08f, 0.45f), wood);
                    k.Box("Silla", new Vector3(0.8f, 0.45f, 0f), new Vector3(0.45f, 0.08f, 0.45f), wood);
                    k.Box("Plato", new Vector3(-0.25f, 0.77f, 0f), new Vector3(0.28f, 0.02f, 0.28f), Color.white);
                    k.Box("Plato", new Vector3(0.25f, 0.77f, 0f), new Vector3(0.28f, 0.02f, 0.28f), Color.white);
                });
            }

            Player(kit, anchors, work, place);
            Colleagues(kit, anchors, work, 3, place);
        }

        /// <summary>Maestro: una obra con andamio, betonera, ladrillos y cascos.</summary>
        private static void Site(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            Color steel = new Color(0.45f, 0.47f, 0.50f);
            Models.Place(kit, anchors["ancla.andamio"], "obra.andamio", k =>
            {
                k.Box("Muro en obra", new Vector3(0f, 1.2f, 0.4f), new Vector3(3.2f, 2.4f, 0.2f), new Color(0.68f, 0.66f, 0.62f));
                for (int x = 0; x < 3; x++)
                {
                    k.Box("Pilar del andamio", new Vector3(-1.4f + (x * 1.4f), 1.1f, 0f), new Vector3(0.06f, 2.2f, 0.06f), steel);
                }

                k.Box("Tablón del andamio", new Vector3(0f, 1.2f, 0f), new Vector3(3.0f, 0.06f, 0.5f), new Color(0.70f, 0.55f, 0.35f));
                k.Box("Malla de seguridad", new Vector3(0f, 1.8f, -0.25f), new Vector3(3.0f, 0.9f, 0.02f), new Color(0.30f, 0.60f, 0.35f));
            });
            Models.Place(kit, anchors["ancla.betonera"], "obra.betonera", k =>
            {
                k.Ball("Tambor de la betonera", new Vector3(0f, 0.8f, 0f), 0.8f, new Color(0.85f, 0.45f, 0.20f));
                k.Box("Base de la betonera", new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.6f), steel);
                k.Box("Saco de cemento", new Vector3(0.8f, 0.15f, 0.2f), new Vector3(0.45f, 0.3f, 0.3f), new Color(0.85f, 0.82f, 0.72f));
                k.Box("Saco de cemento", new Vector3(0.8f, 0.42f, 0.2f), new Vector3(0.45f, 0.25f, 0.3f), new Color(0.82f, 0.79f, 0.70f));
            });
            Models.Put(kit, anchors["ancla.arena"], "obra.arena", Vector3.zero, 0f);
            Models.Place(kit, anchors["ancla.ladrillos"], "obra.ladrillos", k =>
            {
                for (int row = 0; row < 3; row++)
                {
                    k.Box("Ladrillos", new Vector3(0f, 0.12f + (row * 0.22f), 0f), new Vector3(0.9f, 0.2f, 0.6f), new Color(0.70f, 0.35f, 0.25f));
                }

                k.Box("Carretilla", new Vector3(0.9f, 0.3f, 0.9f), new Vector3(0.6f, 0.3f, 0.9f), new Color(0.25f, 0.40f, 0.60f));
            });

            Player(kit, anchors, work, place);
            Colleagues(kit, anchors, work, 3, place);
        }

        /// <summary>
        /// Lo que se gana subiendo de cargo (el rango lo calcula el núcleo): desde el segundo
        /// ascenso, una segunda pantalla. Desde el tercero, cada tipo de lugar arma su propio
        /// rincón (vidrio y planta) donde no choque con los muebles.
        /// </summary>
        private static void SecondScreen(ShapeKit kit, Anchors anchors, int rank)
        {
            if (rank >= 2)
            {
                Models.Place(kit, anchors["ancla.pantalla_extra"], "trabajo.pantalla_extra", k =>
                    k.Box("Segunda pantalla", Vector3.zero, new Vector3(0.7f, 0.42f, 0.04f), Palette.Screen));
            }
        }

        /// <summary>Un panel de vidrio con marco oscuro arriba, para que se distinga del fondo claro.</summary>
        private static void Glass(ShapeKit kit, Vector3 center, Vector3 size)
        {
            kit.Box("Vidrio", center, size, new Color(0.58f, 0.78f, 0.90f));
            Vector3 top = center + new Vector3(0f, size.y / 2f, 0f);
            Vector3 frame = new Vector3(Mathf.Max(size.x, 0.08f), 0.06f, Mathf.Max(size.z, 0.08f));
            kit.Box("Marco", top, frame, new Color(0.30f, 0.32f, 0.36f));
        }

        /// <summary>
        /// Los colegas que haya, cada uno trabajando en su puesto (<see cref="WorkSpots"/>). En tu pega que se
        /// toca (<paramref name="place"/>) son tu equipo real: los primeros en los puestos del lugar, el resto de
        /// pie adelante, y tu jefa o jefe en ancla.jefe.
        /// </summary>
        private static void Colleagues(ShapeKit kit, Anchors anchors, WorkplaceView work, int count, PlaceView? place)
        {
            IReadOnlyDictionary<string, WorkSpot> spots = WorkSpots.For(PlaceOf(work));
            if (place != null)
            {
                // En una microempresa hay menos muebles: los puestos que faltan no se usan.
                int seats = 0;
                while (spots.ContainsKey(WorkSpots.Mate(seats + 1)) && (!IsMicro(work) || seats < 1))
                {
                    seats++;
                }

                for (int i = 0; i < place.People.Count && i < seats + WorkSpots.StandingSpots; i++)
                {
                    PlacePersonView mate = place.People[i];
                    string spot = i < seats ? WorkSpots.Mate(i + 1) : WorkSpots.OnFoot(i - seats + 1);
                    // Quien queda de pie sin nadie al lado no conversa: mira su celular.
                    bool alone = i == place.People.Count - 1 && i >= seats && (i - seats) % 2 == 0;
                    PersonStance stance = alone ? new PersonStance(PersonDoing.Phone) { Helmet = spots[spot].Stance.Helmet } : spots[spot].Stance;
                    PlaceBuilder.Named(kit, PlaceBuilder.PersonPrefix + mate.Id, k => Person(k, anchors, spot, spots[spot].Turn, stance, mate.Figure, i + 1));
                }

                if (place.Lead != null)
                {
                    PlacePersonView boss = place.Lead;
                    WorkSpot stand = spots[WorkSpots.Boss];
                    PlaceBuilder.Named(kit, PlaceBuilder.PersonPrefix + boss.Id, k => Person(k, anchors, WorkSpots.Boss, stand.Turn, stand.Stance, boss.Figure, 0));
                }

                return;
            }

            // Sin tu equipo real: en una microempresa trabaja una persona más, en una pequeña dos; en el resto, todos los del lugar.
            int limit = IsMicro(work) ? 1 : work.CompanySizeId == "empresa.tamano.pequena" ? 2 : count;
            for (int index = 1; index <= Mathf.Min(count, limit); index++)
            {
                var person = new HomeMemberView(-index, string.Empty, string.Empty, 35, LifeStage.Adult, index % 2 == 0, false);
                WorkSpot spot = spots[WorkSpots.Mate(index)];
                Person(kit, anchors, WorkSpots.Mate(index), spot.Turn, spot.Stance, person, index);
            }
        }

        /// <summary>
        /// El jugador en su puesto. En el trabajo solo lleva la bolita sobre la cabeza: el círculo del piso
        /// queda bajo los muebles y se asomaba lejos de él, entre paneles.
        /// </summary>
        private static void Player(ShapeKit kit, Anchors anchors, WorkplaceView work, PlaceView? place)
        {
            WorkSpot spot = WorkSpots.For(PlaceOf(work))[WorkSpots.Player];
            Person(kit, anchors, WorkSpots.Player, spot.Turn, spot.Stance, work.Player, 0);
            if (place != null && place.Things.Any(t => t.Id == PlaceView.Agenda))
            {
                // Tu agenda azul, sobre un mueble a tu lado: se toca para ver las tareas del mes.
                Vector3 top = anchors[WorkSpots.Agenda].localPosition;
                PlaceBuilder.Named(kit, PlaceView.Agenda, k =>
                    k.Box("Agenda", top, new Vector3(0.34f, 0.05f, 0.26f), new Color(0.17f, 0.29f, 0.48f)));
            }
        }

        private static void Person(ShapeKit kit, Anchors anchors, string anchor, float turn, PersonStance stance, HomeMemberView member, int index) =>
            RoomBuilder.Person(kit, member, anchors[anchor].localPosition, index, Quaternion.Euler(0f, turn, 0f), stance, markerSize: 0f);

        private static bool IsMicro(WorkplaceView work) => work.CompanySizeId == "empresa.tamano.micro";

        private static void Plant(ShapeKit kit) => Plant(kit, Vector3.zero);

        private static void Plant(ShapeKit kit, Vector3 at)
        {
            kit.Box("Macetero", at + new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.5f, 0.4f), new Color(0.60f, 0.38f, 0.26f));
            kit.Ball("Planta", at + new Vector3(0f, 0.8f, 0f), 0.7f, new Color(0.30f, 0.55f, 0.30f));
        }
    }
}

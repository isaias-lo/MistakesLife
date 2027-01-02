#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Dibuja los objetos que dependen de la vida del jugador (<see cref="HomeView.SceneObjects"/>):
    /// libros si estudia, el diploma si se tituló, cuentas rojas si está moroso, remedios si
    /// está enfermo... Cuándo aparece cada uno lo decide su condición en el paquete
    /// (packs/base/scene/); aquí solo se sabe cómo se ve y dónde va. Un id que esta pantalla
    /// no conoce se salta, así un paquete nuevo nunca rompe el juego.
    /// </summary>
    public static class SceneObjectBuilder
    {
        /// <summary>
        /// Los objetos de la pieza, cada uno en su ancla (<see cref="RoomBuilder.DefaultAnchors"/>).
        /// Si existe Resources/Modelos/&lt;id&gt;.prefab (por ejemplo escena.casa.diploma.prefab),
        /// se usa ese modelo en vez de la forma simple.
        /// </summary>
        public static void BuildRoomObjects(ShapeKit kit, HomeView home, Anchors anchors)
        {
            foreach (string id in home.SceneObjects)
            {
                string? anchor = AnchorOf(id);
                if (anchor != null)
                {
                    GameObject placed = PlaceObject(kit, anchors[anchor], id, home.BankId);
                    if (id == Nightstand && home.HasKitchen)
                    {
                        ClearOfKitchen(placed.transform, anchors);
                    }
                }
            }
        }

        private const string Nightstand = "escena.casa.licencia_reposo";

        /// <summary>
        /// En las casas chicas la cocina queda pegada a la cabecera: ahí el velador se corre hacia los pies de la
        /// cama, para que no atraviese el mueble.
        /// </summary>
        private static void ClearOfKitchen(Transform nightstand, Anchors anchors)
        {
            Vector3 gap = anchors["ancla.cocina"].position - (anchors["ancla.cama"].position + new Vector3(1.36f, 0f, 0.72f));
            if (Mathf.Abs(gap.x) < 0.70f && Mathf.Abs(gap.z) < 0.50f)
            {
                nightstand.localPosition += new Vector3(0f, 0f, -0.55f);
            }
        }

        /// <summary>
        /// Pone un objeto de la casa en su ancla (su modelo de Blender o la forma simple) y, si es una de
        /// tus tarjetas, el logo de <paramref name="bankId"/> encima. La usa también la vitrina de capturas.
        /// </summary>
        public static GameObject PlaceObject(ShapeKit kit, Transform anchor, string id, string? bankId)
        {
            GameObject placed = Models.Place(kit, anchor, id, k => DrawSimple(k, id));
            BankLogo(placed.transform, id, bankId);
            return placed;
        }

        /// <summary>
        /// El logo de tu banco impreso arriba a la derecha de tus tarjetas, como en una de verdad (idea 9
        /// de los logos). Las medidas son las de los modelos de Blender (escena.casa.billetera_tarjeta.py
        /// y tarjetas.py): centro de la tarjeta, giro y altura de su cara de arriba.
        /// </summary>
        private static void BankLogo(Transform holder, string id, string? bankId)
        {
            Vector3 center;
            float yaw;
            if (id == "escena.casa.billetera_tarjeta")
            {
                center = new Vector3(0.20f, 0.4613f, 0.38f);
                yaw = 14f;
            }
            else if (id == "escena.casa.tarjeta_clasica" || id == "escena.casa.tarjeta_gold" || id == "escena.casa.tarjeta_platinum" || id == "escena.casa.tarjeta_black")
            {
                center = new Vector3(0.30f, 0.4416f, 0.33f);
                yaw = 22f;
            }
            else
            {
                return;
            }

            // Arriba a la derecha de la tarjeta (en los modelos, "arriba" es hacia -z), lejos del chip y de los números.
            Vector3 corner = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.028f, 0f, -0.016f);
            LogoDecal.Place(holder, bankId, center + corner, LogoDecal.OnTable(yaw), CardLogoSize);
        }

        /// <summary>El lado del logo del banco en una tarjeta (85,6 x 54 mm): 13 mm, como el de un banco de verdad.</summary>
        private const float CardLogoSize = 0.013f;

        /// <summary>En qué ancla va cada objeto. Un id que esta pantalla no conoce se salta.</summary>
        private static string? AnchorOf(string id) => id switch
        {
            "escena.casa.libros" => "ancla.mesa",
            "escena.casa.cuaderno_apuntes" => "ancla.mesa",
            "escena.casa.credencial_u" => "ancla.mesa",
            "escena.casa.credencial_pega" => "ancla.puerta",
            "escena.casa.polera_tienda" => "ancla.puerta",
            "escena.casa.delantal_garzon" => "ancla.puerta",
            "escena.casa.casco_obra" => "ancla.puerta",
            "escena.casa.caja_pega" => "ancla.puerta",
            "escena.casa.cosas_companero" => "ancla.puerta",
            "escena.casa.negocio" => "ancla.mesa",
            "escena.casa.maleta" => "ancla.ropero",
            "escena.casa.comprobante_cae" => "ancla.mesa",
            "escena.casa.notebook" => "ancla.mesa",
            "escena.casa.agenda_pega" => "ancla.mesa",
            "escena.casa.avisos_trabajo" => "ancla.mesa",
            "escena.casa.cuentas" => "ancla.mesa",
            "escena.casa.remedios" => "ancla.mesa",
            "escena.casa.cigarros" => "ancla.mesa",
            "escena.casa.contrato_arriendo" => "ancla.mesa",
            "escena.casa.llaves" => "ancla.mesa",
            "escena.casa.bolsas_super" => "ancla.cocina",
            "escena.casa.cartas_rechazo" => "ancla.mesa",
            "escena.casa.velas" => "ancla.mesa",
            "escena.casa.celular" => "ancla.mesa",
            "escena.casa.celular_avisos" => "ancla.mesa",
            "escena.casa.billetera_tarjeta" => "ancla.mesa",
            "escena.casa.hoja_credito" => "ancla.mesa",
            "escena.casa.libreta_ahorro" => "ancla.mesa",
            "escena.casa.certificado_deposito" => "ancla.mesa",
            "escena.casa.tarjeta_clasica" => "ancla.mesa",
            "escena.casa.tarjeta_gold" => "ancla.mesa",
            "escena.casa.tarjeta_platinum" => "ancla.mesa",
            "escena.casa.tarjeta_black" => "ancla.mesa",
            "escena.casa.ropa_entrevista" => "ancla.ropero",
            "escena.casa.mochila_emergencia" => "ancla.puerta",
            "escena.casa.tarjeta_transporte" => "ancla.puerta",
            "escena.casa.zapatillas" => "ancla.puerta",
            "escena.casa.mochila_escolar" => "ancla.puerta",
            "escena.casa.delantal_jardin" => "ancla.puerta",
            "escena.casa.router" => "ancla.tele",
            "escena.casa.alcancia" => "ancla.mesa",
            "escena.casa.sobre_aporte" => "ancla.mesa",
            "escena.casa.bono_y_receta" => "ancla.mesa",
            "escena.casa.carpeta_isapre" => "ancla.mesa",
            "escena.casa.aviso_remate" => "ancla.mesa",
            "escena.casa.licencia_reposo" => "ancla.cama",
            "escena.casa.camarote" => "ancla.cama",
            "escena.casa.muletas" => "ancla.cama",
            "escena.casa.tripode_aro" => "ancla.cama",
            "escena.casa.resfriado" => "ancla.cama",
            "escena.casa.guatero" => "ancla.cama",
            "escena.casa.silla_ruedas" => "ancla.cama",
            "escena.casa.baston" => "ancla.cama",
            "escena.casa.barra_apoyo" => "ancla.cama",
            "escena.casa.baston_guiador" => "ancla.cama",
            "escena.casa.silla_brazos" => "ancla.cama",
            "escena.casa.lupa_luz" => "ancla.mesa",
            "escena.casa.tensiometro" => "ancla.mesa",
            "escena.casa.bolsas_tiendas" => "ancla.cama",
            "escena.casa.sello_embargo" => "ancla.tele",
            "escena.casa.carta_tribunal" => "ancla.puerta",
            "escena.casa.foto_matrimonio" => "ancla.cuadro_izquierda",
            "escena.casa.calendario_visitas" => "ancla.muro_lateral",
            "escena.casa.certificado_deudor" => "ancla.mesa",
            "escena.casa.frazada" => "ancla.sillon",
            "escena.casa.estufa" => "ancla.sillon",
            "escena.casa.grietas" => "ancla.muro_lateral",
            "escena.casa.bebidas" => "ancla.cocina",
            "escena.casa.mochila" => "ancla.mochila",
            "escena.casa.diploma" => "ancla.cuadro_izquierda",
            "escena.casa.foto_pareja" => "ancla.cuadro_derecha",
            "escena.casa.flores" => "ancla.ventana",
            "escena.casa.desorden" => "ancla.piso",
            "escena.casa.juguetes" => "ancla.piso",
            "escena.casa.foto_recuerdo" => "ancla.muro_lateral",
            "escena.casa.recuerdo_herencia" => "ancla.muro_lateral",
            "escena.casa.maquina_coser" => "ancla.muro_lateral",
            "escena.casa.radio_antigua" => "ancla.muro_lateral",
            "escena.casa.parlante" => "ancla.tele",
            "escena.casa.foto_ahijado" => "ancla.muro_lateral",
            "escena.casa.postal_amigo_lejos" => "ancla.muro_lateral",
            "escena.casa.foto_viaje_pareja" => "ancla.cuadro_derecha",
            "escena.casa.foto_pareja_luto" => "ancla.cuadro_derecha",
            "escena.casa.dos_tazas" => "ancla.mesa",
            "escena.casa.tarjetas_presentacion" => "ancla.mesa",
            "escena.casa.mecedora" => "ancla.mecedora",
            "escena.casa.camiseta_seleccion" => "ancla.muro_lateral",
            "escena.casa.tarjeta_refri" => "ancla.muro_lateral",
            "escena.casa.afiche_lista" => "ancla.muro_lateral",
            "escena.casa.folletos_estudios" => "ancla.mesa",
            "escena.casa.prueba_refri" => "ancla.muro_lateral",
            "escena.casa.ecografia" => "ancla.muro_lateral",
            "escena.casa.cosas_bebe" => "ancla.muro_lateral",
            "escena.casa.citacion_apoderado" => "ancla.mesa",
            "escena.casa.post_its_proyecto" => "ancla.muro_lateral",
            "escena.casa.tesis_empastada" => "ancla.mesa",
            "escena.casa.facsimiles_paes" => "ancla.mesa",
            "escena.casa.resultados_paes" => "ancla.muro_lateral",
            "escena.casa.acta_centro" => "ancla.mesa",
            "escena.casa.guitarra" => "ancla.sillon",
            "escena.casa.pelota_futbol" => "ancla.puerta",
            "escena.casa.libreto_teatro" => "ancla.mesa",
            "escena.casa.vela_recuerdo" => "ancla.mesa",
            _ => null,
        };

        /// <summary>La forma simple de reserva de cada objeto, medida desde su ancla.</summary>
        /// <summary>El color de la tarjeta de crédito de cada nivel (como en sus modelos de Blender).</summary>
        private static Color CreditCardColor(string id) => id switch
        {
            "escena.casa.tarjeta_gold" => new Color(0.74f, 0.60f, 0.32f),
            "escena.casa.tarjeta_platinum" => new Color(0.46f, 0.48f, 0.52f),
            "escena.casa.tarjeta_black" => new Color(0.06f, 0.06f, 0.07f),
            _ => new Color(0.62f, 0.66f, 0.70f),
        };

        private static void DrawSimple(ShapeKit kit, string id)
        {
            switch (id)
            {
                case "escena.casa.libros":
                    Books(kit, new Vector3(-0.45f, 0.44f, -0.15f));
                    break;
                case "escena.casa.cuaderno_apuntes":
                    // Estudiaste de verdad este año (D5a): un cuaderno abierto con sus apuntes y un lápiz encima.
                    GameObject notebook = kit.Box("Cuaderno de apuntes", new Vector3(-0.05f, 0.446f, 0.05f), new Vector3(0.24f, 0.008f, 0.17f), Palette.Paper);
                    notebook.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);
                    kit.Box("Lomo del cuaderno", new Vector3(-0.05f, 0.451f, 0.05f), new Vector3(0.008f, 0.004f, 0.17f), new Color(0.30f, 0.42f, 0.62f));
                    kit.Box("Apuntes", new Vector3(-0.11f, 0.451f, 0.05f), new Vector3(0.08f, 0.002f, 0.1f), new Color(0.55f, 0.60f, 0.72f));
                    GameObject pencil = kit.Box("Lápiz", new Vector3(0.04f, 0.455f, 0.08f), new Vector3(0.16f, 0.012f, 0.012f), new Color(0.93f, 0.76f, 0.25f));
                    pencil.transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
                    break;
                case "escena.casa.credencial_u":
                    // La credencial de la U (o del CFT o instituto) con su cordón, sobre la mesa.
                    kit.Box("Credencial de estudiante", new Vector3(-0.15f, 0.445f, -0.3f), new Vector3(0.14f, 0.01f, 0.09f), Palette.Paper);
                    kit.Box("Foto de la credencial", new Vector3(-0.19f, 0.452f, -0.3f), new Vector3(0.04f, 0.005f, 0.05f), new Color(0.55f, 0.45f, 0.38f));
                    kit.Box("Cordón de la credencial", new Vector3(-0.15f, 0.443f, -0.22f), new Vector3(0.22f, 0.006f, 0.015f), new Color(0.20f, 0.30f, 0.55f));
                    break;
                case "escena.casa.credencial_pega":
                    // La tarjeta del trabajo colgada de su cordón en un gancho junto a la puerta, lista para mañana.
                    kit.Box("Gancho de la tarjeta del trabajo", new Vector3(0.03f, 1.35f, 0.52f), new Vector3(0.04f, 0.04f, 0.04f), Palette.DarkWood);
                    kit.Box("Cordón de la tarjeta del trabajo", new Vector3(0.04f, 1.24f, 0.52f), new Vector3(0.01f, 0.2f, 0.012f), new Color(0.55f, 0.18f, 0.16f));
                    kit.Box("Tarjeta del trabajo", new Vector3(0.045f, 1.1f, 0.52f), new Vector3(0.008f, 0.11f, 0.08f), Palette.Paper);
                    kit.Box("Foto de la tarjeta", new Vector3(0.05f, 1.12f, 0.52f), new Vector3(0.004f, 0.04f, 0.035f), new Color(0.55f, 0.45f, 0.38f));
                    break;
                case "escena.casa.polera_tienda":
                    // La polera de la tienda en su colgador, con la piocha del nombre prendida.
                    kit.Box("Gancho de la polera", new Vector3(0.03f, 1.35f, 0.3f), new Vector3(0.04f, 0.04f, 0.04f), Palette.DarkWood);
                    kit.Box("Polera de la tienda", new Vector3(0.05f, 1.12f, 0.3f), new Vector3(0.02f, 0.4f, 0.3f), new Color(0.20f, 0.24f, 0.32f));
                    kit.Box("Manga de la polera", new Vector3(0.05f, 1.26f, 0.12f), new Vector3(0.02f, 0.12f, 0.08f), new Color(0.20f, 0.24f, 0.32f));
                    kit.Box("Manga de la polera", new Vector3(0.05f, 1.26f, 0.48f), new Vector3(0.02f, 0.12f, 0.08f), new Color(0.20f, 0.24f, 0.32f));
                    kit.Box("Piocha con el nombre", new Vector3(0.065f, 1.2f, 0.38f), new Vector3(0.006f, 0.03f, 0.07f), Palette.Paper);
                    break;
                case "escena.casa.delantal_garzon":
                    // El delantal negro largo del restorán y la libreta de comandas en el bolsillo.
                    kit.Box("Gancho del delantal del restorán", new Vector3(0.03f, 1.35f, 0.3f), new Vector3(0.04f, 0.04f, 0.04f), Palette.DarkWood);
                    kit.Box("Delantal del restorán", new Vector3(0.045f, 1.02f, 0.3f), new Vector3(0.012f, 0.62f, 0.3f), new Color(0.12f, 0.12f, 0.14f));
                    kit.Box("Bolsillo del delantal", new Vector3(0.055f, 0.95f, 0.3f), new Vector3(0.008f, 0.1f, 0.22f), new Color(0.18f, 0.18f, 0.20f));
                    kit.Box("Libreta de comandas", new Vector3(0.062f, 1.0f, 0.24f), new Vector3(0.006f, 0.08f, 0.06f), Palette.Paper);
                    break;
                case "escena.casa.casco_obra":
                    // El casco blanco y los zapatos de seguridad en el suelo, junto a la puerta.
                    kit.Ball("Casco de la obra", new Vector3(0.32f, 0.1f, 0.05f), 0.24f, new Color(0.95f, 0.95f, 0.93f));
                    kit.Box("Visera del casco", new Vector3(0.32f, 0.04f, -0.08f), new Vector3(0.18f, 0.015f, 0.08f), new Color(0.92f, 0.92f, 0.90f));
                    for (int boot = 0; boot < 2; boot++)
                    {
                        float bootZ = -0.25f - (boot * 0.14f);
                        kit.Box("Zapato de seguridad", new Vector3(0.32f, 0.06f, bootZ), new Vector3(0.28f, 0.12f, 0.11f), new Color(0.35f, 0.25f, 0.18f));
                        kit.Box("Puntera del zapato", new Vector3(0.45f, 0.06f, bootZ), new Vector3(0.04f, 0.1f, 0.1f), new Color(0.25f, 0.18f, 0.12f));
                    }

                    break;
                case "escena.casa.caja_pega":
                    // Renunciaste: la caja de cartón con tus cosas de la pega, a medio llenar junto a la puerta.
                    kit.Box("Caja con tus cosas de la pega", new Vector3(0.62f, 0.14f, 0.3f), new Vector3(0.4f, 0.28f, 0.3f), new Color(0.72f, 0.55f, 0.36f));
                    kit.Box("Taza de la pega", new Vector3(0.55f, 0.32f, 0.26f), new Vector3(0.08f, 0.1f, 0.08f), Color.white);
                    kit.Box("Carpeta de la pega", new Vector3(0.7f, 0.33f, 0.34f), new Vector3(0.03f, 0.12f, 0.2f), new Color(0.20f, 0.35f, 0.60f));
                    break;
                case "escena.casa.cosas_companero":
                    // Vives con un amigo: sus zapatillas y su mochila, de otro color que las tuyas, junto a la puerta.
                    kit.Box("Mochila de tu compañero de casa", new Vector3(0.12f, 0.2f, -0.62f), new Vector3(0.3f, 0.4f, 0.2f), new Color(0.24f, 0.52f, 0.36f));
                    for (int shoe = 0; shoe < 2; shoe++)
                    {
                        kit.Box("Zapatilla de tu compañero de casa", new Vector3(0.5f, 0.05f, -0.58f - (shoe * 0.13f)), new Vector3(0.26f, 0.1f, 0.1f), new Color(0.92f, 0.92f, 0.95f));
                    }

                    break;
                case "escena.casa.negocio":
                    // Tienes un negocio con un socio: la caja chica metálica y el cuaderno de cuentas sobre la mesa.
                    kit.Box("Caja chica del negocio", new Vector3(-0.25f, 0.48f, 0.25f), new Vector3(0.2f, 0.08f, 0.14f), new Color(0.25f, 0.42f, 0.36f));
                    kit.Box("Manilla de la caja chica", new Vector3(-0.25f, 0.53f, 0.25f), new Vector3(0.08f, 0.015f, 0.02f), new Color(0.7f, 0.7f, 0.72f));
                    kit.Box("Cuaderno de cuentas del negocio", new Vector3(-0.02f, 0.45f, 0.27f), new Vector3(0.16f, 0.02f, 0.22f), new Color(0.60f, 0.20f, 0.18f));
                    break;
                case "escena.casa.maleta":
                    // Vacaciones ganadas y sin tomar: la maleta espera parada al lado del ropero.
                    kit.Box("Maleta", new Vector3(0.45f, 0.3f, -0.3f), new Vector3(0.36f, 0.5f, 0.18f), new Color(0.55f, 0.18f, 0.16f));
                    kit.Box("Manilla de la maleta", new Vector3(0.45f, 0.58f, -0.3f), new Vector3(0.12f, 0.03f, 0.03f), new Color(0.15f, 0.15f, 0.16f));
                    kit.Box("Correa de la maleta", new Vector3(0.45f, 0.3f, -0.395f), new Vector3(0.36f, 0.04f, 0.01f), new Color(0.85f, 0.75f, 0.45f));
                    break;
                case "escena.casa.comprobante_cae":
                    // El comprobante del crédito de estudios, doblado bajo un clip, al lado de las cuentas.
                    kit.Box("Comprobante del crédito de estudios", new Vector3(0.05f, 0.444f, -0.32f), new Vector3(0.16f, 0.006f, 0.21f), new Color(0.93f, 0.92f, 0.86f));
                    kit.Box("Franja del crédito", new Vector3(0.05f, 0.448f, -0.40f), new Vector3(0.16f, 0.003f, 0.03f), new Color(0.20f, 0.35f, 0.60f));
                    kit.Box("Clip", new Vector3(0.0f, 0.45f, -0.25f), new Vector3(0.02f, 0.008f, 0.05f), new Color(0.7f, 0.7f, 0.72f));
                    break;
                case "escena.casa.mochila":
                    kit.Box("Mochila", new Vector3(0f, 0.22f, 0f), new Vector3(0.4f, 0.44f, 0.24f), new Color(0.25f, 0.45f, 0.75f));
                    kit.Box("Bolsillo de la mochila", new Vector3(0f, 0.16f, -0.13f), new Vector3(0.3f, 0.2f, 0.04f), new Color(0.20f, 0.36f, 0.60f));
                    break;
                case "escena.casa.diploma":
                    Picture(kit, "Diploma", Vector3.zero, new Vector2(0.7f, 0.5f), Palette.Paper);
                    kit.Ball("Sello del diploma", new Vector3(0.2f, -0.13f, -0.03f), 0.08f, new Color(0.85f, 0.65f, 0.20f));
                    break;
                case "escena.casa.notebook":
                    kit.Box("Notebook", new Vector3(0.3f, 0.455f, 0.15f), new Vector3(0.5f, 0.03f, 0.34f), new Color(0.25f, 0.26f, 0.30f));
                    GameObject screen = kit.Box("Pantalla del notebook", new Vector3(0.3f, 0.61f, 0.32f), new Vector3(0.5f, 0.32f, 0.03f), new Color(0.35f, 0.60f, 0.85f));
                    screen.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                    break;
                case "escena.casa.avisos_trabajo":
                    kit.Box("Diario con avisos", new Vector3(-0.3f, 0.45f, 0.25f), new Vector3(0.5f, 0.02f, 0.36f), new Color(0.82f, 0.82f, 0.80f));
                    kit.Shape(PrimitiveType.Cylinder, "Aviso marcado", new Vector3(-0.22f, 0.465f, 0.2f), new Vector3(0.14f, 0.005f, 0.14f), Palette.Alarm);
                    break;
                case "escena.casa.cuentas":
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 place = new Vector3(-0.1f + (i * 0.07f), 0.45f + (i * 0.015f), -0.32f + (i * 0.03f));
                        GameObject bill = kit.Box("Cuenta impaga", place, new Vector3(0.32f, 0.012f, 0.2f), i % 2 == 0 ? Palette.Alarm : Palette.Paper);
                        bill.transform.localRotation = Quaternion.Euler(0f, i * 17f, 0f);
                    }

                    break;
                case "escena.casa.llaves":
                    // Vives en tu casa propia (D7b-2a-3): la carpeta de la escritura con las llaves encima (reserva mínima; el modelo es de Blender).
                    GameObject deed = kit.Box("Carpeta de la escritura", new Vector3(-0.36f, 0.442f, 0.08f), new Vector3(0.23f, 0.004f, 0.34f), new Color(0.16f, 0.26f, 0.48f));
                    deed.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);
                    kit.Box("Llaves", new Vector3(-0.33f, 0.447f, 0.02f), new Vector3(0.06f, 0.003f, 0.05f), new Color(0.78f, 0.62f, 0.32f));
                    break;
                case "escena.casa.contrato_arriendo":
                    // El contrato que firmaste: una hoja sobre la mesa con tu firma en amarillo.
                    GameObject contract = kit.Box("Contrato de arriendo", new Vector3(-0.1f, 0.446f, -0.02f), new Vector3(0.22f, 0.006f, 0.3f), Palette.Paper);
                    contract.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
                    GameObject signature = kit.Box("Tu firma", new Vector3(-0.09f, 0.451f, -0.12f), new Vector3(0.12f, 0.004f, 0.02f), Palette.PlayerMark);
                    signature.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
                    break;
                case "escena.casa.cartas_rechazo":
                    // Las respuestas de las postulaciones que no resultaron: sobres abiertos con un timbre rojo.
                    for (int i = 0; i < 3; i++)
                    {
                        GameObject letter = kit.Box("Carta de rechazo", new Vector3(0.48f + (i * 0.02f), 0.446f + (i * 0.006f), -0.1f + (i * 0.015f)), new Vector3(0.2f, 0.005f, 0.12f), Palette.Paper);
                        letter.transform.localRotation = Quaternion.Euler(0f, -14f + (i * 13f), 0f);
                    }

                    kit.Box("Timbre rojo", new Vector3(0.53f, 0.464f, -0.07f), new Vector3(0.05f, 0.002f, 0.04f), Palette.Alarm);
                    break;
                case "escena.casa.celular":
                    // Tu celular sobre la mesa: el material oscuro del celular con su pantalla apagada.
                    GameObject phone = kit.Box("Celular", new Vector3(0f, 0.449f, 0.36f), new Vector3(0.09f, 0.012f, 0.17f), new Color(0.043f, 0.059f, 0.102f));
                    phone.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
                    GameObject off = kit.Box("Pantalla del celular", new Vector3(0f, 0.4555f, 0.36f), new Vector3(0.078f, 0.002f, 0.15f), Palette.Screen);
                    off.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
                    break;
                case "escena.casa.billetera_tarjeta":
                    // Abriste tu cuenta: la billetera con la tarjeta de débito encima (reserva mínima; el modelo es de Blender).
                    kit.Box("Billetera", new Vector3(0.17f, 0.449f, 0.39f), new Vector3(0.11f, 0.018f, 0.09f), new Color(0.30f, 0.18f, 0.11f));
                    kit.Box("Tarjeta de débito", new Vector3(0.2f, 0.4605f, 0.38f), new Vector3(0.086f, 0.002f, 0.054f), new Color(0.12f, 0.20f, 0.36f));
                    break;
                case "escena.casa.hoja_credito":
                    // Pediste un crédito de consumo: la hoja resumen del banco sobre el pagaré (reserva mínima; el modelo es de Blender).
                    kit.Box("Hoja resumen del crédito", new Vector3(0.55f, 0.441f, 0.26f), new Vector3(0.216f, 0.002f, 0.279f), new Color(0.97f, 0.97f, 0.95f));
                    kit.Box("Franja del banco", new Vector3(0.55f, 0.443f, 0.135f), new Vector3(0.216f, 0.002f, 0.025f), new Color(0.11f, 0.42f, 0.31f));
                    break;
                case "escena.casa.libreta_ahorro":
                    // Tienes plata en una cuenta de ahorro: la libreta azul del banco (reserva mínima; el modelo es de Blender).
                    GameObject passbook = kit.Box("Libreta de ahorro", new Vector3(-0.14f, 0.443f, 0.33f), new Vector3(0.09f, 0.006f, 0.14f), new Color(0.10f, 0.17f, 0.33f));
                    passbook.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
                    break;
                case "escena.casa.certificado_deposito":
                    // Tienes un depósito a plazo corriendo: su certificado sobre la mesa (reserva mínima; el modelo es de Blender).
                    GameObject depositCertificate = kit.Box("Certificado de depósito a plazo", new Vector3(0.42f, 0.441f, 0.05f), new Vector3(0.216f, 0.0012f, 0.14f), new Color(0.97f, 0.96f, 0.92f));
                    depositCertificate.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
                    break;
                case "escena.casa.tarjeta_clasica":
                case "escena.casa.tarjeta_gold":
                case "escena.casa.tarjeta_platinum":
                case "escena.casa.tarjeta_black":
                    // Te dieron una tarjeta de crédito: queda al lado de la billetera, del color de su nivel (reserva mínima; el modelo es de Blender).
                    GameObject credit = kit.Box("Tarjeta de crédito", new Vector3(0.3f, 0.4408f, 0.33f), new Vector3(0.086f, 0.002f, 0.054f), CreditCardColor(id));
                    credit.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
                    break;
                case "escena.casa.celular_avisos":
                    // Llegaron correos sin leer: la pantalla del celular se ilumina y aparece el punto rojo.
                    GameObject lit = kit.Box("Pantalla encendida", new Vector3(0f, 0.457f, 0.36f), new Vector3(0.078f, 0.002f, 0.15f), new Color(0.62f, 0.84f, 1f));
                    lit.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
                    kit.Ball("Aviso del correo", new Vector3(0.02f, 0.466f, 0.42f), 0.03f, new Color(1f, 0.54f, 0.48f));
                    break;
                case "escena.casa.velas":
                    // Hubo temporal y se cortó la luz: dos velas encendidas en la mesa.
                    foreach (float z in new[] { 0.2f, 0.36f })
                    {
                        kit.Shape(PrimitiveType.Cylinder, "Vela", new Vector3(0.63f, 0.51f, z), new Vector3(0.05f, 0.07f, 0.05f), Palette.Paper);
                        kit.Ball("Llama", new Vector3(0.63f, 0.6f, z), 0.035f, new Color(1f, 0.72f, 0.25f));
                    }

                    break;
                case "escena.casa.ropa_entrevista":
                    // La ropa para la entrevista lista en un colgador: camisa, chaqueta y corbata.
                    kit.Shape(PrimitiveType.Cylinder, "Pie del colgador", new Vector3(-0.75f, 0.8f, -0.35f), new Vector3(0.04f, 0.8f, 0.04f), Palette.DarkWood);
                    kit.Shape(PrimitiveType.Cylinder, "Base del colgador", new Vector3(-0.75f, 0.02f, -0.35f), new Vector3(0.36f, 0.02f, 0.36f), Palette.DarkWood);
                    kit.Box("Chaqueta", new Vector3(-0.75f, 1.25f, -0.45f), new Vector3(0.46f, 0.6f, 0.06f), new Color(0.22f, 0.26f, 0.36f));
                    kit.Box("Camisa", new Vector3(-0.75f, 1.32f, -0.485f), new Vector3(0.14f, 0.44f, 0.02f), Color.white);
                    kit.Box("Corbata", new Vector3(-0.75f, 1.3f, -0.5f), new Vector3(0.05f, 0.34f, 0.01f), Palette.PlayerMark);
                    break;
                case "escena.casa.mochila_emergencia":
                    // La mochila de emergencia que armaste, lista junto a la puerta.
                    kit.Box("Mochila de emergencia", new Vector3(0.35f, 0.22f, 0.65f), new Vector3(0.3f, 0.44f, 0.4f), new Color(0.95f, 0.50f, 0.15f));
                    kit.Box("Franja reflectante", new Vector3(0.505f, 0.28f, 0.65f), new Vector3(0.01f, 0.05f, 0.4f), new Color(0.85f, 0.88f, 0.90f));
                    kit.Shape(PrimitiveType.Cylinder, "Linterna", new Vector3(0.35f, 0.47f, 0.55f), new Vector3(0.06f, 0.05f, 0.06f), new Color(0.20f, 0.20f, 0.22f));
                    break;
                case "escena.casa.tarjeta_transporte":
                    // Te mueves en micro o metro: la tarjeta del pasaje colgada de un gancho junto a la puerta.
                    kit.Box("Gancho de la puerta", new Vector3(0.03f, 1.35f, 0.7f), new Vector3(0.04f, 0.04f, 0.04f), Palette.DarkWood);
                    kit.Box("Cordón de la tarjeta", new Vector3(0.04f, 1.25f, 0.7f), new Vector3(0.01f, 0.18f, 0.01f), Palette.Alarm);
                    kit.Box("Tarjeta del transporte", new Vector3(0.045f, 1.13f, 0.7f), new Vector3(0.008f, 0.08f, 0.13f), new Color(0.20f, 0.45f, 0.80f));
                    break;
                case "escena.casa.zapatillas":
                    // Te vas caminando: las zapatillas gastadas listas al lado de la puerta.
                    foreach (float z in new[] { -0.62f, -0.76f })
                    {
                        kit.Box("Zapatilla", new Vector3(0.32f, 0.05f, z), new Vector3(0.28f, 0.1f, 0.11f), new Color(0.85f, 0.85f, 0.88f));
                        kit.Box("Suela de la zapatilla", new Vector3(0.32f, 0.008f, z), new Vector3(0.29f, 0.016f, 0.115f), new Color(0.30f, 0.30f, 0.32f));
                    }

                    break;
                case "escena.casa.mochila_escolar":
                    // Tus hijos van al colegio que elegiste: la mochila chica del colegio, lista junto a la puerta.
                    kit.Box("Mochila del colegio", new Vector3(0.3f, 0.16f, 0.2f), new Vector3(0.18f, 0.32f, 0.28f), new Color(0.85f, 0.25f, 0.30f));
                    kit.Box("Bolsillo de la mochila del colegio", new Vector3(0.4f, 0.12f, 0.2f), new Vector3(0.03f, 0.14f, 0.2f), new Color(0.95f, 0.80f, 0.25f));
                    kit.Box("Asa de la mochila del colegio", new Vector3(0.3f, 0.34f, 0.2f), new Vector3(0.04f, 0.04f, 0.12f), new Color(0.20f, 0.20f, 0.22f));
                    break;
                case "escena.casa.delantal_jardin":
                    // Tu hijo chico va al jardín: el delantal cuadrillé colgado de un gancho junto a la puerta.
                    kit.Box("Gancho del delantal", new Vector3(0.03f, 1.35f, 0.95f), new Vector3(0.04f, 0.04f, 0.04f), Palette.DarkWood);
                    for (int row = 0; row < 4; row++)
                    {
                        for (int col = 0; col < 3; col++)
                        {
                            Color square = (row + col) % 2 == 0 ? new Color(0.35f, 0.55f, 0.85f) : Color.white;
                            kit.Box("Cuadrito del delantal", new Vector3(0.045f, 1.25f - (row * 0.08f), 0.87f + (col * 0.08f)), new Vector3(0.01f, 0.08f, 0.08f), square);
                        }
                    }

                    break;
                case "escena.casa.recuerdo_herencia":
                    // Heredaste algo: el reloj de pared antiguo de la familia, con su péndulo, en el muro.
                    kit.Box("Caja del reloj antiguo", new Vector3(0.04f, 1.8f, 1.35f), new Vector3(0.07f, 0.56f, 0.3f), Palette.DarkWood);
                    kit.Shape(PrimitiveType.Cylinder, "Esfera del reloj", new Vector3(0.08f, 1.93f, 1.35f), new Vector3(0.22f, 0.008f, 0.22f), new Color(0.96f, 0.93f, 0.85f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    kit.Box("Punta de hora", new Vector3(0.09f, 1.96f, 1.35f), new Vector3(0.005f, 0.06f, 0.012f), Color.black);
                    kit.Box("Punta de minutos", new Vector3(0.09f, 1.93f, 1.39f), new Vector3(0.005f, 0.012f, 0.09f), Color.black);
                    kit.Box("Vara del péndulo", new Vector3(0.08f, 1.7f, 1.35f), new Vector3(0.005f, 0.16f, 0.01f), new Color(0.80f, 0.65f, 0.25f));
                    kit.Ball("Péndulo", new Vector3(0.08f, 1.6f, 1.35f), 0.07f, new Color(0.85f, 0.70f, 0.25f));
                    break;
                case "escena.casa.maquina_coser":
                    // Reserva mínima del modelo de Blender: el mueble de la máquina de coser heredada y la máquina encima.
                    kit.Box("Mueble de la máquina", new Vector3(0.27f, 0.39f, -0.95f), new Vector3(0.45f, 0.78f, 0.9f), Palette.DarkWood);
                    kit.Box("Máquina de coser", new Vector3(0.27f, 0.88f, -0.95f), new Vector3(0.12f, 0.2f, 0.36f), new Color(0.05f, 0.05f, 0.06f));
                    break;
                case "escena.casa.radio_antigua":
                    // Reserva mínima del modelo de Blender: la mesita y la radio de madera heredada.
                    kit.Box("Mesita", new Vector3(0.27f, 0.3f, -0.95f), new Vector3(0.4f, 0.6f, 0.46f), Palette.DarkWood);
                    kit.Box("Radio antigua", new Vector3(0.27f, 0.75f, -0.95f), new Vector3(0.2f, 0.3f, 0.42f), Palette.Wood);
                    break;
                case "escena.casa.parlante":
                    // Las fiestas ruidosas de tu casa: el parlante grande en el suelo, al lado de la tele.
                    kit.Box("Parlante", new Vector3(1.25f, -0.6f, -0.1f), new Vector3(0.36f, 0.6f, 0.3f), new Color(0.12f, 0.12f, 0.14f));
                    for (int i = 0; i < 2; i++)
                    {
                        float height = -0.75f + (i * 0.28f);
                        kit.Shape(PrimitiveType.Cylinder, "Bocina del parlante", new Vector3(1.25f, height, -0.255f), new Vector3(0.22f - (i * 0.08f), 0.01f, 0.22f - (i * 0.08f)), new Color(0.25f, 0.25f, 0.28f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }

                    kit.Box("Luces del parlante", new Vector3(1.25f, -0.32f, -0.255f), new Vector3(0.3f, 0.02f, 0.01f), new Color(0.75f, 0.30f, 0.95f));
                    break;
                case "escena.casa.router":
                    // Contrataste internet: el router de la fibra en el muro, al lado de la tele, con sus luces verdes.
                    kit.Box("Router", new Vector3(0.78f, -0.25f, 0.1f), new Vector3(0.24f, 0.16f, 0.05f), Color.white);
                    foreach (float x in new[] { 0.7f, 0.86f })
                    {
                        kit.Box("Antena del router", new Vector3(x, -0.1f, 0.1f), new Vector3(0.015f, 0.16f, 0.015f), new Color(0.20f, 0.20f, 0.22f));
                    }

                    for (int i = 0; i < 3; i++)
                    {
                        kit.Ball("Luz del router", new Vector3(0.72f + (i * 0.06f), -0.29f, 0.07f), 0.018f, new Color(0.30f, 0.90f, 0.40f));
                    }

                    break;
                case "escena.casa.frazada":
                    // Cuidas las cuentas: en vez de prender la estufa, una frazada doblada sobre el sillón.
                    kit.Box("Frazada", new Vector3(0f, 0.63f, 0.15f), new Vector3(0.62f, 0.06f, 0.55f), new Color(0.75f, 0.35f, 0.30f));
                    kit.Box("Franja de la frazada", new Vector3(0f, 0.665f, 0.15f), new Vector3(0.63f, 0.012f, 0.1f), new Color(0.95f, 0.85f, 0.60f));
                    break;
                case "escena.casa.estufa":
                    // No cuidas las cuentas: la estufa prendida al lado del sillón, con la resistencia al rojo.
                    kit.Box("Estufa", new Vector3(-0.6f, 0.3f, -0.95f), new Vector3(0.4f, 0.6f, 0.2f), new Color(0.82f, 0.82f, 0.80f));
                    kit.Box("Resistencia encendida", new Vector3(-0.6f, 0.33f, -1.055f), new Vector3(0.3f, 0.36f, 0.01f), new Color(1f, 0.45f, 0.15f));
                    break;
                case "escena.casa.carta_tribunal":
                    // Tienes una causa abierta: el sobre del tribunal en el suelo, recién pasado bajo la puerta.
                    GameObject court = kit.Box("Carta del tribunal", new Vector3(0.38f, 0.006f, -0.1f), new Vector3(0.26f, 0.008f, 0.17f), Palette.Paper);
                    court.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                    kit.Shape(PrimitiveType.Cylinder, "Timbre del tribunal", new Vector3(0.4f, 0.012f, -0.08f), new Vector3(0.06f, 0.003f, 0.06f), new Color(0.20f, 0.30f, 0.60f));
                    break;
                case "escena.casa.sello_embargo":
                    // Te embargaron: las etiquetas del receptor pegadas en la tele.
                    foreach (Vector3 place in new[] { new Vector3(-0.35f, 0.18f, -0.04f), new Vector3(0.3f, -0.2f, -0.04f) })
                    {
                        kit.Box("Etiqueta de embargo", place, new Vector3(0.2f, 0.1f, 0.006f), Palette.Paper);
                        kit.Box("Franja roja del embargo", place + new Vector3(0f, 0.03f, -0.004f), new Vector3(0.2f, 0.025f, 0.004f), Palette.Alarm);
                    }

                    break;
                case "escena.casa.foto_matrimonio":
                    // Te casaste: la foto del matrimonio colgada, tú de oscuro y tu pareja de blanco (o como se vistieron).
                    Picture(kit, "Foto del matrimonio", new Vector3(-0.6f, -0.05f, 0f), new Vector2(0.36f, 0.44f), new Color(0.90f, 0.86f, 0.80f));
                    kit.Ball("Novios en la foto", new Vector3(-0.66f, -0.1f, -0.05f), 0.09f, Color.white);
                    kit.Ball("Novios en la foto", new Vector3(-0.54f, -0.1f, -0.05f), 0.09f, new Color(0.18f, 0.20f, 0.26f));
                    break;
                case "escena.casa.calendario_visitas":
                    // Tus hijos viven con su otro papá o mamá: el calendario con los días de visita marcados.
                    kit.Box("Calendario de visitas", new Vector3(0.03f, 1.05f, 0f), new Vector3(0.015f, 0.32f, 0.26f), Palette.Paper);
                    for (int i = 0; i < 4; i++)
                    {
                        kit.Box("Día de visita", new Vector3(0.04f, 1.12f - (i * 0.06f), -0.08f + ((i % 2) * 0.12f)), new Vector3(0.005f, 0.035f, 0.035f), Palette.Alarm);
                    }

                    break;
                case "escena.casa.certificado_deudor":
                    // Quedaste en el Registro de Deudores de Pensiones de Alimentos: el certificado con timbre sobre la mesa.
                    GameObject certificate = kit.Box("Certificado de deudor", new Vector3(-0.5f, 0.452f, 0.33f), new Vector3(0.21f, 0.006f, 0.28f), Palette.Paper);
                    certificate.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);
                    kit.Shape(PrimitiveType.Cylinder, "Timbre oficial", new Vector3(-0.46f, 0.458f, 0.25f), new Vector3(0.07f, 0.003f, 0.07f), Palette.Alarm);
                    break;
                case "escena.casa.alcancia":
                    // Gastas lo justo: el chanchito de las monedas sobre la mesa.
                    kit.Ball("Chanchito", new Vector3(-0.6f, 0.53f, 0.15f), 0.18f, new Color(0.95f, 0.62f, 0.68f));
                    kit.Shape(PrimitiveType.Cylinder, "Nariz del chanchito", new Vector3(-0.6f, 0.53f, 0.05f), new Vector3(0.06f, 0.015f, 0.06f), new Color(0.90f, 0.50f, 0.58f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    kit.Box("Ranura del chanchito", new Vector3(-0.6f, 0.62f, 0.15f), new Vector3(0.06f, 0.006f, 0.015f), new Color(0.30f, 0.20f, 0.22f));
                    break;
                case "escena.casa.bolsas_tiendas":
                    // Te das tus gustos: bolsas de tiendas a los pies de la cama.
                    Color[] shops = { new Color(0.15f, 0.15f, 0.18f), new Color(0.85f, 0.30f, 0.45f), Color.white };
                    for (int i = 0; i < shops.Length; i++)
                    {
                        GameObject bag = kit.Box("Bolsa de tienda", new Vector3(-0.25f + (i * 0.25f), 0.17f, -1.25f), new Vector3(0.22f, 0.34f, 0.1f), shops[i]);
                        bag.transform.localRotation = Quaternion.Euler(0f, -15f + (i * 15f), 0f);
                        kit.Box("Asa de la bolsa", new Vector3(-0.25f + (i * 0.25f), 0.37f, -1.25f), new Vector3(0.1f, 0.06f, 0.01f), shops[i]);
                    }

                    break;
                case "escena.casa.sobre_aporte":
                    // Aportas a la casa de tu familia: el sobre con tu parte del sueldo sobre la mesa.
                    GameObject envelope = kit.Box("Sobre del aporte", new Vector3(0.62f, 0.448f, -0.38f), new Vector3(0.22f, 0.01f, 0.11f), new Color(0.92f, 0.86f, 0.70f));
                    envelope.transform.localRotation = Quaternion.Euler(0f, 6f, 0f);
                    kit.Box("Billetes del aporte", new Vector3(0.6f, 0.456f, -0.36f), new Vector3(0.15f, 0.006f, 0.06f), new Color(0.55f, 0.75f, 0.55f));
                    break;
                case "escena.casa.vela_recuerdo":
                    // Estás de duelo: una foto con una cinta negra en la esquina y una vela encendida al lado.
                    GameObject mourningPhoto = kit.Box("Foto de quien murió", new Vector3(0.42f, 0.53f, -0.32f), new Vector3(0.12f, 0.16f, 0.015f), Palette.DarkWood);
                    mourningPhoto.transform.localRotation = Quaternion.Euler(-10f, 20f, 0f);
                    kit.Box("Cinta negra", new Vector3(0.38f, 0.59f, -0.33f), new Vector3(0.05f, 0.012f, 0.018f), new Color(0.08f, 0.08f, 0.08f));
                    kit.Box("Vela", new Vector3(0.28f, 0.49f, -0.3f), new Vector3(0.035f, 0.09f, 0.035f), new Color(0.96f, 0.93f, 0.84f));
                    kit.Box("Llama de la vela", new Vector3(0.28f, 0.548f, -0.3f), new Vector3(0.012f, 0.025f, 0.012f), new Color(1.00f, 0.75f, 0.30f));
                    break;
                case "escena.casa.bono_y_receta":
                    // Fuiste al médico hace poco: el bono (o la boleta) y la receta sobre la mesa, con la caja del remedio.
                    GameObject voucher = kit.Box("Bono de atención", new Vector3(-0.12f, 0.466f, 0.2f), new Vector3(0.18f, 0.004f, 0.1f), new Color(0.80f, 0.90f, 0.95f));
                    voucher.transform.localRotation = Quaternion.Euler(0f, -10f, 0f);
                    GameObject prescription = kit.Box("Receta", new Vector3(-0.08f, 0.47f, 0.27f), new Vector3(0.12f, 0.004f, 0.16f), Palette.Paper);
                    prescription.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
                    kit.Box("Caja del remedio", new Vector3(0.04f, 0.49f, 0.22f), new Vector3(0.1f, 0.045f, 0.06f), Color.white);
                    kit.Box("Franja de la caja", new Vector3(0.04f, 0.513f, 0.22f), new Vector3(0.1f, 0.002f, 0.02f), new Color(0.25f, 0.55f, 0.80f));
                    break;
                case "escena.casa.camarote":
                    // Compartes pieza con un hermano (reserva mínima del modelo de Blender): la cama de arriba del camarote sobre la tuya.
                    kit.Box("Cama de arriba", new Vector3(0f, 1.2f, 0f), new Vector3(1.0f, 0.2f, 1.96f), Palette.Wood);
                    kit.Box("Pilar", new Vector3(0.49f, 0.82f, -0.97f), new Vector3(0.06f, 1.65f, 0.06f), Palette.Wood);
                    kit.Box("Pilar", new Vector3(0.49f, 0.82f, 0.97f), new Vector3(0.06f, 1.65f, 0.06f), Palette.Wood);
                    break;
                case "escena.casa.licencia_reposo":
                    // Con licencia (reserva mínima del modelo de Blender): el velador junto a la cabecera, con la licencia y un remedio.
                    kit.Box("Velador", new Vector3(1.36f, 0.26f, 0.72f), new Vector3(0.42f, 0.52f, 0.38f), Palette.Wood);
                    kit.Box("Licencia medica", new Vector3(1.29f, 0.522f, 0.66f), new Vector3(0.16f, 0.004f, 0.22f), Palette.Paper);
                    kit.Box("Caja de remedio", new Vector3(1.47f, 0.543f, 0.82f), new Vector3(0.1f, 0.045f, 0.06f), Color.white);
                    break;
                case "escena.casa.tripode_aro":
                    // Abriste tu canal de MiTubo (reserva mínima del modelo de Blender): el trípode con el aro de luz, a los pies de la cama.
                    kit.Box("Tubo del tripode", new Vector3(1.25f, 0.72f, -0.75f), new Vector3(0.03f, 1.44f, 0.03f), new Color(0.08f, 0.08f, 0.09f));
                    kit.Box("Aro de luz", new Vector3(1.25f, 1.61f, -0.75f), new Vector3(0.03f, 0.34f, 0.34f), Color.white);
                    break;
                case "escena.casa.muletas":
                    // Licencia por un accidente (reserva mínima del modelo de Blender): las dos muletas apoyadas en el muro, junto al velador.
                    kit.Box("Muleta", new Vector3(1.66f, 0.48f, 0.80f), new Vector3(0.025f, 0.96f, 0.025f), new Color(0.74f, 0.76f, 0.79f));
                    kit.Box("Muleta", new Vector3(1.78f, 0.48f, 0.79f), new Vector3(0.025f, 0.96f, 0.025f), new Color(0.74f, 0.76f, 0.79f));
                    break;
                case "escena.casa.ecografia":
                    // Un embarazo desde el tercer mes (reserva mínima del modelo de Blender): la ecografía pegada en el muro.
                    kit.Box("Ecografia", new Vector3(0.026f, 1.56f, 0.32f), new Vector3(0.002f, 0.17f, 0.22f), new Color(0.12f, 0.12f, 0.13f));
                    break;
                case "escena.casa.cosas_bebe":
                    // Un embarazo desde el quinto mes (reserva mínima del modelo de Blender): la caja de la cuna por armar.
                    kit.Box("Caja de la cuna", new Vector3(0.20f, 0.10f, 0.20f), new Vector3(0.34f, 0.20f, 0.72f), new Color(0.72f, 0.56f, 0.38f));
                    break;
                case "escena.casa.resfriado":
                    // Resfrío o influenza (reserva mínima del modelo de Blender): la caja de pañuelos sobre la cama y el basurero al lado.
                    kit.Box("Caja de panuelos", new Vector3(0.02f, 0.57f, 0.35f), new Vector3(0.24f, 0.1f, 0.12f), new Color(0.62f, 0.76f, 0.88f));
                    kit.Box("Basurero", new Vector3(-0.75f, 0.14f, 0.45f), new Vector3(0.22f, 0.28f, 0.22f), new Color(0.55f, 0.58f, 0.62f));
                    break;
                case "escena.casa.guatero":
                    // Lumbago (reserva mínima del modelo de Blender): el guatero con su funda tejida sobre la cama.
                    kit.Box("Guatero", new Vector3(0.42f, 0.55f, 0.25f), new Vector3(0.22f, 0.05f, 0.3f), new Color(0.80f, 0.62f, 0.50f));
                    break;
                case "escena.casa.silla_ruedas":
                    // Ayuda técnica de la invalidez (reserva mínima del modelo de Blender): la silla junto a la cama.
                    kit.Box("Asiento de la silla", new Vector3(1.56f, 0.5f, -0.35f), new Vector3(0.44f, 0.05f, 0.46f), new Color(0.12f, 0.16f, 0.28f));
                    kit.Box("Respaldo de la silla", new Vector3(1.82f, 0.75f, -0.35f), new Vector3(0.03f, 0.36f, 0.46f), new Color(0.12f, 0.16f, 0.28f));
                    break;
                case "escena.casa.baston":
                case "escena.casa.baston_guiador":
                    // Ayuda técnica (reserva mínima): el bastón apoyado en el borde de la cama.
                    kit.Box("Baston", new Vector3(1.16f, 0.45f, 0.6f), new Vector3(0.02f, 0.9f, 0.02f), id == "escena.casa.baston" ? new Color(0.30f, 0.32f, 0.36f) : Color.white);
                    break;
                case "escena.casa.barra_apoyo":
                    // Ayuda técnica (reserva mínima): la barra de apoyo en el muro de la cabecera.
                    kit.Box("Barra de apoyo", new Vector3(1.55f, 0.85f, 0.96f), new Vector3(0.8f, 0.03f, 0.03f), new Color(0.80f, 0.82f, 0.85f));
                    break;
                case "escena.casa.silla_brazos":
                    // Ayuda técnica (reserva mínima): la silla con brazos junto a la cama.
                    kit.Box("Silla con brazos", new Vector3(1.55f, 0.47f, -0.35f), new Vector3(0.46f, 0.06f, 0.46f), new Color(0.35f, 0.50f, 0.45f));
                    break;
                case "escena.casa.lupa_luz":
                    // Ayuda técnica (reserva mínima): la lámpara con lupa sobre la mesa.
                    kit.Box("Lupa con luz", new Vector3(-0.05f, 0.77f, 0.15f), new Vector3(0.18f, 0.02f, 0.18f), Color.white);
                    break;
                case "escena.casa.tensiometro":
                    // Ayuda técnica (reserva mínima): el tensiómetro sobre la mesa.
                    kit.Box("Tensiometro", new Vector3(0.3f, 0.47f, -0.2f), new Vector3(0.11f, 0.06f, 0.14f), Color.white);
                    break;
                case "escena.casa.carpeta_isapre":
                    // Firmaste con una isapre: la carpeta del contrato de salud, parada al fondo de la mesa.
                    kit.Box("Carpeta de la isapre", new Vector3(0.62f, 0.6f, 0.3f), new Vector3(0.035f, 0.3f, 0.24f), new Color(0.20f, 0.58f, 0.55f));
                    kit.Box("Etiqueta de la carpeta", new Vector3(0.6f, 0.66f, 0.3f), new Vector3(0.005f, 0.06f, 0.14f), Palette.Paper);
                    break;
                case "escena.casa.aviso_remate":
                    // Te demandó el banco por el dividendo (reserva mínima): el diario con el aviso de remate sobre la mesa.
                    kit.Box("Diario con el aviso de remate", new Vector3(-0.05f, 0.442f, 0.05f), new Vector3(0.42f, 0.003f, 0.3f), Palette.Paper);
                    kit.Box("Notificacion del receptor", new Vector3(0.2f, 0.445f, -0.12f), new Vector3(0.15f, 0.003f, 0.2f), Color.white);
                    break;
                case "escena.casa.grietas":
                    // No reparaste la casa después del terremoto: grietas en zigzag en el muro.
                    Vector3[] crack =
                    {
                        new Vector3(0.06f, 2.3f, 0.8f), new Vector3(0.06f, 2.0f, 0.95f), new Vector3(0.06f, 1.7f, 0.82f),
                        new Vector3(0.06f, 1.4f, 1.0f), new Vector3(0.06f, 1.1f, 0.9f),
                    };
                    for (int i = 0; i < crack.Length - 1; i++)
                    {
                        Vector3 from = crack[i];
                        Vector3 to = crack[i + 1];
                        GameObject piece = kit.Box("Grieta", (from + to) / 2f, new Vector3(0.01f, Vector3.Distance(from, to), 0.025f), new Color(0.18f, 0.16f, 0.15f));
                        piece.transform.localRotation = Quaternion.Euler(Mathf.Atan2(to.z - from.z, to.y - from.y) * Mathf.Rad2Deg, 0f, 0f);
                    }

                    break;
                case "escena.casa.bolsas_super":
                    // Tu compra: dos bolsas de papel en el suelo, al lado de la cocina, con lo que compraste asomando.
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 bag = new Vector3(0.62f + (i * 0.34f), 0f, -0.12f - (i * 0.06f));
                        GameObject paper = kit.Box("Bolsa del supermercado", bag + new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, 0.4f, 0.2f), new Color(0.79f, 0.64f, 0.45f));
                        paper.transform.localRotation = Quaternion.Euler(0f, -10f + (i * 22f), 0f);
                    }

                    kit.Ball("Lechuga", new Vector3(0.58f, 0.42f, -0.12f), 0.14f, new Color(0.44f, 0.70f, 0.42f));
                    kit.Ball("Tomate", new Vector3(0.68f, 0.41f, -0.1f), 0.1f, new Color(0.91f, 0.42f, 0.36f));
                    kit.Box("Pan", new Vector3(1.0f, 0.43f, -0.18f), new Vector3(0.16f, 0.08f, 0.1f), new Color(0.90f, 0.72f, 0.45f));
                    break;
                case "escena.casa.bebidas":
                    // Compras con antojos: bebidas de dos litros junto a las bolsas.
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 bottle = new Vector3(1.28f + (i * 0.13f), 0.16f, -0.1f);
                        kit.Shape(PrimitiveType.Cylinder, "Bebida", bottle, new Vector3(0.11f, 0.16f, 0.11f), new Color(0.35f, 0.18f, 0.12f));
                        kit.Shape(PrimitiveType.Cylinder, "Etiqueta de la bebida", bottle, new Vector3(0.115f, 0.04f, 0.115f), Palette.Alarm);
                        kit.Shape(PrimitiveType.Cylinder, "Tapa de la bebida", bottle + new Vector3(0f, 0.18f, 0f), new Vector3(0.04f, 0.02f, 0.04f), Color.white);
                    }

                    break;
                case "escena.casa.remedios":
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 bottle = new Vector3(0.45f + (i * 0.12f), 0.52f, -0.28f);
                        kit.Shape(PrimitiveType.Cylinder, "Remedio", bottle, new Vector3(0.08f, 0.08f, 0.08f), Color.white);
                        kit.Shape(PrimitiveType.Cylinder, "Tapa del remedio", bottle + new Vector3(0f, 0.09f, 0f), new Vector3(0.085f, 0.015f, 0.085f), Palette.Alarm);
                    }

                    break;
                case "escena.casa.flores":
                    kit.Shape(PrimitiveType.Cylinder, "Florero", new Vector3(0f, 1.27f, -0.18f), new Vector3(0.16f, 0.12f, 0.16f), new Color(0.45f, 0.65f, 0.80f));
                    kit.Ball("Flor", new Vector3(-0.07f, 1.47f, -0.18f), 0.13f, new Color(0.95f, 0.45f, 0.55f));
                    kit.Ball("Flor", new Vector3(0.08f, 1.5f, -0.2f), 0.12f, new Color(0.98f, 0.85f, 0.30f));
                    kit.Ball("Flor", new Vector3(0f, 1.56f, -0.16f), 0.12f, new Color(0.90f, 0.55f, 0.85f));
                    break;
                case "escena.casa.desorden":
                    Clothes(kit, new Vector3(0.3f, 0.02f, -0.2f), 20f, new Color(0.55f, 0.30f, 0.30f));
                    Clothes(kit, new Vector3(-0.9f, 0.02f, 0.1f), -35f, new Color(0.30f, 0.35f, 0.55f));
                    Clothes(kit, new Vector3(1.2f, 0.03f, 1.2f), 60f, new Color(0.45f, 0.45f, 0.42f));
                    break;
                case "escena.casa.juguetes":
                    kit.Ball("Pelota", new Vector3(1.0f, 0.12f, -0.1f), 0.24f, new Color(0.95f, 0.55f, 0.20f));
                    kit.Box("Cubo de juguete", new Vector3(1.45f, 0.08f, -0.3f), new Vector3(0.16f, 0.16f, 0.16f), new Color(0.30f, 0.70f, 0.40f));
                    kit.Box("Cubo de juguete", new Vector3(1.6f, 0.08f, -0.15f), new Vector3(0.16f, 0.16f, 0.16f), new Color(0.35f, 0.50f, 0.90f));
                    kit.Box("Cubo de juguete", new Vector3(1.52f, 0.24f, -0.22f), new Vector3(0.16f, 0.16f, 0.16f), new Color(0.95f, 0.80f, 0.25f));
                    break;
                case "escena.casa.foto_pareja":
                    Picture(kit, "Foto con la pareja", Vector3.zero, new Vector2(0.5f, 0.4f), new Color(0.95f, 0.75f, 0.78f));
                    break;
                case "escena.casa.foto_recuerdo":
                    // En el muro lateral, con una cinta negra en la esquina: alguien que ya no está.
                    kit.Box("Foto del recuerdo", new Vector3(0.03f, 1.7f, 0f), new Vector3(0.04f, 0.5f, 0.4f), Palette.Frame);
                    kit.Box("Retrato", new Vector3(0.05f, 1.7f, 0f), new Vector3(0.02f, 0.4f, 0.3f), new Color(0.75f, 0.72f, 0.68f));
                    GameObject ribbon = kit.Box("Cinta negra", new Vector3(0.06f, 1.88f, 0.15f), new Vector3(0.02f, 0.05f, 0.22f), Color.black);
                    ribbon.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                    kit.Shape(PrimitiveType.Cylinder, "Vela", new Vector3(0.25f, 0.15f, 0f), new Vector3(0.08f, 0.15f, 0.08f), Palette.Paper);
                    break;
                case "escena.casa.foto_ahijado":
                    // Aceptaste ser padrino o madrina: la foto del bautizo en el muro lateral, con la guagua de blanco.
                    kit.Box("Foto del bautizo", new Vector3(0.03f, 1.7f, 0.45f), new Vector3(0.04f, 0.36f, 0.3f), Palette.Frame);
                    kit.Box("Foto del bautizo (lámina)", new Vector3(0.05f, 1.7f, 0.45f), new Vector3(0.02f, 0.29f, 0.24f), new Color(0.72f, 0.84f, 0.95f));
                    kit.Ball("Guagua de blanco", new Vector3(0.065f, 1.66f, 0.45f), 0.12f, Color.white);
                    kit.Ball("Cara de la guagua", new Vector3(0.07f, 1.75f, 0.45f), 0.06f, new Color(0.95f, 0.80f, 0.68f));
                    break;
                case "escena.casa.camiseta_seleccion":
                    // La camiseta de la selección de la comuna, colgada en la pared con su número.
                    kit.Box("Camiseta de la selección", new Vector3(0.03f, 0.95f, -0.4f), new Vector3(0.01f, 0.32f, 0.3f), new Color(0.80f, 0.15f, 0.15f));
                    kit.Box("Mangas de la camiseta", new Vector3(0.03f, 1.06f, -0.4f), new Vector3(0.01f, 0.09f, 0.46f), new Color(0.80f, 0.15f, 0.15f));
                    kit.Box("Número de la camiseta", new Vector3(0.037f, 0.94f, -0.4f), new Vector3(0.005f, 0.12f, 0.09f), Palette.Paper);
                    break;
                case "escena.casa.tarjeta_refri":
                    // La tarjeta de cumpleaños que le hiciste a tu mamá: ella la pegó en la pared con cinta.
                    GameObject card = kit.Box("Tarjeta para tu mamá", new Vector3(0.03f, 1.2f, 0.05f), new Vector3(0.01f, 0.2f, 0.16f), new Color(0.98f, 0.85f, 0.35f));
                    card.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
                    kit.Ball("Corazón de la tarjeta", new Vector3(0.04f, 1.2f, 0.05f), 0.035f, Palette.Alarm);
                    kit.Box("Cinta de la tarjeta", new Vector3(0.037f, 1.31f, 0.05f), new Vector3(0.005f, 0.03f, 0.08f), new Color(0.91f, 0.84f, 0.59f));
                    break;
                case "escena.casa.afiche_lista":
                    // El afiche de tu lista al centro de alumnos, hecho a mano con plumón, pegado con cinta.
                    kit.Box("Afiche de la lista", new Vector3(0.03f, 0.62f, 0.3f), new Vector3(0.01f, 0.36f, 0.26f), Palette.Paper);
                    kit.Box("Franja de la lista", new Vector3(0.037f, 0.72f, 0.3f), new Vector3(0.005f, 0.08f, 0.22f), new Color(0.20f, 0.55f, 0.35f));
                    kit.Box("Letras del afiche", new Vector3(0.037f, 0.58f, 0.3f), new Vector3(0.005f, 0.03f, 0.18f), new Color(0.15f, 0.15f, 0.20f));
                    kit.Box("Cinta del afiche", new Vector3(0.037f, 0.8f, 0.3f), new Vector3(0.005f, 0.03f, 0.08f), new Color(0.91f, 0.84f, 0.59f));
                    break;
                case "escena.casa.citacion_apoderado":
                    // Te pillaron copiando o haciendo la cimarra (D5a3): la libreta de comunicaciones
                    // abierta sobre la mesa, con la citación al apoderado escrita en rojo.
                    GameObject booklet = kit.Box("Libreta de comunicaciones", new Vector3(0.18f, 0.446f, -0.12f), new Vector3(0.2f, 0.008f, 0.14f), new Color(0.22f, 0.36f, 0.62f));
                    booklet.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                    GameObject page = kit.Box("Hoja de la citación", new Vector3(0.18f, 0.452f, -0.12f), new Vector3(0.17f, 0.004f, 0.12f), Palette.Paper);
                    page.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                    GameObject note = kit.Box("Citación en rojo", new Vector3(0.18f, 0.455f, -0.1f), new Vector3(0.11f, 0.002f, 0.025f), Palette.Alarm);
                    note.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                    break;
                case "escena.casa.post_its_proyecto":
                    // Estás en un taller de la carrera (D5a4): las tareas del proyecto en post-its pegados al muro, por colores.
                    Color[] notes = { new Color(0.98f, 0.88f, 0.35f), new Color(0.55f, 0.82f, 0.95f), new Color(0.95f, 0.60f, 0.70f), new Color(0.65f, 0.90f, 0.55f) };
                    for (int i = 0; i < 6; i++)
                    {
                        GameObject postIt = kit.Box("Post-it del proyecto", new Vector3(0.03f, 1.05f + ((i / 3) * 0.12f), -0.35f + ((i % 3) * 0.12f)), new Vector3(0.006f, 0.09f, 0.09f), notes[i % notes.Length]);
                        postIt.transform.localRotation = Quaternion.Euler(-4f + (i * 3f), 0f, 0f);
                    }

                    break;
                case "escena.casa.tesis_empastada":
                    // Defendiste tu tesis (D5a4): el ejemplar empastado en tapa dura, con letras doradas, sobre la mesa.
                    kit.Box("Tesis empastada", new Vector3(-0.38f, 0.455f, -0.2f), new Vector3(0.16f, 0.025f, 0.22f), new Color(0.12f, 0.18f, 0.38f));
                    kit.Box("Letras doradas de la tesis", new Vector3(-0.38f, 0.469f, -0.17f), new Vector3(0.1f, 0.002f, 0.03f), new Color(0.85f, 0.70f, 0.30f));
                    break;
                case "escena.casa.agenda_pega":
                    // Las tareas del mes en la pega (D5b): la agenda de tapa oscura abierta en la semana, con
                    // los post-it de lo que falta pegados en el borde y un lápiz encima.
                    kit.Box("Tapa de la agenda de la pega", new Vector3(0.42f, 0.448f, -0.22f), new Vector3(0.36f, 0.012f, 0.24f), new Color(0.16f, 0.20f, 0.28f));
                    kit.Box("Hoja de la semana", new Vector3(0.42f, 0.456f, -0.22f), new Vector3(0.33f, 0.006f, 0.21f), Palette.Paper);
                    kit.Box("Lomo de la agenda", new Vector3(0.42f, 0.459f, -0.22f), new Vector3(0.008f, 0.004f, 0.21f), new Color(0.16f, 0.20f, 0.28f));
                    for (int i = 0; i < 3; i++)
                    {
                        kit.Box("Post-it de una tarea", new Vector3(0.6f, 0.46f, -0.3f + (i * 0.07f)), new Vector3(0.05f, 0.003f, 0.05f), new Color(0.96f, 0.84f, 0.32f));
                    }

                    GameObject planPencil = kit.Shape(PrimitiveType.Cylinder, "Lápiz de la agenda", new Vector3(0.5f, 0.468f, -0.2f), new Vector3(0.012f, 0.08f, 0.012f), Palette.DarkWood);
                    planPencil.transform.localRotation = Quaternion.Euler(0f, 30f, 90f);
                    break;
                case "escena.casa.facsimiles_paes":
                    // Te preparas para dar la PAES otra vez (D5a5): la pila de facsímiles del preu, con un ensayo corregido encima y el lápiz.
                    for (int i = 0; i < 4; i++)
                    {
                        GameObject sheet = kit.Box("Facsímil de la PAES", new Vector3(-0.1f, 0.446f + (i * 0.006f), 0.18f), new Vector3(0.17f, 0.005f, 0.23f), Palette.Paper);
                        sheet.transform.localRotation = Quaternion.Euler(0f, -6f + (i * 4f), 0f);
                    }

                    kit.Box("Puntaje del ensayo en rojo", new Vector3(-0.06f, 0.473f, 0.24f), new Vector3(0.05f, 0.002f, 0.025f), Palette.Alarm);
                    GameObject essayPencil = kit.Shape(PrimitiveType.Cylinder, "Lápiz del ensayo", new Vector3(0.04f, 0.455f, 0.1f), new Vector3(0.012f, 0.08f, 0.012f), new Color(0.95f, 0.78f, 0.25f));
                    essayPencil.transform.localRotation = Quaternion.Euler(0f, 30f, 90f);
                    break;
                case "escena.casa.resultados_paes":
                    // Diste la PAES (D5a5): la hoja de resultados impresa, pegada al muro con su tabla de puntajes.
                    GameObject results = kit.Box("Hoja de resultados de la PAES", new Vector3(0.03f, 1.35f, 0.02f), new Vector3(0.01f, 0.26f, 0.19f), Palette.Paper);
                    results.transform.localRotation = Quaternion.Euler(3f, 0f, 0f);
                    for (int i = 0; i < 4; i++)
                    {
                        kit.Box("Línea de puntaje", new Vector3(0.037f, 1.42f - (i * 0.045f), 0.02f), new Vector3(0.002f, 0.012f, 0.13f), new Color(0.25f, 0.30f, 0.45f));
                    }

                    break;
                case "escena.casa.acta_centro":
                    // Ganaste el centro de alumnos (D5a3b): el libro de actas del centro, con su timbre al lado.
                    kit.Box("Libro de actas del centro", new Vector3(0.32f, 0.448f, 0.2f), new Vector3(0.16f, 0.012f, 0.22f), new Color(0.18f, 0.40f, 0.30f));
                    kit.Box("Etiqueta del libro de actas", new Vector3(0.32f, 0.455f, 0.22f), new Vector3(0.1f, 0.002f, 0.05f), Palette.Paper);
                    kit.Shape(PrimitiveType.Cylinder, "Timbre del centro", new Vector3(0.45f, 0.47f, 0.12f), new Vector3(0.05f, 0.025f, 0.05f), Palette.DarkWood);
                    break;
                case "escena.casa.guitarra":
                    // Vas al taller de música (D5a3b): la guitarra apoyada al lado del sillón.
                    GameObject guitarBody = kit.Box("Caja de la guitarra", new Vector3(0.65f, 0.25f, -0.95f), new Vector3(0.32f, 0.42f, 0.1f), new Color(0.62f, 0.38f, 0.20f));
                    guitarBody.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                    kit.Ball("Boca de la guitarra", new Vector3(0.66f, 0.3f, -1.005f), 0.08f, new Color(0.15f, 0.10f, 0.08f));
                    GameObject neck = kit.Box("Mástil de la guitarra", new Vector3(0.6f, 0.68f, -0.95f), new Vector3(0.06f, 0.5f, 0.04f), Palette.DarkWood);
                    neck.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                    break;
                case "escena.casa.pelota_futbol":
                    // Vas al taller de fútbol (D5a3b): la pelota en el suelo junto a la puerta, lista para el martes.
                    kit.Ball("Pelota de fútbol", new Vector3(0.25f, 0.11f, 0.35f), 0.22f, Color.white);
                    kit.Ball("Parche de la pelota", new Vector3(0.25f, 0.2f, 0.33f), 0.07f, new Color(0.12f, 0.12f, 0.14f));
                    break;
                case "escena.casa.libreto_teatro":
                    // Vas al taller de teatro (D5a3b): el libreto de la obra, corcheteado y con tu parte subrayada.
                    GameObject script = kit.Box("Libreto de la obra", new Vector3(-0.32f, 0.447f, 0.26f), new Vector3(0.15f, 0.01f, 0.21f), Palette.Paper);
                    script.transform.localRotation = Quaternion.Euler(0f, 10f, 0f);
                    GameObject marked = kit.Box("Tu parte subrayada", new Vector3(-0.32f, 0.453f, 0.24f), new Vector3(0.1f, 0.002f, 0.02f), new Color(0.98f, 0.85f, 0.30f));
                    marked.transform.localRotation = Quaternion.Euler(0f, 10f, 0f);
                    break;
                case "escena.casa.prueba_refri":
                    // La prueba con buena nota que dejaste pegada para que la vieran: hoja blanca, nota en rojo y un imán.
                    GameObject test = kit.Box("Prueba con buena nota", new Vector3(0.03f, 1.0f, 0.25f), new Vector3(0.01f, 0.24f, 0.17f), Palette.Paper);
                    test.transform.localRotation = Quaternion.Euler(-4f, 0f, 0f);
                    kit.Box("Nota de la prueba", new Vector3(0.037f, 1.08f, 0.3f), new Vector3(0.005f, 0.04f, 0.05f), Palette.Alarm);
                    kit.Ball("Imán", new Vector3(0.045f, 1.11f, 0.2f), 0.025f, new Color(0.25f, 0.45f, 0.75f));
                    break;
                case "escena.casa.folletos_estudios":
                    // Los folletos de dónde estudiar que te pasó tu profe jefe, abiertos en abanico sobre la mesa.
                    Color[] colors = { new Color(0.85f, 0.30f, 0.25f), new Color(0.25f, 0.45f, 0.75f), new Color(0.95f, 0.75f, 0.25f) };
                    for (int i = 0; i < 3; i++)
                    {
                        GameObject leaflet = kit.Box("Folleto de estudios", new Vector3(-0.1f + (i * 0.06f), 0.446f + (i * 0.005f), 0.12f), new Vector3(0.14f, 0.005f, 0.2f), colors[i]);
                        leaflet.transform.localRotation = Quaternion.Euler(0f, -20f + (i * 20f), 0f);
                    }

                    break;
                case "escena.casa.postal_amigo_lejos":
                    // La postal que te mandó tu amigo que se fue lejos, clavada con una chinche.
                    GameObject postcard = kit.Box("Postal de tu amigo", new Vector3(0.03f, 1.25f, 0.45f), new Vector3(0.01f, 0.14f, 0.2f), new Color(0.40f, 0.70f, 0.85f));
                    postcard.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
                    kit.Box("Paisaje de la postal", new Vector3(0.036f, 1.22f, 0.45f), new Vector3(0.005f, 0.05f, 0.18f), new Color(0.90f, 0.80f, 0.50f));
                    kit.Ball("Chinche", new Vector3(0.045f, 1.3f, 0.45f), 0.025f, Palette.Alarm);
                    break;
                case "escena.casa.foto_pareja_luto":
                    // La viudez: la foto de tu pareja sigue en su lugar, ahora con una cinta negra.
                    Picture(kit, "Foto de tu pareja", Vector3.zero, new Vector2(0.5f, 0.4f), new Color(0.80f, 0.74f, 0.72f));
                    GameObject mourning = kit.Box("Cinta negra", new Vector3(0.2f, 0.17f, -0.03f), new Vector3(0.22f, 0.05f, 0.02f), Color.black);
                    mourning.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
                    break;
                case "escena.casa.cigarros":
                    // Fuma: la cajetilla y el cenicero en la esquina de la mesa (reserva; el modelo es de Blender).
                    kit.Box("Cajetilla", new Vector3(-0.625f, 0.451f, -0.392f), new Vector3(0.055f, 0.022f, 0.087f), Palette.Frame);
                    break;
                case "escena.casa.dos_tazas":
                    // Viven juntos: dos tazas en la mesa, una de cada uno.
                    kit.Shape(PrimitiveType.Cylinder, "Tu taza", new Vector3(0.32f, 0.51f, -0.18f), new Vector3(0.07f, 0.045f, 0.07f), new Color(0.85f, 0.30f, 0.25f));
                    kit.Shape(PrimitiveType.Cylinder, "La taza de tu pareja", new Vector3(0.42f, 0.51f, -0.12f), new Vector3(0.07f, 0.045f, 0.07f), new Color(0.25f, 0.45f, 0.75f));
                    break;
                case "escena.casa.tarjetas_presentacion":
                    // Gente interesante que conociste (D4b2): un par de tarjetas de presentación en la mesa.
                    GameObject businessCard = kit.Box("Tarjeta de presentación", new Vector3(-0.30f, 0.447f, 0.10f), new Vector3(0.09f, 0.004f, 0.055f), new Color(0.96f, 0.94f, 0.88f));
                    businessCard.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                    GameObject otherCard = kit.Box("Otra tarjeta", new Vector3(-0.26f, 0.451f, 0.14f), new Vector3(0.09f, 0.004f, 0.055f), new Color(0.82f, 0.86f, 0.92f));
                    otherCard.transform.localRotation = Quaternion.Euler(0f, -10f, 0f);
                    break;
                case "escena.casa.foto_viaje_pareja":
                    // El viaje con tu pareja: una foto de playa (cielo, mar y arena) al lado de la foto de la pareja.
                    kit.Box("Foto del viaje", new Vector3(-0.55f, -0.1f, 0f), new Vector3(0.36f, 0.28f, 0.04f), Palette.Frame);
                    kit.Box("Cielo del viaje", new Vector3(-0.55f, -0.04f, -0.025f), new Vector3(0.3f, 0.1f, 0.02f), new Color(0.62f, 0.82f, 0.95f));
                    kit.Box("Mar del viaje", new Vector3(-0.55f, -0.12f, -0.025f), new Vector3(0.3f, 0.06f, 0.02f), new Color(0.20f, 0.50f, 0.75f));
                    kit.Box("Arena del viaje", new Vector3(-0.55f, -0.18f, -0.025f), new Vector3(0.3f, 0.06f, 0.02f), new Color(0.93f, 0.83f, 0.60f));
                    break;
                case "escena.casa.mecedora":
                    RockingChair(kit, Vector3.zero);
                    break;
            }
        }

        private static void Books(ShapeKit kit, Vector3 table)
        {
            Color[] covers = { new Color(0.70f, 0.25f, 0.25f), new Color(0.25f, 0.45f, 0.70f), new Color(0.30f, 0.60f, 0.35f) };
            for (int i = 0; i < covers.Length; i++)
            {
                GameObject book = kit.Box("Libro", table + new Vector3(0f, 0.03f + (i * 0.06f), 0f), new Vector3(0.36f, 0.055f, 0.26f), covers[i]);
                book.transform.localRotation = Quaternion.Euler(0f, i * 12f, 0f);
            }
        }

        /// <summary>Un cuadro colgado en el muro del fondo: marco oscuro y lámina del color pedido.</summary>
        private static void Picture(ShapeKit kit, string name, Vector3 center, Vector2 size, Color inside) =>
            Picture(kit, name, center, size, kit.Box(name + " (lámina)", center + new Vector3(0f, 0f, -0.025f), new Vector3(size.x * 0.84f, size.y * 0.8f, 0.02f), inside));

        private static void Picture(ShapeKit kit, string name, Vector3 center, Vector2 size, Material inside) =>
            Picture(kit, name, center, size, kit.Box(name + " (lámina)", center + new Vector3(0f, 0f, -0.025f), new Vector3(size.x * 0.84f, size.y * 0.8f, 0.02f), inside));

        private static void Picture(ShapeKit kit, string name, Vector3 center, Vector2 size, GameObject sheet)
        {
            kit.Box(name, center, new Vector3(size.x, size.y, 0.04f), Palette.Frame);
            sheet.name = name + " (lámina)";
        }

        private static void Clothes(ShapeKit kit, Vector3 floor, float turn, Color color)
        {
            GameObject piece = kit.Box("Ropa tirada", floor, new Vector3(0.5f, 0.04f, 0.32f), color);
            piece.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        }

        private static void RockingChair(ShapeKit kit, Vector3 floor)
        {
            Material wood = Palette.Wood;
            kit.Box("Asiento de la mecedora", floor + new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.08f, 0.6f), wood);
            GameObject back = kit.Box("Respaldo de la mecedora", floor + new Vector3(0f, 0.85f, 0.3f), new Vector3(0.6f, 0.75f, 0.06f), wood);
            back.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            kit.Box("Pata de la mecedora", floor + new Vector3(-0.25f, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.05f), wood);
            kit.Box("Pata de la mecedora", floor + new Vector3(0.25f, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.05f), wood);
            kit.Box("Balancín", floor + new Vector3(-0.25f, 0.03f, 0f), new Vector3(0.05f, 0.05f, 0.8f), Palette.DarkWood);
            kit.Box("Balancín", floor + new Vector3(0.25f, 0.03f, 0f), new Vector3(0.05f, 0.05f, 0.8f), Palette.DarkWood);
        }
    }
}

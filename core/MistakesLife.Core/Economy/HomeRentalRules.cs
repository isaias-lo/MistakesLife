using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Arrendar tu casa propia (D7b-3b, sección Casa aprobada por Isaias el 06-12-2026): el mismo camino
    /// del arriendo que ya existe, visto desde el otro lado. Para arrendarla tienes que vivir en otro lado.
    /// La publicas en Mi Techo o Mudate al precio que elijas (más cara, menos postulantes), pides la
    /// garantía y decides si usas corredor (cobra comisión, pero revisa las deudas de los postulantes). Te
    /// escriben postulantes con su ficha: lo que ganan, en qué trabajan, lo que dice su arrendador anterior
    /// (que puede mentir) y, si hay corredor, si tienen deudas morosas. Eliges a uno: te deja la garantía y
    /// el primer mes, y desde ahí te paga cada mes, con el reajuste del contrato. El dividendo, las
    /// contribuciones y la casa siguen siendo tuyos; los gastos comunes los paga quien vive ahí.
    /// </summary>
    public static class HomeRentalRules
    {
        /// <summary>Lo que anota el diario cuando te escriben los postulantes (llega un correo de la app).</summary>
        public const string ApplicantsJournal = "diario.casa.postulantes";

        /// <summary>Lo que anota el diario cuando eliges a tu arrendatario (te escribe por Mensajito).</summary>
        public const string RentedJournal = "diario.casa.arrendada";

        /// <summary>Lo que anota el diario cuando tu arrendatario se va y le devuelves la garantía.</summary>
        public const string EndedJournal = "diario.casa.arriendo_termina";

        /// <summary>Las líneas del diario del arriendo de tu casa (para revisar que tengan texto y quien las escuche).</summary>
        public static readonly string[] Journals = { ApplicantsJournal, RentedJournal, EndedJournal };

        /// <summary>Los textos de "Arrendarla" en Dónde vives y los movimientos de la cuenta (para revisar que existan).</summary>
        public static readonly string[] TextKeys =
        {
            "ui.arrendar.copia.bajar",
            "ui.arrendar.copia.denunciado",
            "ui.arrendar.copia.denunciar",
            "ui.arrendar.copia.falso",
            "ui.arrendar.copia.nota",
            "ui.arrendar.copia.nota_bajado",
            "ui.arrendar.copia.nota_victima",
            "ui.arrendar.copia.por",
            "ui.arrendar.copia.respuesta.bajado",
            "ui.arrendar.copia.respuesta.bajado_nota",
            "ui.arrendar.copia.respuesta.denuncia",
            "ui.arrendar.copia.respuesta.denuncia_nota",
            "ui.arrendar.copia.respuesta.ya",
            "ui.arrendar.copia.timbre",
            "ui.arrendar.copia.titulo",
            "ui.arrendar.copia.titulo_victima",
            "ui.arrendar.copia.tuyo",
            "ui.arrendar.reajuste.completo",
            "ui.arrendar.reajuste.medio",
            "ui.arrendar.reajuste.nota",
            "ui.arrendar.reajuste.respuesta.completo",
            "ui.arrendar.reajuste.respuesta.completo_nota",
            "ui.arrendar.reajuste.respuesta.medio",
            "ui.arrendar.reajuste.respuesta.medio_nota",
            "ui.arrendar.reajuste.respuesta.ya",
            "ui.arrendar.reajuste.titulo",
            "ui.arrendar.resena.buena",
            "ui.arrendar.resena.mala",
            "ui.arrendar.resena.nota",
            "ui.arrendar.resena.respuesta",
            "ui.arrendar.resena.respuesta.ya",
            "ui.arrendar.resena.respuesta_nota",
            "ui.arrendar.resena.tarde",
            "ui.arrendar.resena.titulo",
            "ui.arrendar.arrendatario",
            "ui.arrendar.corredor",
            "ui.arrendar.deudas.no",
            "ui.arrendar.deudas.no_sabes",
            "ui.arrendar.deudas.si",
            "ui.arrendar.dividendo",
            "ui.arrendar.esperando",
            "ui.arrendar.falta",
            "ui.arrendar.fila.arriendo",
            "ui.arrendar.fila.arriendo_nota",
            "ui.arrendar.fila.aviso",
            "ui.arrendar.fila.aviso_contrato",
            "ui.arrendar.fila.aviso_ley",
            "ui.arrendar.fila.garantia",
            "ui.arrendar.fila.se_va",
            "ui.arrendar.fila.se_va_nota",
            "ui.arrendar.gana",
            "ui.arrendar.hogar_gana",
            "ui.arrendar.garantia.nota",
            "ui.arrendar.garantia_mes",
            "ui.arrendar.garantia_meses",
            "ui.arrendar.mercado",
            "ui.arrendar.postulantes",
            "ui.arrendar.precio.bajo",
            "ui.arrendar.precio.mercado",
            "ui.arrendar.precio.alto",
            "ui.arrendar.publicar_nota",
            "ui.arrendar.rechazo.vives",
            "ui.arrendar.rechazo.mudanza",
            "ui.arrendar.rechazo.arrendada",
            "ui.arrendar.rechazo.postulante",
            "ui.arrendar.rechazo.opcion",
            "ui.arrendar.rechazo.no_se_puede",
            "ui.arrendar.referencia.buena",
            "ui.arrendar.referencia.tarde",
            "ui.arrendar.referencia.mala",
            "ui.arrendar.rentabilidad",
            "ui.arrendar.respuesta.elegido",
            "ui.arrendar.respuesta.elegido_nota",
            "ui.arrendar.respuesta.mudanza",
            "ui.arrendar.respuesta.mudanza_aviso",
            "ui.arrendar.respuesta.mudanza_nota",
            "ui.arrendar.respuesta.no",
            "ui.arrendar.respuesta.pedida",
            "ui.arrendar.respuesta.pedida_nota",
            "ui.arrendar.respuesta.publicada",
            "ui.arrendar.respuesta.publicada_corredor",
            "ui.arrendar.respuesta.publicada_nota",
            "ui.arrendar.sin_dividendo",
            "ui.arrendar.sin_ingresos",
            "ui.arrendar.sin_postulantes",
            "ui.arrendar.sin_trabajo",
            "ui.arrendar.sobra",
            "ui.arrendar.dfl2",
            "ui.arrendar.titulo",
            "ui.arrendar.mercado_titulo",
            "ui.arrendar.al_mes",
            "ui.arrendar.precio_titulo",
            "ui.arrendar.garantia_titulo",
            "ui.arrendar.corredor_titulo",
            "ui.arrendar.con_corredor",
            "ui.arrendar.sin_corredor",
            "ui.arrendar.boton.publicar",
            "ui.arrendar.boton.sacar",
            "ui.arrendar.boton.elegir",
            "ui.arrendar.boton.pedir",
            "ui.arrendar.boton.mudarte",
            "ui.arrendar.pagina.aviso",
            "ui.arrendar.pagina.postulantes",
            "ui.arrendar.pagina.arrendada",
            "ui.arrendar.dice_anterior",
            "ui.arrendar.letrero",
            "ui.arrendar.al_mes_corto",
            "ui.arrendar.asi_te_ven",
            "ui.arrendar.caja.te_pagarian",
            "ui.arrendar.caja.te_paga",
            "ui.arrendar.caja.dividendo",
            "ui.arrendar.quedan",
            "ui.arrendar.faltan",
            "ui.arrendar.franja",
            "ui.arrendar.tu_precio",
            "ui.arrendar.tag.mercado",
            "ui.arrendar.postula",
            "ui.arrendar.postulan",
            "ui.arrendar.rinde_titulo",
            "ui.arrendar.deposito_rinde",
            "ui.arrendar.vive",
            "ui.arrendar.desde",
            "ui.arrendar.recibo.titulo",
            "ui.arrendar.recibo.de",
            "ui.arrendar.recibo.timbre",
            "ui.arrendar.meses_titulo",
            "ui.arrendar.reajuste",
            "ui.arrendar.mensaje_titulo",
            "ui.arrendar.timbre.gana",
            "ui.arrendar.timbre.sin_ingresos",
            "ui.arrendar.timbre.sin_deudas",
            "ui.arrendar.timbre.deudas",
            "ui.arrendar.timbre.deudas_no_se",
            "ui.arrendar.timbre.buena",
            "ui.arrendar.timbre.tarde",
            "ui.arrendar.timbre.mala",
            "ui.arrendar.cita.buena.1",
            "ui.arrendar.cita.buena.2",
            "ui.arrendar.cita.buena.3",
            "ui.arrendar.cita.tarde.1",
            "ui.arrendar.cita.tarde.2",
            "ui.arrendar.cita.tarde.3",
            "ui.arrendar.cita.mala.1",
            "ui.arrendar.cita.mala.2",
            "ui.arrendar.cita.mala.3",
            "ui.arrendar.ofrece",
            "ui.arrendar.al_medio",
            "ui.arrendar.conoce",
            "ui.arrendar.conoce_lazo",
            "ui.arrendar.respuesta.no_acepto",
            "ui.arrendar.rechazo.no_acepto",
            "ui.arrendar.rechazo.rematada",
            "ui.arrendar.carta_de",
            "ui.arrendar.boton.pasar",
            "ui.arrendar.boton.aceptar_oferta",
            "ui.arrendar.boton.ver_de_nuevo",
            "ui.arrendar.todos_pasados",
            "ui.arrendar.garantia_carta",
            "ui.ano.tu_casa",
            "ui.arrendar.recibo.no_llego",
            "ui.arrendar.cobro.debe_uno",
            "ui.arrendar.cobro.debe",
            "ui.arrendar.cobro.timbre.atrasado",
            "ui.arrendar.cobro.timbre.cobrado",
            "ui.arrendar.cobro.timbre.cuotas",
            "ui.arrendar.cobro.timbre.juicio",
            "ui.arrendar.cobro.te_debe",
            "ui.arrendar.cobro.cubre",
            "ui.arrendar.cobro.cubre_uno",
            "ui.arrendar.cobro.cubre_meses",
            "ui.arrendar.cobro.boton.cobrar",
            "ui.arrendar.cobro.boton.cuotas",
            "ui.arrendar.cobro.boton.demandar",
            "ui.arrendar.cobro.boton.anticipada",
            "ui.arrendar.cobro.cuota",
            "ui.arrendar.cobro.pierdes",
            "ui.arrendar.cobro.abogado",
            "ui.arrendar.cobro.nota.cuotas",
            "ui.arrendar.cobro.nota.juicio",
            "ui.arrendar.cobro.nota.cobrado",
            "ui.arrendar.cobro.nota.atrasado",
            "ui.arrendar.paso.no_pago",
            "ui.arrendar.paso.no_pago_nota",
            "ui.arrendar.paso.chile.cobro",
            "ui.arrendar.paso.chile.cobro_nota",
            "ui.arrendar.paso.chile.demanda",
            "ui.arrendar.paso.chile.demanda_nota",
            "ui.arrendar.paso.chile.lanzamiento",
            "ui.arrendar.paso.chile.lanzamiento_nota",
            "ui.arrendar.paso.argentina.cobro",
            "ui.arrendar.paso.argentina.cobro_nota",
            "ui.arrendar.paso.argentina.demanda",
            "ui.arrendar.paso.argentina.demanda_nota",
            "ui.arrendar.paso.argentina.lanzamiento",
            "ui.arrendar.paso.argentina.lanzamiento_nota",
            "ui.arrendar.paso.mes_esperado",
            "ui.arrendar.paso.vuelve",
            "ui.arrendar.paso.vuelve_nota",
            "ui.arrendar.cobro.rechazo.no_debe",
            "ui.arrendar.cobro.rechazo.demandado",
            "ui.arrendar.cobro.rechazo.ofrecido",
            "ui.arrendar.cobro.rechazo.no_se_puede",
            "ui.arrendar.cobro.respuesta.pago",
            "ui.arrendar.cobro.respuesta.pago_nota",
            "ui.arrendar.cobro.respuesta.cobrado",
            "ui.arrendar.cobro.respuesta.cobrado_nota",
            "ui.arrendar.cobro.respuesta.no_cuotas",
            "ui.arrendar.cobro.respuesta.no_cuotas_nota",
            "ui.arrendar.cobro.respuesta.cuotas",
            "ui.arrendar.cobro.respuesta.cuotas_nota",
            "ui.arrendar.cobro.respuesta.demanda",
            "ui.arrendar.cobro.respuesta.demanda_nota",
            "ui.arrendar.cobro.respuesta.anticipada",
            "ui.arrendar.cobro.respuesta.anticipada_nota",
            RentMovement, DepositMovement, DepositBackMovement, BrokerMovement,
            RentTroubleRules.DebtMovement, RentTroubleRules.LawyerMovement,
        };

        /// <summary>Movimiento de la cuenta: el arriendo que te pagan.</summary>
        public const string RentMovement = "movimiento.arriendo_casa";

        /// <summary>Movimiento de la cuenta: la garantía que te dejan.</summary>
        public const string DepositMovement = "movimiento.garantia_casa";

        /// <summary>Movimiento de la cuenta: la garantía que devuelves.</summary>
        public const string DepositBackMovement = "movimiento.devolucion_garantia_casa";

        /// <summary>Movimiento de la cuenta: la comisión del corredor.</summary>
        public const string BrokerMovement = "movimiento.comision_corredor_casa";

        /// <summary>Lo que dice de un postulante quien le arrendó antes.</summary>
        public enum Reference
        {
            /// <summary>"Pagaba al día, lo recomiendo".</summary>
            Good,

            /// <summary>"Pagaba tarde, pero pagaba".</summary>
            Late,

            /// <summary>"No lo recomiendo".</summary>
            Bad,
        }

        /// <summary>Por qué no puedes publicar tu casa o elegir a alguien (None si sí).</summary>
        public enum Refusal
        {
            None,
            NoHome,
            NotInCountry,
            LivesThere,
            MovingIn,
            Rented,
            NoMarketRent,
            BadOption,
            NotApplicant,

            /// <summary>Le ofreciste quedarse al medio y no quiso: se fue a otro aviso.</summary>
            Declined,

            /// <summary>Se remató (D7b-3d): solo falta entregarla.</summary>
            Auctioned,
        }

        /// <summary>A qué precio le arriendas a quien pidió rebaja (idea 3): al tuyo, al suyo o al medio.</summary>
        public enum Deal
        {
            /// <summary>Al precio que pediste (si no pidió rebaja, siempre es este).</summary>
            Asked,

            /// <summary>Aceptas la rebaja que pidió.</summary>
            Theirs,

            /// <summary>Le ofreces quedarse al medio: puede aceptar o irse.</summary>
            Middle,
        }

        /// <summary>Las reglas de arrendar tu casa de su país, o null si el país no las tiene.</summary>
        public static HomeRentalDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.Rental;

        /// <summary>Si tu casa está arrendada (tiene arrendatario).</summary>
        public static bool IsRented(Character player) => player.Home?.Rental?.TenantId != null;

        /// <summary>Tu arrendatario, o null.</summary>
        public static Character? Tenant(World world, Character player) =>
            player.Home?.Rental?.TenantId is int id && world.TryGetCharacter(id, out Character? tenant) ? tenant : null;

        /// <summary>El arriendo típico de un contrato nuevo de tu casa en su comuna, en dinero de los paquetes (null si no hay precio).</summary>
        public static decimal? MarketRentBase(ContentDatabase content, Character player)
        {
            OwnedHome? home = player.Home;
            return home == null ? null : ListingRules.Commune(content, player, home.CommuneId)?.RentOf(home.TypeId);
        }

        /// <summary>
        /// Lo que pedirías al mes con ese precio, en dinero de los paquetes: el arriendo típico con el
        /// cambio del precio, en montos redondos de a 5.000 como los avisos.
        /// </summary>
        public static decimal AskedBase(ContentDatabase content, Character player, int priceStep)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            decimal market = MarketRentBase(content, player) ?? 0;
            if (definition == null || priceStep < 0 || priceStep >= definition.PriceSteps.Count)
            {
                return market;
            }

            decimal asked = market * (decimal)(1 + definition.PriceSteps[priceStep]);
            return Math.Max(5000, Math.Round(asked / 5000, MidpointRounding.AwayFromZero) * 5000);
        }

        /// <summary>Un monto de los paquetes en dinero de hoy.</summary>
        public static decimal Today(World world, Character player, decimal packMoney) =>
            PayrollCalculator.ToToday(packMoney, PriceIndex(world, player));

        /// <summary>
        /// Lo que te cobraría el corredor por arrendarla a ese precio (en dinero de hoy): los meses de
        /// arriendo de comisión (Chile) o una parte del total del contrato (CABA), más el IVA.
        /// </summary>
        public static decimal BrokerFee(World world, ContentDatabase content, Character player, decimal rentToday)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            if (definition == null)
            {
                return 0;
            }

            decimal fee = (rentToday * (decimal)definition.BrokerFeeMonths) + (rentToday * definition.TermMonths * (decimal)definition.BrokerFeeContractShare);
            return Math.Round(fee * (decimal)(1 + definition.BrokerFeeTax), 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Si su arriendo no paga impuesto a la renta (Chile: vivienda DFL2 de hasta 140 m²).</summary>
        public static bool RentTaxExempt(ContentDatabase content, Character player)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            OwnedHome? home = player.Home;
            int area = home == null ? 0 : HousingRules.RulesFor(content, player)?.Type(home.TypeId)?.Area ?? 0;
            return definition != null && definition.RentTaxExemptArea > 0 && area > 0 && area <= definition.RentTaxExemptArea;
        }

        /// <summary>Por qué no puede publicar su casa hoy (None si puede).</summary>
        public static Refusal WhyNotList(ContentDatabase content, Character player)
        {
            OwnedHome? home = player.Home;
            if (home == null)
            {
                return Refusal.NoHome;
            }

            if (Definition(content, player) == null || player.Residence == null)
            {
                return Refusal.NotInCountry;
            }

            if (home.Foreclosure?.Auctioned == true)
            {
                return Refusal.Auctioned;
            }

            if (home.LivesThere)
            {
                return Refusal.LivesThere;
            }

            if (home.MoveDate != null)
            {
                return Refusal.MovingIn;
            }

            if (IsRented(player))
            {
                return Refusal.Rented;
            }

            return MarketRentBase(content, player) == null ? Refusal.NoMarketRent : Refusal.None;
        }

        /// <summary>
        /// Publica su casa en Mi Techo o Mudate: con ese precio, esa garantía y con corredor o sin él. Un
        /// aviso nuevo borra los postulantes del anterior. Los postulantes escriben unas semanas después
        /// (ver <see cref="HomeRentalSystem"/>).
        /// </summary>
        public static Refusal List(World world, ContentDatabase content, Character player, int priceStep, int depositMonths, bool byBroker)
        {
            Refusal why = WhyNotList(content, player);
            if (why != Refusal.None)
            {
                return why;
            }

            HomeRentalDefinition definition = Definition(content, player)!;
            if (priceStep < 0 || priceStep >= definition.PriceSteps.Count || !definition.DepositMonths.Contains(depositMonths))
            {
                return Refusal.BadOption;
            }

            var rental = new HomeRental
            {
                BaseRent = AskedBase(content, player, priceStep),
                AdjustedPriceIndex = PriceIndex(world, player),
                PriceStep = priceStep,
                DepositMonths = depositMonths,
                ByBroker = byBroker,
                ListedWeek = world.Date.TotalWeeks,
            };
            player.Home!.Rental = rental;
            CopiedListingRules.Roll(world, content, player);
            return Refusal.None;
        }

        /// <summary>Saca el aviso (solo si todavía no hay arrendatario).</summary>
        public static void Unlist(Character player)
        {
            if (player.Home?.Rental != null && player.Home.Rental.TenantId == null)
            {
                player.Home.Rental = null;
            }
        }

        /// <summary>Semanas que faltan para que escriban los postulantes de su aviso.</summary>
        public static int ApplicantWeeks(ContentDatabase content, Character player)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            return definition == null ? 0 : player.Home?.Rental?.ByBroker == true ? definition.BrokerApplicantWeeks : definition.ApplicantWeeks;
        }

        /// <summary>Cuántos postulantes escriben con el precio que eligió.</summary>
        public static int ApplicantCount(ContentDatabase content, Character player)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            int step = player.Home?.Rental?.PriceStep ?? 0;
            return definition == null || step < 0 || step >= definition.ApplicantsByPrice.Count ? 0 : definition.ApplicantsByPrice[step];
        }

        /// <summary>
        /// Le escriben los postulantes de su aviso (lo llama <see cref="HomeRentalSystem"/> cuando pasan las
        /// semanas del aviso): tantos como dice su precio, y se anota en el diario (llega el correo de la app).
        /// </summary>
        public static void ReceiveApplicants(World world, ContentDatabase content, Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental == null || rental.TenantId != null)
            {
                return;
            }

            rental.ListedWeek = null;
            rental.ApplicantIds.Clear();
            int count = ApplicantCount(content, player);
            for (int i = 0; i < count; i++)
            {
                Character applicant = FamilyFactory.CreateTenantApplicant(world, content, player, i);
                rental.ApplicantIds.Add(applicant.Id);
                Introduce(world, content, player, applicant);
            }

            if (count > 0)
            {
                world.WriteJournal(player.Id, ApplicantsJournal);
            }

            CopiedListingRules.Fall(world, content, player);
        }

        /// <summary>Quienes le escribieron por su aviso y siguen disponibles.</summary>
        public static IReadOnlyList<Character> Applicants(World world, Character player)
        {
            var applicants = new List<Character>();
            HomeRental? rental = player.Home?.Rental;
            if (rental == null || rental.TenantId != null)
            {
                return applicants;
            }

            foreach (int id in rental.ApplicantIds)
            {
                if (world.TryGetCharacter(id, out Character? person) && person.IsAlive)
                {
                    applicants.Add(person);
                }
            }

            return applicants;
        }

        /// <summary>
        /// Lo que dice de ese postulante quien le arrendó antes: según qué tan responsable es (y si está
        /// moroso), pero a veces lo recomiendan aunque no pagaba bien (referencia_miente). Sale siempre igual
        /// de la semilla de la partida.
        /// </summary>
        public static Reference ReferenceOf(World world, ContentDatabase content, Character player, Character applicant)
        {
            // Si ya le arrendó a alguien en el juego, es lo que dijo ese dueño (idea 8).
            if (TenantReviewRules.Of(applicant) is Reference said)
            {
                return said;
            }

            int responsibility = applicant.Personality.Conscientiousness;
            Reference truth = applicant.Delinquent || responsibility < 35 ? Reference.Bad : responsibility < 60 ? Reference.Late : Reference.Good;
            if (truth == Reference.Good)
            {
                return truth;
            }

            double lies = Definition(content, player)?.ReferenceLies ?? 0;
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("referencia_arriendo." + applicant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return random.Chance(lies) ? Reference.Good : truth;
        }

        /// <summary>
        /// Cuánto menos ofrece pagar ese postulante (idea 3): 0 si paga lo que pides. Algunos piden rebaja
        /// (pide_rebaja) y ofrecen "rebaja" menos. Sale siempre igual de la semilla de la partida.
        /// </summary>
        public static double DiscountOf(World world, ContentDatabase content, Character player, Character applicant)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            if (definition == null || definition.DiscountAsked <= 0)
            {
                return 0;
            }

            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("rebaja_arriendo." + applicant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return random.Chance(definition.DiscountAskChance) ? definition.DiscountAsked : 0;
        }

        /// <summary>Si acepta quedarse al medio cuando pidió rebaja (acepta_al_medio). Sale de la semilla.</summary>
        public static bool AcceptsMiddle(World world, ContentDatabase content, Character player, Character applicant)
        {
            double chance = Definition(content, player)?.MiddleAccepted ?? 0;
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("al_medio_arriendo." + applicant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return random.Chance(chance);
        }

        /// <summary>
        /// A veces un postulante conoce a alguien de tu gente (idea 4, conocido_en_comun): quedan como amigos,
        /// para que se vea en su carta. Solo con gente viva con quien ya pasó algo.
        /// </summary>
        private static void Introduce(World world, ContentDatabase content, Character player, Character applicant)
        {
            double chance = Definition(content, player)?.KnowsSomeoneChance ?? 0;
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("conocido_arriendo." + applicant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            if (!random.Chance(chance))
            {
                return;
            }

            var people = new List<Character>();
            foreach (Relationship relationship in player.Relationships)
            {
                if (relationship.OtherId != applicant.Id && world.TryGetCharacter(relationship.OtherId, out Character? other) && other.IsAlive
                    && other.AgeInYears(world.Date) >= 18)
                {
                    people.Add(other);
                }
            }

            if (people.Count > 0)
            {
                RelationshipRules.SetBond(world, applicant, random.Pick(people), RelationshipBond.Friend);
            }
        }

        /// <summary>Alguien de tu gente que conoce a ese postulante (idea 4), o null.</summary>
        public static Character? CommonAcquaintance(World world, Character player, Character applicant)
        {
            foreach (Relationship relationship in applicant.Relationships)
            {
                if (relationship.OtherId != player.Id && player.RelationshipWith(relationship.OtherId) != null
                    && world.TryGetCharacter(relationship.OtherId, out Character? other) && other.IsAlive)
                {
                    return other;
                }
            }

            return null;
        }

        /// <summary>
        /// Los arriendos que te pagaron por tu casa desde esa fecha, de la cartola de tu cuenta (los recibos de
        /// la idea 2): fecha y monto, del más viejo al más nuevo. La cartola guarda dos años.
        /// </summary>
        public static IReadOnlyList<BankMovement> Payments(Character player, GameDate since)
        {
            var payments = new List<BankMovement>();
            foreach (BankMovement movement in player.Account?.Movements ?? (IReadOnlyList<BankMovement>)new List<BankMovement>())
            {
                if (movement.Id == RentMovement && movement.Date >= since)
                {
                    payments.Add(movement);
                }
            }

            return payments;
        }

        /// <summary>Redondea a miles (los precios de los avisos).</summary>
        public static decimal Rounded(decimal money) => Math.Round(money / 1000m, MidpointRounding.AwayFromZero) * 1000m;

        /// <summary>
        /// Lo que muestra un postulante que gana al mes (a precios de hoy) y si es lo de su hogar: su
        /// liquidación si tiene una pega del juego; si trabaja en otra cosa, lo que gana un hogar de su nivel
        /// (deciles de ingreso de los hogares, ingreso_hogar_deciles); 0 si no trabaja.
        /// </summary>
        public static (decimal Income, bool Household) ApplicantIncome(World world, ContentDatabase content, Character applicant)
        {
            if (applicant.Job != null && applicant.LastPayslip != null)
            {
                return (applicant.LastPayslip.Net, false);
            }

            if (applicant.WorkStatus != WorkStatus.Working && applicant.Job == null)
            {
                return (0, false);
            }

            decimal household = ListingRules.HouseholdIncome(world, content, applicant);
            return household > 0 ? (household, true) : (RoommateRules.Income(world, content, applicant), false);
        }

        /// <summary>Si sabe si ese postulante tiene deudas morosas: solo cuando la publica un corredor, que lo revisa.</summary>
        public static bool KnowsDebts(Character player) => player.Home?.Rental?.ByBroker == true;

        /// <summary>
        /// Elige a ese postulante como arrendatario: firma el contrato, recibe la garantía y el primer mes,
        /// paga la comisión del corredor si lo usó y su arrendatario se muda a la casa.
        /// </summary>
        public static Refusal Accept(World world, ContentDatabase content, Character player, Character applicant, Deal deal = Deal.Asked)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental == null)
            {
                return Refusal.NoHome;
            }

            if (rental.TenantId != null)
            {
                return Refusal.Rented;
            }

            if (!rental.ApplicantIds.Contains(applicant.Id) || !applicant.IsAlive)
            {
                return Refusal.NotApplicant;
            }

            if (player.Home!.LivesThere)
            {
                return Refusal.LivesThere;
            }

            // Si pidió rebaja (idea 3): aceptas la suya, o le ofreces quedarse al medio y puede irse.
            double discount = DiscountOf(world, content, player, applicant);
            if (discount > 0 && deal == Deal.Middle)
            {
                if (!AcceptsMiddle(world, content, player, applicant))
                {
                    rental.ApplicantIds.Remove(applicant.Id);
                    return Refusal.Declined;
                }

                rental.BaseRent = Rounded(rental.BaseRent * (decimal)(1 - (discount / 2)));
            }
            else if (discount > 0 && deal == Deal.Theirs)
            {
                rental.BaseRent = Rounded(rental.BaseRent * (decimal)(1 - discount));
            }

            double index = PriceIndex(world, player);
            rental.AdjustedPriceIndex = index;
            rental.MonthsSinceAdjustment = 0;
            decimal rent = rental.MonthlyRent;
            rental.TenantId = applicant.Id;
            rental.StartedOn = world.Date;
            rental.EndsOn = null;
            rental.ListedWeek = null;
            rental.ApplicantIds.Clear();
            rental.Deposit = rent * rental.DepositMonths;
            rental.MonthsIn = 1;
            rental.StopsPayingMonth = RentTroubleRules.StopsPayingMonth(world, content, player, applicant);
            RelationshipRules.Edit(world, applicant, player);
            player.Move(world.Date, DepositMovement, rental.Deposit, player.Home.TypeId);
            player.Move(world.Date, RentMovement, rent, player.Home.TypeId);
            if (rental.ByBroker)
            {
                decimal fee = BrokerFee(world, content, player, rent);
                if (fee > 0)
                {
                    player.Move(world.Date, BrokerMovement, -fee, player.Home.TypeId);
                }
            }

            CityDefinition? city = ListingRules.CityOf(content, player, player.Home.CommuneId);
            if (city != null && player.Residence != null)
            {
                applicant.Residence = new Residence(player.Residence.CountryId, city.Id, player.Home.CommuneId);
            }

            world.WriteJournal(player.Id, RentedJournal);
            return Refusal.None;
        }

        /// <summary>
        /// Cuántos meses de aviso le tendría que dar hoy a su arrendatario para pedirle la casa (Chile,
        /// desahucio de la Ley 18.101: 2 meses más uno por cada año completo que vivió ahí, hasta 6).
        /// </summary>
        public static int NoticeMonths(World world, ContentDatabase content, Character player)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            HomeRental? rental = player.Home?.Rental;
            if (definition == null || rental?.StartedOn == null || definition.NoticeMonths <= 0)
            {
                return 0;
            }

            int years = world.Date.WeeksSince(rental.StartedOn.Value) / GameDate.WeeksPerYear;
            int months = definition.NoticeMonths + (years * definition.NoticeMonthsPerYear);
            return definition.NoticeMonthsMax > 0 ? Math.Min(months, definition.NoticeMonthsMax) : months;
        }

        /// <summary>
        /// La semana en que se iría su arrendatario si le pide la casa hoy: lo que pase después entre el fin
        /// del contrato y los meses de aviso (o al terminar el contrato, donde no hay desahucio).
        /// </summary>
        public static GameDate? EndIfAskedToday(World world, ContentDatabase content, Character player)
        {
            HomeRentalDefinition? definition = Definition(content, player);
            HomeRental? rental = player.Home?.Rental;
            if (definition == null || rental?.StartedOn == null)
            {
                return null;
            }

            GameDate contractEnd = rental.StartedOn.Value.AddWeeks(Weeks(definition.TermMonths));
            GameDate notice = world.Date.AddWeeks(Weeks(NoticeMonths(world, content, player)));
            return contractEnd > notice ? contractEnd : notice;
        }

        /// <summary>Le pide la casa a su arrendatario: se va en la semana que dice <see cref="EndIfAskedToday"/>.</summary>
        public static bool AskForHome(World world, ContentDatabase content, Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental?.TenantId == null || rental.EndsOn != null)
            {
                return false;
            }

            rental.EndsOn = EndIfAskedToday(world, content, player);
            return rental.EndsOn != null;
        }

        /// <summary>
        /// El mes del arriendo (lo llama <see cref="HomeRentalSystem"/> la primera semana de cada mes):
        /// reajusta cuando toca y le paga el arriendo. El mes en que firmó ya lo recibió al firmar.
        /// </summary>
        public static void CollectMonth(World world, ContentDatabase content, Character player, GameDate date)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental?.TenantId == null || rental.StartedOn == null)
            {
                return;
            }

            if (rental.StartedOn.Value.Year == date.Year && rental.StartedOn.Value.Month == date.Month)
            {
                return;
            }

            // La contraoferta del reajuste se responde en su mes: si no, queda el reajuste completo.
            RentAdjustmentRules.Expire(player);
            int every = HousingRules.RulesFor(content, player)?.AdjustEveryMonths ?? 12;
            rental.MonthsSinceAdjustment++;
            if (every > 0 && rental.MonthsSinceAdjustment >= every)
            {
                double from = rental.AdjustedPriceIndex;
                rental.AdjustedPriceIndex = PriceIndex(world, player);
                rental.MonthsSinceAdjustment = 0;
                RentAdjustmentRules.Adjusted(world, content, player, from);
            }

            RentTroubleRules.Month(world, content, player, date);
        }

        /// <summary>
        /// Su arrendatario se va (se cumplió el aviso o murió): le devuelve la garantía y la casa queda
        /// libre para volver a publicarla o mudarse.
        /// </summary>
        public static void End(World world, Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental?.TenantId == null)
            {
                return;
            }

            if (rental.Deposit > 0 && Tenant(world, player)?.IsAlive == true)
            {
                player.Move(world.Date, DepositBackMovement, -rental.Deposit, player.Home!.TypeId);
            }

            TenantReviewRules.TenantLeft(player.Home!, Tenant(world, player));
            player.Home!.Rental = null;
            world.WriteJournal(player.Id, EndedJournal);
        }

        /// <summary>Semanas de esos meses.</summary>
        public static int Weeks(int months) => (int)Math.Round(months * GameDate.WeeksPerYear / 12.0, MidpointRounding.AwayFromZero);

        private static double PriceIndex(World world, Character player) =>
            player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
    }
}

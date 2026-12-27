using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Vender tu casa propia (D7b-3c, bocetos aprobados por Isaias el 10-12-2026). La publicas en Mi Techo o
    /// Mudate a un precio cerca de lo que vale (más barata se vende antes), con corredor o sin él. Pasados
    /// unos meses te llegan ofertas: compradores con su ficha, lo que ofrecen (la mitad ofrece algo menos) y
    /// si traen el crédito preaprobado. Aceptas una o contraofertas al medio (puede irse). Desde ahí la venta
    /// avanza paso a paso, en meses: en Chile promesa con multa, el crédito del comprador, escritura y
    /// Conservador; en Argentina reserva, boleto con seña y escritura. A veces se cae (no le aprueban el
    /// crédito): te quedas con la multa o la seña y la casa vuelve al aviso. Al final te pagan, se paga lo que
    /// debes al banco (con el prepago), el corredor y los gastos, el impuesto a la ganancia si corresponde, y
    /// entregas las llaves. La liquidación queda en <see cref="Character.SoldHome"/>.
    /// </summary>
    public static class HomeSaleRules
    {
        /// <summary>Lo que anota el diario cuando llegan las ofertas (correo de la app).</summary>
        public const string OffersJournal = "diario.casa.ofertas";

        /// <summary>Lo que anota el diario cuando aceptas una oferta (te escribe el comprador).</summary>
        public const string DealJournal = "diario.casa.trato";

        /// <summary>Lo que anota el diario cuando el banco le aprueba el crédito al comprador (te escribe).</summary>
        public const string CreditJournal = "diario.casa.credito_aprobado";

        /// <summary>Lo que anota el diario cuando la venta se cae (correo de la app).</summary>
        public const string FellJournal = "diario.casa.venta_cae";

        /// <summary>Lo que anota el diario cuando te arrepientes de vender (correo de la app).</summary>
        public const string BackOutJournal = "diario.casa.venta_arrepentida";

        /// <summary>Lo que anota el diario cuando la vendes y entregas las llaves (correo con la liquidación, tu gente te escribe).</summary>
        public const string SoldJournal = "diario.casa.vendida";

        /// <summary>Lo que anota el diario cuando alguien te ofrece comprarla sin que la publiques (idea 9, te escribe).</summary>
        public const string UnsolicitedJournal = "diario.casa.oferta_sin_publicar";

        /// <summary>Las líneas del diario de vender tu casa (para revisar que tengan texto y quien las escuche).</summary>
        public static readonly string[] Journals = { OffersJournal, DealJournal, CreditJournal, FellJournal, BackOutJournal, SoldJournal, UnsolicitedJournal };

        /// <summary>Quien te escribe por Mensajito: el comprador.</summary>
        public const string BuyerSender = "comprador";

        public const string SaleMovement = "movimiento.venta_casa";
        public const string DepositMovement = "movimiento.sena_venta_casa";
        public const string MortgageMovement = "movimiento.alzamiento_hipoteca";
        public const string PrepaymentMovement = "movimiento.prepago_hipoteca";
        public const string BrokerMovement = "movimiento.comision_venta_casa";
        public const string CostsMovement = "movimiento.gastos_venta_casa";
        public const string TaxMovement = "movimiento.impuesto_ganancia_casa";
        public const string PenaltyMovement = "movimiento.multa_venta_casa";

        /// <summary>Los movimientos de la cuenta de la venta (para revisar que tengan texto).</summary>
        public static readonly string[] Movements =
        {
            SaleMovement, DepositMovement, MortgageMovement, PrepaymentMovement, BrokerMovement, CostsMovement, TaxMovement, PenaltyMovement,
        };

        /// <summary>Los textos de "Venderla" en Tu casa (para revisar que existan).</summary>
        public static readonly string[] TextKeys =
        {
            "ui.casa.dividendos_ano",
            "ui.vender.arrepentirse.gratis",
            "ui.vender.arrepentirse.multa",
            "ui.vender.arrepentirse.sena",
            "ui.vender.bajar_nota",
            "ui.vender.bajo_precio",
            "ui.vender.boton.aceptar",
            "ui.vender.boton.arrepentirse",
            "ui.vender.boton.bajar",
            "ui.vender.boton.medio",
            "ui.vender.boton.publicar",
            "ui.vender.boton.sacar",
            "ui.vender.cita.menos.1",
            "ui.vender.cita.menos.2",
            "ui.vender.cita.menos.3",
            "ui.vender.cita.menos.4",
            "ui.vender.cita.precio.1",
            "ui.vender.cita.precio.2",
            "ui.vender.cita.precio.3",
            "ui.vender.cita.precio.4",
            "ui.vender.cita.sin_publicar.1",
            "ui.vender.cita.sin_publicar.2",
            "ui.vender.cita.sin_publicar.3",
            "ui.vender.cita.sin_publicar.4",
            "ui.vender.corredor_nota",
            "ui.vender.credito.preaprobado",
            "ui.vender.credito.sin_preaprobado",
            "ui.vender.esperando",
            "ui.vender.ganancia.exenta",
            "ui.vender.ganancia.paga",
            "ui.vender.ganancia.perdiste",
            "ui.vender.ganancia.sin_impuesto",
            "ui.vender.ganancia.titulo",
            "ui.vender.ganancia.titulo_perdida",
            "ui.vender.hace_mes",
            "ui.vender.hace_meses",
            "ui.vender.historial",
            "ui.vender.historial.bajo",
            "ui.vender.historial.desde",
            "ui.vender.historial.subio",
            "ui.vender.le_debes",
            "ui.vender.letrero",
            "ui.vender.liquidacion.a_tu_cuenta",
            "ui.vender.liquidacion.alzamiento",
            "ui.vender.liquidacion.corredor",
            "ui.vender.liquidacion.gastos",
            "ui.vender.liquidacion.impuesto",
            "ui.vender.liquidacion.precio",
            "ui.vender.liquidacion.prepago",
            "ui.vender.liquidacion.titulo",
            "ui.vender.meses",
            "ui.vender.ofertas",
            "ui.vender.pagina.aviso",
            "ui.vender.pagina.ofertas",
            "ui.vender.pagina.vendida",
            "ui.vender.pagina.venta",
            "ui.vender.paso.aceptada",
            "ui.vender.paso.entrega",
            "ui.vender.paso.entrega_nota",
            "ui.vender.precio.tasacion",
            "ui.vender.precio_titulo",
            "ui.vender.publicar_nota",
            "ui.vender.puerta.arrendar",
            "ui.vender.puerta.esperando",
            "ui.vender.puerta.ofertas",
            "ui.vender.puerta.publicar",
            "ui.vender.puerta.sin_publicar",
            "ui.vender.puerta.vender",
            "ui.vender.puerta.venta",
            "ui.vender.quiere_bajar",
            "ui.vender.rechazo.arrendada",
            "ui.vender.rechazo.mas_bajo",
            "ui.vender.rechazo.mudanza",
            "ui.vender.rechazo.no_acepto",
            "ui.vender.rechazo.no_oferta",
            "ui.vender.rechazo.no_se_puede",
            "ui.vender.rechazo.rematada",
            "ui.vender.rechazo.vendiendo",
            "ui.vender.respuesta.arrepentida",
            "ui.vender.respuesta.arrepentida_multa",
            "ui.vender.respuesta.arrepentida_nota",
            "ui.vender.respuesta.bajado",
            "ui.vender.respuesta.bajado_nota",
            "ui.vender.respuesta.no",
            "ui.vender.respuesta.publicada",
            "ui.vender.respuesta.publicada_corredor",
            "ui.vender.respuesta.publicada_nota",
            "ui.vender.respuesta.trato",
            "ui.vender.respuesta.trato_nota",
            "ui.vender.seguimiento",
            "ui.vender.sin_ofertas",
            "ui.vender.sin_publicar_nota",
            "ui.vender.te_mudas",
            "ui.vender.te_mudas_arriendas",
            "ui.vender.te_pagan",
            "ui.vender.te_queda",
            "ui.vender.timbre.menos",
            "ui.vender.timbre.preaprobado",
            "ui.vender.timbre.sin_preaprobado",
            "ui.vender.timbre.vendida",
            "ui.vender.titulo",
            "ui.vender.trato_con",
            "ui.vender.ultima_vez",
            "ui.vender.un_mes",
            "ui.vender.unidad_nota",
            "ui.vender.vendidas_cerca",
            "ui.vender.visitas",
            "ui.vender.visitas_nota.alto",
            "ui.vender.visitas_nota.bajo",
            "ui.vender.visitas_nota.mercado",
            "ui.vender.visitas_una",
        };

        /// <summary>Por qué no puedes vender o aceptar una oferta (None si sí).</summary>
        public enum Refusal
        {
            None,
            NoHome,
            NotInCountry,
            MovingIn,
            Rented,
            Selling,
            BadOption,
            NotOffered,
            NoBuyer,
            NotListed,
            Lowest,

            /// <summary>Le contraofertaste al medio y no quiso: se fue.</summary>
            Declined,

            /// <summary>Se remató (D7b-3d): solo falta entregarla.</summary>
            Auctioned,
        }

        /// <summary>Las reglas de vender tu casa de su país, o null si el país no las tiene.</summary>
        public static HomeSaleDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.Sale;

        /// <summary>La venta en curso, o null.</summary>
        public static HomeSale? SaleOf(Character player) => player.Home?.Sale;

        /// <summary>Si está vendiendo su casa (con aviso, ofertas o trato).</summary>
        public static bool IsSelling(Character player) => player.Home?.Sale != null;

        /// <summary>El comprador con quien tiene trato, o null.</summary>
        public static Character? Buyer(World world, Character player) =>
            player.Home?.Sale?.BuyerId is int id && world.TryGetCharacter(id, out Character? buyer) ? buyer : null;

        /// <summary>Quien le escribe por Mensajito: el comprador con trato o, sin trato, quien le ofreció sin publicar (idea 9).</summary>
        public static Character? Writer(World world, Character player)
        {
            if (Buyer(world, player) is Character buyer)
            {
                return buyer;
            }

            HomeSale? sale = player.Home?.Sale;
            return sale != null && sale.Unsolicited && sale.OfferIds.Count > 0 && world.TryGetCharacter(sale.OfferIds[0], out Character? person) ? person : null;
        }

        /// <summary>Redondea un precio como en los avisos: de a 10 UF, o de a 1.000 en precios grandes (dólares).</summary>
        public static decimal RoundPrice(decimal units)
        {
            decimal step = units >= 50000 ? 1000 : 10;
            return Math.Round(units / step, MidpointRounding.AwayFromZero) * step;
        }

        /// <summary>Lo que pediría con ese precio, en la unidad del país (lo que vale con el cambio del precio).</summary>
        public static decimal AskedUnits(World world, ContentDatabase content, Character player, int priceStep)
        {
            HomeSaleDefinition? definition = Definition(content, player);
            decimal value = HomeValueRules.Units(world, content, player) ?? 0;
            if (definition == null || priceStep < 0 || priceStep >= definition.PriceSteps.Count)
            {
                return value;
            }

            return RoundPrice(value * (decimal)(1 + definition.PriceSteps[priceStep]));
        }

        /// <summary>Unidades del país (UF, dólares) en pesos de hoy.</summary>
        public static decimal Money(World world, ContentDatabase content, Character player, decimal units) =>
            Math.Round(units * PurchaseRules.UnitValue(world, content, player), 0, MidpointRounding.AwayFromZero);

        /// <summary>Por qué no puede publicar su casa a la venta hoy (None si puede).</summary>
        public static Refusal WhyNotList(ContentDatabase content, Character player)
        {
            OwnedHome? home = player.Home;
            if (home == null)
            {
                return Refusal.NoHome;
            }

            if (Definition(content, player) == null || HomeValueRules.Definition(content, player) == null || player.Residence == null)
            {
                return Refusal.NotInCountry;
            }

            if (home.Foreclosure?.Auctioned == true)
            {
                return Refusal.Auctioned;
            }

            if (home.MoveDate != null)
            {
                return Refusal.MovingIn;
            }

            if (HomeRentalRules.IsRented(player))
            {
                return Refusal.Rented;
            }

            return home.Sale?.HasBuyer == true ? Refusal.Selling : Refusal.None;
        }

        /// <summary>
        /// Publica su casa a la venta con ese precio, con corredor o sin él. Si tenía un aviso de arriendo sin
        /// arrendatario, lo saca. Las ofertas llegan unos meses después (ver <see cref="HomeSaleSystem"/>).
        /// </summary>
        public static Refusal List(World world, ContentDatabase content, Character player, int priceStep, bool byBroker)
        {
            Refusal why = WhyNotList(content, player);
            if (why != Refusal.None)
            {
                return why;
            }

            HomeSaleDefinition definition = Definition(content, player)!;
            if (priceStep < 0 || priceStep >= definition.PriceSteps.Count)
            {
                return Refusal.BadOption;
            }

            HomeRentalRules.Unlist(player);
            player.Home!.Sale = new HomeSale
            {
                AskedUnits = AskedUnits(world, content, player, priceStep),
                PriceStep = priceStep,
                ByBroker = byBroker,
                ListedWeek = world.Date.TotalWeeks,
            };
            return Refusal.None;
        }

        /// <summary>Saca el aviso o rechaza la oferta que le llegó sin publicar (solo si no hay trato).</summary>
        public static void Unlist(Character player)
        {
            if (player.Home?.Sale != null && !player.Home.Sale.HasBuyer)
            {
                player.Home.Sale = null;
            }
        }

        /// <summary>Semanas que tardan en llegar las ofertas con su precio (más si la publica él solo).</summary>
        public static int OfferWeeks(ContentDatabase content, Character player)
        {
            HomeSaleDefinition? definition = Definition(content, player);
            HomeSale? sale = player.Home?.Sale;
            if (definition == null || sale == null || sale.PriceStep < 0 || sale.PriceStep >= definition.OfferMonths.Count)
            {
                return 0;
            }

            int months = definition.OfferMonths[sale.PriceStep] + (sale.ByBroker ? 0 : definition.MonthsWithoutBroker);
            return HomeRentalRules.Weeks(months);
        }

        /// <summary>Cuántas ofertas llegan con el precio que eligió.</summary>
        public static int OfferCount(ContentDatabase content, Character player)
        {
            HomeSaleDefinition? definition = Definition(content, player);
            int step = player.Home?.Sale?.PriceStep ?? 0;
            return definition == null || step < 0 || step >= definition.OffersByPrice.Count ? 0 : definition.OffersByPrice[step];
        }

        /// <summary>
        /// Le llegan las ofertas (lo llama <see cref="HomeSaleSystem"/> cuando pasan los meses del aviso):
        /// tantos compradores como dice su precio. Se anota en el diario (llega el correo de la app).
        /// </summary>
        public static void ReceiveOffers(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            if (sale == null || sale.HasBuyer)
            {
                return;
            }

            sale.ListedWeek = null;
            sale.OffersWeek = world.Date.TotalWeeks;
            sale.OfferIds.Clear();
            int count = OfferCount(content, player);
            for (int i = 0; i < count; i++)
            {
                Character buyer = FamilyFactory.CreateTenantApplicant(world, content, player, 300 + i);
                sale.OfferIds.Add(buyer.Id);
            }

            if (count > 0)
            {
                world.WriteJournal(player.Id, OffersJournal);
            }
        }

        /// <summary>Quienes le ofrecieron y siguen disponibles.</summary>
        public static IReadOnlyList<Character> Offers(World world, Character player)
        {
            var offers = new List<Character>();
            HomeSale? sale = player.Home?.Sale;
            if (sale == null || sale.HasBuyer)
            {
                return offers;
            }

            foreach (int id in sale.OfferIds)
            {
                if (world.TryGetCharacter(id, out Character? person) && person.IsAlive)
                {
                    offers.Add(person);
                }
            }

            return offers;
        }

        /// <summary>
        /// Cuánto menos de lo que pides ofrece ese comprador (0.05 = 5 % menos; 0 si ofrece lo que pides). La
        /// mitad ofrece algo menos (ofrece_menos), entre los dos valores de "rebaja". Sale de la semilla.
        /// </summary>
        public static double DiscountOf(World world, ContentDatabase content, Character player, Character buyer)
        {
            HomeSaleDefinition? definition = Definition(content, player);
            if (definition == null || definition.Discount.Count == 0)
            {
                return 0;
            }

            GameRandom random = Seeded(world, "rebaja_venta", buyer.Id);
            if (!random.Chance(definition.OffersLessChance))
            {
                return 0;
            }

            double low = definition.Discount[0];
            double high = definition.Discount.Count > 1 ? definition.Discount[1] : low;
            return low + (random.NextDouble() * (high - low));
        }

        /// <summary>Lo que ofrece ese comprador, en la unidad del país.</summary>
        public static decimal OfferUnits(World world, ContentDatabase content, Character player, Character buyer)
        {
            HomeSale? sale = player.Home?.Sale;
            if (sale == null)
            {
                return 0;
            }

            return sale.Unsolicited ? sale.AskedUnits : RoundPrice(sale.AskedUnits * (decimal)(1 - DiscountOf(world, content, player, buyer)));
        }

        /// <summary>Si ese comprador trae el crédito preaprobado. Sale de la semilla.</summary>
        public static bool Preapproved(World world, ContentDatabase content, Character player, Character buyer) =>
            Seeded(world, "preaprobado_venta", buyer.Id).Chance(Definition(content, player)?.PreapprovedChance ?? 0);

        /// <summary>Si ese comprador acepta quedarse al medio cuando le contraofertas. Sale de la semilla.</summary>
        public static bool AcceptsMiddle(World world, ContentDatabase content, Character player, Character buyer) =>
            Seeded(world, "al_medio_venta", buyer.Id).Chance(Definition(content, player)?.MiddleAccepted ?? 0);

        /// <summary>Lo que quedaría al medio entre lo que pides y lo que ofrece.</summary>
        public static decimal MiddleUnits(World world, ContentDatabase content, Character player, Character buyer)
        {
            decimal asked = player.Home?.Sale?.AskedUnits ?? 0;
            return RoundPrice((asked + OfferUnits(world, content, player, buyer)) / 2);
        }

        /// <summary>
        /// Acepta la oferta de ese comprador (o le contraoferta al medio, y puede irse): queda el trato y
        /// empieza el primer paso de la venta. Si al comprador no le van a aprobar el crédito se decide aquí,
        /// de la semilla (se_cae), y se sabe al terminar el paso que puede caerse.
        /// </summary>
        public static Refusal Accept(World world, ContentDatabase content, Character player, Character buyer, HomeRentalRules.Deal deal = HomeRentalRules.Deal.Theirs)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null)
            {
                return Refusal.NoHome;
            }

            if (sale.HasBuyer)
            {
                return Refusal.Selling;
            }

            if (player.Home!.Foreclosure?.Auctioned == true)
            {
                return Refusal.Auctioned;
            }

            if (HomeRentalRules.IsRented(player))
            {
                return Refusal.Rented;
            }

            if (!sale.OfferIds.Contains(buyer.Id) || !buyer.IsAlive)
            {
                return Refusal.NotOffered;
            }

            decimal offer = OfferUnits(world, content, player, buyer);
            decimal agreed = offer;
            if (deal == HomeRentalRules.Deal.Middle && offer < sale.AskedUnits)
            {
                if (!AcceptsMiddle(world, content, player, buyer))
                {
                    sale.OfferIds.Remove(buyer.Id);
                    return Refusal.Declined;
                }

                agreed = MiddleUnits(world, content, player, buyer);
            }

            bool preapproved = Preapproved(world, content, player, buyer);
            double falls = preapproved ? definition.FallsThroughPreapproved : definition.FallsThrough;
            sale.BuyerId = buyer.Id;
            sale.AgreedUnits = agreed;
            sale.AgreedOn = world.Date;
            sale.ListedWeek = null;
            sale.OfferIds.Clear();
            sale.WillFall = Seeded(world, "se_cae_venta." + sale.Falls.ToString(CultureInfo.InvariantCulture), buyer.Id).Chance(falls);
            RelationshipRules.Edit(world, buyer, player);
            world.WriteJournal(player.Id, DealJournal);
            EnterStep(world, content, player, 0);
            return Refusal.None;
        }

        /// <summary>El paso en que va la venta, o null sin trato.</summary>
        public static HomeSaleStepDefinition? CurrentStep(ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            return sale == null || definition == null || sale.Step < 0 || sale.Step >= definition.Steps.Count ? null : definition.Steps[sale.Step];
        }

        /// <summary>Si ya se firmó la promesa (Chile) o el boleto (Argentina): arrepentirse cuesta la multa o la seña.</summary>
        public static bool PenaltySigned(ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null || !sale.HasBuyer)
            {
                return false;
            }

            for (int i = 0; i <= sale.Step && i < definition.Steps.Count; i++)
            {
                if (definition.Steps[i].Penalty)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>La multa de la promesa o la seña del boleto, en pesos de hoy.</summary>
        public static decimal Penalty(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            double share = Definition(content, player)?.Penalty ?? 0;
            return sale == null ? 0 : Money(world, content, player, sale.AgreedUnits * (decimal)share);
        }

        /// <summary>
        /// La venta avanza (lo llama <see cref="HomeSaleSystem"/> cada semana): cuando termina un paso, pasa al
        /// siguiente; si era el que puede caerse y se cae, vuelve al aviso; si era el último, se vende.
        /// </summary>
        public static void Advance(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null || !sale.HasBuyer || sale.StepEndsOn == null || world.Date < sale.StepEndsOn.Value)
            {
                return;
            }

            if (Buyer(world, player)?.IsAlive != true)
            {
                Fall(world, content, player);
                return;
            }

            HomeSaleStepDefinition? step = CurrentStep(content, player);
            if (step != null && step.CanFall)
            {
                if (sale.WillFall)
                {
                    Fall(world, content, player);
                    return;
                }

                world.WriteJournal(player.Id, CreditJournal);
            }

            if (sale.Step + 1 >= definition.Steps.Count)
            {
                Complete(world, content, player);
                return;
            }

            EnterStep(world, content, player, sale.Step + 1);
        }

        /// <summary>
        /// La venta se cae (idea 5): al comprador no le aprobaron el crédito. Si ya firmaron la promesa, te
        /// pagan la multa (Chile); la seña que te dejaron queda tuya (Argentina). La casa vuelve al aviso con el
        /// mismo precio y llegan otras ofertas.
        /// </summary>
        public static void Fall(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null || !sale.HasBuyer)
            {
                return;
            }

            if (PenaltySigned(content, player) && !definition.DepositUpFront)
            {
                player.Move(world.Date, PenaltyMovement, Penalty(world, content, player), player.Home!.TypeId);
            }

            sale.BuyerId = null;
            sale.AgreedUnits = 0;
            sale.AgreedOn = null;
            sale.Step = -1;
            sale.StepEndsOn = null;
            sale.WillFall = false;
            sale.DepositReceived = 0;
            sale.Falls++;
            sale.Unsolicited = false;
            sale.ListedWeek = world.Date.TotalWeeks;
            sale.OffersWeek = null;
            world.WriteJournal(player.Id, FellJournal);
        }

        /// <summary>
        /// Se arrepiente de vender: si ya firmó la promesa paga la multa (Chile) o devuelve la seña doble
        /// (Argentina, art. 1059 del Código Civil y Comercial). Si no, se va sin pagar. La casa sigue siendo suya.
        /// </summary>
        public static Refusal BackOut(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null || !sale.HasBuyer)
            {
                return Refusal.NoBuyer;
            }

            decimal cost = BackOutCost(world, content, player);
            if (cost > 0)
            {
                player.Move(world.Date, PenaltyMovement, -cost, player.Home!.TypeId);
            }

            Character? buyer = Buyer(world, player);
            if (buyer != null)
            {
                RelationshipRules.Edit(world, buyer, player);
            }

            player.Home!.Sale = null;
            world.WriteJournal(player.Id, BackOutJournal);
            return Refusal.None;
        }

        /// <summary>Lo que le costaría arrepentirse hoy, en pesos de hoy (0 antes de la promesa o el boleto).</summary>
        public static decimal BackOutCost(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null || !PenaltySigned(content, player))
            {
                return 0;
            }

            return definition.DepositUpFront ? sale.DepositReceived * 2 : Penalty(world, content, player);
        }

        /// <summary>
        /// Baja el precio del aviso un escalón (idea 4): el aviso dice "bajó de precio" y las ofertas vuelven a
        /// llegar con el nuevo precio.
        /// </summary>
        public static Refusal LowerPrice(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            if (sale == null || sale.HasBuyer || sale.Unsolicited)
            {
                return Refusal.NotListed;
            }

            if (sale.PriceStep <= 0)
            {
                return Refusal.Lowest;
            }

            if (!sale.Lowered)
            {
                sale.FirstAskedUnits = sale.AskedUnits;
            }

            sale.Lowered = true;
            sale.PriceStep--;
            sale.AskedUnits = AskedUnits(world, content, player, sale.PriceStep);
            sale.OfferIds.Clear();
            sale.OffersWeek = null;
            sale.ListedWeek = world.Date.TotalWeeks;
            return Refusal.None;
        }

        /// <summary>Si la app le sugiere bajar el precio (idea 4): llegaron ofertas hace meses y no aceptó ninguna.</summary>
        public static bool SuggestsLowering(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            return sale != null && definition != null && !sale.HasBuyer && !sale.Unsolicited && sale.PriceStep > 0 && sale.OffersWeek is int week
                && world.Date.TotalWeeks - week >= HomeRentalRules.Weeks(definition.SuggestLowerMonths);
        }

        /// <summary>
        /// Cuántas personas pidieron visitar su casa este mes (idea 1): las del precio que eligió, un poco más o
        /// menos cada mes (de la semilla). 0 sin aviso.
        /// </summary>
        public static int VisitsThisMonth(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale == null || definition == null || sale.HasBuyer || sale.Unsolicited || sale.PriceStep < 0 || sale.PriceStep >= definition.VisitsByPrice.Count)
            {
                return 0;
            }

            int typical = definition.VisitsByPrice[sale.PriceStep];
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash($"visitas_venta.{player.Id}.{world.Date.Year}.{world.Date.Month}"));
            return Math.Max(0, typical + random.NextInt(-1, 2));
        }

        /// <summary>
        /// Tres casas como la suya en su comuna que se vendieron los últimos meses (idea 2): lo que vale la suya,
        /// un poco más o menos dentro del rango del país (de la semilla), y hace cuántos meses.
        /// </summary>
        public static IReadOnlyList<(decimal Units, int MonthsAgo)> NearbySales(World world, ContentDatabase content, Character player)
        {
            var sales = new List<(decimal Units, int MonthsAgo)>();
            OwnedHome? home = player.Home;
            HomeValueDefinition? value = HomeValueRules.Definition(content, player);
            decimal units = HomeValueRules.Units(world, content, player) ?? 0;
            if (home == null || value == null || units <= 0)
            {
                return sales;
            }

            var random = new GameRandom(world.Seed ^ GameRandom.StableHash($"vendidas_cerca.{home.CommuneId}.{home.TypeId}.{world.Date.Year}.{world.Date.Month}"));
            int monthsAgo = 0;
            for (int i = 0; i < 3; i++)
            {
                monthsAgo += random.NextInt(1, 3);
                double change = ((random.NextDouble() * 2) - 1) * value.Range;
                sales.Add((RoundPrice(units * (decimal)(1 + change)), monthsAgo));
            }

            return sales;
        }

        /// <summary>
        /// Lo que valió su casa cada año desde que la compró (idea 3): el año de las llaves con lo que pagó y
        /// cada año siguiente con su valor al cierre (el año de hoy, con el valor de hoy).
        /// </summary>
        public static IReadOnlyList<(int Year, decimal Units)> History(World world, ContentDatabase content, Character player)
        {
            var history = new List<(int Year, decimal Units)>();
            OwnedHome? home = player.Home;
            HomeValueDefinition? value = HomeValueRules.Definition(content, player);
            if (home == null || value == null || player.Residence == null)
            {
                return history;
            }

            decimal bought = home.Purchase.AgreedUnitPrice;
            history.Add((home.KeysDate.Year, bought));
            for (int year = home.KeysDate.Year + 1; year <= world.Date.Year; year++)
            {
                GameDate until = year == world.Date.Year ? world.Date : new GameDate(year * GameDate.WeeksPerYear);
                double factor = HomeValueRules.Factor(world, player.Residence.CountryId, value, home.KeysDate, until);
                history.Add((year, RoundPrice(bought * (decimal)factor)));
            }

            return history;
        }

        /// <summary>
        /// Alguien le ofrece comprar su casa sin que la publique (idea 9): un mes cualquiera, con la probabilidad
        /// del año repartida en los meses. Solo si no la está vendiendo ni arrendando. Le escribe por Mensajito.
        /// </summary>
        public static void MaybeUnsolicited(World world, ContentDatabase content, Character player)
        {
            HomeSaleDefinition? definition = Definition(content, player);
            OwnedHome? home = player.Home;
            if (definition == null || home == null || home.Sale != null || home.Rental != null || home.MoveDate != null || definition.UnsolicitedPerYear <= 0
                || HomeValueRules.Definition(content, player) == null)
            {
                return;
            }

            var random = new GameRandom(world.Seed ^ GameRandom.StableHash($"oferta_sin_publicar.{player.Id}.{world.Date.Year}.{world.Date.Month}"));
            if (!random.Chance(definition.UnsolicitedPerYear / 12))
            {
                return;
            }

            decimal value = HomeValueRules.Units(world, content, player) ?? 0;
            double low = definition.UnsolicitedPrice.Count > 0 ? definition.UnsolicitedPrice[0] : 0;
            double high = definition.UnsolicitedPrice.Count > 1 ? definition.UnsolicitedPrice[1] : low;
            double change = low + (random.NextDouble() * (high - low));
            Character buyer = FamilyFactory.CreateTenantApplicant(world, content, player, 400);
            var sale = new HomeSale
            {
                AskedUnits = RoundPrice(value * (decimal)(1 + change)),
                PriceStep = definition.PriceSteps.Count / 2,
                ByBroker = false,
                Unsolicited = true,
                OffersWeek = world.Date.TotalWeeks,
            };
            sale.OfferIds.Add(buyer.Id);
            home.Sale = sale;
            world.WriteJournal(player.Id, UnsolicitedJournal);
        }

        /// <summary>Lo que le quedaría si vende a ese precio (en la unidad del país), en pesos de hoy: la liquidación por adelantado.</summary>
        public static HomeSaleRecord Settlement(World world, ContentDatabase content, Character player, decimal units, bool byBroker)
        {
            HomeSaleDefinition? definition = Definition(content, player);
            OwnedHome home = player.Home ?? throw new InvalidOperationException("No tiene casa propia.");
            decimal price = Money(world, content, player, units);
            Debt? mortgage = HomeKeysRules.Mortgage(content, player);
            decimal owed = mortgage?.Balance ?? 0;
            if (mortgage != null && home.Foreclosure is HomeForeclosure lawsuit && lawsuit.Sued)
            {
                // Si el banco ya lo demandó, con el precio también se pagan la mora y las costas del juicio.
                owed += lawsuit.Penalty + lawsuit.Costs;
            }

            decimal prepayment = 0;
            if (mortgage != null && definition != null && definition.PrepaymentInterestMonths > 0)
            {
                DebtTypeDefinition? type = content.GetCountry(player.Residence!.CountryId).Economy?.Debts?.Type(mortgage.TypeId);
                double monthly = type == null ? 0 : DebtSystem.MonthlyRateOf(mortgage, type);
                prepayment = Math.Round(mortgage.Balance * (decimal)(monthly * definition.PrepaymentInterestMonths), 0, MidpointRounding.AwayFromZero);
            }

            decimal broker = definition != null && byBroker ? Math.Round(price * (decimal)(definition.BrokerFee * (1 + definition.BrokerFeeTax)), 0, MidpointRounding.AwayFromZero) : 0;
            decimal costs = definition == null ? 0 : Math.Round(price * (decimal)definition.Costs.Sum(c => c.PriceShare), 0, MidpointRounding.AwayFromZero);
            decimal gain = units - home.Purchase.AgreedUnitPrice;
            decimal tax = 0;
            if (definition != null && definition.GainTax > 0 && gain > definition.ExemptGain)
            {
                tax = Math.Round(Money(world, content, player, gain - definition.ExemptGain) * (decimal)definition.GainTax, 0, MidpointRounding.AwayFromZero);
            }

            return new HomeSaleRecord
            {
                CountryId = player.Residence?.CountryId ?? string.Empty,
                TypeId = home.TypeId,
                CommuneId = home.CommuneId,
                SoldOn = world.Date,
                Units = units,
                BoughtUnits = home.Purchase.AgreedUnitPrice,
                Price = price,
                Mortgage = owed,
                Prepayment = prepayment,
                Broker = broker,
                Costs = costs,
                Tax = tax,
                Net = price - owed - prepayment - broker - costs - tax,
                LivedThere = home.LivesThere,
            };
        }

        /// <summary>
        /// Se vende (último paso): le pagan el precio (menos la seña que ya recibió), se paga lo que debe al banco
        /// y se alza la hipoteca, el prepago, el corredor, los gastos y el impuesto; entrega las llaves y la casa
        /// deja de ser suya. Si vivía ahí y no arrienda otra, vuelve a vivir con su familia.
        /// </summary>
        public static void Complete(World world, ContentDatabase content, Character player)
        {
            HomeSale? sale = player.Home?.Sale;
            if (sale == null || !sale.HasBuyer)
            {
                return;
            }

            OwnedHome home = player.Home!;
            HomeSaleRecord record = Settlement(world, content, player, sale.AgreedUnits, sale.ByBroker && !sale.Unsolicited);
            record.BuyerId = sale.BuyerId!.Value;
            string detail = home.TypeId;
            player.Move(world.Date, SaleMovement, record.Price - sale.DepositReceived, detail);
            Debt? mortgage = HomeKeysRules.Mortgage(content, player);
            if (mortgage != null)
            {
                player.Move(world.Date, MortgageMovement, -record.Mortgage, detail);
                player.RemoveDebt(mortgage);
            }

            player.Move(world.Date, PrepaymentMovement, -record.Prepayment, detail);
            player.Move(world.Date, BrokerMovement, -record.Broker, detail);
            player.Move(world.Date, CostsMovement, -record.Costs, detail);
            player.Move(world.Date, TaxMovement, -record.Tax, detail);
            if (home.LivesThere && player.Lease == null)
            {
                player.ClearFlag(HousingRules.LivesOnOwnFlag);
            }

            player.SoldHome = record;
            player.Home = null;
            world.WriteJournal(player.Id, SoldJournal);
        }

        /// <summary>El mes en que termina cada paso, desde el que va (para el seguimiento en meses).</summary>
        public static IReadOnlyList<GameDate> StepEnds(ContentDatabase content, Character player)
        {
            var ends = new List<GameDate>();
            HomeSale? sale = player.Home?.Sale;
            HomeSaleDefinition? definition = Definition(content, player);
            if (sale?.StepEndsOn == null || definition == null)
            {
                return ends;
            }

            GameDate end = sale.StepEndsOn.Value;
            for (int i = sale.Step; i < definition.Steps.Count; i++)
            {
                if (i > sale.Step)
                {
                    end = end.AddWeeks(HomeRentalRules.Weeks(definition.Steps[i].Months));
                }

                ends.Add(end);
            }

            return ends;
        }

        private static void EnterStep(World world, ContentDatabase content, Character player, int index)
        {
            HomeSale sale = player.Home!.Sale!;
            HomeSaleDefinition definition = Definition(content, player)!;
            sale.Step = index;
            if (index >= definition.Steps.Count)
            {
                Complete(world, content, player);
                return;
            }

            HomeSaleStepDefinition step = definition.Steps[index];
            sale.StepEndsOn = world.Date.AddWeeks(HomeRentalRules.Weeks(step.Months));
            if (step.Penalty && definition.DepositUpFront && sale.DepositReceived == 0)
            {
                sale.DepositReceived = Penalty(world, content, player);
                player.Move(world.Date, DepositMovement, sale.DepositReceived, player.Home.TypeId);
            }
        }

        private static GameRandom Seeded(World world, string purpose, int personId) =>
            new GameRandom(world.Seed ^ GameRandom.StableHash(purpose + "." + personId.ToString(CultureInfo.InvariantCulture)));
    }
}

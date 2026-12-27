using System;
using System.Globalization;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Si dejas de pagar el dividendo de tu casa (D7b-3d, bocetos aprobados por Isaias el 12-12-2026). Con unos
    /// dividendos sin pagar te llama alguien de cobranza del banco. Con más, el banco te demanda (en Chile el
    /// juicio especial de la Ley General de Bancos, art. 103): un receptor te entrega el requerimiento en tu
    /// reja, los dividendos atrasados suman interés por mora y costas, y unos meses después sale el aviso de
    /// remate con su mínimo (art. 104: al menos lo que se debe). El remate es por videollamada (Ley 21.394):
    /// puede quedar desierto (baja el mínimo y se repite; con varios, el banco se queda con la casa) o alguien
    /// se la adjudica. Con el precio se paga al banco; lo que sobra es tuyo y lo que falta lo sigues debiendo.
    /// Un mes después entregas la casa. Hasta el remate puedes pagar lo atrasado (antes de la demanda) o todo
    /// lo que cobra el juicio (después) y se acaba. La liquidación queda en <see cref="Character.ForeclosedHome"/>.
    /// </summary>
    public static class HomeForeclosureRules
    {
        public const string CollectionStep = "cobranza";
        public const string ReceptorStep = "receptor";
        public const string NoticeStep = "aviso";
        public const string AuctionStep = "remate";

        /// <summary>Lo que anota el diario cuando te llaman de cobranza (te escribe quien te llamó).</summary>
        public const string CollectionJournal = "diario.remate.cobranza";

        /// <summary>Lo que anota el diario cuando el banco te demanda (correo del juzgado).</summary>
        public const string LawsuitJournal = "diario.remate.demanda";

        /// <summary>Lo que anota el diario cuando sale el aviso del remate (correo del juzgado).</summary>
        public const string NoticeJournal = "diario.remate.aviso";

        /// <summary>Lo que anota el diario cuando un remate queda desierto (correo del juzgado).</summary>
        public const string DesertedJournal = "diario.remate.desierto";

        /// <summary>Lo que anota el diario cuando se remata tu casa (correo con la liquidación, tu gente te escribe).</summary>
        public const string AuctionedJournal = "diario.remate.rematada";

        /// <summary>Lo que anota el diario cuando entregas la casa rematada (capítulo).</summary>
        public const string HandoverJournal = "diario.remate.entregada";

        /// <summary>Lo que anota el diario cuando pagas y se termina el juicio (correo del banco).</summary>
        public const string PaidJournal = "diario.remate.pagado";

        /// <summary>Las líneas del diario del remate (para revisar que tengan texto y quien las escuche).</summary>
        public static readonly string[] Journals = { CollectionJournal, LawsuitJournal, NoticeJournal, DesertedJournal, AuctionedJournal, HandoverJournal, PaidJournal };

        /// <summary>Quien te escribe por Mensajito: quien te llamó de cobranza.</summary>
        public const string CollectorSender = "cobranza";

        /// <summary>El receptor judicial que te entregó el requerimiento (con él pasa el momento en tu reja).</summary>
        public const string ReceptorSender = "receptor";

        public const string ArrearsMovement = "movimiento.pago_atrasados_casa";
        public const string SurplusMovement = "movimiento.sobrante_remate";

        /// <summary>Los movimientos de la cuenta del remate (para revisar que tengan texto).</summary>
        public static readonly string[] Movements = { ArrearsMovement, SurplusMovement };

        /// <summary>Las reglas del remate de su país, o null si el país no las tiene.</summary>
        public static HomeForeclosureDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.Foreclosure;

        /// <summary>El juicio en curso, o null.</summary>
        public static HomeForeclosure? Of(Character player) => player.Home?.Foreclosure;

        /// <summary>El paso que espera un momento ("cobranza", "receptor", "aviso", "remate"), o null si nada.</summary>
        public static string? Due(World world, Character player)
        {
            HomeForeclosure? foreclosure = Of(player);
            return foreclosure != null && foreclosure.Step.Length > 0 && foreclosure.StepWeek <= world.Date.TotalWeeks ? foreclosure.Step : null;
        }

        /// <summary>Si un momento del remate espera al jugador esta semana.</summary>
        public static bool IsDue(World world, Character player) => Due(world, player) != null;

        /// <summary>Quien te llamó de cobranza, o null.</summary>
        public static Character? Collector(World world, Character player) =>
            Of(player)?.CollectorId is int id && world.TryGetCharacter(id, out Character? person) ? person : null;

        /// <summary>El receptor que te entregó el requerimiento, o null.</summary>
        public static Character? Receptor(World world, Character player) =>
            Of(player)?.ReceptorId is int id && world.TryGetCharacter(id, out Character? person) ? person : null;

        /// <summary>El dividendo de su crédito a precios de hoy, sin seguros (0 sin crédito).</summary>
        public static decimal Installment(ContentDatabase content, Character player)
        {
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            DebtTypeDefinition? type = TypeOf(content, player, debt);
            return debt == null || type == null ? 0 : DebtSystem.InstallmentOf(debt, type);
        }

        /// <summary>
        /// Lo que tiene que pagar para ponerse al día hoy: antes de la demanda, los dividendos atrasados; después,
        /// todo lo que cobra el juicio (los dividendos atrasados, la mora y las costas). 0 si no debe nada.
        /// </summary>
        public static decimal ToCatchUp(ContentDatabase content, Character player)
        {
            HomeForeclosure? foreclosure = Of(player);
            if (foreclosure != null && foreclosure.Auctioned)
            {
                return 0;
            }

            if (foreclosure != null && foreclosure.Sued)
            {
                // Si el banco cobra todo (Argentina), lo que se debe es el crédito entero, no solo lo atrasado.
                decimal claimed = Definition(content, player)?.ClaimsAll == true ? HomeKeysRules.Mortgage(content, player)?.Balance ?? 0 : foreclosure.Owed;
                return claimed + foreclosure.Penalty + foreclosure.Costs;
            }

            Debt? debt = HomeKeysRules.Mortgage(content, player);
            return debt == null || debt.MonthsLate <= 0 ? 0 : Installment(content, player) * debt.MonthsLate;
        }

        /// <summary>Si puede ponerse al día hoy (debe algo y le alcanza).</summary>
        public static bool CanCatchUp(ContentDatabase content, Character player)
        {
            decimal amount = ToCatchUp(content, player);
            return amount > 0 && player.Money >= amount;
        }

        /// <summary>
        /// Se pone al día (idea 5): paga lo atrasado o todo lo que cobra el juicio, el crédito sigue como antes y
        /// se termina la cobranza o el juicio. No hace nada si no debe o no le alcanza.
        /// </summary>
        public static bool CatchUp(World world, ContentDatabase content, Character player)
        {
            decimal amount = ToCatchUp(content, player);
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            if (amount <= 0 || player.Money < amount || debt == null)
            {
                return false;
            }

            HomeForeclosure? foreclosure = Of(player);
            bool sued = foreclosure?.Sued == true;
            int months = sued ? foreclosure!.MonthsOwed : debt.MonthsLate;
            decimal principal = sued ? amount - foreclosure!.Penalty - foreclosure.Costs : amount;
            player.Move(world.Date, ArrearsMovement, -amount, player.Home!.TypeId);
            debt.Balance = Math.Max(0, debt.Balance - principal);
            debt.RemainingInstallments = Math.Max(1, debt.RemainingInstallments - months);
            debt.MonthsLate = 0;
            player.Home.Foreclosure = null;
            if (debt.Balance <= 0)
            {
                // Pagó el crédito entero (el juicio cobraba todo): la casa queda sin hipoteca.
                player.RemoveDebt(debt);
            }

            if (sued)
            {
                world.WriteJournal(player.Id, PaidJournal);
            }

            return true;
        }

        /// <summary>Contesta el momento que esperaba (lo cierra sin hacer nada más).</summary>
        public static void Answer(Character player)
        {
            if (Of(player) is HomeForeclosure foreclosure)
            {
                foreclosure.Step = string.Empty;
            }
        }

        /// <summary>
        /// Un mes de la cobranza y el juicio (lo llama <see cref="HomeForeclosureSystem"/> en la primera semana del
        /// mes, después de cobrar el dividendo): llama cobranza, demanda el banco, y en el juicio suma lo que no
        /// pagaste ese mes y la mora.
        /// </summary>
        public static void Month(World world, ContentDatabase content, Character player)
        {
            HomeForeclosureDefinition? definition = Definition(content, player);
            OwnedHome? home = player.Home;
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            if (definition == null || home == null || home.MoveDate != null)
            {
                return;
            }

            HomeForeclosure? foreclosure = home.Foreclosure;
            if (debt == null)
            {
                // Terminó de pagar o ya no tiene crédito: no hay juicio que seguir (salvo lo ya rematado).
                if (foreclosure != null && !foreclosure.Auctioned)
                {
                    home.Foreclosure = null;
                }

                return;
            }

            if (foreclosure == null || !foreclosure.Sued)
            {
                if (debt.MonthsLate <= 0)
                {
                    // Se puso al día pagando el dividendo: se acaba la cobranza.
                    home.Foreclosure = null;
                    return;
                }

                if (debt.MonthsLate >= definition.LawsuitMonths)
                {
                    Sue(world, content, player, definition, debt);
                }
                else if (debt.MonthsLate >= definition.CollectionMonths && foreclosure?.CollectorId == null)
                {
                    foreclosure = home.Foreclosure ?? new HomeForeclosure();
                    home.Foreclosure = foreclosure;
                    foreclosure.CollectorId = FamilyFactory.CreateOfficial(world, content, player, "cobranza", definition.OfficialAges).Id;
                    Open(world, foreclosure, CollectionStep);
                    world.WriteJournal(player.Id, CollectionJournal);
                }

                return;
            }

            if (foreclosure.Auctioned)
            {
                return;
            }

            // En el juicio: el dividendo de este mes que no pagó se suma a lo que cobra, y lo atrasado suma mora.
            if (debt.MonthsLate > 0)
            {
                foreclosure.Owed += definition.ClaimsAll ? 0 : Installment(content, player);
                foreclosure.MonthsOwed++;
            }

            if (definition.ClaimsAll)
            {
                foreclosure.Owed = debt.Balance;
            }

            foreclosure.Penalty += Round(foreclosure.Owed * (decimal)definition.MonthlyPenalty);
        }

        /// <summary>
        /// Una semana del juicio (lo llama <see cref="HomeForeclosureSystem"/>): sale el aviso, llega el remate o
        /// entrega la casa. Los pasos sin contestar se cierran solos pasados unos meses.
        /// </summary>
        public static void Week(World world, ContentDatabase content, Character player)
        {
            HomeForeclosureDefinition? definition = Definition(content, player);
            HomeForeclosure? foreclosure = Of(player);
            if (definition == null || foreclosure == null)
            {
                return;
            }

            int now = world.Date.TotalWeeks;
            if (foreclosure.Step.Length > 0 && now - foreclosure.StepWeek > HomeRentalRules.Weeks(2))
            {
                foreclosure.Step = string.Empty;
            }

            if (foreclosure.HandoverWeek is int handover)
            {
                if (now >= handover)
                {
                    HandOver(world, player);
                }

                return;
            }

            if (foreclosure.AuctionWeek is not int auction)
            {
                return;
            }

            if (!foreclosure.NoticeSent && now >= auction - HomeRentalRules.Weeks(definition.NoticeMonths))
            {
                foreclosure.NoticeSent = true;
                if (foreclosure.Deserted == 0)
                {
                    // El primero parte del mínimo de ley; tras uno desierto vale el mínimo rebajado.
                    foreclosure.Minimum = Math.Max(foreclosure.Minimum, FirstMinimum(world, content, player, definition, foreclosure));
                }

                Open(world, foreclosure, NoticeStep);
                world.WriteJournal(player.Id, NoticeJournal);
            }

            if (now >= auction)
            {
                Auction(world, content, player, definition, foreclosure);
            }
        }

        /// <summary>Lo que se debe al banco con la mora y las costas: el mínimo del primer remate (art. 104 de la Ley General de Bancos).</summary>
        public static decimal MinimumOwed(ContentDatabase content, Character player, HomeForeclosure foreclosure) =>
            (HomeKeysRules.Mortgage(content, player)?.Balance ?? 0) + foreclosure.Penalty + foreclosure.Costs;

        /// <summary>El mínimo del primer remate: la parte del valor de la casa que fija el país (Argentina) o lo que se debe al banco (Chile).</summary>
        public static decimal FirstMinimum(World world, ContentDatabase content, Character player, HomeForeclosureDefinition definition, HomeForeclosure foreclosure) =>
            definition.BaseShare > 0
                ? Round(HomeValueRules.Money(world, content, player) * (decimal)definition.BaseShare)
                : MinimumOwed(content, player, foreclosure);

        /// <summary>Los meses que faltan para el remate (0 si es este mes o ya pasó; null si no hay remate fijado).</summary>
        public static int? MonthsToAuction(World world, Character player)
        {
            HomeForeclosure? foreclosure = Of(player);
            if (foreclosure?.AuctionWeek is not int auction || foreclosure.Auctioned)
            {
                return null;
            }

            int weeks = Math.Max(0, auction - world.Date.TotalWeeks);
            return (int)Math.Ceiling(weeks * 12.0 / Time.GameDate.WeeksPerYear);
        }

        private static void Sue(World world, ContentDatabase content, Character player, HomeForeclosureDefinition definition, Debt debt)
        {
            OwnedHome home = player.Home!;
            HomeForeclosure foreclosure = home.Foreclosure ?? new HomeForeclosure();
            home.Foreclosure = foreclosure;
            decimal installment = Installment(content, player);
            foreclosure.SuedWeek = world.Date.TotalWeeks;
            foreclosure.MonthsOwed = debt.MonthsLate;
            foreclosure.Owed = definition.ClaimsAll ? debt.Balance : installment * debt.MonthsLate;
            foreclosure.Costs = Round(debt.Balance * (decimal)definition.Costs);
            foreclosure.ReceptorId = FamilyFactory.CreateOfficial(world, content, player, "receptor", definition.OfficialAges).Id;
            GameRandom random = Seeded(world, "remate.meses", player.Id);
            int low = definition.AuctionMonths.Count > 0 ? definition.AuctionMonths[0] : 6;
            int high = definition.AuctionMonths.Count > 1 ? Math.Max(low, definition.AuctionMonths[1]) : low;
            foreclosure.AuctionWeek = world.Date.TotalWeeks + HomeRentalRules.Weeks(random.NextInt(low, high + 1));
            Open(world, foreclosure, ReceptorStep);
            player.Papers.Add(new Paper(PaperRules.MortgageLawsuit, world.Date.TotalWeeks, home.TypeId, definition.Law, foreclosure.MonthsOwed));
            world.WriteJournal(player.Id, LawsuitJournal);
        }

        private static void Auction(World world, ContentDatabase content, Character player, HomeForeclosureDefinition definition, HomeForeclosure foreclosure)
        {
            OwnedHome home = player.Home!;
            if (home.Sale?.HasBuyer == true)
            {
                // La está vendiendo con trato: el juzgado espera la venta, que paga al banco (se corre el remate).
                foreclosure.AuctionWeek = world.Date.TotalWeeks + HomeRentalRules.Weeks(definition.RetryMonths);
                return;
            }

            decimal minimum = foreclosure.Minimum > 0 ? foreclosure.Minimum : FirstMinimum(world, content, player, definition, foreclosure);
            GameRandom random = Seeded(world, "remate." + foreclosure.Deserted.ToString(CultureInfo.InvariantCulture), player.Id);
            bool toBank = false;
            decimal price;
            if (definition.NoBaseAfter > 0 && foreclosure.Deserted >= definition.NoBaseAfter)
            {
                // Subasta sin base: nadie quiso pagar la última base, así que se vende por menos que eso.
                decimal low = minimum * (decimal)(1 - definition.DesertedCut);
                price = Round(low + ((minimum - low) * (decimal)random.NextDouble()));
            }
            else if (random.Chance(definition.DesertedChance))
            {
                foreclosure.Deserted++;
                if (definition.NoBaseAfter > 0 || foreclosure.Deserted < definition.DesertedToBank)
                {
                    // Nadie ofreció: el mínimo baja y se hace otro remate (si el que sigue es sin base, ya no baja más).
                    bool noBase = definition.NoBaseAfter > 0 && foreclosure.Deserted >= definition.NoBaseAfter;
                    foreclosure.Minimum = noBase ? minimum : Round(minimum * (decimal)(1 - definition.DesertedCut));
                    foreclosure.AuctionWeek = world.Date.TotalWeeks + HomeRentalRules.Weeks(definition.RetryMonths);
                    foreclosure.NoticeSent = false;
                    world.WriteJournal(player.Id, DesertedJournal);
                    return;
                }

                // Con los remates desiertos, el banco se queda con la casa por el mínimo.
                toBank = true;
                price = minimum;
            }
            else
            {
                decimal value = HomeValueRules.Money(world, content, player);
                decimal top = Math.Max(minimum, value * (decimal)definition.PriceCap);
                price = Round(minimum + ((top - minimum) * (decimal)random.NextDouble()));
            }

            Settle(world, content, player, definition, foreclosure, price, toBank);
        }

        private static void Settle(World world, ContentDatabase content, Character player, HomeForeclosureDefinition definition, HomeForeclosure foreclosure, decimal price, bool toBank)
        {
            OwnedHome home = player.Home!;
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            decimal mortgage = debt?.Balance ?? 0;
            decimal owed = mortgage + foreclosure.Penalty + foreclosure.Costs;
            decimal surplus = Math.Max(0, price - owed);
            decimal leftover = Math.Max(0, owed - price);
            if (surplus > 0)
            {
                player.Move(world.Date, SurplusMovement, surplus, home.TypeId);
            }

            if (debt != null)
            {
                if (leftover > 0)
                {
                    // Lo que el precio no alcanzó a pagar lo sigue debiendo al banco (el saldo).
                    debt.Balance = leftover;
                    debt.MonthsLate = 0;
                }
                else
                {
                    player.RemoveDebt(debt);
                }
            }

            player.ForeclosedHome = new HomeForeclosureRecord
            {
                CountryId = player.Residence?.CountryId ?? string.Empty,
                TypeId = home.TypeId,
                CommuneId = home.CommuneId,
                AuctionedOn = world.Date,
                Price = price,
                ToBank = toBank,
                Mortgage = mortgage,
                Penalty = foreclosure.Penalty,
                Costs = foreclosure.Costs,
                Surplus = surplus,
                Leftover = leftover,
                Value = HomeValueRules.Money(world, content, player),
                LivedThere = home.LivesThere,
            };
            // Ya no es suya para vender ni arrendar: se sacan los avisos sin trato.
            HomeSaleRules.Unlist(player);
            HomeRentalRules.Unlist(player);
            foreclosure.HandoverWeek = world.Date.TotalWeeks + HomeRentalRules.Weeks(definition.HandoverMonths);
            Open(world, foreclosure, AuctionStep);
            world.WriteJournal(player.Id, AuctionedJournal);
        }

        /// <summary>Entrega la casa rematada: deja de ser suya; si vivía ahí y no arrienda otra, vuelve con su familia.</summary>
        private static void HandOver(World world, Character player)
        {
            OwnedHome home = player.Home!;
            if (home.LivesThere && player.Lease == null)
            {
                player.ClearFlag(HousingRules.LivesOnOwnFlag);
            }

            player.Home = null;
            world.WriteJournal(player.Id, HandoverJournal);
        }

        private static void Open(World world, HomeForeclosure foreclosure, string step)
        {
            foreclosure.Step = step;
            foreclosure.StepWeek = world.Date.TotalWeeks;
        }

        private static DebtTypeDefinition? TypeOf(ContentDatabase content, Character player, Debt? debt) =>
            debt == null || player.Residence == null ? null : content.GetCountry(player.Residence.CountryId).Economy?.Debts?.Type(debt.TypeId);

        private static decimal Round(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);

        private static GameRandom Seeded(World world, string purpose, int personId) =>
            new GameRandom(world.Seed ^ GameRandom.StableHash(purpose + "." + personId.ToString(CultureInfo.InvariantCulture)));
    }
}

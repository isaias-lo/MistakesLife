using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Cuando el arriendo sale mal (D7b-3b-2, bocetos aprobados por Isaias el 08-12-2026): tu arrendatario
    /// puede dejar de pagar (no_paga, estimación del 8 %, más si su arrendador anterior no lo recomendaba).
    /// Entonces decides, una cosa a la vez: esperar, cobrarle por escrito (con tu firma, idea 5), ofrecerle
    /// pagar lo que debe en cuotas (idea 3: acepta la mitad de las veces) o demandarlo (Chile: procedimiento
    /// monitorio de la Ley 21.461 "Devuélveme mi casa", con restitución anticipada; Argentina: intimación,
    /// mediación y juicio de desalojo). Mientras dura el juicio no te paga; al lanzamiento te devuelven la
    /// casa, te quedas con la garantía a cuenta de lo que te debe y el resto queda como deuda que no cobras.
    /// Su cara cambia con cómo va la relación (idea 4).
    /// </summary>
    public static class RentTroubleRules
    {
        /// <summary>El primer mes que no te paga: te escribe con su excusa.</summary>
        public const string LateJournal = "diario.casa.atraso";

        /// <summary>Le cobraste por escrito (queda el papel firmado en tu carpeta).</summary>
        public const string DemandJournal = "diario.casa.cobro";

        /// <summary>Pagó lo que debía al cobrarle.</summary>
        public const string PaidJournal = "diario.casa.pago_deuda";

        /// <summary>Aceptó pagar en cuotas.</summary>
        public const string InstallmentsJournal = "diario.casa.cuotas";

        /// <summary>Lo demandaste (llega el correo del juzgado).</summary>
        public const string LawsuitJournal = "diario.casa.demanda";

        /// <summary>El lanzamiento: te devuelven la casa.</summary>
        public const string EvictionJournal = "diario.casa.lanzamiento";

        /// <summary>Las líneas del diario del cobro (para revisar que tengan texto y quien las escuche).</summary>
        public static readonly string[] Journals = { LateJournal, DemandJournal, PaidJournal, InstallmentsJournal, LawsuitJournal, EvictionJournal };

        /// <summary>Movimiento de la cuenta: lo que te paga de lo que debía (al cobrar o en cuotas).</summary>
        public const string DebtMovement = "movimiento.deuda_arriendo_casa";

        /// <summary>Movimiento de la cuenta: el abogado del juicio.</summary>
        public const string LawyerMovement = "movimiento.abogado_arriendo_casa";

        /// <summary>Por qué no se puede hacer eso ahora (None si sí).</summary>
        public enum Refusal
        {
            None,
            NotRented,
            NotOwed,
            AlreadySued,
            AlreadyOffered,
            NoLaw,

            /// <summary>No aceptó pagar en cuotas.</summary>
            Declined,
        }

        /// <summary>
        /// En qué mes del contrato deja de pagar ese arrendatario, o null si paga siempre: no_paga por el peso
        /// de lo que diría su arrendador anterior (la verdad, no lo que te dijo), en un mes entre
        /// no_paga_desde_meses. Sale siempre igual de la semilla de la partida.
        /// </summary>
        public static int? StopsPayingMonth(World world, ContentDatabase content, Character player, Character tenant)
        {
            HomeRentalDefinition? definition = HomeRentalRules.Definition(content, player);
            if (definition == null || definition.StopsPayingChance <= 0 || definition.StopsPayingMonths.Count != 2)
            {
                return null;
            }

            int responsibility = tenant.Personality.Conscientiousness;
            int truth = tenant.Delinquent || responsibility < 35 ? 2 : responsibility < 60 ? 1 : 0;
            double weight = definition.StopsPayingByReference.Count == 3 ? definition.StopsPayingByReference[truth] : 1;
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("no_paga_arriendo." + tenant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            if (!random.Chance(Math.Min(1, definition.StopsPayingChance * weight)))
            {
                return null;
            }

            return random.NextInt(definition.StopsPayingMonths[0], definition.StopsPayingMonths[1] + 1);
        }

        /// <summary>
        /// El mes del arriendo (lo llama <see cref="HomeRentalRules.CollectMonth"/>, ya con el reajuste): te
        /// paga, te paga con la cuota, no te paga, o sigue el juicio.
        /// </summary>
        public static void Month(World world, ContentDatabase content, Character player, GameDate date)
        {
            HomeRental rental = player.Home!.Rental!;
            rental.MonthsIn++;
            decimal rent = rental.MonthlyRent;
            switch (rental.Trouble)
            {
                case RentTroubleStage.Lawsuit:
                    // Mientras dura el juicio no paga: la deuda sigue creciendo.
                    Owe(rental, rent);
                    return;
                case RentTroubleStage.Installments:
                    player.Move(date, HomeRentalRules.RentMovement, rent, player.Home.TypeId);
                    decimal installment = Math.Min(rental.Installment, rental.Owed);
                    if (installment > 0)
                    {
                        player.Move(date, DebtMovement, installment, player.Home.TypeId);
                        rental.Owed -= installment;
                    }

                    rental.InstallmentsLeft--;
                    if (rental.InstallmentsLeft <= 0 || rental.Owed <= 0)
                    {
                        ClearDebt(rental);
                    }

                    return;
            }

            if (rental.StopsPayingMonth is int stops && rental.MonthsIn >= stops)
            {
                bool first = rental.Trouble == RentTroubleStage.None;
                Owe(rental, rent);
                if (first)
                {
                    rental.Trouble = RentTroubleStage.Late;
                    Feel(world, player, affection: 0, resentment: 0, trust: -10);
                    world.WriteJournal(player.Id, LateJournal);
                }

                return;
            }

            player.Move(date, HomeRentalRules.RentMovement, rent, player.Home.TypeId);
        }

        /// <summary>Si te debe algo y todavía puedes cobrarle (no lo has demandado).</summary>
        public static bool CanCollect(Character player) =>
            player.Home?.Rental is HomeRental rental && rental.TenantId != null && rental.MonthsOwed > 0
            && (rental.Trouble == RentTroubleStage.Late || rental.Trouble == RentTroubleStage.Demanded);

        /// <summary>
        /// Le cobras por escrito (con tu firma: queda el papel en tu carpeta). Paga todo lo que debe con
        /// probabilidad paga_al_cobrar (y vuelve a pagar al día); si no, queda cobrado y sigue sin pagar.
        /// </summary>
        public static Refusal Demand(World world, ContentDatabase content, Character player)
        {
            if (player.Home?.Rental is not HomeRental rental || rental.TenantId == null)
            {
                return Refusal.NotRented;
            }

            if (rental.Trouble != RentTroubleStage.Late || rental.MonthsOwed == 0)
            {
                return rental.Trouble == RentTroubleStage.Lawsuit ? Refusal.AlreadySued : Refusal.NotOwed;
            }

            player.Papers.Add(new Paper(PaperRules.RentDemand, world.Date.TotalWeeks, player.Home.TypeId, player.Home.CommuneId, rental.MonthsOwed));
            world.WriteJournal(player.Id, DemandJournal);
            double pays = HomeRentalRules.Definition(content, player)?.PaysWhenDemanded ?? 0;
            if (Roll(world, rental, "cobro").Chance(pays))
            {
                player.Move(world.Date, DebtMovement, rental.Owed, player.Home.TypeId);
                ClearDebt(rental);
                Feel(world, player, affection: 0, resentment: 10, trust: 0);
                world.WriteJournal(player.Id, PaidJournal);
                return Refusal.None;
            }

            rental.Trouble = RentTroubleStage.Demanded;
            Feel(world, player, affection: -10, resentment: 20, trust: 0);
            return Refusal.None;
        }

        /// <summary>
        /// Le ofreces pagar lo que debe en cuotas (idea 3, una sola vez): acepta con probabilidad
        /// acepta_cuotas (Isaias: la mitad de las veces) y desde el mes que viene paga el arriendo más la
        /// cuota, y deja de atrasarse. Si no acepta, vuelves al cobro.
        /// </summary>
        public static Refusal OfferInstallments(World world, ContentDatabase content, Character player)
        {
            if (player.Home?.Rental is not HomeRental rental || rental.TenantId == null)
            {
                return Refusal.NotRented;
            }

            if (rental.InstallmentsOffered)
            {
                return Refusal.AlreadyOffered;
            }

            if (!CanCollect(player))
            {
                return rental.Trouble == RentTroubleStage.Lawsuit ? Refusal.AlreadySued : Refusal.NotOwed;
            }

            HomeRentalDefinition? definition = HomeRentalRules.Definition(content, player);
            rental.InstallmentsOffered = true;
            if (definition == null || !Roll(world, rental, "cuotas").Chance(definition.AcceptsInstallments))
            {
                Feel(world, player, affection: 0, resentment: 5, trust: 0);
                return Refusal.Declined;
            }

            int count = Math.Max(1, definition.Installments);
            rental.Trouble = RentTroubleStage.Installments;
            rental.InstallmentsLeft = count;
            rental.Installment = Math.Ceiling(rental.Owed / count);
            rental.StopsPayingMonth = null;
            Feel(world, player, affection: 10, resentment: -10, trust: 5);
            world.WriteJournal(player.Id, InstallmentsJournal);
            return Refusal.None;
        }

        /// <summary>
        /// Lo demandas: pagas al abogado y el juicio dura entre juicio_meses (de la semilla). Queda la demanda
        /// en tu carpeta y te escribe el juzgado.
        /// </summary>
        public static Refusal Sue(World world, ContentDatabase content, Character player)
        {
            if (player.Home?.Rental is not HomeRental rental || rental.TenantId == null)
            {
                return Refusal.NotRented;
            }

            if (!CanCollect(player))
            {
                return rental.Trouble == RentTroubleStage.Lawsuit ? Refusal.AlreadySued : Refusal.NotOwed;
            }

            HomeRentalDefinition? definition = HomeRentalRules.Definition(content, player);
            if (definition == null || definition.LawsuitMonths.Count != 2)
            {
                return Refusal.NoLaw;
            }

            decimal fee = LawyerFee(world, content, player);
            if (fee > 0)
            {
                player.Move(world.Date, LawyerMovement, -fee, player.Home.TypeId);
            }

            int months = Roll(world, rental, "juicio").NextInt(definition.LawsuitMonths[0], definition.LawsuitMonths[1] + 1);
            rental.Trouble = RentTroubleStage.Lawsuit;
            rental.SuedOn = world.Date;
            rental.EvictionOn = world.Date.AddWeeks(HomeRentalRules.Weeks(months));
            player.Papers.Add(new Paper(PaperRules.RentLawsuit, world.Date.TotalWeeks, player.Home.TypeId, definition.CollectionLaw, rental.MonthsOwed));
            Feel(world, player, affection: -20, resentment: 40, trust: -10);
            world.WriteJournal(player.Id, LawsuitJournal);
            return Refusal.None;
        }

        /// <summary>Si puedes pedir la restitución anticipada (Chile, Ley 21.461), con el juicio andando.</summary>
        public static bool CanAskEarlyRestitution(ContentDatabase content, Character player) =>
            player.Home?.Rental is HomeRental rental && rental.Trouble == RentTroubleStage.Lawsuit && !rental.EarlyRestitution
            && HomeRentalRules.Definition(content, player)?.EarlyRestitution == true;

        /// <summary>
        /// Pides la restitución anticipada: lo que falta del juicio se acorta a la mitad, al menos un mes
        /// (estimación: la ley deja al juez decidir cuándo).
        /// </summary>
        public static bool AskEarlyRestitution(World world, ContentDatabase content, Character player)
        {
            if (!CanAskEarlyRestitution(content, player))
            {
                return false;
            }

            HomeRental rental = player.Home!.Rental!;
            rental.EarlyRestitution = true;
            if (rental.EvictionOn is GameDate end)
            {
                int left = end.TotalWeeks - world.Date.TotalWeeks;
                rental.EvictionOn = world.Date.AddWeeks(Math.Max(HomeRentalRules.Weeks(1), left / 2));
            }

            return true;
        }

        /// <summary>Si ya llegó el lanzamiento.</summary>
        public static bool EvictionDue(Character player, GameDate date) =>
            player.Home?.Rental is HomeRental rental && rental.Trouble == RentTroubleStage.Lawsuit && rental.EvictionOn is GameDate end && date >= end;

        /// <summary>
        /// El lanzamiento: te devuelven la casa. Te quedas con la garantía a cuenta de lo que debía (no se la
        /// devuelves) y la casa queda libre para volver a publicarla.
        /// </summary>
        public static void Evict(World world, Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental?.TenantId == null)
            {
                return;
            }

            TenantReviewRules.TenantLeft(player.Home!, HomeRentalRules.Tenant(world, player));
            player.Home!.Rental = null;
            world.WriteJournal(player.Id, EvictionJournal);
        }

        /// <summary>Lo que cobra el abogado hoy (abogado, a precios de hoy).</summary>
        public static decimal LawyerFee(World world, ContentDatabase content, Character player) =>
            HomeRentalRules.Today(world, player, HomeRentalRules.Definition(content, player)?.LawyerFee ?? 0);

        /// <summary>Cuántos meses de arriendo cubre la garantía que te dejó (idea 2).</summary>
        public static int MonthsCovered(HomeRental rental) =>
            rental.MonthlyRent <= 0 ? 0 : (int)Math.Floor(rental.Deposit / rental.MonthlyRent);

        private static void Owe(HomeRental rental, decimal rent)
        {
            rental.MonthsOwed++;
            rental.Owed += rent;
        }

        private static void ClearDebt(HomeRental rental)
        {
            rental.Trouble = RentTroubleStage.None;
            rental.MonthsOwed = 0;
            rental.Owed = 0;
            rental.Installment = 0;
            rental.InstallmentsLeft = 0;
            rental.StopsPayingMonth = null;
        }

        /// <summary>Lo que siente tu arrendatario por ti cambia con el cobro (idea 4: su cara lo muestra).</summary>
        internal static void Feel(World world, Character player, int affection, int resentment, int trust)
        {
            Character? tenant = HomeRentalRules.Tenant(world, player);
            if (tenant == null)
            {
                return;
            }

            Relationship feelings = RelationshipRules.Edit(world, tenant, player);
            feelings.Affection += affection;
            feelings.Resentment += resentment;
            feelings.Trust += trust;
        }

        private static GameRandom Roll(World world, HomeRental rental, string what) =>
            new GameRandom(world.Seed ^ GameRandom.StableHash("cobro_arriendo." + what + "." + rental.TenantId!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "." + (rental.StartedOn?.TotalWeeks ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }
}

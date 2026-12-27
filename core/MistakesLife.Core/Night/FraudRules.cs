using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Night
{
    /// <summary>
    /// El robo que te puede dejar sin nada (la noche, parte E2b, aprobada por Isaias el 06-12-2026).
    /// Si te roban el celular y te faltaban cuidados (bloqueo de pantalla, claves fuera del celular),
    /// es muy probable que entren a tus apps: transfieren tu plata, piden un crédito a tu nombre,
    /// venden tus acciones (si no tenías segunda clave en Mercado) y le piden plata a tu mamá. Si
    /// bloqueaste al tiro, solo alcanzan la primera transferencia.
    ///
    /// El reclamo sigue la ley real (en Chile, la Ley 20.009 con la reforma de la Ley 21.673): el
    /// banco devuelve hasta el umbral (35 UF) al tiro; el resto también, salvo que alegue culpa
    /// grave (te faltaban cuidados), y entonces lo suspende y te lleva al Juzgado de Policía Local.
    /// La plata de tus acciones y la de tu mamá no la cubre esa ley.
    /// </summary>
    public static class FraudRules
    {
        /// <summary>D8-E2c: el lugar del juicio con el banco (la sala del Juzgado de Policía Local) y su escena.</summary>
        public const string CourtPlace = "lugar.juzgado";

        /// <summary>La forma de la escena del juzgado (modelo de Blender "salida.juzgado").</summary>
        public const string CourtShape = "juzgado";

        /// <summary>Edades de quien juzga (jueces de Policía Local con años de abogado).</summary>
        public const int JudgeMinAge = 38;

        /// <summary>Edad máxima de quien juzga.</summary>
        public const int JudgeMaxAge = 68;

        /// <summary>El nivel de su casa: un sueldo de juez.</summary>
        public const int JudgeHousehold = 75;

        /// <summary>Cuidado: bloqueo de pantalla con huella o clave.</summary>
        public const string LockFlag = "cuidado_bloqueo";

        /// <summary>Cuidado: las claves del banco no están anotadas en el celular.</summary>
        public const string KeysFlag = "cuidado_claves";

        /// <summary>Cuidado: segunda clave para vender en Mercado.</summary>
        public const string SecondKeyFlag = "cuidado_segunda_clave";

        /// <summary>Cuidado: las fotos respaldadas y la sesión se cierra desde otro equipo (lo usa la parte de las fotos).</summary>
        public const string BackupFlag = "cuidado_respaldo";

        /// <summary>Marca del robo: bloqueó el celular y la tarjeta apenas pudo.</summary>
        public const string BlockedInTimeFlag = "bloqueo_a_tiempo";

        /// <summary>Paso de la noche: el seguro del celular (si lo tenía).</summary>
        public const string InsuranceStep = "seguro";

        /// <summary>Paso de la noche: ver lo que hicieron y reclamar.</summary>
        public const string FraudStep = "fraude";

        /// <summary>
        /// Paso de la noche (D8-E2d-3, idea 45): desde tu número viejo le escriben a tu gente pidiendo plata
        /// y decides si avisas que te robaron.
        /// </summary>
        public const string WarnStep = "aviso";

        /// <summary>Paso de la noche: tu celular robado apareció a la venta y lo recuperaste.</summary>
        public const string RecoveredStep = "celular_recuperado";

        /// <summary>Paso de la noche: tu celular robado apareció a la venta, pero no lo recuperaste.</summary>
        public const string NotRecoveredStep = "celular_perdido";

        /// <summary>Cuánta confianza pierde quien le transfirió al ladrón creyendo que eras tú.</summary>
        public const int FooledTrustLoss = 5;

        public const string TransferMovement = "movimiento.fraude";
        public const string RefundMovement = "movimiento.fraude_devolucion";
        public const string LawyerMovement = "movimiento.abogado";
        public const string DeductibleMovement = "movimiento.deducible_celular";
        public const string BankInsuranceMovement = "movimiento.seguro_banco";

        /// <summary>
        /// Lo que la ley obliga al banco a devolver al tiro, en palabras del país ("Hasta 35 UF:
        /// {0}"). Va en lang/ de cada país porque nombra su ley y su unidad.
        /// </summary>
        public const string LawNoteKey = "noche.fraude.ley";

        /// <summary>El título del reclamo en la app del banco ("Reclamo por fraude · Ley 21.673").</summary>
        public const string ClaimTitleKey = "noche.fraude.reclamo";

        public static readonly string[] TextKeys = { TransferMovement, RefundMovement, LawyerMovement, DeductibleMovement, BankInsuranceMovement, LawNoteKey, ClaimTitleKey, MatterKey };

        /// <summary>D8-E2c-2: la materia de la citación al juzgado, con la ley del país.</summary>
        public const string MatterKey = "noche.fraude.materia";

        public static FraudDefinition? Of(ContentDatabase content, Character character) => NightRules.Of(content, character)?.Fraud;

        /// <summary>Si le faltaba un cuidado que el banco usa para alegar culpa grave.</summary>
        public static bool IsCareless(Character character) =>
            !character.HasFlag(LockFlag) || !character.HasFlag(KeysFlag);

        /// <summary>Si su último fraude sigue esperando que lo vea y reclame.</summary>
        public static bool IsPending(Character character) =>
            character.Fraud != null && !character.Fraud.Claimed && character.Fraud.Outcome.Length == 0;

        /// <summary>Si tiene contratado el seguro del celular de su país.</summary>
        public static bool HasPhoneInsurance(ContentDatabase content, Character character)
        {
            string? service = Of(content, character)?.PhoneInsurance;
            return service != null && character.Services.ContainsKey(service);
        }

        /// <summary>Si tiene contratado el seguro del banco de su país.</summary>
        public static bool HasBankInsurance(ContentDatabase content, Character character)
        {
            string? service = Of(content, character)?.BankInsurance;
            return service != null && character.Services.ContainsKey(service);
        }

        /// <summary>
        /// Si el seguro del celular le da otro: tiene el seguro y denunció el robo a tiempo (idea 47:
        /// sin denuncia, la compañía lo rechaza).
        /// </summary>
        public static bool InsuranceCovers(World world, ContentDatabase content, Character character)
        {
            if (!HasPhoneInsurance(content, character))
            {
                return false;
            }

            PoliceReport? last = character.PoliceReports.LastOrDefault();
            return last != null && last.Filed && world.Date.WeeksSince(last.Date) <= 2;
        }

        /// <summary>El seguro del celular le da otro igual: paga el deducible.</summary>
        public static void ClaimPhoneInsurance(World world, ContentDatabase content, Character character)
        {
            FraudDefinition fraud = Of(content, character) ?? throw new InvalidOperationException("Su país no tiene fraude.");
            if (!InsuranceCovers(world, content, character))
            {
                throw new InvalidOperationException("El seguro no lo cubre (revisa jugador.seguro_celular_cubre).");
            }

            character.Move(world.Date, DeductibleMovement, -Today(world, character, fraud.PhoneDeductible), fraud.PhoneInsurance ?? string.Empty);
            Devices.PhoneRules.GivePhone(world, content, character);
        }

        /// <summary>El seguro del banco devuelve lo que le quitaron en un asalto (sin seguro, nada).</summary>
        public static void ClaimBankInsurance(World world, ContentDatabase content, Character character, decimal amount)
        {
            if (amount > 0 && HasBankInsurance(content, character))
            {
                character.Move(world.Date, BankInsuranceMovement, amount, Of(content, character)!.BankInsurance!);
            }
        }

        /// <summary>Lo que cuesta hoy una cifra del paquete del país.</summary>
        public static decimal Today(World world, Character character, decimal amount)
        {
            CountryEconomy? economy = character.Residence == null ? null : world.EconomyOf(character.Residence.CountryId);
            return economy == null ? amount : Math.Round(PayrollCalculator.ToToday(amount, economy.PriceIndex));
        }

        /// <summary>Hasta cuánto devuelve el banco apenas reclamas (35 UF en Chile), en dinero de hoy.</summary>
        public static decimal ThresholdToday(World world, ContentDatabase content, Character character)
        {
            FraudDefinition fraud = Of(content, character) ?? throw new InvalidOperationException("Su país no tiene fraude (noche.fraude de country.json).");
            return Today(world, character, fraud.Threshold * fraud.UnitValue);
        }

        /// <summary>
        /// Después de que le roban el celular: se tira el azar de si entran a sus apps (más alto si le
        /// faltaban cuidados) y, si entran, se llevan lo que se llevan. Queda como paso el seguro (si
        /// lo tenía) o el fraude para la semana siguiente; si no pasó nada más, termina la noche.
        /// </summary>
        public static FraudCase? AfterTheft(World world, ContentDatabase content, Character character)
        {
            FraudDefinition? fraud = Of(content, character);
            FraudCase? committed = null;
            if (fraud != null)
            {
                GameRandom random = world.Random.Fork("fraude." + character.Id + "." + world.Date.TotalWeeks);
                double chance = IsCareless(character) ? fraud.CarelessChance : fraud.CarefulChance;
                if (random.Chance(chance))
                {
                    committed = Commit(world, content, character, fraud);
                }
            }

            character.NightStep = committed != null && FamilyAtRisk(world, character)
                ? WarnStep
                : NextStep(content, character, committed != null);
            return committed;
        }

        /// <summary>Lo que sigue después del robo (o del aviso): el seguro si lo tenía, el fraude si entraron, o nada.</summary>
        private static string NextStep(ContentDatabase content, Character character, bool committed) =>
            Of(content, character) != null && HasPhoneInsurance(content, character)
                ? InsuranceStep
                : committed ? FraudStep : string.Empty;

        /// <summary>
        /// Si entraron a sus apps sin que bloqueara a tiempo y su mamá tiene plata: desde su número le van a
        /// pedir plata ("cambié de número"), salvo que avise antes.
        /// </summary>
        public static bool FamilyAtRisk(World world, Character character) =>
            character.Fraud is FraudCase record && !record.BlockedInTime && record.Family == 0
            && character.MotherId is int motherId && world.TryGetCharacter(motherId, out Character? mother)
            && mother.IsAlive && mother.Money > 0;

        /// <summary>
        /// Idea 45, "No soy yo, me robaron": avisar en todos sus grupos ('todos') salva a todos; avisar
        /// solo a su mamá ('mama') la salva a ella, pero el ladrón le escribe al amigo más cercano, que le
        /// transfiere; no avisar todavía ('despues') deja que su mamá transfiera. Después sigue el seguro o el fraude.
        /// </summary>
        public static void Warn(World world, ContentDatabase content, Character character, string who)
        {
            FraudDefinition? fraud = Of(content, character);
            if (fraud != null && character.Fraud is FraudCase record)
            {
                if (who == "despues")
                {
                    TakeFamily(world, character, fraud, record);
                }
                else if (who == "mama" && ClosestFriend(world, character) is Character friend && friend.Money > 0)
                {
                    friend.Money -= Math.Min(friend.Money, Today(world, character, fraud.Family));
                    Relationship? toPlayer = friend.RelationshipWith(character.Id);
                    if (toPlayer != null)
                    {
                        toPlayer.Trust -= FooledTrustLoss;
                    }
                }
            }

            character.NightStep = NextStep(content, character, character.Fraud != null);
        }

        /// <summary>El amigo o amiga que más quiere al jugador (al que el ladrón le escribe primero).</summary>
        public static Character? ClosestFriend(World world, Character character) =>
            Devices.ChatSystem.PeopleAs(world, character, "amigo", 0)
                .OrderByDescending(p => p.RelationshipWith(character.Id)?.Affection ?? 0)
                .ThenBy(p => p.Id)
                .FirstOrDefault();

        /// <summary>
        /// Idea 43: su celular robado aparece a la venta. Con Carabineros ('carabineros') o juntándose él
        /// ('solo') se tira el azar de recuperarlo; si se junta solo y no lo recupera, puede que el vendedor lo asalte.
        /// </summary>
        public static void LookForPhone(World world, ContentDatabase content, Character character, bool withPolice)
        {
            FraudDefinition? fraud = Of(content, character);
            if (fraud == null)
            {
                return;
            }

            GameRandom random = world.Random.Fork("celular_venta." + character.Id + "." + world.Date.TotalWeeks);
            if (random.Chance(withPolice ? fraud.SaleRecoveryPolice : fraud.SaleRecoverySelf))
            {
                character.NightStep = RecoveredStep;
            }
            else
            {
                character.NightStep = !withPolice && random.Chance(fraud.SaleRobberySelf) ? NightRules.Robbery : NotRecoveredStep;
            }
        }

        /// <summary>Después del seguro del celular: si entraron a sus apps, le toca verlo y reclamar.</summary>
        public static void AfterInsurance(Character character) =>
            character.NightStep = IsPending(character) ? FraudStep : string.Empty;

        /// <summary>
        /// Lo que hacen con su celular en minutos. Si bloqueó a tiempo, solo alcanzan la primera
        /// transferencia. Sin cuenta en el banco no hay transferencia ni crédito.
        /// </summary>
        public static FraudCase Commit(World world, ContentDatabase content, Character character, FraudDefinition fraud)
        {
            var record = new FraudCase(world.Date)
            {
                HadSomeCare = character.HasFlag(LockFlag) || character.HasFlag(KeysFlag),
                HadLock = character.HasFlag(LockFlag),
                HadKeys = character.HasFlag(KeysFlag),
                BlockedInTime = character.HasFlag(BlockedInTimeFlag),
            };
            character.Fraud = record;
            if (character.Account != null && character.Money > 0)
            {
                record.Transfer = Math.Min(character.Money, Today(world, character, fraud.Transfer));
                character.Move(world.Date, TransferMovement, -record.Transfer, "fraude.transferencia");
            }

            if (character.HasFlag(BlockedInTimeFlag))
            {
                return record;
            }

            if (character.Account != null && BankRules.BanksFor(content, character)?.Loan != null)
            {
                decimal asked = Today(world, character, fraud.Loan);
                LoanQuote? quote = ConsumerLoanRules.Quote(world, content, character, asked, fraud.LoanMonths);
                if (quote != null && !quote.Approved && quote.Offer > 0
                    && (quote.Refusal == ConsumerLoanRules.Refusal.BankLimit || quote.Refusal == ConsumerLoanRules.Refusal.Installment))
                {
                    asked = quote.Offer;
                    quote = ConsumerLoanRules.Quote(world, content, character, asked, fraud.LoanMonths);
                }

                if (quote != null && quote.Approved)
                {
                    LoanQuote taken = ConsumerLoanRules.Take(world, content, character, asked, fraud.LoanMonths);
                    record.Loan = taken.Amount;
                    record.LoanDebt = taken.Amount + taken.Tax;
                    character.Move(world.Date, TransferMovement, -taken.Amount, "fraude.credito");
                }
            }

            if (character.Portfolio != null && !character.HasFlag(SecondKeyFlag))
            {
                decimal before = character.Money;
                foreach (StockHolding holding in character.Portfolio.Holdings.ToList())
                {
                    StockMarketRules.Sell(world, content, character, holding.InstrumentId, holding.Units);
                }

                record.Stocks = Math.Max(0, character.Money - before);
                character.Move(world.Date, TransferMovement, -record.Stocks, "fraude.acciones");
            }

            // La plata de su mamá no se la llevan aquí: llega el paso del aviso (idea 45) y ahí se decide.
            return record;
        }

        /// <summary>Su mamá le cree a "su" mensaje y le transfiere al ladrón: pierde su plata y algo de confianza.</summary>
        public static void TakeFamily(World world, Character character, FraudDefinition fraud, FraudCase record)
        {
            if (character.MotherId is int motherId && world.TryGetCharacter(motherId, out Character? mother) && mother.IsAlive && mother.Money > 0)
            {
                record.Family = Math.Min(mother.Money, Today(world, character, fraud.Family));
                record.FamilyId = motherId;
                mother.Money -= record.Family;
                Relationship? toPlayer = mother.RelationshipWith(character.Id);
                if (toPlayer != null)
                {
                    toPlayer.Trust -= FooledTrustLoss;
                }
            }
        }

        /// <summary>
        /// Reclama al banco. Si no le faltaban cuidados, el banco devuelve todo y anula el crédito.
        /// Si le faltaban, devuelve hasta el umbral (primero la transferencia, después el crédito) y
        /// alega culpa grave por el resto: eso lo sigue el juzgado.
        /// </summary>
        public static void Claim(World world, ContentDatabase content, Character character)
        {
            FraudCase record = character.Fraud ?? throw new InvalidOperationException("No tiene un fraude que reclamar.");
            record.Claimed = true;
            record.GraveFault = IsCareless(character) && record.Bank > ThresholdToday(world, content, character);
            decimal amount = record.GraveFault ? ThresholdToday(world, content, character) : record.Bank;
            Refund(world, content, character, record, amount);
            if (!record.GraveFault)
            {
                record.Outcome = "devuelto";
                return;
            }

            CallJudge(world, content, character, record);
        }

        /// <summary>
        /// D8-E2c: quien juzga la causa en el Juzgado de Policía Local, una persona con nombre y cara
        /// (la jueza o el juez de la audiencia y de la sentencia). Se conocen ahí: no queda ningún lazo.
        /// </summary>
        public static void CallJudge(World world, ContentDatabase content, Character character, FraudCase record)
        {
            if (record.JudgeId != null || character.Residence == null)
            {
                return;
            }

            GameRandom random = world.Random.Fork($"fraude.juez.{character.Id}.{record.Date.TotalWeeks}");
            CountryDefinition country = content.GetCountry(character.Residence.CountryId);
            Sex sex = WorldFactory.RandomSex(random);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            int age = random.NextInt(JudgeMinAge, JudgeMaxAge + 1);
            Character judge = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            judge.Residence = character.Residence;
            judge.HouseholdLevel = Math.Max(0, Math.Min(100, JudgeHousehold + random.NextInt(-10, 11)));
            Diversity.AssignAtBirth(judge, country, random);
            world.AddCharacter(judge);
            record.JudgeId = judge.Id;
        }

        /// <summary>No reclama: pierde todo y el crédito sigue a su nombre.</summary>
        public static void Drop(Character character)
        {
            FraudCase record = character.Fraud ?? throw new InvalidOperationException("No tiene un fraude.");
            record.Outcome = "sin_reclamo";
        }

        /// <summary>Acepta lo que alega el banco: no le devuelven el resto, pero se queda con lo devuelto.</summary>
        public static void Accept(Character character)
        {
            FraudCase record = character.Fraud ?? throw new InvalidOperationException("No tiene un fraude.");
            record.Outcome = "aceptado";
        }

        /// <summary>Paga al abogado que lo defiende en el juzgado.</summary>
        public static void HireLawyer(World world, ContentDatabase content, Character character)
        {
            FraudDefinition fraud = Of(content, character) ?? throw new InvalidOperationException("Su país no tiene fraude.");
            character.Move(world.Date, LawyerMovement, -Today(world, character, fraud.Lawyer), "fraude.abogado");
        }

        /// <summary>El juzgado no da por probada la culpa grave: el banco devuelve el resto y anula el crédito.</summary>
        public static void Win(World world, ContentDatabase content, Character character)
        {
            FraudCase record = character.Fraud ?? throw new InvalidOperationException("No tiene un fraude.");
            Refund(world, content, character, record, record.Bank - record.Refunded);
            record.Outcome = "ganado";
        }

        /// <summary>
        /// El juzgado da por probada la culpa grave: devuelve también lo que el banco le había
        /// devuelto (como la persona que en 2026 tuvo que devolver las 35 UF), y el crédito sigue.
        /// </summary>
        public static void Lose(World world, Character character)
        {
            FraudCase record = character.Fraud ?? throw new InvalidOperationException("No tiene un fraude.");
            character.Move(world.Date, TransferMovement, -record.Refunded, "fraude.restitucion");
            record.Refunded = 0;
            record.Outcome = "perdido";
        }

        /// <summary>
        /// El banco devuelve <paramref name="amount"/>: primero lo transferido (vuelve a la cuenta),
        /// después anula esa parte del crédito que pidieron a su nombre.
        /// </summary>
        private static void Refund(World world, ContentDatabase content, Character character, FraudCase record, decimal amount)
        {
            decimal transferLeft = Math.Max(0, record.Transfer - Math.Min(record.Refunded, record.Transfer));
            decimal toAccount = Math.Min(amount, transferLeft);
            if (toAccount > 0)
            {
                character.Move(world.Date, RefundMovement, toAccount, "fraude.transferencia");
            }

            decimal toLoan = Math.Min(amount - toAccount, record.Loan);
            if (toLoan > 0)
            {
                // Se anula esa parte del crédito (con su impuesto, en proporción).
                string? debtType = BankRules.BanksFor(content, character)?.Loan?.Debt;
                Debt? debt = debtType == null ? null : character.Debts.FirstOrDefault(d => d.TypeId == debtType);
                if (debt != null)
                {
                    decimal cancel = record.Loan == 0 ? 0 : Math.Min(debt.Balance, record.LoanDebt * (toLoan / record.Loan));
                    debt.Balance -= cancel;
                    if (debt.Balance <= 0)
                    {
                        character.RemoveDebt(debt);
                    }
                }
            }

            record.Refunded += toAccount + toLoan;
        }
    }
}

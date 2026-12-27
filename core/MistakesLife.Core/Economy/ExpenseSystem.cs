using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de sistemas, después de los sueldos: al empezar cada mes el jugador
    /// paga el arriendo del contrato que firmó (si arrienda), la compra de comida
    /// que eligió (si vive por su cuenta), los servicios que contrató, su plan de salud
    /// privado si no tiene contrato que lo descuente, y los gastos de su
    /// país ("economia.gastos") que le corresponden según su vida (con condiciones
    /// del lenguaje; algunos son plata que recibe, como una pensión de alimentos).
    /// Los gastos compartidos se dividen
    /// con la pareja. Si el dinero no alcanza, es un mes "en rojo": baja la
    /// felicidad (estrés financiero) y los eventos pueden reaccionar. Lo que falta
    /// lo cubre la deuda del país para eso (la línea de crédito, con su interés):
    /// así el saldo nunca queda en negativo sin explicación y el rojo cuesta.
    /// Por ahora solo el jugador lleva sus cuentas; los demás personajes no. La compra del mes, los
    /// servicios y el plan de salud que el jugador eligió pagar con su tarjeta de crédito (D6-2c) se
    /// cargan a la tarjeta mientras le alcance el cupo: se pagan con el estado de cuenta del mes que viene.
    /// </summary>
    public sealed class ExpenseSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.gastos";

        /// <summary>Diario: la primera vez que la línea de crédito cubre lo que falta.</summary>
        public const string DeficitJournal = "diario.gastos.linea_credito";

        /// <summary>Diario: la primera vez que quedan cuentas atrasadas (sin línea de crédito que las cubra).</summary>
        public const string LateBillsJournal = "diario.gastos.cuentas_atrasadas";

        /// <summary>Lo del mes que quedaste debiendo, en "en qué se fue tu plata" (no es un movimiento del banco).</summary>
        public const string UnpaidLine = "movimiento.cuentas_sin_pagar";

        /// <summary>La línea de los gastos del mes con las cuentas atrasadas del mes pasado y su recargo.</summary>
        public const string LateBillsLine = "gasto.cuentas_atrasadas";

        private readonly ContentDatabase _content;

        public ExpenseSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        /// <summary>
        /// Lo que le toca pagar de arriendo al mes, a precios de hoy, sin cambiar nada (lo muestra el
        /// presupuesto): se divide con la pareja (si viven juntos) y con quien lo comparte. 0 sin
        /// contrato. Un contrato de un guardado viejo (sin monto) toma el precio de la comuna.
        /// </summary>
        public static decimal RentShare(World world, ContentDatabase content, Character player, double priceIndex)
        {
            if (player.Lease == null || HousingRules.RulesFor(content, player) == null)
            {
                return 0;
            }

            decimal rent = player.Lease.BaseRent == 0
                ? PayrollCalculator.ToToday(HousingRules.MarketRent(content, player, player.Lease.TypeId), priceIndex)
                : player.Lease.MonthlyRent;
            return Split(world, player, rent);
        }

        /// <summary>
        /// Los gastos comunes que le tocan al mes, a precios de hoy, divididos como el arriendo (D7a). Los
        /// de su casa propia los paga desde que tiene las llaves, viva ahí o no (D7b-2a-3), salvo que la tenga arrendada (D7b-3b).
        /// </summary>
        public static decimal CommonFeesShare(World world, Character player, double priceIndex)
        {
            decimal fees = player.Lease == null || player.Lease.BaseCommonFees <= 0
                ? 0
                : Split(world, player, PayrollCalculator.ToToday(player.Lease.BaseCommonFees, priceIndex));
            OwnedHome? home = player.Home;
            // Si la tiene arrendada, los gastos comunes los paga su arrendatario (D7b-3b).
            if (home != null && home.Purchase.BaseCommonFees > 0 && !HomeRentalRules.IsRented(player))
            {
                decimal own = PayrollCalculator.ToToday(home.Purchase.BaseCommonFees, priceIndex);
                fees += home.LivesThere ? Split(world, player, own) : own;
            }

            return fees;
        }

        /// <summary>Divide un gasto de la casa entre quienes viven y pagan ahí: él, su pareja si viven juntos y cada roomie.</summary>
        private static decimal Split(World world, Character player, decimal amount)
        {
            int payers = 1 + (Life.CoupleRules.LivesWithPartner(world, player) ? 1 : 0) + HousingRules.Roommates(world, player).Count;
            return payers > 1 ? Math.Round(amount / payers, MidpointRounding.AwayFromZero) : amount;
        }

        /// <summary>Movimiento y línea de los gastos del mes: los gastos comunes del edificio o el condominio (D7a).</summary>
        public const string CommonFeesLine = "gasto.gastos_comunes";

        /// <summary>Lo que le toca pagar al mes por esa compra del súper, a precios de hoy.</summary>
        public static decimal GroceryShare(World world, ContentDatabase content, Character player, string basketId, double priceIndex) =>
            PayrollCalculator.ToToday(GroceryRules.MonthlyShare(world, content, player, basketId), priceIndex);

        /// <summary>Si ese servicio se cobra este mes (sus condiciones), contratado o no.</summary>
        public static bool IsCharged(ServiceDefinition service, EventScope scope) =>
            service.CompiledConditions == null || service.CompiledConditions.IsTrue(scope);

        /// <summary>
        /// Lo que costaría al mes esa opción del servicio, a precios de hoy: por cada uno si tiene
        /// cantidad (el colegio, por cada hijo en edad escolar) y a medias con la pareja si es compartido.
        /// </summary>
        public static decimal ServiceFee(World world, Character player, ServiceDefinition service, string optionId, EventScope scope, double priceIndex)
        {
            decimal price = service.Option(optionId)?.Price ?? 0;
            if (service.CompiledQuantity != null)
            {
                // Lo que se paga por cada uno (el colegio, por cada hijo en edad escolar).
                double quantity = service.CompiledQuantity.Evaluate(scope).AsNumber("cantidad de " + service.Id);
                price *= (decimal)Math.Max(0, Math.Floor(quantity));
            }

            if (service.Shared && Life.CoupleRules.LivesWithPartner(world, player))
            {
                price = Math.Round(price / 2, MidpointRounding.AwayFromZero);
            }

            return PayrollCalculator.ToToday(price, priceIndex);
        }

        public void Tick(World world, WeekContext context)
        {
            if (!context.Date.IsFirstWeekOfMonth || !world.TryGetCharacter(world.PlayerId, out Character? player) || !player.IsAlive || player.Residence == null)
            {
                return;
            }

            ExpensesDefinition? rules = _content.GetCountry(player.Residence.CountryId).Economy?.Expenses;
            CountryEconomy? economy = world.EconomyOf(player.Residence.CountryId);
            if (rules == null || economy == null || player.AgeInYears(context.Date) < rules.FromAge)
            {
                return;
            }

            // Los cambios del presupuesto pedidos el mes pasado empiezan a regir antes de cobrar.
            BudgetRules.ApplyPending(world, _content, player);

            var lines = new List<PayslipLine>();
            var scope = new EventScope(world, _content, player, null, readOnly: true);
            // Solo si viven juntos: con quien solo pololea, cada uno paga lo suyo.
            bool hasPartner = Life.CoupleRules.LivesWithPartner(world, player);
            if (player.UnpaidBills > 0)
            {
                // Las cuentas que quedaron atrasadas el mes pasado, con su recargo por el mes de atraso.
                decimal late = player.UnpaidBills + Math.Round(player.UnpaidBills * (decimal)(rules.LateSurcharge ?? 0), MidpointRounding.AwayFromZero);
                player.UnpaidBills = 0;
                lines.Add(new PayslipLine(LateBillsLine, late));
                player.Move(context.Date, LateBillsLine, -late);
            }

            HousingDefinition? housing = HousingRules.RulesFor(_content, player);
            if (player.Lease != null && housing != null)
            {
                // El arriendo sale del contrato que firmó el jugador; se divide con la pareja y
                // con quien lo comparte (un amigo que se vino a vivir con él). El mes que se pagó por
                // adelantado al firmar (D7a) no se cobra otra vez.
                HousingRules.MonthlyRent(_content, player, housing, economy.PriceIndex);
                decimal rent = RentShare(world, _content, player, economy.PriceIndex);
                if (player.Lease.PrepaidMonths > 0)
                {
                    player.Lease.PrepaidMonths--;
                    rent = 0;
                }

                if (rent > 0)
                {
                    lines.Add(new PayslipLine(player.Lease.TypeId, rent));
                    player.Move(context.Date, player.Lease.TypeId, -rent);
                }
            }

            decimal fees = housing == null ? 0 : CommonFeesShare(world, player, economy.PriceIndex);
            if (fees > 0)
            {
                lines.Add(new PayslipLine(CommonFeesLine, fees));
                player.Move(context.Date, CommonFeesLine, -fees);
            }

            // Los impuestos de su casa propia (D7b-3a): contribuciones, ABL o Inmobiliario, en sus meses.
            PropertyTaxRules.Charge(world, _content, player, context.Date, lines);

            if (player.GroceryBasketId != null && player.HasFlag(HousingRules.LivesOnOwnFlag) && GroceryRules.RulesFor(_content, player)?.Basket(player.GroceryBasketId) != null)
            {
                // La comida sale de la compra que eligió el jugador, para todos los de su casa.
                decimal food = GroceryShare(world, _content, player, player.GroceryBasketId, economy.PriceIndex);
                if (food > 0)
                {
                    lines.Add(new PayslipLine(player.GroceryBasketId, food));
                    CreditCardRules.PayExpense(context.Date, _content, player, player.GroceryBasketId, food);
                }
            }

            foreach (ServiceDefinition service in ServiceRules.ServicesFor(_content, player))
            {
                // Los servicios que contrató el jugador (el plan del celular...).
                if (!player.Services.TryGetValue(service.Id, out string? optionId) || service.Option(optionId) == null
                    || !IsCharged(service, scope))
                {
                    continue;
                }

                decimal fee = ServiceFee(world, player, service, optionId, scope, economy.PriceIndex);
                if (fee > 0)
                {
                    lines.Add(new PayslipLine(optionId, fee));
                    CreditCardRules.PayExpense(context.Date, _content, player, optionId, fee);
                }
            }

            HealthCareDefinition? health = _content.GetCountry(player.Residence.CountryId).Economy?.HealthCare;
            if (health != null && player.HealthPlanId != null)
            {
                // El plan de salud privado: sin contrato nadie lo descuenta del sueldo, lo paga el jugador.
                decimal plan = HealthCareRules.MonthlyPlanCharge(health, player, context.Date, economy.PriceIndex);
                if (plan > 0)
                {
                    lines.Add(new PayslipLine(player.HealthPlanId, plan));
                    CreditCardRules.PayExpense(context.Date, _content, player, player.HealthPlanId, plan);
                }
            }

            decimal bankFee = BankRules.MonthlyFee(_content, player, economy.PriceIndex);
            if (bankFee > 0)
            {
                // La mantención de la cuenta: el banco la cobra sola cada mes.
                lines.Add(new PayslipLine(BankRules.MonthlyFeeMovement, bankFee));
                player.Move(context.Date, BankRules.MonthlyFeeMovement, -bankFee, player.Account!.BankId);
            }

            foreach (ExpenseDefinition expense in rules.Categories)
            {
                if (expense.CompiledConditions != null && !expense.CompiledConditions.IsTrue(scope))
                {
                    continue;
                }

                double amount = expense.CompiledAmount!.Evaluate(scope).AsNumber("monto de " + expense.Id);
                if (expense.Shared && hasPartner)
                {
                    amount /= 2;
                }

                decimal today = expense.InTodayMoney
                    ? Math.Round((decimal)Math.Max(0, amount), MidpointRounding.AwayFromZero)
                    : PayrollCalculator.ToToday((decimal)Math.Max(0, amount), economy.PriceIndex);
                if (today > 0 && expense.Income)
                {
                    // Lo que le pagan (la pensión de alimentos que recibe): entra, no es un gasto.
                    // Queda en la cartola del mes con monto negativo, para que se vea de dónde vino.
                    lines.Add(new PayslipLine(expense.Id, -today));
                    player.Move(context.Date, expense.Id, today);
                }
                else if (today > 0)
                {
                    lines.Add(new PayslipLine(expense.Id, today));
                    player.Move(context.Date, expense.Id, -today);
                }
            }

            player.LastExpenses = lines;
            if (player.Money < 0)
            {
                player.MonthsInRed++;
                using (player.Because(StatCause.InRed))
                {
                    player.Stats.Happiness -= rules.HappinessInRed;
                }
                CoverDeficit(world, player, rules, economy);
            }
            else
            {
                player.MonthsInRed = 0;
            }
        }

        /// <summary>
        /// Lo que falta pasa a la línea de crédito (la deuda "deuda_por_deficit" del país), hasta su
        /// cupo, y el dinero queda en cero (ver <see cref="CreditLineRules"/>). Esa deuda suma su
        /// interés y cobra su pago mínimo como cualquier otra; si no se paga, lleva al registro de
        /// morosos. Si no tiene línea (su cuenta no la trae, la usó entera o el banco ya la castigó),
        /// lo que falta son cuentas atrasadas: con "recargo_atraso" se pagan el mes siguiente con
        /// recargo; sin él, quedan sin pagar.
        /// </summary>
        private void CoverDeficit(World world, Character player, ExpensesDefinition rules, CountryEconomy economy)
        {
            DebtTypeDefinition? type = CreditLineRules.Type(_content, player);
            if (type == null && !rules.LateSurcharge.HasValue)
            {
                // Un país sin línea ni recargo: el dinero queda en negativo.
                return;
            }

            decimal missing = -player.Money;
            decimal covered = 0;
            Debt? current = type == null ? null : player.Debts.FirstOrDefault(d => d.TypeId == type.Id);
            if (type != null && CreditLineRules.Has(_content, player) && !(current != null && DebtSystem.IsWrittenOff(current, type)))
            {
                decimal? limit = CreditLineRules.Limit(_content, player, economy.PriceIndex);
                covered = limit.HasValue ? Math.Max(0, Math.Min(missing, limit.Value - (current?.Balance ?? 0))) : missing;
            }

            if (covered > 0)
            {
                // La línea de crédito pone lo que falta: queda en la cartola como un préstamo.
                DebtSystem.Borrow(world.Date, player, type!, covered, economy.PriceIndex);
                if (current == null)
                {
                    world.WriteJournal(player.Id, DeficitJournal);
                }
            }

            player.Money = 0;
            decimal unpaid = missing - covered;
            if (unpaid > 0 && rules.LateSurcharge.HasValue)
            {
                // Lo que nadie cubrió son cuentas atrasadas: se pagan el mes que viene, con recargo.
                if (player.UnpaidBills <= 0)
                {
                    world.WriteJournal(player.Id, LateBillsJournal);
                }

                player.UnpaidBills += unpaid;
                // Lo que no se pagó no salió de tu plata: así la cuenta de "en qué se fue" calza.
                player.Ledger?.Record(new BankMovement(world.Date, UnpaidLine, unpaid, string.Empty));
            }
        }
    }
}

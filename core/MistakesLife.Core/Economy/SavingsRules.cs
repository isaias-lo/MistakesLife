using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El ahorro en el banco (D6-3c): abrir una meta, guardar plata en ella, sacarla, apartar parte
    /// del sueldo apenas llega y lo que gana cada producto mes a mes. Lo que gana se cuenta sobre la
    /// inflación del país, como en la vida real: la cuenta de ahorro sigue a la UF y suma poco, el
    /// depósito a plazo deja su tasa fija al abrirlo y el fondo de renta fija se mueve un poco cada
    /// mes (y baja con una recesión o una crisis). Los productos vienen de "economia.bancos.ahorro".
    /// </summary>
    public static class SavingsRules
    {
        /// <summary>El movimiento de la cartola cuando guardas plata en una meta.</summary>
        public const string DepositMovement = "movimiento.ahorro";

        /// <summary>El movimiento cuando se aparta parte del sueldo apenas llega.</summary>
        public const string AsideMovement = "movimiento.apartado";

        /// <summary>El movimiento cuando sacas plata de una meta.</summary>
        public const string WithdrawMovement = "movimiento.rescate_ahorro";

        /// <summary>El movimiento cuando vence el depósito a plazo que pediste sacar.</summary>
        public const string MaturityMovement = "movimiento.vence_deposito";

        /// <summary>Por qué no se pudo hacer lo que pediste (None si se hizo).</summary>
        public enum Refusal
        {
            None,
            NoAccount,
            NotOffered,
            AlreadyHas,
            NoMoney,
            Locked,
            Empty,
        }

        /// <summary>Lo que el banco tiene para ahorrar en el país donde vive, o null si no hay.</summary>
        public static SavingsDefinition? For(ContentDatabase content, Character character) =>
            BankRules.BanksFor(content, character)?.Savings;

        /// <summary>Cuántas semanas dura un depósito de tantos días (30 días = 4 semanas, 365 = un año).</summary>
        public static int TermWeeks(int days) => Math.Max(1, (int)Math.Round(days / 7.0));

        /// <summary>
        /// La tasa anual que gana hoy ese producto, sin la variación del mes del fondo: la inflación
        /// del país en este momento más su "tasa_real", o su "tasa_nominal" si paga fijo en pesos.
        /// </summary>
        public static double AnnualRate(World world, Character character, SavingsProductDefinition product)
        {
            if (product.NominalRate.HasValue)
            {
                return product.NominalRate.Value;
            }

            double inflation = character.Residence == null ? 0 : world.EconomyOf(character.Residence.CountryId)?.AnnualInflation ?? 0;
            return inflation + product.RealRate;
        }

        /// <summary>De tasa anual a lo que gana en un mes (compuesto).</summary>
        public static double MonthlyRate(double annual) => Math.Pow(1 + Math.Max(-0.99, annual), 1.0 / 12) - 1;

        /// <summary>La meta, en dinero de hoy (0 si no tiene monto).</summary>
        public static decimal TargetToday(World world, Character character, SavingsGoal goal) =>
            PayrollCalculator.ToToday(goal.Target, PriceIndex(world, character));

        /// <summary>Cuánto sería la meta de ese tipo si la abres hoy, en dinero de los paquetes (0 = sin monto).</summary>
        public static decimal TargetFor(World world, Character character, SavingsGoalKindDefinition kind)
        {
            if (kind.Salaries > 0)
            {
                decimal net = character.LastPayslip?.Net ?? 0;
                double index = PriceIndex(world, character);
                return net <= 0 ? 0 : Math.Round(net * (decimal)kind.Salaries / (decimal)index, MidpointRounding.AwayFromZero);
            }

            return kind.Amount;
        }

        /// <summary>Abre una meta para ahorrar, guardada en ese producto (y en el depósito, a ese plazo).</summary>
        public static Refusal Open(World world, ContentDatabase content, Character character, string kindId, string productId, int termDays, out SavingsGoal? goal) =>
            Open(world, content, character, kindId, productId, termDays, null, out goal);

        /// <summary>
        /// Abre una meta con un monto propio en dinero de hoy (el pie que te falta para la casa que
        /// elegiste, D7b-1c2) en vez del monto de su tipo.
        /// </summary>
        public static Refusal Open(World world, ContentDatabase content, Character character, string kindId, string productId, int termDays, decimal? targetToday, out SavingsGoal? goal)
        {
            goal = null;
            SavingsDefinition? savings = For(content, character);
            BankAccount? account = character.Account;
            if (account == null)
            {
                return Refusal.NoAccount;
            }

            SavingsGoalKindDefinition? kind = savings?.Goal(kindId);
            SavingsProductDefinition? product = savings?.Product(productId);
            if (kind == null || product == null || (product.Kind == SavingsProductDefinition.Deposit && !product.TermsDays.Contains(termDays)))
            {
                return Refusal.NotOffered;
            }

            if (account.Goals.Any(g => g.KindId == kindId))
            {
                return Refusal.AlreadyHas;
            }

            decimal target = targetToday.HasValue
                ? Math.Round(targetToday.Value / (decimal)PriceIndex(world, character), MidpointRounding.AwayFromZero)
                : TargetFor(world, character, kind);
            goal = new SavingsGoal(account.NextGoalId, kindId, target, productId)
            {
                TermDays = product.Kind == SavingsProductDefinition.Deposit ? termDays : 0,
            };
            account.NextGoalId++;
            account.AddGoal(goal);
            return Refusal.None;
        }

        /// <summary>
        /// Guarda plata de tu saldo en una meta. En un depósito a plazo solo se puede cuando no hay
        /// uno corriendo: guardar lo abre, con la tasa de hoy fija hasta que vence.
        /// </summary>
        public static Refusal Deposit(World world, ContentDatabase content, Character character, int goalId, decimal amount)
        {
            SavingsGoal? goal = character.Account?.Goals.FirstOrDefault(g => g.Id == goalId);
            SavingsProductDefinition? product = goal == null ? null : For(content, character)?.Product(goal.ProductId);
            if (goal == null || product == null)
            {
                return Refusal.NotOffered;
            }

            if (amount <= 0 || amount > character.Money)
            {
                return Refusal.NoMoney;
            }

            if (product.Kind == SavingsProductDefinition.Deposit)
            {
                if (goal.Maturity.HasValue)
                {
                    return Refusal.Locked;
                }

                StartDeposit(world, character, goal, product);
            }

            character.Move(world.Date, DepositMovement, -amount, goal.KindId);
            goal.Balance += amount;
            CheckMet(world, content, character, goal);
            return Refusal.None;
        }

        /// <summary>
        /// Saca plata de una meta a tu saldo. De la cuenta y del fondo sale al tiro; del depósito a
        /// plazo no se puede antes de que venza: queda pedido y te llega ese día (Refusal.Locked).
        /// </summary>
        public static Refusal Withdraw(World world, ContentDatabase content, Character character, int goalId, decimal amount)
        {
            SavingsGoal? goal = character.Account?.Goals.FirstOrDefault(g => g.Id == goalId);
            SavingsProductDefinition? product = goal == null ? null : For(content, character)?.Product(goal.ProductId);
            if (goal == null || product == null)
            {
                return Refusal.NotOffered;
            }

            if (goal.Balance <= 0)
            {
                return Refusal.Empty;
            }

            if (product.Kind == SavingsProductDefinition.Deposit && goal.Maturity.HasValue && goal.Maturity.Value > world.Date)
            {
                goal.WithdrawAtMaturity = true;
                return Refusal.Locked;
            }

            decimal taken = Math.Min(goal.Balance, amount <= 0 ? goal.Balance : amount);
            goal.Balance -= taken;
            if (goal.Balance <= 0)
            {
                goal.Balance = 0;
                goal.Maturity = null;
                goal.WithdrawAtMaturity = false;
            }

            character.Move(world.Date, WithdrawMovement, taken, goal.KindId);
            return Refusal.None;
        }

        /// <summary>Cierra una meta vacía (si tiene plata, primero hay que sacarla).</summary>
        public static Refusal Close(Character character, int goalId)
        {
            SavingsGoal? goal = character.Account?.Goals.FirstOrDefault(g => g.Id == goalId);
            if (goal == null)
            {
                return Refusal.NotOffered;
            }

            if (goal.Balance > 0)
            {
                return Refusal.Locked;
            }

            character.Account!.RemoveGoal(goal);
            return Refusal.None;
        }

        /// <summary>Eliges qué parte del sueldo se aparta apenas llega (una de "apartar").</summary>
        public static Refusal SetAside(ContentDatabase content, Character character, double rate)
        {
            SavingsDefinition? savings = For(content, character);
            if (character.Account == null)
            {
                return Refusal.NoAccount;
            }

            if (savings == null || !savings.AsideRates.Any(r => Math.Abs(r - rate) < 1e-9))
            {
                return Refusal.NotOffered;
            }

            character.Account.AsideRate = rate;
            return Refusal.None;
        }

        /// <summary>
        /// Cada semana: los depósitos a plazo que vencen se pagan (si pediste sacarlos) o se renuevan
        /// solos con la tasa de ese día. El primero de cada mes, además, cada meta gana lo de su
        /// producto y se aparta lo que elegiste del sueldo que acaba de llegar.
        /// </summary>
        public static void Week(World world, ContentDatabase content, Character character, GameRandom random)
        {
            BankAccount? account = character.Account;
            SavingsDefinition? savings = For(content, character);
            if (account == null || savings == null)
            {
                return;
            }

            if (world.Date.IsFirstWeekOfMonth)
            {
                foreach (SavingsGoal goal in account.Goals)
                {
                    SavingsProductDefinition? product = savings.Product(goal.ProductId);
                    if (product == null || goal.Balance <= 0)
                    {
                        continue;
                    }

                    double annual = product.Kind == SavingsProductDefinition.Deposit && goal.Maturity.HasValue
                        ? goal.FixedRate
                        : AnnualRate(world, character, product) + (product.Kind == SavingsProductDefinition.Fund ? ((random.NextDouble() * 2) - 1) * product.AnnualSwing : 0);
                    decimal earned = Math.Round(goal.Balance * (decimal)MonthlyRate(annual), MidpointRounding.AwayFromZero);
                    goal.Balance = Math.Max(0, goal.Balance + earned);
                    CheckMet(world, content, character, goal);
                }

                SetAsideFromSalary(world, content, character, savings);
            }

            foreach (SavingsGoal goal in account.Goals.Where(g => g.Maturity.HasValue && g.Maturity.Value <= world.Date).ToList())
            {
                if (goal.WithdrawAtMaturity)
                {
                    decimal paid = goal.Balance;
                    goal.Balance = 0;
                    goal.Maturity = null;
                    goal.WithdrawAtMaturity = false;
                    character.Move(world.Date, MaturityMovement, paid, goal.KindId);
                    if (savings.DepositPaidJournal != null && character.Id == world.PlayerId)
                    {
                        world.WriteJournal(character.Id, savings.DepositPaidJournal);
                    }
                }
                else
                {
                    StartDeposit(world, character, goal, savings.Product(goal.ProductId)!);
                }
            }
        }

        /// <summary>
        /// Una recesión o una crisis ("golpe_fondos" de la fase): los fondos de renta fija de quienes
        /// viven en el país bajan su "parte_golpe" de ese golpe.
        /// </summary>
        public static void Shock(World world, SavingsDefinition? savings, string countryId, double shock)
        {
            if (savings == null || shock == 0)
            {
                return;
            }

            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Account != null && c.Residence?.CountryId == countryId))
            {
                foreach (SavingsGoal goal in character.Account!.Goals)
                {
                    SavingsProductDefinition? product = savings.Product(goal.ProductId);
                    if (product?.Kind == SavingsProductDefinition.Fund && goal.Balance > 0)
                    {
                        goal.Balance = Math.Max(0, Math.Round(goal.Balance * (decimal)(1 + (shock * product.ShockShare)), MidpointRounding.AwayFromZero));
                    }
                }
            }
        }

        /// <summary>
        /// Cuánto tendrías en un año guardando ese monto cada mes en ese producto, con las tasas de
        /// hoy (para comparar los productos lado a lado).
        /// </summary>
        public static decimal InAYear(World world, Character character, SavingsProductDefinition product, decimal monthly)
        {
            double rate = MonthlyRate(AnnualRate(world, character, product));
            decimal total = 0;
            for (int month = 0; month < 12; month++)
            {
                total = (total * (decimal)(1 + rate)) + monthly;
            }

            return Math.Round(total, MidpointRounding.AwayFromZero);
        }

        /// <summary>Lo que se aparta este mes del sueldo que llegó, si alcanza (si no, ese mes no se aparta).</summary>
        public static decimal AsideAmount(World world, Character character)
        {
            BankAccount? account = character.Account;
            if (account == null || account.AsideRate <= 0)
            {
                return 0;
            }

            decimal salary = account.Movements
                .Where(m => m.Date == world.Date && m.Id == PayrollSystem.SalaryMovement)
                .Sum(m => m.Amount);
            return Math.Round(salary * (decimal)account.AsideRate, MidpointRounding.AwayFromZero);
        }

        private static void SetAsideFromSalary(World world, ContentDatabase content, Character character, SavingsDefinition savings)
        {
            decimal amount = AsideAmount(world, character);
            if (amount <= 0 || character.Money - amount < 0)
            {
                return;
            }

            SavingsGoal? goal = AsideGoal(content, character);
            if (goal == null)
            {
                SavingsGoalKindDefinition? kind = savings.Goal(savings.AsideGoal);
                if (kind == null || Open(world, content, character, kind.Id, kind.Product, 0, out goal) != Refusal.None)
                {
                    return;
                }
            }

            character.Move(world.Date, AsideMovement, -amount, goal!.KindId);
            goal.Balance += amount;
            CheckMet(world, content, character, goal);
        }

        /// <summary>Adónde va lo apartado: la primera meta sin cumplir que no sea un depósito a plazo (o la primera de esas).</summary>
        public static SavingsGoal? AsideGoal(ContentDatabase content, Character character)
        {
            SavingsDefinition? savings = For(content, character);
            var open = character.Account?.Goals
                .Where(g => savings?.Product(g.ProductId)?.Kind != SavingsProductDefinition.Deposit)
                .ToList();
            return open?.FirstOrDefault(g => !g.Met) ?? open?.FirstOrDefault();
        }

        private static void StartDeposit(World world, Character character, SavingsGoal goal, SavingsProductDefinition product)
        {
            int days = goal.TermDays > 0 ? goal.TermDays : product.TermsDays.FirstOrDefault();
            goal.TermDays = days;
            goal.Maturity = world.Date.AddWeeks(TermWeeks(days));
            goal.FixedRate = AnnualRate(world, character, product);
        }

        private static void CheckMet(World world, ContentDatabase content, Character character, SavingsGoal goal)
        {
            if (goal.Met || goal.Target <= 0 || goal.Balance < TargetToday(world, character, goal))
            {
                return;
            }

            goal.Met = true;
            string? journal = For(content, character)?.GoalMetJournal;
            if (journal != null && character.Id == world.PlayerId)
            {
                world.WriteJournal(character.Id, journal);
            }
        }

        private static double PriceIndex(World world, Character character) =>
            character.Residence == null ? 1 : world.EconomyOf(character.Residence.CountryId)?.PriceIndex ?? 1;
    }
}

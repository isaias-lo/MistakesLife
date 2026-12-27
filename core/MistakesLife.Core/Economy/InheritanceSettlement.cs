using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La herencia, con las reglas del país donde vivía quien murió ("economia.herencia"):
    /// - Los bienes son su dinero, lo ahorrado en el banco y lo ahorrado para la pensión; las deudas que no
    ///   se extinguen al morir se restan.
    /// - Heredan los hijos vivos y la pareja (que recibe "porciones_pareja" partes de
    ///   un hijo). Sin hijos ni pareja, heredan los padres vivos. Sin nadie, lo
    ///   recibe el Estado (se pierde).
    /// - Si las deudas son más que los bienes: con beneficio de inventario, nadie
    ///   hereda ni paga; sin él, cada heredero paga su parte de lo que falta.
    /// - Si el país pide un trámite ("posesion_efectiva"), lo heredado queda pendiente
    ///   (Character.PendingInheritance) hasta que un evento lo entregue.
    /// </summary>
    public static class InheritanceSettlement
    {
        public const string ReceivedJournal = "diario.herencia.recibida";
        public const string DebtsJournal = "diario.herencia.deudas";
        public const string PendingJournal = "diario.herencia.pendiente";

        /// <summary>Te tocó una herencia siendo menor: la guarda quien te cría hasta que cumplas 18.</summary>
        public const string HeldJournal = "diario.herencia.hasta_los_18";

        /// <summary>Cumpliste 18 y te entregaron lo que heredaste de chico.</summary>
        public const string AdultJournal = "diario.herencia.mayor_de_edad";

        /// <summary>Quien murió te eligió en su testamento.</summary>
        public const string WillJournal = "diario.herencia.testamento";

        /// <summary>Las deudas eran más que los bienes: no heredaste nada (ni pagas).</summary>
        public const string EmptyJournal = "diario.herencia.sin_bienes";

        /// <summary>Marca de quien nadie juega: es dueño de la casa donde vive (lo supo al morir su pareja).</summary>
        public const string OwnsHomeFlag = "herencia.casa_propia";

        /// <summary>Marca de quien nadie juega: arrienda o vive en casa ajena (lo supo al morir su pareja).</summary>
        public const string RentsHomeFlag = "herencia.sin_casa_propia";

        /// <summary>Desde esta edad se recibe lo heredado (antes lo administra quien te cría).</summary>
        public const int AdultAge = 18;

        /// <summary>Reparte lo que dejó alguien que acaba de morir (antes de que termine su pareja).</summary>
        public static void Settle(World world, ContentDatabase content, Character deceased)
        {
            if (deceased.Residence == null)
            {
                return;
            }

            EconomyDefinition? rules = content.GetCountry(deceased.Residence.CountryId).Economy;
            CountryEconomy? economy = world.EconomyOf(deceased.Residence.CountryId);
            double priceIndex = economy?.PriceIndex ?? 1;
            decimal debts = 0;
            foreach (Debt debt in deceased.Debts.ToList())
            {
                DebtTypeDefinition? type = rules?.Debts?.Type(debt.TypeId);
                if (type == null || !type.EndsAtDeath)
                {
                    debts += debt.Balance;
                }

                deceased.RemoveDebt(debt);
            }

            // Las deudas pasan a la herencia, pero el expediente cerrado tiene que saber que murió
            // con ellas (sello "sin deudas al final", D15-5f).
            if (debts > 0)
            {
                deceased.SetFlag(Life.SealRules.DiedInDebtFlag);
            }

            // Lo ahorrado en el banco (D6-3c) también se hereda: el banco lo entrega a los herederos.
            decimal saved = 0;
            if (deceased.Account != null)
            {
                foreach (SavingsGoal goal in deceased.Account.Goals.ToList())
                {
                    saved += goal.Balance;
                    deceased.Account.RemoveGoal(goal);
                }

                deceased.Account.AsideRate = 0;
            }

            InheritanceDefinition? inheritance = rules?.Inheritance;
            decimal cash = deceased.Money + saved;
            decimal fund = PayrollCalculator.ToToday(deceased.PensionFund, priceIndex);
            decimal home = inheritance == null ? 0 : HomeShare(world, content, deceased, inheritance);
            if (inheritance != null && deceased.InheritedHomeShare > 0)
            {
                // Su parte de una casa heredada que no quiso vender (F2c-3) también se hereda.
                home += PayrollCalculator.ToToday(deceased.InheritedHomeShare, priceIndex);
                deceased.InheritedHomeShare = 0;
            }

            decimal estate = cash + fund + home - debts;
            deceased.Money = 0;
            deceased.PensionFund = 0;
            deceased.Delinquent = false;
            if (inheritance == null || estate == 0)
            {
                return;
            }

            List<KeyValuePair<Character, double>> heirs = Heirs(world, deceased, inheritance);
            double totalShares = heirs.Sum(h => h.Value);
            if (totalShares <= 0 && deceased.Will?.HasFreeChoice != true)
            {
                // Sin herederos ni testamento, lo recibe el Estado. Con testamento, todo va a quien eligió (idea 23).
                return;
            }

            // Testamento (herencia F2c): quien lo deja le da la libre disposición (y en Chile las mejoras)
            // al hijo o nieto que más quiere. Solo cambia algo si hay más de un hijo o nieto para elegir.
            // El jugador decide el suyo (idea 18): a quién, también fuera de la familia o a una fundación (idea 23).
            List<Character> descendants = heirs.Select(h => h.Key).Where(h => IsDescendant(world, deceased, h)).ToList();
            Will? will = deceased.Will;
            Character? chosen = null;
            if (will == null)
            {
                GameRandom random = new GameRandom(world.Seed ^ GameRandom.StableHash("herencia.testamento." + deceased.Id));
                bool drew = inheritance.WillShare > 0 && random.Chance(inheritance.WillShare);
                chosen = drew && estate > 0 && descendants.Count > 1 && inheritance.WillPortion > 0
                    ? descendants.OrderByDescending(d => Liking(world, deceased, d)).ThenBy(d => d.Id).First()
                    : null;
                will = !drew ? null : new Will(world.Date, string.Empty)
                {
                    FreeToId = chosen?.Id,
                    BettermentToId = inheritance.Betterment > 0 ? chosen?.Id : null,
                };
            }
            else if (will.FreeToId is int freeId && world.TryGetCharacter(freeId, out Character? freeTo) && freeTo.IsAlive)
            {
                chosen = freeTo;
            }
            else if (will.BettermentToId is int betterId && world.TryGetCharacter(betterId, out Character? betterTo) && betterTo.IsAlive)
            {
                chosen = betterTo;
            }

            bool hadWill = will != null;

            // El recuerdo de la familia (idea 13): sus cosas se quedan con el hijo o nieto que más quería, haya o no
            // testamento y aunque las deudas se coman la plata.
            Character? keepsakeHeir = descendants.Count == 0 ? null
                : descendants.OrderByDescending(d => Liking(world, deceased, d)).ThenBy(d => d.Id).First();

            bool limited = estate < 0 && inheritance.LimitedToEstate;
            WillDistribution distribution = WillRules.Distribute(world, deceased, inheritance, estate, heirs, will);
            var shares = new Dictionary<int, decimal>();
            foreach (KeyValuePair<Character, double> heir in heirs)
            {
                shares[heir.Key.Id] = limited ? 0 : distribution.Of(heir.Key.Id);
            }

            // Quien eligió el testamento sin ser heredero por ley (una amistad, la pareja sin vivir juntos: idea 23)
            // recibe su parte directo; lo de una fundación sale de la familia.
            List<int> outsiders = distribution.People.Keys.Where(id => !shares.ContainsKey(id)).ToList();
            foreach (int id in outsiders)
            {
                shares[id] = limited ? 0 : distribution.People[id];
            }

            void Note(InheritanceRecord record, Character heir, decimal share)
            {
                record.Cash = cash;
                record.PensionFund = fund;
                record.Home = home;
                record.Debts = debts;
                record.HadWill = hadWill;
                record.ChosenId = chosen?.Id;
                record.Will = deceased.Will?.Copy();
                record.FoundationShare = limited ? 0 : distribution.ToFoundation;
                record.Heirs = heirs.Count;
                record.ByRepresentation = IsDescendant(world, deceased, heir) && !IsChild(deceased, heir);
                record.YourShare = share;
                record.PriceIndex = priceIndex;
                foreach (KeyValuePair<int, decimal> other in shares)
                {
                    record.Shares[other.Key] = other.Value;
                }
            }

            foreach (int id in outsiders)
            {
                decimal share = shares[id];
                if (share <= 0 || !world.TryGetCharacter(id, out Character? outsider))
                {
                    continue;
                }

                // Un nieto con su papá vivo, una amistad: no hereda por ley pero el testamento lo eligió. Le queda su
                // ficha si es el jugador y, si es menor de edad, también lo administra quien lo cría hasta los 18.
                InheritanceRecord? record = RecordFor(world, deceased, outsider);
                if (record != null)
                {
                    Note(record, outsider, share);
                }

                if (outsider.Id == world.Player.Id)
                {
                    world.WriteJournal(outsider.Id, WillJournal);
                }

                if (outsider.AgeInYears(world.Date) < AdultAge)
                {
                    outsider.HeldInheritance += share / (decimal)(priceIndex > 0 ? priceIndex : 1);
                    if (record != null)
                    {
                        record.HeldUntilAdult = true;
                    }

                    world.WriteJournal(outsider.Id, HeldJournal);
                    continue;
                }

                outsider.Move(world.Date, "movimiento.herencia", share);
            }

            foreach (KeyValuePair<Character, double> heir in heirs)
            {
                decimal share = shares[heir.Key.Id];
                InheritanceRecord? record = RecordFor(world, deceased, heir.Key);
                if (record != null)
                {
                    Note(record, heir.Key, share);
                    record.Keepsake = KeepsakeRules.For(world, deceased, heir.Key, keepsakeHeir);
                }

                if (limited)
                {
                    // Con beneficio de inventario las deudas se pagan solo hasta lo que había: nadie hereda ni paga.
                    if (heir.Key.Id == world.Player.Id)
                    {
                        world.WriteJournal(heir.Key.Id, EmptyJournal);
                    }

                    continue;
                }

                // También a tus hijos cuando mueres tú (uno sigue la vida): así quien quedó fuera le puede escribir (boceto D).
                if ((heir.Key.Id == world.Player.Id || record != null) && (heir.Key == chosen || will?.BettermentToId == heir.Key.Id) && share > 0)
                {
                    world.WriteJournal(heir.Key.Id, WillJournal);
                }

                decimal packMoney = share / (decimal)(priceIndex > 0 ? priceIndex : 1);
                if (share > 0 && heir.Key.AgeInYears(world.Date) < AdultAge)
                {
                    // Siendo menor de edad, lo hereda igual pero lo administra quien lo cría hasta que cumpla 18
                    // (patria potestad: Código Civil de Chile art. 250, CCyC de Argentina art. 685).
                    heir.Key.HeldInheritance += packMoney;
                    if (record != null)
                    {
                        record.HeldUntilAdult = true;
                    }

                    world.WriteJournal(heir.Key.Id, HeldJournal);
                    continue;
                }

                // La casa en comunidad (herencia F2c-3): con más herederos, la parte de la casa no es plata todavía.
                // Se decide en la notaría con los demás (no venderla, venderla o vender tu parte): mientras, queda
                // aparte (Character.InheritedHomeShare) y el resto se entrega como siempre.
                decimal assets = cash + fund + home;
                if (share > 0 && home > 0 && assets > 0 && heir.Key.Id == world.Player.Id
                    && heirs.Any(h => h.Key != heir.Key && h.Key.AgeInYears(world.Date) >= AdultAge))
                {
                    // Primero la proporción: multiplicar dos montos grandes se sale de lo que cabe en un número (precios de Argentina).
                    decimal homePart = Math.Round(share * (home / assets), MidpointRounding.AwayFromZero);
                    heir.Key.InheritedHomeShare += homePart / (decimal)(priceIndex > 0 ? priceIndex : 1);
                    heir.Key.SetFlag(InheritedHomeRules.PendingFlag);
                    if (record != null)
                    {
                        record.HomeShare = homePart;
                    }

                    share -= homePart;
                    packMoney = share / (decimal)(priceIndex > 0 ? priceIndex : 1);
                    if (share <= 0)
                    {
                        continue;
                    }
                }

                if (share > 0 && inheritance.NeedsProceedings)
                {
                    // Queda pendiente (en dinero de los paquetes, así no pierde valor) hasta el trámite.
                    heir.Key.PendingInheritance += packMoney;
                    if (record != null)
                    {
                        record.Pending = true;
                    }

                    world.WriteJournal(heir.Key.Id, PendingJournal);
                    continue;
                }

                heir.Key.Move(world.Date, "movimiento.herencia", share);
                world.WriteJournal(heir.Key.Id, share >= 0 ? ReceivedJournal : DebtsJournal);
            }
        }

        /// <summary>
        /// Entrega lo heredado siendo menor de edad a quien ya cumplió 18 (en pesos de hoy). Devuelve
        /// cuánto le entregó (0 si no tenía nada guardado o todavía no cumple 18).
        /// </summary>
        public static decimal ReleaseHeld(World world, Character heir)
        {
            if (heir.HeldInheritance <= 0 || heir.AgeInYears(world.Date) < AdultAge)
            {
                return 0;
            }

            double priceIndex = heir.Residence == null ? 1 : world.EconomyOf(heir.Residence.CountryId)?.PriceIndex ?? 1;
            decimal amount = PayrollCalculator.ToToday(heir.HeldInheritance, priceIndex);
            heir.HeldInheritance = 0;
            heir.Move(world.Date, "movimiento.herencia", amount);
            world.WriteJournal(heir.Id, AdultJournal);
            return amount;
        }

        /// <summary>
        /// Lo que valía la parte de la casa de quien murió, en pesos de hoy. Si la compró en el juego, lo que vale
        /// hoy. Si es alguien que nadie juega, es dueño de la casa de las familias de su comuna con la
        /// probabilidad de su edad ("casa_propia"); su pareja, si viven juntos, queda sabiendo si la casa es
        /// suya para cuando le toque a ella. Con pareja, la mitad de la casa ya es de la pareja (sociedad
        /// conyugal en Chile, gananciales en Argentina): a la herencia entra la otra mitad.
        /// </summary>
        public static decimal HomeShare(World world, ContentDatabase content, Character deceased, InheritanceDefinition inheritance)
        {
            Character? partner = Life.CoupleRules.LivesWithPartner(world, deceased) && world.TryGetCharacter(deceased.PartnerId!.Value, out Character? p) ? p : null;
            decimal value;
            if (deceased.Home != null)
            {
                value = HomeValueRules.Money(world, content, deceased);
            }
            else if (deceased.Id == world.Player.Id || partner?.Id == world.Player.Id || partner?.Home != null || deceased.Lease != null)
            {
                // El jugador sin casa comprada no tiene casa; la pareja del jugador vive donde vive el jugador; la casa
                // comprada por su pareja es de ella; quien arrienda no deja casa.
                return 0;
            }
            else
            {
                bool owns;
                if (deceased.HasFlag(OwnsHomeFlag) || deceased.HasFlag(RentsHomeFlag))
                {
                    owns = deceased.HasFlag(OwnsHomeFlag);
                }
                else
                {
                    var random = new GameRandom(world.Seed ^ GameRandom.StableHash("herencia.casa." + deceased.Id));
                    owns = random.Chance(inheritance.HomeOwnershipAt(deceased.AgeInYears(world.Date)));
                }

                partner?.SetFlag(owns ? OwnsHomeFlag : RentsHomeFlag);
                CommuneDefinition? commune = ListingRules.Commune(content, deceased, deceased.Residence!.CommuneId);
                string? type = commune?.FamilyHomeFor(deceased.HouseholdLevel);
                decimal? units = type == null ? null : commune!.SalePriceOf(type);
                if (!owns || units == null || PurchaseRules.Terms(content, deceased) == null)
                {
                    return 0;
                }

                value = Math.Round(units.Value * PurchaseRules.UnitValue(world, content, deceased), 0, MidpointRounding.AwayFromZero);
            }

            return partner == null ? value : Math.Round(value / 2, 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Los herederos y cuántas partes recibe cada uno.</summary>
        public static List<KeyValuePair<Character, double>> Heirs(World world, Character deceased, InheritanceDefinition rules)
        {
            var heirs = new List<KeyValuePair<Character, double>>();
            foreach (Character child in world.ChildrenOf(deceased.Id).OrderBy(c => c.Id))
            {
                if (child.IsAlive)
                {
                    heirs.Add(new KeyValuePair<Character, double>(child, 1));
                    continue;
                }

                // Derecho de representación (CC Chile art. 984, CCyC Argentina art. 2427): los hijos de un hijo que
                // murió antes se reparten la parte que le habría tocado a él.
                List<Character> grandchildren = world.ChildrenOf(child.Id).Where(c => c.IsAlive).OrderBy(c => c.Id).ToList();
                foreach (Character grandchild in grandchildren)
                {
                    heirs.Add(new KeyValuePair<Character, double>(grandchild, 1.0 / grandchildren.Count));
                }
            }

            // Hereda la pareja con quien vivía (no alguien con quien solo salía o pololeaba).
            if (Life.CoupleRules.LivesWithPartner(world, deceased) && world.TryGetCharacter(deceased.PartnerId!.Value, out Character? partner))
            {
                heirs.Add(new KeyValuePair<Character, double>(partner, heirs.Count == 0 ? 1 : rules.PartnerShares));
            }

            if (heirs.Count == 0)
            {
                foreach (int? parentId in new[] { deceased.MotherId, deceased.FatherId })
                {
                    if (parentId.HasValue && world.TryGetCharacter(parentId.Value, out Character? parent) && parent.IsAlive)
                    {
                        heirs.Add(new KeyValuePair<Character, double>(parent, 1));
                    }
                }
            }

            return heirs;
        }

        private static InheritanceRecord? RecordFor(World world, Character deceased, Character heir)
        {
            // Se anota para el jugador y, si muere el jugador, para sus hijos (uno de ellos sigue la vida).
            if (heir.Id != world.Player.Id && !(deceased.Id == world.Player.Id && IsDescendant(world, deceased, heir)))
            {
                return null;
            }

            var record = new InheritanceRecord(deceased.Id, world.Date);
            heir.Inheritances.Add(record);
            return record;
        }

        private static bool IsChild(Character parent, Character child) =>
            child.MotherId == parent.Id || child.FatherId == parent.Id;

        /// <summary>Si es hijo o nieto de quien murió.</summary>
        internal static bool IsDescendant(World world, Character deceased, Character heir)
        {
            if (IsChild(deceased, heir))
            {
                return true;
            }

            foreach (int? parentId in new[] { heir.MotherId, heir.FatherId })
            {
                if (parentId.HasValue && world.TryGetCharacter(parentId.Value, out Character? parent) && IsChild(deceased, parent))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Cuánto quiere quien murió a esa persona: cariño menos rencor.</summary>
        internal static int Liking(World world, Character deceased, Character heir)
        {
            Characters.Relationship feelings = Life.RelationshipRules.Feelings(world, deceased, heir);
            return feelings.Affection - feelings.Resentment;
        }
    }
}

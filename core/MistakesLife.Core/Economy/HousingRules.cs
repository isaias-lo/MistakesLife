using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Reglas del arriendo: firmar un contrato con el precio de la comuna, dejar la
    /// garantía, renovarlo, irse (y recuperar la garantía) y pagar cada mes con su
    /// reajuste. Todo lo decide el jugador en los eventos; aquí solo se aplica.
    /// </summary>
    public static class HousingRules
    {
        /// <summary>Marca de quien vive fuera de la casa de su familia (la usan los gastos y los eventos).</summary>
        public const string LivesOnOwnFlag = "vive_independiente";

        /// <summary>Las reglas de arriendo del país donde vive, o null si ahí no se arrienda.</summary>
        public static HousingDefinition? RulesFor(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).Economy?.Housing;

        /// <summary>
        /// La forma de una vivienda (la genérica a la que se parece: "vivienda.departamento" para un
        /// depto de 2 dormitorios); la misma si es genérica o si el país no la conoce.
        /// </summary>
        public static string FormOf(ContentDatabase content, Character character, string typeId) =>
            RulesFor(content, character)?.Type(typeId)?.FormId ?? typeId;

        /// <summary>Arriendo típico de un contrato nuevo de ese tipo en la comuna donde vive, en dinero de los paquetes.</summary>
        public static decimal MarketRent(ContentDatabase content, Character character, string typeId)
        {
            if (character.Residence == null)
            {
                throw new ScriptException($"arriendo('{typeId}'): el personaje no vive en ninguna parte.");
            }

            string communeId = character.Residence.CommuneId;
            CommuneDefinition commune = content.GetCountry(character.Residence.CountryId).Cities
                .SelectMany(c => c.Communes)
                .FirstOrDefault(c => c.Id == communeId)
                ?? throw new ScriptException($"arriendo('{typeId}'): la comuna {communeId} no existe.");
            return commune.RentOf(typeId) ?? throw new ScriptException($"arriendo('{typeId}'): la comuna {communeId} no tiene ese tipo de vivienda.");
        }

        /// <summary>
        /// Firma un contrato nuevo en la comuna donde vive: deja un contrato anterior
        /// (y recupera su garantía), paga la garantía del nuevo y queda viviendo por su cuenta.
        /// </summary>
        public static Lease Sign(World world, ContentDatabase content, Character character, string typeId)
        {
            HousingDefinition rules = RulesFor(content, character)
                ?? throw new ScriptException($"jugador.arrendar('{typeId}'): en su país no se arrienda (falta economia.vivienda).");
            if (rules.Type(typeId) == null)
            {
                throw new ScriptException($"jugador.arrendar('{typeId}'): ese tipo de vivienda no existe en su país.");
            }

            decimal baseRent = MarketRent(content, character, typeId);
            double priceIndex = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            Leave(world.Date, character);
            decimal deposit = PayrollCalculator.ToToday(baseRent, priceIndex) * rules.DepositMonths;
            character.Move(world.Date, "movimiento.garantia", -deposit, typeId);
            character.Lease = new Lease(typeId, character.Residence.CommuneId, baseRent, priceIndex, rules.TermMonths, deposit);
            character.SetFlag(LivesOnOwnFlag);
            LeaveOwnHome(character);
            NeighborRules.MoveIn(world, content, character);
            return character.Lease;
        }

        /// <summary>
        /// Contrato que ya tenía alguien que el jugador no vivió de cerca (vida_previa
        /// en el legado): al precio de hoy de su comuna, sin cobrar garantía.
        /// </summary>
        public static Lease AssumeLease(World world, ContentDatabase content, Character character, string typeId)
        {
            HousingDefinition rules = RulesFor(content, character)
                ?? throw new ScriptException($"vida_previa: en su país no se arrienda (falta economia.vivienda).");
            decimal baseRent = MarketRent(content, character, typeId);
            double priceIndex = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            character.Lease = new Lease(typeId, character.Residence.CommuneId, baseRent, priceIndex, rules.TermMonths, 0);
            character.SetFlag(LivesOnOwnFlag);
            NeighborRules.MoveIn(world, content, character);
            return character.Lease;
        }

        /// <summary>
        /// Si arrienda otra vivienda mientras tiene su casa propia, deja de vivir en ella (sigue siendo
        /// suya y paga sus gastos comunes y su dividendo, D7b-2a-3).
        /// </summary>
        public static void LeaveOwnHome(Character character)
        {
            if (character.Home != null)
            {
                character.Home.LivesThere = false;
                character.Home.MoveDate = null;
            }
        }

        /// <summary>Renueva el contrato por otro plazo, con el mismo arriendo (sigue reajustándose).</summary>
        public static void Renew(Character character, HousingDefinition rules)
        {
            if (character.Lease == null)
            {
                throw new ScriptException("jugador.renovar_arriendo(): no tiene contrato de arriendo (revisa jugador.vivienda).");
            }

            character.Lease.MonthsLeft = rules.TermMonths;
        }

        /// <summary>Deja el arriendo: recupera la garantía y ya no vive por su cuenta.</summary>
        public static void Leave(GameDate date, Character character)
        {
            if (character.Lease == null)
            {
                return;
            }

            character.Move(date, "movimiento.devolucion_garantia", character.Lease.Deposit, character.Lease.TypeId);
            character.Lease = null;
            character.ClearFlag(LivesOnOwnFlag);
        }

        /// <summary>
        /// El arriendo de este mes: reajusta con la inflación cuando toca, descuenta
        /// un mes del contrato y devuelve lo que se paga (a precios de hoy).
        /// </summary>
        /// <summary>Con quiénes comparte el arriendo (D7a-2): los que siguen vivos y no son su pareja.</summary>
        public static IReadOnlyList<Character> Roommates(Worlds.World world, Character character)
        {
            var roommates = new List<Character>();
            if (character.Lease == null)
            {
                return roommates;
            }

            foreach (int id in character.Lease.RoommateIds)
            {
                if (id != character.PartnerId && world.TryGetCharacter(id, out Character? roommate) && roommate.IsAlive)
                {
                    roommates.Add(roommate);
                }
            }

            return roommates;
        }

        /// <summary>Si esa persona vive con él como roomie.</summary>
        public static bool IsRoommate(Worlds.World world, Character character, int personId) =>
            Roommates(world, character).Any(r => r.Id == personId);

        public static decimal MonthlyRent(ContentDatabase content, Character character, HousingDefinition rules, double priceIndex)
        {
            Lease lease = character.Lease!;
            if (lease.BaseRent == 0)
            {
                // Contrato de un guardado viejo: toma el precio de la comuna de hoy.
                lease.BaseRent = MarketRent(content, character, lease.TypeId);
                lease.AdjustedPriceIndex = priceIndex;
            }
            else if (++lease.MonthsSinceAdjustment >= rules.AdjustEveryMonths)
            {
                lease.AdjustedPriceIndex = priceIndex;
                lease.MonthsSinceAdjustment = 0;
            }

            if (lease.MonthsLeft > 0)
            {
                lease.MonthsLeft--;
            }

            return lease.MonthlyRent;
        }
    }
}

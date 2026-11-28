using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de sistemas, después de las deudas (D6-2a): al empezar cada mes, el banco le pone nota a
    /// cómo paga cada persona con cuenta. Ver <see cref="CreditScoreRules"/>.
    /// </summary>
    public sealed class CreditScoreSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.puntaje";

        private readonly ContentDatabase _content;

        public CreditScoreSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            if (!context.Date.IsFirstWeekOfMonth)
            {
                return;
            }

            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Account != null && c.Residence != null).OrderBy(c => c.Id))
            {
                CreditScoreDefinition? rules = _content.GetCountry(character.Residence!.CountryId).Economy?.Banks?.Score;
                if (rules != null)
                {
                    CreditScoreRules.Month(rules, character, character.Account!, context.Date);
                }
            }
        }
    }
}

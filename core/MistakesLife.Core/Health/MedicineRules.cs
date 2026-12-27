using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Los remedios con precio (D8-E1c, idea 29 aprobada por Isaias el 06-12-2026): después de la
    /// consulta, la receta se saca gratis en la farmacia del consultorio (si se atendió ahí y lo
    /// tienen) o se compra en la farmacia: bioequivalente, de marca o en la farmacia popular de la
    /// comuna. El bioequivalente sirve igual que el de marca; lo que cambia es el precio. El gasto
    /// queda en Tu dinero.
    /// </summary>
    public static class MedicineRules
    {
        /// <summary>El movimiento de la cartola al comprar un remedio.</summary>
        public const string BuyMovement = "movimiento.farmacia";

        /// <summary>
        /// Cuánta salud devuelve tomar el remedio (estimación: con el tratamiento la enfermedad pasa
        /// más rápido y duele menos; ver SOURCES.md del paquete de Chile).
        /// </summary>
        public const int HealthBack = 3;

        /// <summary>Las claves de texto que estas reglas usan desde el código.</summary>
        public static readonly string[] TextKeys = { BuyMovement, MedicalEntry.FromClinic };

        /// <summary>El remedio con precio de la receta en el país donde vive, o null.</summary>
        public static MedicineDefinition? Of(ContentDatabase content, Character character, MedicalEntry entry)
        {
            string? medicineId = content.Diagnosis(entry.DiagnosisId)?.Medicine;
            return medicineId == null || character.Residence == null ? null : content.Medicine(character.Residence.CountryId, medicineId);
        }

        /// <summary>Si la comuna donde vive tiene farmacia popular.</summary>
        public static bool HasPopularPharmacy(ContentDatabase content, Character character) =>
            character.Residence != null && content.CommuneHealth(character.Residence.CommuneId)?.PopularPharmacy == true;

        /// <summary>Las formas de comprarlo que tiene a mano (la farmacia popular solo si su comuna tiene una).</summary>
        public static IReadOnlyList<MedicineFormDefinition> Forms(ContentDatabase content, Character character, MedicineDefinition medicine) =>
            medicine.Forms.Where(f => f.Id != MedicineFormDefinition.Popular || HasPopularPharmacy(content, character)).ToList();

        /// <summary>El precio de hoy de la caja, con el índice de precios del país.</summary>
        public static decimal PriceToday(World world, Character character, MedicineFormDefinition form)
        {
            CountryEconomy? economy = character.Residence == null ? null : world.EconomyOf(character.Residence.CountryId);
            return economy == null ? form.Price : Math.Round(PayrollCalculator.ToToday(form.Price, economy.PriceIndex));
        }

        /// <summary>Si la receta todavía espera el remedio: se trata, tiene remedio con precio y no lo ha sacado.</summary>
        public static bool Waiting(ContentDatabase content, Character character, MedicalEntry entry) =>
            entry.State == MedicalEntry.Treated && entry.MedicineForm == null && Of(content, character, entry) != null;

        /// <summary>Si puede comprar la receta de esa forma ahora: la espera, la forma está a mano y le alcanza.</summary>
        public static bool CanBuy(World world, ContentDatabase content, Character character, MedicalEntry entry, string formId)
        {
            MedicineDefinition? medicine = Of(content, character, entry);
            MedicineFormDefinition? form = medicine == null ? null : Forms(content, character, medicine).FirstOrDefault(f => f.Id == formId);
            return form != null && Waiting(content, character, entry) && character.Money >= PriceToday(world, character, form);
        }

        /// <summary>Compra el remedio de la receta: lo paga hoy, queda en Tu dinero y le devuelve algo de salud.</summary>
        public static void Buy(World world, ContentDatabase content, Character character, MedicalEntry entry, string formId)
        {
            if (!CanBuy(world, content, character, entry, formId))
            {
                throw new InvalidOperationException($"No puede comprar el remedio de {entry.DiagnosisId} en {formId} ahora.");
            }

            MedicineDefinition medicine = Of(content, character, entry)!;
            decimal price = PriceToday(world, character, Forms(content, character, medicine).First(f => f.Id == formId));
            character.Move(world.Date, BuyMovement, -price, medicine.Id);
            entry.MedicineForm = formId;
            entry.MedicinePaid = price;
            using (character.Because(StatCause.Medicine))
            {
                character.Stats.Health += HealthBack;
            }
        }

        /// <summary>
        /// Saca gratis en la farmacia del consultorio el remedio de la última receta de ese
        /// diagnóstico, si el consultorio lo tiene (<c>jugador.retirar_remedio</c> en la opción del
        /// Cesfam). Si no lo tiene, la receta queda esperando y se compra en la farmacia.
        /// </summary>
        public static void FromClinic(ContentDatabase content, Character character, string diagnosisId)
        {
            MedicalEntry? entry = character.MedicalRecord.LastOrDefault(e => e.DiagnosisId == diagnosisId);
            MedicineDefinition? medicine = entry == null ? null : Of(content, character, entry);
            if (entry == null || medicine == null || !medicine.AtPublicClinic || !Waiting(content, character, entry))
            {
                return;
            }

            entry.MedicineForm = MedicalEntry.FromClinic;
            using (character.Because(StatCause.Medicine))
            {
                character.Stats.Health += HealthBack;
            }
        }
    }
}

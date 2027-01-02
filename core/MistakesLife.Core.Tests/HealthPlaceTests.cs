using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Dónde atenderse (D8-1b): los lugares de salud de Chile con sus médicos con nombre y precio,
    /// pedir hora con tu previsión, la consulta el día de la hora, el médico de cabecera y la salud
    /// de tu comuna con datos reales.
    /// </summary>
    public class HealthPlaceTests
    {
        private const string Cesfam = "lugar.salud.chile.cesfam";
        private const string Consulta = "lugar.salud.chile.consulta";

        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession Adult(int age)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            // Una semana con las tardes libres, para tener tiempo de ir al médico.
            session.World.Player.Routine = new Routine("libre");
            return session;
        }

        /// <summary>Avanza semana a semana eligiendo la primera opción hasta que llega un momento de salud.</summary>
        private static string? AdvanceUntilHealthMoment(LifeSession session, int weeks)
        {
            for (int i = 0; i < weeks; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId.StartsWith("evento.chile.salud.consulta.", System.StringComparison.Ordinal)
                        || pending.EventId.StartsWith("evento.chile.salud.cabecera.", System.StringComparison.Ordinal))
                    {
                        return pending.EventId;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            return null;
        }

        [Fact]
        public void LugaresDeChile_CesfamYConsulta_ConSusMedicosYPrecios()
        {
            HealthPlaceDefinition cesfam = Content.HealthPlaces.Single(p => p.Id == Cesfam);
            HealthPlaceDefinition consulta = Content.HealthPlaces.Single(p => p.Id == Consulta);

            Assert.Equal("pais.chile", cesfam.CountryId);
            Assert.Equal("atencion.chile.cesfam", cesfam.Service);
            Assert.Single(cesfam.Doctors);
            Assert.Equal(2, consulta.Doctors.Count);
            Assert.True(consulta.Doctors[0].Price < consulta.Doctors[1].Price);
        }

        [Fact]
        public void LugaresDeSalud_EstanEnElMapaDelBarrio_YAbrenSuLugar()
        {
            foreach (HealthPlaceDefinition place in Content.HealthPlaces)
            {
                MapPlaceDefinition? map = Content.MapPlaceOfMoment(place.Id);
                Assert.NotNull(map);
                Assert.Equal(MapPlaceDefinition.OpensHealth, map!.Open);
            }
        }

        [Fact]
        public void EntrarAlLugar_ConoceASusMedicos_YAlVolverSonLosMismos()
        {
            LifeSession session = Adult(30);

            var first = session.EnterHealthPlace(Consulta).Select(d => d.Id).ToList();
            var again = session.EnterHealthPlace(Consulta).Select(d => d.Id).ToList();

            Assert.Equal(2, first.Count);
            Assert.Equal(first, again);
            Character doctor = session.World.GetCharacter(first[0]);
            Assert.True(HealthPlaceRules.IsDoctor(doctor));
            Assert.Equal(session.World.Player.Residence!.CityId, doctor.Residence!.CityId);
            Assert.InRange(doctor.AgeInYears(session.World.Date), HealthPlaceRules.MinDoctorAge, HealthPlaceRules.MaxDoctorAge);
        }

        [Fact]
        public void ConsultaParticular_ElMedicoMasCaroCobraMas()
        {
            LifeSession session = Adult(30);
            session.EnterHealthPlace(Consulta);
            HealthPlaceDefinition place = Content.HealthPlaces.Single(p => p.Id == Consulta);

            decimal cheap = HealthPlaceRules.Copay(session.World, Content, session.World.Player, place, 0);
            decimal pricey = HealthPlaceRules.Copay(session.World, Content, session.World.Player, place, 1);

            Assert.True(cheap > 0);
            Assert.True(pricey > cheap);
        }

        [Fact]
        public void PedirHora_GastaUnaTarde_YQuedaParaLaSemanaDeEspera()
        {
            LifeSession session = Adult(30);
            Character player = session.World.Player;
            int doctor = session.EnterHealthPlace(Cesfam)[0].Id;
            int tardes = FreeTimeRules.Left(session.World, Content, player);
            Assert.True(tardes >= 1);

            session.BookAppointment(Cesfam, doctor);

            Assert.Equal(tardes - 1, FreeTimeRules.Left(session.World, Content, player));
            Assert.NotNull(player.Appointment);
            Assert.Equal(session.World.Date.AddWeeks(1), player.Appointment!.Date);
            Assert.Equal(doctor, player.Appointment.DoctorId);
            Assert.Throws<System.InvalidOperationException>(() => session.BookAppointment(Cesfam, doctor));
        }

        [Fact]
        public void DiaDeLaHora_LlegaLaConsultaEnEseLugarConEseMedico_YQuedaAnotada()
        {
            LifeSession session = Adult(30);
            Character player = session.World.Player;
            int doctor = session.EnterHealthPlace(Cesfam)[0].Id;
            session.BookAppointment(Cesfam, doctor);

            string? moment = AdvanceUntilHealthMoment(session, 3);

            Assert.Equal("evento.chile.salud.consulta.cesfam", moment);
            Assert.Equal(doctor, session.Pending!.PersonId);
            session.Choose(session.Pending.AvailableOptions[0]);
            Assert.Null(player.Appointment);
            Assert.Equal(1, HealthPlaceRules.VisitsWith(player, doctor));
            Assert.Equal(session.World.Date, player.LastHealthCareDate);
        }

        [Fact]
        public void HoraQueNoLlego_SePierdeSinPagarNiAnotarse()
        {
            LifeSession session = Adult(30);
            Character player = session.World.Player;
            int doctor = session.EnterHealthPlace(Cesfam)[0].Id;
            player.Appointment = new MedicalVisit(session.World.Date.AddWeeks(-(HealthPlaceRules.MissedWeeks + 1)), Cesfam, doctor);

            session.Advance(1);

            Assert.Null(player.Appointment);
            Assert.Empty(player.MedicalVisits);
        }

        [Fact]
        public void TresConsultasConLaMismaPersona_EsTuMedicoDeCabecera_YTeDaSuConclusionPorCorreo()
        {
            LifeSession session = Adult(40);
            Character player = session.World.Player;
            Effect.Parse("jugador.dar_celular()").Apply(new EventScope(session.World, Content, player, null, readOnly: false));
            Effect.Parse("jugador.crear_correo()").Apply(new EventScope(session.World, Content, player, null, readOnly: false));
            int doctor = session.EnterHealthPlace(Cesfam)[0].Id;
            for (int i = 0; i < HealthPlaceRules.FamilyDoctorVisits; i++)
            {
                player.MedicalVisits.Add(new MedicalVisit(session.World.Date.AddWeeks(-10 * (i + 1)), Cesfam, doctor));
            }

            session.BookAppointment(Cesfam, doctor);
            string? moment = AdvanceUntilHealthMoment(session, 3);

            Assert.Equal("evento.chile.salud.cabecera.cesfam", moment);
            int mails = player.Mail!.Messages.Count;
            session.Choose(session.Pending!.AvailableOptions[0]);
            Assert.Null(player.Appointment);
            Assert.Equal(mails + 1, player.Mail!.Messages.Count);
            Assert.StartsWith("correo.salud.conclusion.", player.Mail!.Messages.Last().MailId);
            Assert.True(new LifePresenter(session).OpenHealthPlace(Cesfam).Doctors[0].FamilyDoctor);
        }

        [Fact]
        public void SaludDeLaComuna_ConDatoReal_YSinDatoLoDice()
        {
            LifeSession session = Adult(30);
            Character player = session.World.Player;
            var presenter = new LifePresenter(session);
            string city = player.Residence!.CityId;

            player.Residence = new Residence("pais.chile", city, "comuna.las_condes");
            HealthView lasCondes = presenter.HealthSection();
            player.Residence = new Residence("pais.chile", city, "comuna.la_pintana");
            HealthView laPintana = presenter.HealthSection();

            Assert.Equal(2, lasCondes.Commune.Count);
            Assert.Contains("85", lasCondes.Commune[0].Value);
            Assert.Equal("Sin dato público para esta comuna", Assert.Single(laPintana.Commune).Value);
            Assert.Equal(2, lasCondes.Places.Count);
            // El precio y la espera también van por separado: la ventanita "¿Dónde te atiendes?" pone el precio a la derecha.
            Assert.All(lasCondes.Places.Where(p => p.CanUse), p => Assert.Equal(p.Line, p.Price + " · " + p.Wait));
        }

        [Fact]
        public void HoraYConsultas_SeGuardanYSeCargan()
        {
            LifeSession session = Adult(30);
            Character player = session.World.Player;
            int doctor = session.EnterHealthPlace(Consulta)[1].Id;
            player.MedicalVisits.Add(new MedicalVisit(session.World.Date.AddWeeks(-5), Consulta, doctor));
            session.BookAppointment(Consulta, doctor);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Character again = loaded.World.Player;
            Assert.Equal(player.Appointment!.Date, again.Appointment!.Date);
            Assert.Equal(doctor, again.Appointment.DoctorId);
            Assert.Equal(Consulta, Assert.Single(again.MedicalVisits).PlaceId);
            Assert.Equal(doctor, loaded.EnterHealthPlace(Consulta)[1].Id);
        }
    }
}

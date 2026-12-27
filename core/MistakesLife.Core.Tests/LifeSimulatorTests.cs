using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MistakesLife.Core.Analysis;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    public class LifeSimulatorTests
    {
        [Fact]
        public void Simulador_ConLaMismaSemilla_DaElMismoInforme()
        {
            var simulator = new LifeSimulator(RepoPacks.Content);

            string first = simulator.Run(lives: 5, finalAge: 25).ToMarkdown();
            string second = simulator.Run(lives: 5, finalAge: 25).ToMarkdown();

            Assert.Equal(first, second);
        }

        [Fact]
        public void Simulador_DensidadDeCotizacion_SeparaMujeresYHombres()
        {
            // 8 vidas hasta los 66: la densidad de todos queda entre la de las mujeres y la de los hombres.
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 8, finalAge: 66);

            Assert.InRange(report.WomenContributionDensity, 0.0, 1.0);
            Assert.InRange(report.MenContributionDensity, 0.0, 1.0);
            double low = System.Math.Min(report.WomenContributionDensity, report.MenContributionDensity);
            double high = System.Math.Max(report.WomenContributionDensity, report.MenContributionDensity);
            Assert.InRange(report.AverageContributionDensity, low - 1e-9, high + 1e-9);
            Assert.Contains("(mujeres ", report.ToMarkdown());
        }

        [Fact]
        public void Simulador_CuentaLasDecisionesChicasEnCartaPorEdad()
        {
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 4, finalAge: 30);

            // De 18 a 30 llegan cartas (la pega, la casa, tu gente) y el informe dice cuántas por año.
            Assert.True(report.CardsPerYear[2] > 0);
            Assert.Contains("Decisiones chicas en carta por año", report.ToMarkdown());
        }

        [Fact]
        public void Simulador_VidasAlMismoTiempo_DaElMismoInformeQueDeAUna()
        {
            // 9 vidas con 2 a la vez: así se juegan en más de una tanda (de 8) y la última queda a medias.
            var oneByOne = new LifeSimulator(RepoPacks.Content) { Parallelism = 1 };
            var together = new LifeSimulator(RepoPacks.Content) { Parallelism = 2 };

            string first = oneByOne.Run(lives: 9, finalAge: 30).ToMarkdown();
            string second = together.Run(lives: 9, finalAge: 30).ToMarkdown();

            Assert.Equal(first, second);
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void Simulador_ConElContenidoReal_TodosLosEventosAparecenYPocosMuerenJovenes()
        {
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 200, finalAge: 25);

            Assert.Equal(200, report.Lives);
            // En Chile, cerca del 2 % muere antes de los 25 (tabla de mortalidad del INE).
            Assert.InRange(report.Deaths, 0, 10);
            Assert.Contains("# Simulación de 200 vidas hasta los 25 años", report.ToMarkdown());
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void Simulador_VidasJovenesYHastaLaVejez_TodosLosEventosAparecenAlMenosUnaVez()
        {
            // Muchas vidas jóvenes (1000, como el revisor de equilibrio), para los eventos que le pasan a pocas personas
            // (por ejemplo, a quienes son asexuales, cerca del 1 %), y menos vidas
            // hasta los 85, para los eventos de adultos y de vejez (por ejemplo, jubilar).
            // Y vidas que trabajan en cada área de cada carrera, para los eventos de
            // áreas a las que pocas personas llegan, y vidas que trabajan enfermas (dejar
            // el trabajo por salud y volver), que en una vida al azar son cerca del 1 %,
            // y vidas que ascendieron y andan mal en el trabajo (bajar de cargo).
            // Cada grupo de vidas es independiente: se juegan todos a la vez (y el simulador,
            // además, juega sus vidas de a varias). El resultado es el mismo que de a uno.
            var simulator = new LifeSimulator(RepoPacks.Content);
            SimulationReport young = null!, old = null!;
            HashSet<string> careers = null!, sick = null!, struggling = null!, careerSeeds = null!, separated = null!,
                inheritance = null!, top = null!, topSoftware = null!, freelance = null!, roommates = null!, drift = null!, partner = null!, borrowed = null!, promoted = null!, builder = null!, waiter = null!, sickLeave = null!, calls = null!, flechazo = null!, meetings = null!, argentinaBank = null!, argentinaAccidents = null!, argentinaVisit = null!, argentinaMortgage = null!, chilePapers = null!, argentinaPapers = null!, disability = null!, crash = null!, employer = null!, juntas = null!, nightCar = null!, gerencia = null!, argentinaSplit = null!, chileChildhood = null!, wills = null!, foreclosure = null!, argentinaForeclosure = null!, homeLoan = null!, moduleBorn = null!, workshop = null!, vitrina = null!, vitrinaLife = null!, leaked = null!, infections = null!, treatments = null!, argentinaYoung = null!, sameSex = null!, proposals = null!;
            Parallel.Invoke(
                () => young = simulator.Run(lives: 1000, finalAge: 25),
                // 300 hasta los 85: algunos eventos de adultos le pasan a cerca del 1 % de las vidas
                // (por ejemplo, que la pareja se vaya por el rencor acumulado).
                () => old = simulator.Run(lives: 300, finalAge: 85),
                () => careers = CareerAreaLives.SeenEvents(RepoPacks.Content, livesPerArea: 6),
                () => sick = CareerAreaLives.SickWorkerEvents(RepoPacks.Content, lives: 12),
                // Y vidas que ascendieron y andan mal en el trabajo, para bajar de cargo
                // (en vidas al azar, menos del 1 %).
                // 12 vidas: bajar de cargo es una probabilidad (50 % al año con desempeño bajo) y con 8 quedaba
                // justo; un momento nuevo que gasta azar (la noche, D8-E2a) lo dejaba sin salir.
                () => struggling = CareerAreaLives.StrugglingWorkerEvents(RepoPacks.Content, lives: 12),
                // Y una vida por carrera con las semillas de su carrera ya plantadas, para los
                // eventos que vienen de una semilla rara (por ejemplo, un reclamo de ética).
                () => careerSeeds = CareerAreaLives.CareerSeedEvents(RepoPacks.Content),
                // Y vidas en Chile que se separan con hijos chicos, para los caminos raros de la
                // pensión de alimentos y el cuidado personal (el juicio por los niños, el registro de deudores).
                () => separated = CareerAreaLives.SeparatedParentEvents(RepoPacks.Content, lives: 60),
                // Y vidas en Chile cuyos papás dejan ahorros, para la posesión efectiva de la herencia.
                () => inheritance = CareerAreaLives.InheritanceEvents(RepoPacks.Content, lives: 12),
                // Y vidas que ascienden cada vez que pueden, para llegar a lo más alto de la carrera.
                () => top = CareerAreaLives.TopOfCareerEvents(RepoPacks.Content, lives: 6),
                // Y vidas en Software que llegan a senior con la barra de tu jefa en 100, para el
                // momento de elegir entre los dos caminos (en vidas al azar, casi nadie llega a 100).
                () => topSoftware = CareerAreaLives.TopOfCareerEvents(RepoPacks.Content, lives: 3, careerId: "carrera.software"),
                // Y vidas que trabajan por su cuenta, sin jefe ni colegas (casi nadie en una vida al azar).
                () => freelance = CareerAreaLives.FreelanceWorkerEvents(RepoPacks.Content, lives: 4),
                // Y vidas que viven con un amigo, para lo que pasa al compartir el arriendo.
                () => roommates = CareerAreaLives.RoommateEvents(RepoPacks.Content, lives: 40),
                // Y vidas donde la amistad se enfría, para que el amigo se aleje (en vidas al azar,
                // muy pocas: dependía de la suerte).
                () => drift = CareerAreaLives.FriendDriftEvents(RepoPacks.Content, lives: 10),
                // Y vidas donde la pareja acumula rencor, para que se vaya (en vidas al azar, menos
                // del 1 %: también dependía de la suerte).
                () => partner = CareerAreaLives.PartnerLeavesEvents(RepoPacks.Content, lives: 20),
                // Y vidas que le piden plata prestada a la mamá (una acción, que el simulador no
                // hace), para lo que pasa cuando hay que devolverla.
                () => borrowed = CareerAreaLives.BorrowedMoneyEvents(RepoPacks.Content, lives: 10),
                // Y vidas que conocen a quien manda en su área y le piden que las recomiende (dos
                // acciones de la gente interesante, D4b2), para el ascenso que llega por esa recomendación.
                () => promoted = CareerAreaLives.RecommendedPromotionEvents(RepoPacks.Content, lives: 40),
                // Y maestros de primera con años en el cargo, para el desafío de quedar de capataz
                // (en vidas al azar casi nadie llega: dependía de la suerte).
                () => builder = CareerAreaLives.MasterBuilderEvents(RepoPacks.Content, lives: 4),
                // Y maîtres con años en el cargo, para el desafío de quedar de administrador (igual que el capataz).
                () => waiter = CareerAreaLives.HeadWaiterEvents(RepoPacks.Content, lives: 4),
                // Y vidas con contrato a las que les rechazan la licencia médica, para el momento de
                // reclamar (en vidas al azar, la licencia llega después de los 50 y el rechazo es raro).
                () => sickLeave = CareerAreaLives.RejectedSickLeaveEvents(RepoPacks.Content, lives: 4),
                // Y vidas con celular a las que llama una empresa del portal (el simulador no
                // postula en Vacante ni Laburo, así que la llamada no sale en vidas al azar).
                () => calls = CareerAreaLives.JobCallEvents(RepoPacks.Content, lives: 4),
                // Y vidas que usan Flechazo hasta la primera cita en cada lugar (el simulador no usa la app).
                () => flechazo = CareerAreaLives.FlechazoDateEvents(RepoPacks.Content, lives: 2),
                // Y vidas que hacen lo que no hace el simulador (acciones, fotos, Flechazo, datos de la bolsa), para las decisiones que nacen de los módulos.
                () => moduleBorn = CareerAreaLives.ModuleBornEvents(RepoPacks.Content, lives: 24),
                // Y vidas que van a la entrevista en la oficina y viven la oferta en persona y por correo.
                () => meetings = CareerAreaLives.JobMeetingEvents(RepoPacks.Content, lives: 24),
                // Y vidas en Argentina, que no salen al azar (se nace en Chile), para los momentos de su banco.
                () => argentinaBank = CareerAreaLives.ArgentinaBankEvents(RepoPacks.Content, lives: 4),
                // Y vidas en Argentina con un laburo en blanco, para el accidente del trabajo y el in itinere (D8-2d).
                () => argentinaAccidents = CareerAreaLives.ArgentinaAccidentEvents(RepoPacks.Content, lives: 6),
                // Y vidas en Argentina que van a ver una propiedad de Mudate, con y sin pareja.
                () => argentinaVisit = CareerAreaLives.ArgentinaHomeVisitEvents(RepoPacks.Content, lives: 8),
                // Y vidas en Argentina que piden el crédito UVA para la propiedad que eligieron.
                () => argentinaMortgage = CareerAreaLives.ArgentinaMortgageEvents(RepoPacks.Content, lives: 4),
                // Y vidas que parten en cada paso de la pensión de invalidez (D8-3a), que casi no sale al azar.
                () => disability = CareerAreaLives.DisabilityEvents(RepoPacks.Content, lives: 10),
                // Y vidas en Chile que siguen los papeles de una casa usada con crédito (promesa, cláusula, tasación, títulos).
                () => chilePapers = CareerAreaLives.ChileHomePaperworkEvents(RepoPacks.Content, lives: 40),
                // Y vidas con casa propia que dejan de pagar el dividendo: cobranza, receptor, aviso y remate (D7b-3d).
                () => foreclosure = CareerAreaLives.ForeclosureEvents(RepoPacks.Content, lives: 2),
                // Y las mismas en Argentina con crédito UVA: carta documento, oficial de justicia, edicto y subasta (D7b-3d-4).
                () => argentinaForeclosure = CareerAreaLives.ArgentinaForeclosureEvents(RepoPacks.Content, lives: 2),
                // Y vidas que atrasan el dividendo y le piden la plata a su gente, para cuando se la piden de vuelta (D7b-3d-3).
                () => homeLoan = CareerAreaLives.HomeLoanEvents(RepoPacks.Content, lives: 3),
                // Y vidas en Argentina que siguen los papeles con crédito UVA (reserva, tasación, inhibición, escritura).
                () => argentinaPapers = CareerAreaLives.ArgentinaHomePaperworkEvents(RepoPacks.Content, lives: 30),
                // Y vidas con algo en la bolsa cuando llega una recesión, para el momento del desplome (Mercado 3c-1).
                () => crash = CareerAreaLives.StockCrashEvents(RepoPacks.Content, lives: 3),
                // Y vidas que trabajan en una empresa de la bolsa con malos y buenos resultados (Mercado 3d: recorte y bono).
                () => employer = CareerAreaLives.StockEmployerEvents(RepoPacks.Content, lives: 6),
                // Y vidas con acciones que van en persona a la junta de accionistas (Mercado 4b).
                () => juntas = CareerAreaLives.StockMeetingEvents(RepoPacks.Content, lives: 3),
                // Y vidas con auto propio que vuelven manejando del carrete (D8-E2a: el simulador no tiene autos).
                () => nightCar = CareerAreaLives.NightCarEvents(RepoPacks.Content, lives: 1),
                // Y vidas en el cargo más alto cuando se va el gerente general (Mercado 4c: la entrevista).
                () => gerencia = CareerAreaLives.GeneralManagerEvents(RepoPacks.Content, lives: 2),
                // Y niños en Argentina y Chile a los que les cambia la familia (F2: las vidas al azar nacen
                // en Chile, y quedarse sin papás siendo menor casi no sale al azar).
                () => argentinaSplit = CareerAreaLives.ChildhoodFamilyEvents(RepoPacks.Content, "pais.argentina", lives: 9),
                () => chileChildhood = CareerAreaLives.ChildhoodFamilyEvents(RepoPacks.Content, "pais.chile", lives: 9),
                // Y vidas que dejan listo su testamento (idea 18), para firmarlo en la notaría o de puño y letra.
                () => wills = CareerAreaLives.WillEvents(RepoPacks.Content, lives: 6),
                // Y vidas que cursan el Taller de Desarrollo de software (en vidas al azar casi nadie
                // llega al 9º semestre: el compañero que no hace su parte salía en 1 de 1.000 vidas).
                () => workshop = CareerAreaLives.SoftwareWorkshopEvents(RepoPacks.Content, lives: 6),
                // Y niños que quieren bajar Instante sin la edad (Vitrina parte 2: la carta solo la abre su botón).
                () => vitrina = CareerAreaLives.VitrinaLieEvents(RepoPacks.Content, lives: 2),
                // Y vidas con pega e Instante a las que les abren una cuenta falsa con sus fotos (D8-E2d-3b: en vidas
                // al azar casi todas tienen clave en el celular), para el rumor en la pega.
                () => leaked = CareerAreaLives.LeakedPhotoEvents(RepoPacks.Content, lives: 2),
                // Y vidas que tocan los botones de Vitrina parte 3: pedir permiso, borrar Instante y borrar Flechazo con pareja.
                () => vitrinaLife = CareerAreaLives.VitrinaLifeEvents(RepoPacks.Content, lives: 2),
                // Y vidas que se arriesgan sin condón todas las semanas, para la clamidia, la gonorrea y la sífilis (D8-5a).
                () => infections = CareerAreaLives.InfectionEvents(RepoPacks.Content, lives: 8),
                // Y parejas que llevan un año buscando y van a la médica, para cada hallazgo y el intento que no resulta (D8-5b).
                () => treatments = CareerAreaLives.FertilityTreatmentEvents(RepoPacks.Content, lives: 30),
                // Y jóvenes con laburo en Argentina, para el fin de contrato que allá sigue (paso 1b: en Chile ya no corre).
                () => argentinaYoung = CareerAreaLives.ArgentinaYoungContractEvents(RepoPacks.Content, lives: 6),
                // Y parejas del mismo sexo que buscan un hijo: dos mamás con donante, dos papás con la adopción (D8-5b-2).
                () => sameSex = CareerAreaLives.SameSexFertilityEvents(RepoPacks.Content, lives: 12),
                // Y pedidas de matrimonio en cada lugar a quien quiere mucho, a medias y poco (JD2a: el "no" casi no sale al azar).
                () => proposals = CareerAreaLives.ProposalEvents(RepoPacks.Content));

            string[] never = young.NeverSeenEvents.Intersect(old.NeverSeenEvents).Except(careers).Except(sick).Except(struggling).Except(careerSeeds).Except(separated).Except(inheritance).Except(top).Except(topSoftware).Except(freelance).Except(roommates).Except(drift).Except(partner).Except(borrowed).Except(promoted).Except(builder).Except(waiter).Except(sickLeave).Except(calls).Except(flechazo).Except(meetings).Except(argentinaBank).Except(argentinaAccidents).Except(argentinaVisit).Except(argentinaMortgage).Except(disability).Except(chilePapers).Except(crash).Except(argentinaPapers).Except(employer).Except(juntas).Except(nightCar).Except(gerencia).Except(argentinaSplit).Except(chileChildhood).Except(wills).Except(foreclosure).Except(argentinaForeclosure).Except(homeLoan).Except(moduleBorn).Except(workshop).Except(vitrina).Except(leaked).Except(vitrinaLife).Except(infections).Except(treatments).Except(argentinaYoung).Except(sameSex).Except(proposals).ToArray();

            Assert.Empty(never);
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void TallerDeSoftware_LlegaElCompaneroQueNoHaceSuParte()
        {
            HashSet<string> seen = CareerAreaLives.SoftwareWorkshopEvents(RepoPacks.Content, lives: 6);
            Assert.Contains("evento.software.taller.flojo", seen);
            Assert.Contains("evento.software.taller.entrega_1", seen);
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void TestamentoListo_LlegaElMomentoDeFirmarlo()
        {
            HashSet<string> seen = CareerAreaLives.WillEvents(RepoPacks.Content, lives: 6);
            Assert.Contains("evento.testamento.notaria", seen);
            Assert.Contains("evento.testamento.olografo", seen);
        }

        [Fact]
        public void ConAutoPropio_VolverManejandoDelCarrete_PuedeTerminarEnChoque()
        {
            Assert.Contains("evento.chile.noche.choque", CareerAreaLives.NightCarEvents(RepoPacks.Content, lives: 1));
        }

        [Fact]
        public void AccionistaQueVaEnPersona_LlegaElMomentoDeLaJunta()
        {
            Assert.Contains("evento.chile.bolsa.junta_en_persona", CareerAreaLives.StockMeetingEvents(RepoPacks.Content, lives: 1));
        }

        [Fact]
        public void CargoMasAlto_CuandoSeVaElGerente_LlegaLaEntrevistaConElDirectorio()
        {
            Assert.Contains("evento.chile.bolsa.entrevista_gerencia", CareerAreaLives.GeneralManagerEvents(RepoPacks.Content, lives: 1));
        }

        [Fact]
        public void PlataPrestada_LlegaElMomentoDeDevolverla()
        {
            Assert.Contains("evento.devolver_plata", CareerAreaLives.BorrowedMoneyEvents(RepoPacks.Content, lives: 10));
        }

        [Fact]
        public void ParejaConMuchoRencor_SeVa()
        {
            Assert.Contains("evento.pareja_se_va", CareerAreaLives.PartnerLeavesEvents(RepoPacks.Content, lives: 20));
        }

        [Fact]
        public void AmistadQueSeEnfria_ElAmigoSeAleja()
        {
            Assert.Contains("evento.amigo_se_aleja", CareerAreaLives.FriendDriftEvents(RepoPacks.Content, lives: 10));
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void Simulador_ConElContenidoReal_NingunEventoComunSeRepiteDemasiado()
        {
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 200, finalAge: 25);

            // Un evento al azar que aparece más de 10 veces en una misma vida cansa al jugador. Las tareas de la pega
            // (evento.<carrera>.tarea.*) son la rutina del mes: tocan una al mes entre las de tu área (sin repetir el mes
            // siguiente), así que en una vida que lleva años en la misma área una puede pasar de 10 antes de los 25. Para
            // ellas el tope es 20: sigue avisando si una tarea saliera casi todos los meses.
            foreach (var ev in report.EventCount)
            {
                double perLife = (double)ev.Value / report.LivesWithEvent[ev.Key];
                int limit = ev.Key.Contains(".tarea.") ? 20 : 10;
                Assert.True(perLife <= limit, $"{ev.Key} aparece {perLife:0.0} veces por vida.");
            }
        }

        [Fact]
        public void Plantar_LaMismaSemillaDosVeces_LaHaceMasFuerteEnVezDeDuplicarla()
        {
            var content = new ContentDatabase();
            content.AddSeedsJson("pack.prueba", "seeds/prueba.json", @"[
              { ""id"": ""semilla.copio"", ""tipo"": ""negativa"", ""fuerza"": 30, ""vence_anios"": 5,
                ""condiciones"": ""jugador.tiene('nunca')"" }
            ]");
            content.AddEventsJson("pack.prueba", "events/prueba.json", @"[
              { ""id"": ""evento.copia_dos_veces"", ""peso"": 1000, ""unico"": true,
                ""efectos"": [""plantar('semilla.copio')"", ""plantar('semilla.copio')""] },
              { ""id"": ""evento.profesor_recuerda"", ""semilla"": ""semilla.copio"" }
            ]");
            content.Build();

            var world = WorldFactory.CreateNewLife(3);
            new WeekCycle()
                .Register(new SeedSystem(new SeedRules()))
                .Register(new EventSystem(content, new EventRules { WeeklyRandomEventChance = 1.0 }))
                .AdvanceWeeks(world, 2);

            Seed seed = Assert.Single(world.Seeds.All, s => s.TypeId == "semilla.copio");
            Assert.Equal(60, seed.Strength);
        }
    }
}

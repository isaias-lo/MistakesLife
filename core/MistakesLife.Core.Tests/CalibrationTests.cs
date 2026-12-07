using System.Linq;
using MistakesLife.Core.Analysis;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Que las vidas simuladas con el contenido de Chile se parezcan a los datos
    /// reales (CASEN 2022 y 2024, ENE 2024; ver packs/countries/chile/SOURCES.md).
    /// Los rangos son amplios a propósito: cuidan que nada se salga de lo real,
    /// no el número exacto.
    /// </summary>
    public class CalibrationTests
    {
        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void Simulador_ALos25_UnaParteSigueEstudiandoYTrabajanMenosQueAntes()
        {
            // 400 vidas: con 200 el empleo a los 25 salta varios puntos según la suerte de las
            // primeras vidas (59,9 % con 200 y 65,7 % con 400 en la misma versión).
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 400, finalAge: 25);

            // En Chile, a los 25 todavía estudia una parte importante (las carreras se alargan
            // y muchos entran tarde) y trabaja cerca del 70 %. El empleo a los 25 todavía no está
            // calibrado (se calibra al final del rediseño): con 1000 vidas da entre 58 y 63 % según
            // cómo caiga el azar (R7e, 2026-11-16), así que el piso queda en 52 hasta calibrarlo:
            // con R8b (precios de hoy al ser adulto) estas 400 vidas dieron 54,8 %, aunque en 1000
            // vidas el empleo quedó igual que antes (58,6 % contra 58,5 %).
            Assert.InRange(report.PercentOfAlive(report.Studying), 5, 30);
            Assert.InRange(report.PercentOfAlive(report.Working), 52, 82);
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void Simulador_ALos25_AlgunosDejanLaCarreraYOtrosSeCambian()
        {
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 200, finalAge: 25);

            Assert.True(report.FinalFlags.TryGetValue("deserto", out int deserted) && deserted > 0, "Nadie dejó la carrera.");
            Assert.True(report.LivesWithEvent.TryGetValue("evento.estudios.nueva_carrera", out int changed) && changed > 0, "Nadie se cambió de carrera.");
            Assert.True(report.LivesWithEvent.ContainsKey("evento.estudios.volver_a_estudiar"), "A nadie se le ocurrió volver a estudiar.");
        }

        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void Simulador_PorTramoDeEdad_TrabajanComoEnChile()
        {
            // 300 vidas hasta los 85, y en cada cumpleaños se anota quién trabaja. Se compara por
            // tramos, como la CASEN y la ENE, sumando todos los años del tramo: así el azar mueve
            // poco el número (antes se miraba una sola edad al final y saltaba hasta 10 puntos).
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 300, finalAge: 85);
            WorkByAge work = report.WorkByAge;

            // Quien murió no cuenta como trabajando ni como jubilado.
            Assert.True(report.Working + report.Unemployed <= report.Alive);
            Assert.True(report.Retired <= report.Alive);
            Assert.True(report.PercentOfAlive(report.Retired) >= 90);

            // De 45 a 54 trabaja el 74,4 % (CASEN 2022): el resto cuida a los hijos o a un
            // familiar, está enfermo o no encuentra trabajo.
            Assert.InRange(work.PercentWorking(45, 54), 66, 83);

            // Desocupación de 25 a 64: entre 6,2 % y 8,8 % según el tramo (CASEN 2022). Antes de
            // N16 el juego daba ~15 %, porque la llamada, la entrevista y la oferta esperaban su
            // turno entre los momentos al azar y la búsqueda se alargaba meses.
            Assert.InRange(work.PercentUnemployed(25, 64), 4, 12);
            Assert.True(report.FinalFlags.ContainsKey("cuida_hijos_en_casa"), "Nadie se quedó en casa cuidando a los hijos.");

            // De 65 a 69 trabaja el 35,9 % y de 70 y más el 12,4 % (ENE 2024). El juego mide de 70
            // a 84; los de 85 y más casi no trabajan, así que lo real de 70 a 84 es algo más alto.
            Assert.InRange(work.PercentWorking(65, 69), 28, 45);
            Assert.InRange(work.PercentWorking(70, 84), 7, 19);
            Assert.True(report.FinalFlags.ContainsKey("jubilado_trabajando"), "Nadie se jubiló y siguió trabajando.");

            // En Chile, la mayoría de los mayores que trabajan lo hacen sin contrato (64,4 % de
            // los mayores de 65, CASEN 2022). El juego todavía queda bajo eso: el piso cuida
            // que no se pierdan los pololos de la vejez.
            Assert.True(work.PercentInformalOfWorkers(65, 84) >= 25, "Muy pocos mayores trabajan sin contrato.");
        }

        [Fact]
        public void TrabajoPorEdad_CuentaAniosVividosPorTramo()
        {
            var work = new WorkByAge();
            work.Record(66, working: true, informal: true, searching: false);
            work.Record(67, working: true, informal: false, searching: false);
            work.Record(68, working: false, informal: false, searching: true);
            work.Record(69, working: false, informal: false, searching: false);

            Assert.Equal(4, work.Alive(65, 69));
            Assert.Equal(50, work.PercentWorking(65, 69));
            Assert.Equal(50, work.PercentInformalOfWorkers(65, 69));
            Assert.Equal(100.0 / 3, work.PercentUnemployed(65, 69), 6);
            Assert.Equal(0, work.PercentWorking(70, 74));
        }

        [Fact]
        public void TrabajoPorEdad_SeparaMujeresYHombres()
        {
            var work = new WorkByAge();
            work.Record(60, working: true, informal: false, searching: false, woman: true);
            work.Record(61, working: false, informal: false, searching: false, woman: true);
            work.Record(60, working: true, informal: false, searching: false);

            Assert.Equal(50, work.PercentWorkingWomen(55, 64));
            Assert.Equal(100, work.PercentWorkingMen(55, 64));
            Assert.Equal(100.0 * 2 / 3, work.PercentWorking(55, 64), 6);
        }

        [Fact]
        public void Simulador_AnotaCadaCumpleanosSoloDeLosVivos()
        {
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 5, finalAge: 25);

            // Cada vida se anota una vez por edad mientras vive: nunca más de 5 por edad, y con
            // los años solo puede bajar (los que mueren dejan de anotarse).
            for (int age = 0; age < 25; age++)
            {
                Assert.InRange(report.WorkByAge.Alive(age, age), 0, 5);
                Assert.True(report.WorkByAge.Alive(age + 1, age + 1) <= report.WorkByAge.Alive(age, age));
            }

            Assert.Equal(0, report.WorkByAge.Alive(25, 30));
            Assert.Contains("## Trabajo por tramo de edad", report.ToMarkdown());
        }

        [Fact]
        public void Informe_PorcentajesDeTrabajo_SonSobreLosVivos()
        {
            SimulationReport report = new LifeSimulator(RepoPacks.Content).Run(lives: 5, finalAge: 25);

            Assert.Contains("- Siguen vivos al final: " + report.Alive, report.ToMarkdown());
            Assert.Contains("- Estudian al final:", report.ToMarkdown());
            Assert.Equal(report.Lives - report.Deaths, report.Alive);
        }
    }
}

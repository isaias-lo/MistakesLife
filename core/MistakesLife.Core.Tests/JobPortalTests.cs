using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>El portal de empleo del celular: Vacante en Chile, Laburo en Argentina (D15-3d).</summary>
    public class JobPortalTests
    {
        private const string Instituto = "carrera.software.nivel.analista_programador";
        private const string Portales = "busqueda.forma.portales";

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Un jugador de 25 años que busca trabajo, con título de analista programador si se pide.</summary>
        private static LifeSession Searching(string country = "pais.chile", bool degree = false, ulong seed = 3)
        {
            var session = new LifeSession(RepoPacks.Content, seed, country);
            session.TimeMachine.Enabled = false;
            Character player = session.World.Player;
            int weeks = 25 * Time.GameDate.WeeksPerYear - player.AgeInWeeks(session.World.Date);
            new WeekCycle().AdvanceWeeks(session.World, weeks);
            if (degree)
            {
                Run(session, $"estudiar('{Instituto}')");
                Run(session, "jugador.titularse()");
            }

            Run(session, "jugador.marcar('buscando_trabajo')");
            return session;
        }

        private static IReadOnlyList<JobPosting> Postings(LifeSession session) =>
            JobPortalRules.Postings(session.World, session.Content, session.World.Player.Residence!.CountryId);

        private static void NextWeek(LifeSession session) =>
            new WeekCycle().Register(new JobSearchSystem(session.Content)).AdvanceWeek(session.World);

        [Fact]
        public void Avisos_SonLosMismosEnLaSemana_YCambianLaSiguiente()
        {
            LifeSession session = Searching();

            IReadOnlyList<JobPosting> first = Postings(session);
            IReadOnlyList<JobPosting> again = Postings(session);
            NextWeek(session);
            IReadOnlyList<JobPosting> next = Postings(session);

            Assert.Equal(12, first.Count);
            Assert.Equal(first.Select(p => p.Id + p.CompanyNameId + p.Target), again.Select(p => p.Id + p.CompanyNameId + p.Target));
            Assert.DoesNotContain(next, p => first.Any(f => f.Id == p.Id));
        }

        [Fact]
        public void Avisos_SalenDeLasCarrerasOficiosYEmpresasQueExisten()
        {
            LifeSession session = Searching();
            JobSearchDefinition rules = session.Content.GetCountry("pais.chile").Economy!.JobSearch!;
            var postings = new List<JobPosting>();
            for (int week = 0; week < 20; week++)
            {
                postings.AddRange(Postings(session));
                NextWeek(session);
            }

            foreach (JobPosting posting in postings)
            {
                Assert.True(posting.Salary > 0, posting.Id);
                if (posting.Target == JobSearch.AnyJob)
                {
                    Assert.Contains(posting.CompanyNameId, rules.Companies);
                    Assert.Null(posting.PositionId);
                    continue;
                }

                Assert.True(session.Content.TryGetCareerArea(posting.Target, out CareerAreaDefinition? area), posting.Target);
                // Las empresas de la carrera, o las de la bolsa que contratan esa carrera.
                Assert.Contains(posting.CompanyNameId, StockMarketRules.EmployerNames(session.Content, "pais.chile", session.Content.GetCareer(area!.CareerId)));
                Assert.Equal(area.CareerId, session.Content.GetCareerPosition(posting.PositionId!).CareerId);
            }

            Assert.Contains(postings, p => p.Target == JobSearch.AnyJob);
            Assert.Contains(postings, p => p.ExperienceMonths > 0);
        }

        [Fact]
        public void AvisoDeCarrera_SinElTitulo_DiceQueLoPidenYNoTeLlaman()
        {
            LifeSession session = Searching();
            JobPosting posting = SoftwarePosting(session, entry: true);
            JobSearchMethodDefinition method = session.Content.GetCountry("pais.chile").Economy!.JobSearch!.Method(Portales)!;

            JobPostingFit fit = JobPortalRules.Fit(session.World, session.Content, session.World.Player, posting);

            Assert.True(fit.MissingDegree);
            Assert.True(fit.Blocked);
            Assert.Equal(0, JobPortalRules.CallChance(session.World, session.Content, session.World.Player, posting, method));
            JobPostingView view = new LifePresenter(session).JobPortal()!.Postings.First(p => p.Id == posting.Id);
            Assert.Contains("Piden título en Desarrollo de software", view.Reasons);
        }

        [Fact]
        public void AvisoDeEntrada_ConElTitulo_LoCumples_YUnaPostulacionReparteLaProbabilidadDeLaSemana()
        {
            LifeSession session = Searching(degree: true);
            JobPosting posting = SoftwarePosting(session, entry: true);
            JobSearchMethodDefinition method = session.Content.GetCountry("pais.chile").Economy!.JobSearch!.Method(Portales)!;
            var weeklySearch = new JobSearch(posting.Target) { MethodId = Portales };
            double weekly = JobSearchRules.InterviewChance(session.World, session.Content, session.World.Player, weeklySearch);

            double each = JobPortalRules.CallChance(session.World, session.Content, session.World.Player, posting, method);

            Assert.True(JobPortalRules.Fit(session.World, session.Content, session.World.Player, posting).Meets);
            Assert.Equal(weekly, 1 - Math.Pow(1 - each, method.ApplicationsPerWeek), 6);
        }

        [Fact]
        public void Postular_SinBuscarTrabajo_NoSePuede()
        {
            LifeSession session = Searching();
            Run(session, "jugador.desmarcar('buscando_trabajo')");

            Assert.Throws<InvalidOperationException>(() => session.ApplyToPosting(Postings(session)[0].Id));
            Assert.False(new LifePresenter(session).JobPortal()!.CanApply);
        }

        [Fact]
        public void Postular_GastaUnaPostulacionDeLaSemana_NoDosVecesAlMismoAviso_YSeAcabanALas10()
        {
            LifeSession session = Searching();
            IReadOnlyList<JobPosting> postings = Postings(session);

            session.ApplyToPosting(postings[0].Id);

            Assert.Equal(9, JobPortalRules.ApplicationsLeft(session.World, session.Content, session.World.Player));
            Assert.Equal(Portales, session.World.Player.JobSearch!.MethodId);
            Assert.Throws<InvalidOperationException>(() => session.ApplyToPosting(postings[0].Id));
            for (int i = 1; i < 10; i++)
            {
                if (session.World.Player.JobSearch!.Stage != JobSearchStage.Searching)
                {
                    return;
                }

                session.ApplyToPosting(postings[i].Id);
            }

            Assert.Equal(0, JobPortalRules.ApplicationsLeft(session.World, session.Content, session.World.Player));
            Assert.Throws<InvalidOperationException>(() => session.ApplyToPosting(postings[10].Id));
        }

        [Fact]
        public void Postulaciones_CadaRespuestaLlegaEnSuSemana_ElDescarteComoCorreo_YElLlamadoComoEntrevistaDelAviso()
        {
            bool sawCall = false, sawRejection = false, sawSilence = false;
            for (ulong seed = 1; seed <= 6 && !(sawCall && sawRejection && sawSilence); seed++)
            {
                LifeSession session = Searching(degree: true, seed: seed);
                Run(session, "jugador.dar_celular()");
                Character player = session.World.Player;
                for (int week = 0; week < 40 && !sawCall; week++)
                {
                    foreach (JobPosting posting in Postings(session).Where(p => JobPortalRules.Fit(session.World, session.Content, player, p).Meets))
                    {
                        if (player.JobSearch?.Stage == JobSearchStage.Interview || JobPortalRules.ApplicationsLeft(session.World, session.Content, player) == 0)
                        {
                            break;
                        }

                        session.ApplyToPosting(posting.Id);
                    }

                    JobSearch search = player.JobSearch!;
                    if (search.Stage == JobSearchStage.Interview)
                    {
                        JobApplication called = search.PortalApplications.Last(a => a.Answered && a.Outcome == JobApplicationOutcome.Call);
                        Assert.Equal(called.CompanyNameId, search.CompanyNameId);
                        Assert.Equal(called.Target, search.Target);
                        Assert.Equal(called.PositionId, search.PositionId);
                        Assert.Equal(called.Salary, search.PostingSalary);
                        sawCall = true;
                    }

                    foreach (JobApplication application in search.PortalApplications)
                    {
                        Assert.False(application.Answered && application.AnswerWeek > session.World.Date.TotalWeeks);
                    }

                    sawRejection |= search.PortalApplications.Any(a => a.Answered && a.Outcome == JobApplicationOutcome.Rejected);
                    sawSilence |= search.PortalApplications.Any(a => a.Answered && a.Outcome == JobApplicationOutcome.Silence);
                    if (!sawCall)
                    {
                        NextWeek(session);
                    }
                }

                if (sawRejection)
                {
                    Assert.Contains(session.World.Journal, e => e.CharacterId == player.Id && e.TextKey == JobPortalRules.RejectionJournal);
                }
            }

            Assert.True(sawCall);
            Assert.True(sawRejection);
            Assert.True(sawSilence);
        }

        [Fact]
        public void BuscarPorElPortal_ReemplazaLasPostulacionesACiegas()
        {
            LifeSession session = Searching();
            Run(session, $"jugador.buscar_trabajo('{Portales}')");
            JobPosting general = Postings(session).First(p => p.Target == JobSearch.AnyJob);
            session.ApplyToPosting(general.Id);
            int applications = session.World.Player.JobSearch!.Applications;

            NextWeek(session);

            Assert.Equal(applications, session.World.Player.JobSearch!.Applications);
            Assert.True(JobPortalRules.UsesPortal(session.Content, session.World.Player));
        }

        [Fact]
        public void AceptarLaOfertaDeUnAviso_EntrasAlCargoYConElSueldoDelAviso()
        {
            LifeSession session = Searching(degree: true);
            Character player = session.World.Player;
            JobPosting posting = SoftwarePosting(session, entry: true);
            player.JobSearch = new JobSearch(posting.Target)
            {
                MethodId = Portales,
                Stage = JobSearchStage.Offer,
                CompanyNameId = posting.CompanyNameId,
                PositionId = posting.PositionId,
                PostingSalary = posting.Salary,
            };

            Run(session, "jugador.aceptar_oferta()");

            Assert.Equal(posting.PositionId, player.Job!.Position!.PositionId);
            Assert.Equal(posting.Salary, player.Job.BaseSalary);
        }

        [Fact]
        public void LasPostulacionesSeGuardanYSeLeenIgual()
        {
            LifeSession session = Searching();
            IReadOnlyList<JobPosting> postings = Postings(session);
            session.ApplyToPosting(postings[0].Id);
            session.ApplyToPosting(postings[1].Id);

            string saved = session.SaveToText();
            LifeSession loaded = LifeSession.Load(RepoPacks.Content, saved);

            Assert.Equal(saved, loaded.SaveToText());
            Assert.Equal(2, loaded.World.Player.JobSearch!.PortalApplications.Count);
            Assert.Equal(postings[1].Id, loaded.World.Player.JobSearch.PortalApplications[1].PostingId);
        }

        [Fact]
        public void LaAppTieneElNombreDeSuPais_VacanteEnChileYLaburoEnArgentina()
        {
            LifeSession chile = Searching();
            LifeSession argentina = Searching("pais.argentina");
            Run(chile, "jugador.dar_celular()");
            Run(argentina, "jugador.dar_celular()");

            Assert.Equal("Vacante", new LifePresenter(chile).JobPortal()!.Name);
            Assert.Equal("Laburo", new LifePresenter(argentina).JobPortal()!.Name);

            // Vitrina (parte 2): buscando trabajo, la vida te pide bajar el portal; no aparece solo.
            Assert.DoesNotContain(new LifePresenter(chile).Phone().Apps, a => a.AppId == "app.vacante");
            Assert.Contains(new LifePresenter(chile).Vitrina()!.ForYou, a => a.AppId == "app.vacante" && a.Name == "Vacante" && a.Brand == "vacante");
            Assert.Contains(new LifePresenter(argentina).Vitrina()!.ForYou, a => a.AppId == "app.vacante" && a.Name == "Laburo");
            chile.DownloadApp("app.vacante");
            Assert.Contains(new LifePresenter(chile).Phone().Apps, a => a.AppId == "app.vacante" && a.Name == "Vacante");
        }

        [Fact]
        public void SinLaApp_TuBusquedaAbreLaPaginaWeb_ConSuDireccion_YLaFranjaDeLaAppUnaSolaVez()
        {
            LifeSession chile = Searching();
            LifeSession argentina = Searching("pais.argentina");
            Run(chile, "jugador.dar_celular()");
            Run(argentina, "jugador.dar_celular()");

            JobPortalView web = new LifePresenter(chile).JobPortal()!;
            Assert.False(web.Installed);
            Assert.Equal("vacante.cl", web.WebAddress);
            Assert.Equal("vacante.cl", web.Where);
            Assert.True(web.ShowAppBanner);
            Assert.Equal("laburo.com.ar", new LifePresenter(argentina).JobPortal()!.WebAddress);

            // Idea 1: la franja "Mejor en la app" se cierra y no vuelve.
            new LifePresenter(chile).CloseJobPortalWebBanner();
            Assert.False(new LifePresenter(chile).JobPortal()!.ShowAppBanner);
            Assert.False(new LifePresenter(chile).JobPortal()!.Installed);
        }

        [Fact]
        public void ConLaApp_ElPortalEsLaApp_SinFranja_YLoPostuladoEnLaWebSigueAhi()
        {
            LifeSession session = Searching(degree: true);
            Run(session, "jugador.dar_celular()");
            JobPostingView posting = new LifePresenter(session).JobPortal()!.Postings.First(p => !p.Blocked);

            // Idea 3: una sola cuenta. Lo que postulas en la web sale en la app al bajarla.
            session.ApplyToPosting(posting.Id);
            session.DownloadApp("app.vacante");
            JobPortalView app = new LifePresenter(session).JobPortal()!;

            Assert.True(app.Installed);
            Assert.Equal("Vacante", app.Where);
            Assert.False(app.ShowAppBanner);
            Assert.Single(app.Applications);
            Assert.True(app.Postings.Single(p => p.Id == posting.Id).Applied);
        }

        [Fact]
        public void CadaAreaDeCarreraConRequisitos_DiceEnPalabrasLoQuePide()
        {
            LifeSession session = Searching();
            var presenter = new LifePresenter(session);
            foreach (CareerDefinition career in session.Content.Careers.Where(c => !c.IsOccupation))
            {
                foreach (CareerAreaDefinition area in career.Areas.Where(a => a.Requirements != null))
                {
                    Assert.NotEqual(area.Id + ".requisitos", presenter.Text(area.Id + ".requisitos"));
                }
            }
        }

        [Fact]
        public void Portal_AvisosDeTuCarrera_VanArribaYSuRubroPrimero()
        {
            LifeSession session = Searching(degree: true);
            Run(session, "jugador.dar_celular()");

            JobPortalView portal = new LifePresenter(session).JobPortal()!;

            List<JobPostingView> postings = portal.Postings.ToList();
            int lastYours = postings.FindLastIndex(p => p.Yours);
            int firstOther = postings.FindIndex(p => !p.Yours);
            Assert.True(lastYours >= 0, "Debe haber algún aviso de software esta semana.");
            Assert.True(firstOther < 0 || lastYours < firstOther, "Los avisos de tu carrera van antes que los demás.");
            Assert.All(postings.Where(p => p.Yours), p => Assert.Equal("carrera.software", p.RubroId));
            Assert.Equal("carrera.software", portal.Rubros[0].Id);
            Assert.True(portal.Rubros[0].Yours);
            Assert.Equal(postings.Count, portal.Rubros.Sum(r => r.Count));
            Assert.Equal("Software", portal.Rubros[0].Name);
            Assert.Equal("\U0001F4BB", portal.Profile.Icon);
            Assert.Equal("Analista programador", portal.Profile.Title);
        }

        [Fact]
        public void Portal_CadaAvisoTraeSuIcono_LasInicialesDeLaEmpresa_YLoQuePideUnoPorUno()
        {
            LifeSession session = Searching();
            Run(session, "jugador.dar_celular()");
            var presenter = new LifePresenter(session);
            for (int week = 0; week < 6; week++)
            {
                foreach (JobPostingView posting in presenter.JobPortal()!.Postings)
                {
                    Assert.False(string.IsNullOrEmpty(posting.Icon), posting.Title);
                    Assert.InRange(posting.CompanyInitials.Length, 1, 2);
                    Assert.Contains(posting.Requirements, r => r.Label == "Mayor de 18" && r.Detail == "Tienes 25 años" && r.Meets);
                    Assert.Equal(posting.Meets, posting.Requirements.All(r => r.Meets));
                }

                NextWeek(session);
            }
        }

        [Fact]
        public void Portal_TieneLaMarcaDeSuPais_YLosRubrosConSuNombreDeAlla()
        {
            LifeSession chile = Searching(degree: true);
            LifeSession argentina = Searching("pais.argentina", degree: true);
            Run(chile, "jugador.dar_celular()");
            Run(argentina, "jugador.dar_celular()");

            JobPortalView vacante = new LifePresenter(chile).JobPortal()!;
            JobPortalView laburo = new LifePresenter(argentina).JobPortal()!;

            Assert.Equal("vacante", vacante.Brand);
            Assert.Equal("laburo", laburo.Brand);
            Assert.Equal("Sistemas", laburo.Rubros.First(r => r.Id == "carrera.software").Name);
        }

        [Fact]
        public void TodaCarreraOficioYEmpresaDelPortal_TieneUnIconoConSuImagen()
        {
            ContentDatabase content = RepoPacks.Content;
            string icons = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!,
                "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            var used = new List<string> { "\U0001F4BC" };
            foreach (CareerDefinition career in content.Careers)
            {
                Assert.False(string.IsNullOrEmpty(career.Icon), career.Id + " no tiene \"icono\".");
                used.Add(career.Icon!);
                used.AddRange(career.Areas.Where(a => a.Icon != null).Select(a => a.Icon!));
            }

            foreach (string country in new[] { "pais.chile", "pais.argentina" })
            {
                JobSearchDefinition search = content.GetCountry(country).Economy!.JobSearch!;
                Assert.All(search.Companies, c => Assert.True(search.CompanyIcons.ContainsKey(c), c + " no tiene ícono."));
                used.AddRange(search.CompanyIcons.Values);
            }

            foreach (string icon in used.Distinct())
            {
                string file = IconFile(icon);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(icons, file + ".png")),
                    $"Falta la imagen Resources/Iconos/{file}.png del ícono {icon}.");
            }
        }

        /// <summary>El nombre del archivo de un emoji, como lo arma Unity (Emoji.cs): sus códigos en hexadecimal sin el FE0F.</summary>
        private static string IconFile(string emoji)
        {
            var codes = new List<string>();
            for (int i = 0; i < emoji.Length; i += char.IsSurrogatePair(emoji, i) ? 2 : 1)
            {
                int code = char.ConvertToUtf32(emoji, i);
                if (code != 0xFE0F)
                {
                    codes.Add(code.ToString("x"));
                }
            }

            return string.Join("-", codes);
        }

        /// <summary>Un aviso de desarrollo de software (de entrada o no), buscando en las próximas semanas.</summary>
        private static JobPosting SoftwarePosting(LifeSession session, bool entry)
        {
            for (int week = 0; week < 200; week++)
            {
                JobPosting? posting = Postings(session).FirstOrDefault(p => p.Target == "carrera.software.area.desarrollo" && (p.ExperienceMonths == 0) == entry);
                if (posting != null)
                {
                    return posting;
                }

                NextWeek(session);
            }

            throw new InvalidOperationException("No salió un aviso de desarrollo de software en 200 semanas.");
        }
    }
}

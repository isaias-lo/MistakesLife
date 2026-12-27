namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu trabajo en una sola pantalla (D16c, parte 3), listo para mostrar.</summary>
    public sealed class WorkHomeView
    {
        public WorkHomeView(string title, FreeTimeView? freeTime, string company, string role, string? icon, TeamView? team, WorkTaskView? task, string taskStory, bool canDoTask)
        {
            Title = title;
            FreeTime = freeTime;
            Company = company;
            Role = role;
            Icon = icon;
            Team = team;
            Task = task;
            TaskStory = taskStory;
            CanDoTask = canDoTask;
        }

        /// <summary>"Tu pega".</summary>
        public string Title { get; }

        /// <summary>Tu tiempo libre del mes; null si no tienes horario.</summary>
        public FreeTimeView? FreeTime { get; }

        /// <summary>Dónde trabajas: "Nodo Austral", "En una empresa mediana" o "Por tu cuenta".</summary>
        public string Company { get; }

        /// <summary>Tu cargo ("Junior · Desarrollo"); vacío si no tienes uno.</summary>
        public string Role { get; }

        /// <summary>El dibujo de tu carrera u oficio (un emoji del paquete); null si no hay.</summary>
        public string? Icon { get; }

        /// <summary>Tu jefa, cómo te ve y tus colegas; null si trabajas sin equipo.</summary>
        public TeamView? Team { get; }

        /// <summary>La tarea del mes que falta; null si ya la hiciste o tu pega no trae tareas.</summary>
        public WorkTaskView? Task { get; }

        /// <summary>De qué se trata la tarea ("La página de pagos se cae cada tanto..."); vacío sin tarea.</summary>
        public string TaskStory { get; }

        /// <summary>Si la puede hacer ahora (no, si hay un momento esperando).</summary>
        public bool CanDoTask { get; }
    }
}

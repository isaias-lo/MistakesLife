namespace MistakesLife.Core.Economy
{
    /// <summary>Lo que un aviso del portal pide y el personaje no tiene (D15-3d).</summary>
    public sealed class JobPostingFit
    {
        public JobPostingFit(bool tooYoung, bool missingDegree, bool missingRequirements, bool missingExperience)
        {
            TooYoung = tooYoung;
            MissingDegree = missingDegree;
            MissingRequirements = missingRequirements;
            MissingExperience = missingExperience;
        }

        /// <summary>No tiene la edad mínima del aviso.</summary>
        public bool TooYoung { get; }

        /// <summary>El aviso es de una carrera y no tiene su título.</summary>
        public bool MissingDegree { get; }

        /// <summary>No cumple los requisitos del área (una certificación, otro título).</summary>
        public bool MissingRequirements { get; }

        /// <summary>No tiene la experiencia que pide el cargo.</summary>
        public bool MissingExperience { get; }

        /// <summary>Le falta algo que la empresa no pasa por alto: no lo van a llamar.</summary>
        public bool Blocked => TooYoung || MissingDegree || MissingRequirements;

        /// <summary>Cumple todo lo que pide el aviso.</summary>
        public bool Meets => !Blocked && !MissingExperience;
    }
}

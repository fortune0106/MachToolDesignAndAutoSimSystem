namespace MachineAutoSim
{
    public class DataMat
    {
        public string MainId { get; set; }

        public string Name { get; set; }

        public string ParentId { get; set; }

        public string ElasticModulus { get; set; }

        public string PoissonRatio { get; set; }

        public string Density { get; set; }

        public string Conductivity { get; set; }

        public string Expansion { get; set; }

        public string SpecificHeat { get; set; }

        public DataMat() 
        {
            MainId = "";
            Name = "";
            ParentId = "";
            ElasticModulus = "";
            PoissonRatio = "";
            Density = "";
            Conductivity = "";
            Expansion = "";
            SpecificHeat = "";
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MachineAutoSim
{
    internal class CaeModel
    {
        public string MainId { get; set; }

        public string Type { get; set; }

        public string Spec { get; set; }

        public string IbePath { get; set; }

        public string JsonPath { get; set; }


        public CaeModel()
        {
            MainId = "";
            Type = "";
            Spec = "";
            IbePath = "";
            JsonPath = "";
        }
    }
}

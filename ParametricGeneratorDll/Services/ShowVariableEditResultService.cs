using ParametricGeneratorDll.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGeneratorDll.Services
{
    /// <summary>
    /// 显示变量修改结果
    /// </summary>
    public class ShowVariableEditResultService : IShowVariableEditResultService
    {

        public void ShowVariableEditResult(ObservableCollection<ParameterInfo> parameterInfos, List<OccurrenceModel> occurrenceModels)
        {

            if (occurrenceModels!=null)
            {
                foreach (OccurrenceModel occurrenceModel in occurrenceModels)
                {
                    if (occurrenceModel?.Variables != null)
                    {
                        foreach (VariableModel variableModel in occurrenceModel.Variables)
                        {
                            var sameVaribaleModel = parameterInfos.Where((p) => p.VariableModel.VariableName == variableModel.VariableName).Select(p => p.VariableModel).ToList();
                            if (sameVaribaleModel.Count > 0)
                                sameVaribaleModel[0].EditResult = variableModel.EditResult;
                        }
                    }
                  
                }
            }

        }
    }
}

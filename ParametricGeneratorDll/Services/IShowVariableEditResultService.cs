using ParametricGeneratorDll.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ParametricGeneratorDll.Services
{
    public interface IShowVariableEditResultService
    {
        /// <summary>
        /// 显示变量修改结果
        /// </summary>
        /// <param name="parameterInfos">参数对象集合</param>
        /// <param name="occurrenceModels">部件对象集合</param>
        void ShowVariableEditResult(ObservableCollection<ParameterInfo> parameterInfos, List<OccurrenceModel> occurrenceModels);
    }
}
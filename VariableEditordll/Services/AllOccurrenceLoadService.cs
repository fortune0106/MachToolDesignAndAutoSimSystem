using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AdvancedWpfTreeGrid;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 装配体所有模型部件加载
    /// </summary>
    class AllOccurrenceLoadService : IAllOccurrencesLoadService
    {
        /// <summary>
        /// 加载变量服务接口
        /// </summary>
        private ILoadVariableListService _loadVariableListService;
        public AllOccurrenceLoadService(ILoadVariableListService loadVariableListService)
        {
            _loadVariableListService = loadVariableListService;
        }
        public void LoadOccurrences(SolidEdgeAssembly.Occurrences occurrences, OccurrenceModel rootElement, OccurrenceModel parentElement, List<string> addedOccurrences ,OccurrenceSqlModel parentOccurrenceSqlModel,
            CopyLinkedVariable CopyLinkedVariable,int parentID ,ref int id)
        {
            if (occurrences != null)
            {
                foreach (SolidEdgeAssembly.Occurrence occurrence in occurrences)
                {
                    try
                    {
                        if (addedOccurrences.Contains(occurrence.OccurrenceFileName))
                            continue;
                        else
                            addedOccurrences.Add(occurrence.OccurrenceFileName);
                        id++;
                        OccurrenceSqlModel occurrenceSqlModel = new OccurrenceSqlModel()
                        {
                            OccurrenceName = Path.GetFileName(occurrence.OccurrenceFileName),
                            ID = id,
                            ParentID = parentID,
                            ImageExtension = Path.GetExtension(occurrence.OccurrenceFileName),
                        };
                        OccurrenceModel occurrenceModel = new OccurrenceModel()
                        {
                            Name = Path.GetFileName(occurrence.OccurrenceFileName),
                            Document = occurrence.OccurrenceDocument,
                            CopyLinkedVariableFromClipboard = CopyLinkedVariable,
                            HasChildNodes = true,
                            Occurrence = occurrence,
                            ImageExtension = Path.GetExtension(occurrence.OccurrenceFileName),
                            TopOccurrenceModel = rootElement,
                            IsTopAssembly = false,
                            SqlModel = occurrenceSqlModel
                        };
                        parentOccurrenceSqlModel.Children.Add(occurrenceSqlModel);
                        _loadVariableListService.LoadVariables(occurrenceModel);
                        parentElement.ChildNodes.Add(occurrenceModel);
                        if (occurrence.Subassembly)  //子装配部件
                        {
                            SolidEdgeAssembly.Occurrences subOccurrences = occurrence.OccurrenceDocument.Occurrences;
                            LoadOccurrences(subOccurrences, rootElement, occurrenceModel, addedOccurrences, occurrenceSqlModel, CopyLinkedVariable, id, ref id);
                        }
                    }
                    catch
                    {

                    }
                    

                }
            }
        }
 
    }
}

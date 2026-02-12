using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AdvancedWpfTreeGrid;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 变量表查找服务：在树形结构中按关键字搜索，自动展开祖先节点并定位匹配项
    /// </summary>
    public class VariableSearchService
    {
        private int _currentIndex = -1;
        private string _lastKeyword;
        private List<VariableModel> _cachedList;

        /// <summary>
        /// 查找下一个匹配项（名称或公式列），自动展开所在的树节点
        /// </summary>
        /// <param name="flatModel">树的平铺数据源</param>
        /// <param name="keyword">搜索关键字</param>
        /// <returns>匹配的 VariableModel，未找到返回 null</returns>
        public VariableModel FindNext(TreeGridFlatStore flatModel, string keyword)
        {
            if (flatModel == null || flatModel.Count == 0 || string.IsNullOrWhiteSpace(keyword))
                return null;

            keyword = keyword.Trim();

            // 关键字变化时重建缓存并重置索引
            if (_cachedList == null || !string.Equals(_lastKeyword, keyword, StringComparison.OrdinalIgnoreCase))
            {
                _cachedList = Tools.GetAllVariables(flatModel).Cast<VariableModel>().ToList();
                _currentIndex = -1;
                _lastKeyword = keyword;
            }

            if (_cachedList.Count == 0)
                return null;

            int count = _cachedList.Count;
            int start = _currentIndex + 1;

            // 从当前位置往后搜索，再回绕
            for (int offset = 0; offset < count; offset++)
            {
                int i = (start + offset) % count;
                if (IsMatch(_cachedList[i], keyword))
                {
                    _currentIndex = i;
                    ExpandAncestors(_cachedList[i]);
                    return _cachedList[i];
                }
            }

            return null;
        }

        /// <summary>
        /// 重置搜索状态（数据源变化时调用）
        /// </summary>
        public void Reset()
        {
            _currentIndex = -1;
            _cachedList = null;
            _lastKeyword = null;
        }

        /// <summary>
        /// 展开目标节点的所有祖先节点，使其在树中可见
        /// </summary>
        private static void ExpandAncestors(TreeGridNode node)
        {
            var parent = node.ParentNode;
            while (parent != null)
            {
                if (!parent.IsNodeExpanded)
                    parent.IsNodeExpanded = true;
                parent = parent.ParentNode;
            }
        }

        private static bool IsMatch(VariableModel vm, string keyword)
        {
            return (!string.IsNullOrEmpty(vm.DisplayName) && vm.DisplayName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                || (!string.IsNullOrEmpty(vm.Formula) && vm.Formula.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// 替换单个模型中的匹配文本，返回是否有变化
        /// </summary>
        public bool ReplaceInModel(VariableModel vm, string keyword, string replacement)
        {
            if (vm == null || string.IsNullOrWhiteSpace(keyword))
                return false;

            string pattern = Regex.Escape(keyword);
            bool changed = false;

            if (!vm.IsReadOnly
                && !string.IsNullOrEmpty(vm.DisplayName)
                && vm.DisplayName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                vm.DisplayName = Regex.Replace(vm.DisplayName, pattern, replacement, RegexOptions.IgnoreCase);
                changed = true;
            }

            if (!vm.FormalAndRangeReadOnly
                && !string.IsNullOrEmpty(vm.Formula)
                && vm.Formula.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                vm.Formula = Regex.Replace(vm.Formula, pattern, replacement, RegexOptions.IgnoreCase);
                changed = true;
            }

            if (changed)
            {
                vm.IsEdited = true;
                Reset();
            }
            return changed;
        }

        /// <summary>
        /// 批量替换所有匹配项（DisplayName 和 Formula 列），返回受影响的变量数
        /// </summary>
        public int ReplaceAll(TreeGridFlatStore flatModel, string keyword, string replacement)
        {
            if (flatModel == null || flatModel.Count == 0 || string.IsNullOrWhiteSpace(keyword))
                return 0;

            keyword = keyword.Trim();
            replacement = replacement ?? string.Empty;
            var allVars = Tools.GetAllVariables(flatModel).Cast<VariableModel>().ToList();
            string pattern = Regex.Escape(keyword);
            int count = 0;

            foreach (var vm in allVars)
            {
                bool changed = false;

                // DisplayName — 跳过只读行
                if (!vm.IsReadOnly
                    && !string.IsNullOrEmpty(vm.DisplayName)
                    && vm.DisplayName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    vm.DisplayName = Regex.Replace(vm.DisplayName, pattern, replacement, RegexOptions.IgnoreCase);
                    changed = true;
                }

                // Formula — 跳过公式只读行
                if (!vm.FormalAndRangeReadOnly
                    && !string.IsNullOrEmpty(vm.Formula)
                    && vm.Formula.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    vm.Formula = Regex.Replace(vm.Formula, pattern, replacement, RegexOptions.IgnoreCase);
                    changed = true;
                }

                if (changed)
                {
                    vm.IsEdited = true;
                    count++;
                }
            }

            Reset();   // 数据已变更，清除搜索缓存
            return count;
        }
    }
}

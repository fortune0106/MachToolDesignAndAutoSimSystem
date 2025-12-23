using System;
using System.Windows.Controls;
using SolidEdgeAssembly;

namespace ReplacementOnly.Services
{
    /// <summary>
    /// Solid Edge 服务的接口定义
    /// </summary>
    public interface ISolidEdgeService
    {
        /// <summary>
        /// 当前活跃的装配文档
        /// </summary>
        AssemblyDocument ActiveDocument { get; }

        /// <summary>
        /// 状态变化事件
        /// </summary>
        event Action<string> StatusChanged;

        /// <summary>
        /// 连接到 Solid Edge 应用
        /// </summary>
        void Connect();

        /// <summary>
        /// 打开装配文件
        /// </summary>
        void OpenAssembly(string filePath);

        /// <summary>
        /// 构建装配树
        /// </summary>
        void BuildAssemblyTree(Occurrences occurrences, ItemCollection uiNodes, ref int asmCount, ref int parCount);

        /// <summary>
        /// 替换装配或零件
        /// </summary>
        void Replace(Occurrence targetOcc, string newFilePath);

        /// <summary>
        /// 保存文档
        /// </summary>
        void Save();

        /// <summary>
        /// 获取根装配名称
        /// </summary>
        string GetRootName();

        /// <summary>
        /// 获取所有顶级零组件
        /// </summary>
        Occurrences GetOccurrences();
    }
}

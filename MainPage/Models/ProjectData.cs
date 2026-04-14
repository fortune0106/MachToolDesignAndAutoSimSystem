using System;

namespace MainPage.Models
{
    // 项目类型枚举
    public enum ProjectType
    {
        MTFD,           // 机床正向设计
        AIInference,    // AI推理
        Modeling,       // 结构建模
        CAE,            // 静动热仿真
        MBD,            // 多体动力学仿真
        Accuracy,        // 精度分配
        VirtualTuning,   // 虚拟装调
    }

    // 基础项目数据类
    public class ProjectData
    {
        public ProjectType ProjectType { get; set; }
        public string Version { get; set; } = "1.0";
        public string Name { get; set; }
        public DateTime CreatedTime { get; set; }
        public DateTime LastModifiedTime { get; set; }
        public object Data { get; set; } // 各项目特定数据
    }

    // 机床正向设计项目数据
    public class MTFDProjectData
    {
        public string MachineModel { get; set; }
        public string Description { get; set; }
        
        // 8步骤流程数据
        public int CurrentStep { get; set; } = 1;
        public string UserRequirement { get; set; } // 步骤1：用户需求
        public string DesignParametersJson { get; set; } // 步骤2：知识驱动生成的设计参数
        public string ModelFilePath { get; set; } // 步骤3：结构建模生成的模型文件路径
        public string BomData { get; set; } // BOM数据
    }

    // AI推理项目数据
    public class AIInferenceProjectData
    {
        public string ModelPath { get; set; }
        public string InputType { get; set; }
        // 添加更多AI特定字段
    }

    // 结构建模项目数据
    public class ModelingProjectData
    {
        public string ModelType { get; set; }
        public string Units { get; set; }
        // 添加更多建模特定字段
    }

    // 静动热仿真项目数据
    public class CAEProjectData
    {
        public string SimulationType { get; set; }
        public string MeshSettings { get; set; }
        // 添加更多仿真特定字段
    }

    // 多体动力学仿真项目数据
    public class MBDProjectData
    {
        public string DynamicsType { get; set; }
        public string SolverSettings { get; set; }
        // 添加更多MBD特定字段
    }

    // 精度分配项目数据
    public class AccuracyProjectData
    {
        public string AllocationMethod { get; set; }
        public string ToleranceStandard { get; set; }
        // 添加更多精度特定字段
    }
}

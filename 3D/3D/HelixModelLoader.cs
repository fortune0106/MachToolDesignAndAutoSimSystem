using System;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace MachToolDesign.Viewer3D
{
    /// <summary>
    /// HelixToolkit 3D 模型加载器 - 支持 OBJ、STL、3DS、OFF 等格式
    /// </summary>
    public class HelixModelLoader
    {
        private readonly HelixViewport3D _viewport;

        public HelixModelLoader(HelixViewport3D viewport)
        {
            _viewport = viewport ?? throw new ArgumentNullException(nameof(viewport));
        }

        /// <summary>
        /// 加载 3D 模型文件
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        /// <returns>加载是否成功</returns>
        public bool LoadModel(string filePath)
        {
            try
            {
                // 清空当前场景
                ClearScene();

                string ext = System.IO.Path.GetExtension(filePath).ToLower();
                Model3D model = null;

                switch (ext)
                {
                    case ".obj":
                        model = LoadObjFile(filePath);
                        break;
                    case ".stl":
                        model = LoadStlFile(filePath);
                        break;
                    case ".3ds":
                        model = LoadGenericFile(filePath);
                        break;
                    case ".off":
                        model = LoadGenericFile(filePath);
                        break;
                    default:
                        throw new NotSupportedException($"不支持的文件格式: {ext}");
                }

                if (model != null)
                {
                    AddModelToScene(model);
                    ResetCamera();
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                throw new Exception($"加载模型失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 加载 OBJ 文件
        /// </summary>
        private Model3D LoadObjFile(string filePath)
        {
            var importer = new ModelImporter();
            return importer.Load(filePath);
        }

        /// <summary>
        /// 加载 STL 文件
        /// </summary>
        private Model3D LoadStlFile(string filePath)
        {
            var reader = new StLReader();
            var model = reader.Read(filePath);
            return model;
        }

        /// <summary>
        /// 加载通用格式文件
        /// </summary>
        private Model3D LoadGenericFile(string filePath)
        {
            var importer = new ModelImporter();
            return importer.Load(filePath);
        }

        /// <summary>
        /// 将模型添加到场景
        /// </summary>
        private void AddModelToScene(Model3D model)
        {
            var modelVisual = new ModelVisual3D { Content = model };
            _viewport.Children.Add(modelVisual);
        }

        /// <summary>
        /// 清空场景（保留灯光和坐标轴）
        /// </summary>
        public void ClearScene()
        {
            // 移除所有 ModelVisual3D（保留内置元素）
            for (int i = _viewport.Children.Count - 1; i >= 0; i--)
            {
                if (_viewport.Children[i] is ModelVisual3D visual && 
                    visual.Content is Model3DGroup == false)
                {
                    _viewport.Children.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// 重置相机到默认视角
        /// </summary>
        public void ResetCamera()
        {
            // 使用 Dispatcher 确保在 UI 线程上执行，并延迟以确保模型已完全加载
            _viewport.Dispatcher.BeginInvoke(new Action(() =>
            {
                _viewport.ZoomExtents(300);
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        /// <summary>
        /// 检查文件格式是否被 HelixToolkit 支持
        /// </summary>
        public static bool IsSupportedFormat(string extension)
        {
            extension = extension.ToLower();
            return extension == ".obj" || 
                   extension == ".stl" || 
                   extension == ".3ds" || 
                   extension == ".off";
        }
    }
}

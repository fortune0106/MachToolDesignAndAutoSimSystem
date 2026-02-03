using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 属性处理服务
    /// </summary>
    class PropertyHandlerService : IPropertyHandlerService
    {

        public string GetPropertyValue(dynamic document, string propertyName)
        {
            string value = "";
            try
            {
                if (document != null)
                {
                    SolidEdgeFramework.PropertySets propertySets = document.Properties;
                    SolidEdgeFramework.Properties properties = propertySets.Item("Custom");
                    SolidEdgeFramework.Property property = properties.Item(propertyName);
                    value = ((dynamic)property).Value;
                }
            }
            catch
            {

            }
            return value;
        }

        public void SetPropertyValue(dynamic document, string propertyName, string propertyValue)
        {
            try
            {
                if (document != null)
                {
                    SolidEdgeFramework.PropertySets propertySets = document.Properties;
                    SolidEdgeFramework.Properties properties = propertySets.Item("Custom");
                    properties.Add(propertyName, propertyValue);
                }
            }
            catch
            {

            }
        }
    }
}

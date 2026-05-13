using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MachineAutoSim
{
    public interface IFace1
    {
        /// <summary>
        /// 获取所有数据
        /// </summary>
        /// <typeparam name="T">实体类</typeparam>
        /// <param name="sql">sql语句</param>
        /// <param name="param">sql参数</param>
        /// <returns>List<T></returns>
        List<T> Query<T>(string sql, object param);

        /// <summary>
        /// 获取单条数据没有返回默认值
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sql"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        T QuerySingleOrDefault<T>(string sql, object param);

        /// <summary>
        /// 查询第一个数据没有返回默认值
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sql"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        T QueryFirstOrDefault<T>(string sql, object param);

        /// <summary>
        /// 增、删、改
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        void Execute(string sql, object param);
    }
}

using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;


namespace MachineAutoSim
{
    public class SqlHelp:IFace1
    {
        /// <summary>
        /// 连接字符串
        /// </summary>
        public static string connString = "";

        /// <summary>
        /// 构造函数  创建连接字符串
        /// </summary>
        public SqlHelp()
        {
            if (string.IsNullOrEmpty(connString))
            {
                connString = String.Format("Data Source={0};port={1};Initial Catalog={2};user id={3};password={4};Charset=utf8;",
                    ConfigurationManager.AppSettings["DataSource"], ConfigurationManager.AppSettings["Port"], ConfigurationManager.AppSettings["DataName"],
                    ConfigurationManager.AppSettings["UserName"], ConfigurationManager.AppSettings["Pwd"]);
            }
        }
        
        public List<T> Query<T>(string sql, object param)
        {
            using (IDbConnection conn = new MySqlConnection(connString))
            {
                return conn.Query<T>(sql, param).ToList();
            }
        }

        /// <summary>
        /// 查询第一个数据没有返回默认值
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        public T QueryFirstOrDefault<T>(string sql, object param)
        {
            using (IDbConnection conn = new MySqlConnection(connString))
            {
                return conn.QueryFirstOrDefault<T>(sql, param);
            }
        }

        /// <summary>
        /// 查询单条数据没有返回默认值
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        public T QuerySingleOrDefault<T>(string sql, object param)
        {
            using (IDbConnection conn = new MySqlConnection(connString))
            {
                return conn.QuerySingleOrDefault<T>(sql, param);
            }
        }

        /// <summary>
        /// 增删改
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        public void Execute(string sql, object param)
        {
            using (IDbConnection conn = new MySqlConnection(connString))
            {
                conn.Execute(sql, param);
            }
        }
    }
}

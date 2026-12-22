using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public static class DBHelper
    {
        private static string _connectionString = "Server=localhost;Database=MegaWord_Slash;Integrated Security=True;";

        public static string ConnectionString
        {
            get => _connectionString;
            set => _connectionString = value;
        }

        /// <summary>
        /// 创建并打开数据库连接
        /// </summary>
        public static async Task<SqlConnection> CreateConnectionAsync()
        {
            var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            return connection;
        }

        /// <summary>
        /// 执行查询并返回DataTable
        /// </summary>
        public static async Task<DataTable> ExecuteQueryAsync(string sql, params SqlParameter[] parameters)
        {
            using (var connection = await CreateConnectionAsync())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);

                var dataTable = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                {
                    await Task.Run(() => adapter.Fill(dataTable));
                }
                return dataTable;
            }
        }

        /// <summary>
        /// 执行非查询操作
        /// </summary>
        public static async Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[] parameters)
        {
            using (var connection = await CreateConnectionAsync())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return await command.ExecuteNonQueryAsync();
            }
        }

        /// <summary>
        /// 执行查询并返回单个值
        /// </summary>
        public static async Task<object> ExecuteScalarAsync(string sql, params SqlParameter[] parameters)
        {
            using (var connection = await CreateConnectionAsync())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return await command.ExecuteScalarAsync();
            }
        }

        /// <summary>
        /// 测试数据库连接
        /// </summary>
        public static async Task<bool> TestConnectionAsync()
        {
            try
            {
                using (var connection = await CreateConnectionAsync())
                {
                    return connection.State == ConnectionState.Open;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
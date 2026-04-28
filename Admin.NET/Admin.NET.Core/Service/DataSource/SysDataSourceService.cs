// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Admin.NET.Core;
using Mapster;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.Data;

namespace Admin.NET.Core.Service;

/// <summary>
/// 数据源管理服务
/// </summary>
[ApiDescriptionSettings("开发工具", Tag = "数据源管理")]
public class SysDataSourceService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<SysDataSource> _rep;

    public SysDataSourceService(SqlSugarRepository<SysDataSource> rep)
    {
        _rep = rep;
    }

    /// <summary>
    /// 分页获取数据源列表
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("page")]
    [ApiDescriptionSettings(Name = "分页")]
    public async Task<SqlSugarPagedList<SysDataSource>> Page([FromBody] PageDataSourceInput input)
    {
        var query = _rep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Name), u => u.Name.Contains(input.Name))
            .WhereIF(!string.IsNullOrWhiteSpace(input.DbType), u => u.DbType == input.DbType)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Status), u => u.Status == input.Status)
            .OrderBy(u => u.CreateTime, OrderByType.Desc);
        return await query.ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 新增数据源
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("add")]
    [ApiDescriptionSettings(Name = "新增")]
    public async Task<long> Add([FromBody] AddDataSourceInput input)
    {
        var dataSource = input.Adapt<SysDataSource>();
        return await _rep.InsertReturnIdentityAsync(dataSource);
    }

    /// <summary>
    /// 编辑数据源
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPut("update")]
    [ApiDescriptionSettings(Name = "编辑")]
    public async Task Update([FromBody] UpdateDataSourceInput input)
    {
        var dataSource = input.Adapt<SysDataSource>();
        await _rep.UpdateAsync(dataSource);
    }

    /// <summary>
    /// 删除数据源
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpDelete("delete")]
    [ApiDescriptionSettings(Name = "删除")]
    public async Task Delete([FromBody] BaseIdInput input)
    {
        await _rep.DeleteByIdAsync(input.Id);
    }

    /// <summary>
    /// 获取数据源详情
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpGet("detail")]
    [ApiDescriptionSettings(Name = "详情")]
    public async Task<SysDataSource> Detail([FromQuery] BaseIdInput input)
    {
        return await _rep.GetByIdAsync(input.Id);
    }

    /// <summary>
    /// 测试数据源连接
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("testConnection")]
    [ApiDescriptionSettings(Name = "测试连接")]
    public async Task<AdminResult<object>> TestConnection([FromBody] TestDataSourceConnectionInput input)
    {
        try
        {
            // 使用SqlSugar测试连接
            var db = new SqlSugarClient(new ConnectionConfig
            {
                ConnectionString = input.ConnectionString,
                DbType = GetDbType(input.DbType),
                IsAutoCloseConnection = true
            });

            // 测试连接
            string testSql = input.DbType == "Oracle" ? "SELECT 1 FROM DUAL" : "SELECT 1";
            await db.Ado.ExecuteCommandAsync(testSql);
            return new AdminResult<object>
            {
                Code = 200,
                Type = "success",
                Message = "",
                Result = new { success = true, message = "连接成功" }
            };
        }
        catch (Exception ex)
        {
            // 检查是否是缺少数据库驱动程序的错误
            if (ex.Message.Contains("Could not load file or assembly") || 
                ex.Message.Contains("无法加载文件或程序集") ||
                ex.Message.Contains("The type initializer for") ||
                ex.Message.Contains("类型初始值设定项引发异常"))
            {
                return new AdminResult<object>
                {
                    Code = 200,
                    Type = "success",
                    Message = "",
                    Result = new { 
                        success = false, 
                        message = $"缺少{input.DbType}数据库驱动程序，请安装相应的驱动程序后再试。错误信息：{ex.Message}"
                    }
                };
            }
            // 其他错误
            return new AdminResult<object>
            {
                Code = 200,
                Type = "success",
                Message = "",
                Result = new { success = false, message = ex.Message }
            };
        }
    }

    /// <summary>
    /// 获取SQL查询的列名
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("getColumnNames")]
    [ApiDescriptionSettings(Name = "获取列名")]
    public async Task<AdminResult<List<string>>> GetColumnNames([FromBody] GetColumnNamesInput input)
    {
        SqlSugarClient db = null;
        try
        {
            // 获取数据源
            var dataSource = await _rep.GetByIdAsync(input.DataSourceId);
            if (dataSource == null)
            {
                return new AdminResult<List<string>>
                {
                    Code = 500,
                    Type = "error",
                    Message = "数据源不存在",
                    Result = null
                };
            }

            // 创建SqlSugar客户端
            db = new SqlSugarClient(new ConnectionConfig
            {
                ConnectionString = dataSource.ConnectionString,
                DbType = GetDbType(dataSource.DbType),
                IsAutoCloseConnection = true
            });

            // 设置命令超时时间为30秒
            db.Ado.CommandTimeOut = 30;

            var columnNames = new List<string>();

            // 尝试使用SchemaOnly方式获取列名（适用于所有数据库，即使表为空也能获取列名）
            try
            {
                var cmd = db.Ado.GetCommand(input.Sql, null);
                cmd.CommandType = System.Data.CommandType.Text;

                using (var reader = await Task.Run(() => cmd.ExecuteReader(System.Data.CommandBehavior.SchemaOnly)))
                {
                    var schemaTable = reader.GetSchemaTable();
                    if (schemaTable != null)
                    {
                        foreach (DataRow row in schemaTable.Rows)
                        {
                            var columnName = row["ColumnName"]?.ToString();
                            if (!string.IsNullOrEmpty(columnName))
                            {
                                columnNames.Add(columnName);
                            }
                        }
                    }
                }
            }
            catch
            {
                // 如果SchemaOnly方式失败，回退到查询数据方式
                columnNames = await GetColumnNamesFromData(db, input.Sql, dataSource.DbType);
            }

            return new AdminResult<List<string>>
            {
                Code = 200,
                Type = "success",
                Message = "",
                Result = columnNames
            };
        }
        catch (Exception ex)
        {
            return new AdminResult<List<string>>
            {
                Code = 500,
                Type = "error",
                Message = ex.Message,
                Result = null
            };
        }
    }

    /// <summary>
    /// 通过查询数据获取列名（回退方案）
    /// </summary>
    private async Task<List<string>> GetColumnNamesFromData(SqlSugarClient db, string sql, string dbTypeStr)
    {
        var columnNames = new List<string>();
        var dbType = GetDbType(dbTypeStr);
        
        // 根据数据库类型添加LIMIT/TOP，只查询一行数据获取列名
        var limitedSql = sql;
        var upperSql = sql.ToUpper().Trim();
        
        if (dbType == SqlSugar.DbType.SqlServer)
        {
            // SQL Server: 在SELECT后添加TOP 1
            if (upperSql.StartsWith("SELECT "))
            {
                limitedSql = "SELECT TOP 1 " + sql.Substring(7);
            }
        }
        else if (dbType == SqlSugar.DbType.Oracle)
        {
            // Oracle: 在外层包装添加 WHERE ROWNUM <= 1
            limitedSql = $"SELECT * FROM ({sql}) WHERE ROWNUM <= 1";
        }
        else
        {
            // MySQL/PostgreSQL/SQLite等：添加 LIMIT 1
            limitedSql = sql + " LIMIT 1";
        }
        
        var result = await db.Ado.SqlQueryAsync<dynamic>(limitedSql);

        // 获取列名（从第一行结果中获取）
        if (result.Count > 0)
        {
            var firstRow = result[0];
            if (firstRow is IDictionary<string, object> dict)
            {
                columnNames = dict.Keys.ToList();
            }
        }

        return columnNames;
    }

    /// <summary>
    /// 执行SQL查询
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("executeSql")]
    [ApiDescriptionSettings(Name = "执行SQL")]
    public async Task<AdminResult<object>> ExecuteSql([FromBody] ExecuteSqlInput input)
    {
        SysDataSource dataSource = null;
        SqlSugarClient db = null;
        var startTime = DateTime.Now;
        string actualSql = null;
        try
        {
            // 获取数据源
            dataSource = await _rep.GetByIdAsync(input.DataSourceId);
            if (dataSource == null)
            {
                return new AdminResult<object>
                {
                    Code = 500,
                    Type = "error",
                    Message = "数据源不存在",
                    Result = null
                };
            }

            // 创建SqlSugar客户端，设置300秒命令超时
            db = new SqlSugarClient(new ConnectionConfig
            {
                ConnectionString = dataSource.ConnectionString,
                DbType = GetDbType(dataSource.DbType),
                IsAutoCloseConnection = true
            });

            // 设置命令超时时间为300秒（5分钟）
            db.Ado.CommandTimeOut = 300;
            
            // SQL执行前日志，捕获实际执行的SQL
            db.Aop.OnLogExecuting = (sql, pars) =>
            {
                actualSql = UtilMethods.GetNativeSql(sql, pars);
                var log = $"【报表SQL查询 - {DateTime.Now}】\r\n【数据源】：{dataSource.Name}\r\n【SQL】：{actualSql}";
                Log.Information(log);
            };
            
            var result = await db.Ado.SqlQueryAsync<dynamic>(input.Sql);

            // 执行时间
            var elapsed = (DateTime.Now - startTime).TotalSeconds;
            
            // 将结果转换为小写字段名，确保前端能正确匹配
            var resultList = new List<Dictionary<string, object>>();
            foreach (var item in result)
            {
                var dict = new Dictionary<string, object>();
                if (item is IDictionary<string, object> itemDict)
                {
                    foreach (var kvp in itemDict)
                    {
                        dict[kvp.Key.ToLower()] = kvp.Value;
                    }
                }
                resultList.Add(dict);
            }

            // 执行完成日志（仅记录SQL和耗时，不记录返回值）
            var finishLog = $"【报表SQL查询完成 - {DateTime.Now}】\r\n【数据源】：{dataSource.Name}\r\n【耗时】：{elapsed:F2}秒\r\n【返回行数】：{resultList.Count}";
            Log.Information(finishLog);

            // 返回查询结果，SQL已在message中（包含换行符，日志层会处理）
            return new AdminResult<object>
            {
                Code = 200,
                Type = "success",
                Message = actualSql ?? input.Sql,
                Result = resultList
            };
        }
        catch (Exception ex)
        {
            // 错误日志（记录SQL和错误信息）
            var errorLog = $"【报表SQL查询错误 - {DateTime.Now}】\r\n【数据源】：{dataSource?.Name}\r\n【错误】：{ex.Message}";
            Log.Error(errorLog, ex);
            
            return new AdminResult<object>
            {
                Code = 500,
                Type = "error",
                Message = ex.Message,
                Result = null
            };
        }
    }

    /// <summary>
    /// 获取数据库类型
    /// </summary>
    /// <param name="dbType"></param>
    /// <returns></returns>
    private SqlSugar.DbType GetDbType(string dbType)
    {
        switch (dbType)
        {
            case "MySQL":
                return SqlSugar.DbType.MySql;
            case "SqlServer":
                return SqlSugar.DbType.SqlServer;
            case "PostgreSQL":
                return SqlSugar.DbType.PostgreSQL;
            case "Oracle":
                return SqlSugar.DbType.Oracle;
            case "Sqlite":
                return SqlSugar.DbType.Sqlite;
            default:
                throw new Exception("不支持的数据库类型");
        }
    }
}

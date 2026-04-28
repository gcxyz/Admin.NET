// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Core.Service;

/// <summary>
/// 分页查询数据源
/// </summary>
public class PageDataSourceInput : BasePageInput
{
    /// <summary>
    /// 数据源名称
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// 数据库类型
    /// </summary>
    public string DbType { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public string Status { get; set; }
}

/// <summary>
/// 新增数据源
/// </summary>
public class AddDataSourceInput
{
    /// <summary>
    /// 数据源名称
    /// </summary>
    [Required(ErrorMessage = "数据源名称不能为空")]
    public string Name { get; set; }

    /// <summary>
    /// 数据库类型
    /// </summary>
    [Required(ErrorMessage = "数据库类型不能为空")]
    public string DbType { get; set; }

    /// <summary>
    /// 连接字符串
    /// </summary>
    [Required(ErrorMessage = "连接字符串不能为空")]
    public string ConnectionString { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [Required(ErrorMessage = "状态不能为空")]
    public string Status { get; set; }
}

/// <summary>
/// 编辑数据源
/// </summary>
public class UpdateDataSourceInput : AddDataSourceInput
{
    /// <summary>
    /// 主键
    /// </summary>
    [Required(ErrorMessage = "主键不能为空")]
    public long Id { get; set; }
}

/// <summary>
/// 测试连接
/// </summary>
public class TestDataSourceConnectionInput
{
    /// <summary>
    /// 数据库类型
    /// </summary>
    [Required(ErrorMessage = "数据库类型不能为空")]
    public string DbType { get; set; }

    /// <summary>
    /// 连接字符串
    /// </summary>
    [Required(ErrorMessage = "连接字符串不能为空")]
    public string ConnectionString { get; set; }
}

/// <summary>
/// 执行SQL
/// </summary>
public class ExecuteSqlInput
{
    /// <summary>
    /// 数据源ID
    /// </summary>
    [Required(ErrorMessage = "数据源ID不能为空")]
    public long DataSourceId { get; set; }

    /// <summary>
    /// SQL语句
    /// </summary>
    [Required(ErrorMessage = "SQL语句不能为空")]
    public string Sql { get; set; }
}

/// <summary>
/// 获取列名输入参数
/// </summary>
public class GetColumnNamesInput
{
    /// <summary>
    /// 数据源ID
    /// </summary>
    [Required(ErrorMessage = "数据源ID不能为空")]
    public long DataSourceId { get; set; }

    /// <summary>
    /// SQL语句
    /// </summary>
    [Required(ErrorMessage = "SQL语句不能为空")]
    public string Sql { get; set; }
}

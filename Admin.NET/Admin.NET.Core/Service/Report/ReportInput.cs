// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Core.Service;

/// <summary>
/// 分页查询报表
/// </summary>
public class PageReportInput : BasePageInput
{
    /// <summary>
    /// 报表名称
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// 数据源ID
    /// </summary>
    public long? DataSourceId { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public string Status { get; set; }

    /// <summary>
    /// 菜单
    /// </summary>
    public string Menu { get; set; }
}

/// <summary>
/// 新增报表
/// </summary>
public class AddReportInput
{
    /// <summary>
    /// 报表名称
    /// </summary>
    [Required(ErrorMessage = "报表名称不能为空")]
    public string Name { get; set; }

    /// <summary>
    /// 数据源ID
    /// </summary>
    public long? DataSourceId { get; set; }

    /// <summary>
    /// 数据源名称
    /// </summary>
    public string DataSourceName { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// 报表SQL
    /// </summary>
    [Required(ErrorMessage = "报表SQL不能为空")]
    public string Sql { get; set; }

    /// <summary>
    /// 字段配置
    /// </summary>
    public string FieldConfig { get; set; }

    /// <summary>
    /// 参数配置
    /// </summary>
    public string ParamConfig { get; set; }

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 状态
    /// </summary>
    [Required(ErrorMessage = "状态不能为空")]
    public string Status { get; set; }

    /// <summary>
    /// 菜单
    /// </summary>
    public string Menu { get; set; }
}

/// <summary>
/// 编辑报表
/// </summary>
public class UpdateReportInput : AddReportInput
{
    /// <summary>
    /// 主键
    /// </summary>
    [Required(ErrorMessage = "主键不能为空")]
    public long Id { get; set; }
}

/// <summary>
/// 删除报表
/// </summary>
public class DeleteReportInput
{
    /// <summary>
    /// 主键
    /// </summary>
    [Required(ErrorMessage = "主键不能为空")]
    public long Id { get; set; }
}

/// <summary>
/// 报表详情
/// </summary>
public class DetailReportInput
{
    /// <summary>
    /// 主键
    /// </summary>
    [Required(ErrorMessage = "主键不能为空")]
    public long Id { get; set; }
}

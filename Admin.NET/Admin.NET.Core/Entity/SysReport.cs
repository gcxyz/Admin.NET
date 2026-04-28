// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Admin.NET.Core.Entity;
using SqlSugar;

namespace Admin.NET.Core.Entity;

/// <summary>
/// 报表管理
/// </summary>
[SugarTable("sys_report")]
public class SysReport : EntityBase
{
    /// <summary>
    /// 报表名称
    /// </summary>
    [SugarColumn(ColumnDescription = "报表名称")]
    public string Name { get; set; }

    /// <summary>
    /// 数据源ID
    /// </summary>
    [SugarColumn(ColumnDescription = "数据源ID")]
    public long? DataSourceId { get; set; }

    /// <summary>
    /// 数据源名称
    /// </summary>
    [SugarColumn(ColumnDescription = "数据源名称")]
    public string DataSourceName { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    [SugarColumn(ColumnDescription = "描述")]
    public string Description { get; set; }

    /// <summary>
    /// 报表SQL
    /// </summary>
    [SugarColumn(ColumnDescription = "报表SQL", ColumnDataType = "text")]
    public string Sql { get; set; }

    /// <summary>
    /// 字段配置
    /// </summary>
    [SugarColumn(ColumnDescription = "字段配置", ColumnDataType = "text")]
    public string FieldConfig { get; set; }

    /// <summary>
    /// 参数配置
    /// </summary>
    [SugarColumn(ColumnDescription = "参数配置", ColumnDataType = "text")]
    public string ParamConfig { get; set; }

    /// <summary>
    /// 是否启用
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 状态
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public string Status { get; set; }

    /// <summary>
    /// 菜单
    /// </summary>
    [SugarColumn(ColumnDescription = "菜单")]
    public string Menu { get; set; }

    /// <summary>
    /// 菜单生成时间
    /// </summary>
    [SugarColumn(ColumnDescription = "菜单生成时间")]
    public DateTime? MenuTime { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    [SugarColumn(ColumnDescription = "创建时间")]
    public override DateTime CreateTime { get; set; }

    /// <summary>
    /// 更新时间
    /// </summary>
    [SugarColumn(ColumnDescription = "更新时间")]
    public override DateTime? UpdateTime { get; set; }

    /// <summary>
    /// 创建人
    /// </summary>
    [SugarColumn(ColumnDescription = "创建人")]
    public override long? CreateUserId { get; set; }

    /// <summary>
    /// 更新人
    /// </summary>
    [SugarColumn(ColumnDescription = "更新人")]
    public override long? UpdateUserId { get; set; }
}

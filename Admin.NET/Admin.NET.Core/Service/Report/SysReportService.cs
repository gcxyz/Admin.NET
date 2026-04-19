// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Admin.NET.Core;
using Admin.NET.Core.Entity;
using Mapster;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Core.Service;

/// <summary>
/// 报表管理服务
/// </summary>
[ApiDescriptionSettings("报表管理", Tag = "报表管理")]
public class SysReportService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<SysReport> _rep;

    public SysReportService(SqlSugarRepository<SysReport> rep)
    {
        _rep = rep;
    }

    /// <summary>
    /// 分页获取报表列表
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("page")]
    [ApiDescriptionSettings(Name = "分页")]
    public async Task<SqlSugarPagedList<SysReport>> Page([FromBody] PageReportInput input)
    {
        var query = _rep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Name), u => u.Name.Contains(input.Name))
            .WhereIF(input.DataSourceId != null, u => u.DataSourceId == input.DataSourceId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Status), u => u.Status == input.Status)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Menu), u => u.Menu == input.Menu)
            .OrderBy(u => u.CreateTime, OrderByType.Desc);
        return await query.ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 新增报表
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("add")]
    [ApiDescriptionSettings(Name = "新增")]
    public async Task<long> Add([FromBody] AddReportInput input)
    {
        var report = input.Adapt<SysReport>();
        return await _rep.InsertReturnIdentityAsync(report);
    }

    /// <summary>
    /// 编辑报表
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPut("update")]
    [ApiDescriptionSettings(Name = "编辑")]
    public async Task Update([FromBody] UpdateReportInput input)
    {
        var report = input.Adapt<SysReport>();
        await _rep.UpdateAsync(report);
    }

    /// <summary>
    /// 删除报表
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpDelete("delete")]
    [ApiDescriptionSettings(Name = "删除")]
    public async Task Delete([FromBody] DeleteReportInput input)
    {
        await _rep.DeleteByIdAsync(input.Id);
    }

    /// <summary>
    /// 获取报表详情
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpGet("detail")]
    [ApiDescriptionSettings(Name = "详情")]
    public async Task<SysReport> Detail([FromQuery] DetailReportInput input)
    {
        return await _rep.GetByIdAsync(input.Id);
    }
}

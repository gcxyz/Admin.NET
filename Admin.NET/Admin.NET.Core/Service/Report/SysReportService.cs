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
    private readonly SqlSugarRepository<SysMenu> _menuRep;
    private readonly SqlSugarRepository<SysRoleMenu> _roleMenuRep;
    private readonly SqlSugarRepository<SysRole> _roleRep;
    private readonly SqlSugarRepository<SysTenantMenu> _tenantMenuRep;
    private readonly SysCacheService _sysCacheService;
    private readonly UserManager _userManager;

    public SysReportService(SqlSugarRepository<SysReport> rep, SqlSugarRepository<SysMenu> menuRep,
        SqlSugarRepository<SysRoleMenu> roleMenuRep, SqlSugarRepository<SysRole> roleRep,
        SqlSugarRepository<SysTenantMenu> tenantMenuRep,
        SysCacheService sysCacheService, UserManager userManager)
    {
        _rep = rep;
        _menuRep = menuRep;
        _roleMenuRep = roleMenuRep;
        _roleRep = roleRep;
        _tenantMenuRep = tenantMenuRep;
        _sysCacheService = sysCacheService;
        _userManager = userManager;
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
        // 记录创建时间
        report.CreateTime = DateTime.Now;
        report.UpdateTime = DateTime.Now;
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
        // 先获取现有记录
        var existingReport = await _rep.GetByIdAsync(input.Id);
        if (existingReport == null) throw Oops.Oh("报表不存在");

        // 更新业务字段，保留原有的创建时间和创建人信息
        existingReport.Name = input.Name;
        existingReport.DataSourceId = input.DataSourceId;
        existingReport.DataSourceName = input.DataSourceName;
        existingReport.Description = input.Description;
        existingReport.Sql = input.Sql;
        existingReport.FieldConfig = input.FieldConfig;
        existingReport.ParamConfig = input.ParamConfig;
        existingReport.Enabled = input.Enabled;
        existingReport.Status = input.Status;
        existingReport.UpdateTime = DateTime.Now;

        await _rep.UpdateAsync(existingReport);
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

    /// <summary>
    /// 生成/删除菜单
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("generateMenu")]
    [ApiDescriptionSettings(Name = "生成菜单")]
    public async Task GenerateMenu([FromBody] DeleteReportInput input)
    {
        var report = await _rep.GetByIdAsync(input.Id);
        if (report == null) throw Oops.Oh("报表不存在");

        // 查找报表中心菜单（父级菜单）
        var parentMenu = await _menuRep.GetFirstAsync(m => m.Title == "报表中心" && m.Type == MenuTypeEnum.Dir);
        if (parentMenu == null) throw Oops.Oh("未找到「报表中心」菜单，请先创建");

        // 解析menu字段，支持多种格式：纯数字、带#号前缀的数字、带其他文本的值
        long existingMenuId = 0;
        bool hasValidMenuId = false;
        
        if (!string.IsNullOrEmpty(report.Menu))
        {
            // 先尝试直接解析
            if (long.TryParse(report.Menu, out existingMenuId))
            {
                hasValidMenuId = true;
            }
            else
            {
                // 尝试提取数字（处理 #797775515295813 这样的格式）
                var match = System.Text.RegularExpressions.Regex.Match(report.Menu, @"\d+");
                if (match.Success && long.TryParse(match.Value, out existingMenuId))
                {
                    hasValidMenuId = true;
                }
            }
        }

        if (hasValidMenuId)
        {
            // 已生成过菜单（Menu字段存储的是有效的菜单ID），执行删除操作
            await _menuRep.DeleteByIdAsync(existingMenuId);
            // 删除角色菜单关联
            var superAdminRole = await _roleRep.GetFirstAsync(r => r.Code == "sys_admin");
            if (superAdminRole != null)
            {
                await _roleMenuRep.DeleteAsync(rm => rm.RoleId == superAdminRole.Id && rm.MenuId == existingMenuId);
            }
            // 删除租户菜单关联
            await _tenantMenuRep.DeleteAsync(tm => tm.MenuId == existingMenuId);
            // 使用UpdateColumns只更新指定列，避免其他列被置空
            await _rep.AsUpdateable().SetColumns(it => new SysReport { Menu = "", MenuTime = null })
                .Where(it => it.Id == report.Id)
                .ExecuteCommandAsync();
            // 清除菜单缓存
            _sysCacheService.Remove("sys_menu:1300000000101");
        }
        else
        {
            // 未生成过菜单（Menu为空或非数字ID），创建新菜单
            // 注意：如果Menu有非数字值（如旧数据"已生成"、"未生成"），也走此分支
            var maxOrderNo = await _menuRep.AsQueryable().Where(m => m.Pid == parentMenu.Id).MaxAsync(m => m.OrderNo);
            
            // 生成一个唯一的菜单ID（使用雪花算法）
            var menuId = YitIdHelper.NextId();
            
            var menu = new SysMenu
            {
                Id = menuId,
                Pid = parentMenu.Id,
                Type = MenuTypeEnum.Menu,
                Name = $"report_{report.Id}",
                Path = $"/report/preview/{report.Id}",
                Component = "/report/preview.vue",
                Title = report.Name,
                Icon = "ele-Document",
                OrderNo = maxOrderNo + 10,
                Status = StatusEnum.Enable,
                IsKeepAlive = true,
                IsHide = false,
                IsIframe = false,
                IsAffix = false,
                Remark = $"报表ID:{report.Id}"
            };
            
            await _menuRep.InsertAsync(menu);
            
            // 获取当前租户ID
            var tenantId = _userManager.TenantId;
            if (tenantId > 0)
            {
                // 将菜单关联到当前租户
                var tenantMenuId = YitIdHelper.NextId();
                await _tenantMenuRep.InsertAsync(new SysTenantMenu { Id = tenantMenuId, TenantId = tenantId, MenuId = menuId });
                // 同时关联父级菜单（报表中心）
                var parentTenantExists = await _tenantMenuRep.GetFirstAsync(tm => tm.TenantId == tenantId && tm.MenuId == parentMenu.Id);
                if (parentTenantExists == null)
                {
                    var parentTenantMenuId = YitIdHelper.NextId();
                    await _tenantMenuRep.InsertAsync(new SysTenantMenu { Id = parentTenantMenuId, TenantId = tenantId, MenuId = parentMenu.Id });
                }
            }
            
            // 获取超级管理员角色
            var superAdminRole = await _roleRep.GetFirstAsync(r => r.Code == "sys_admin");
            if (superAdminRole != null)
            {
                // 为超级管理员角色授予新菜单权限
                await _roleMenuRep.InsertAsync(new SysRoleMenu { RoleId = superAdminRole.Id, MenuId = menuId });
                // 同时授予父级菜单权限（报表中心）
                var parentExists = await _roleMenuRep.GetFirstAsync(rm => rm.RoleId == superAdminRole.Id && rm.MenuId == parentMenu.Id);
                if (parentExists == null)
                {
                    await _roleMenuRep.InsertAsync(new SysRoleMenu { RoleId = superAdminRole.Id, MenuId = parentMenu.Id });
                }
            }
            
            // 使用UpdateColumns只更新指定列
            await _rep.AsUpdateable().SetColumns(it => new SysReport { Menu = menuId.ToString(), MenuTime = DateTime.Now })
                .Where(it => it.Id == report.Id)
                .ExecuteCommandAsync();
            
            // 清除菜单缓存
            _sysCacheService.Remove("sys_menu:1300000000101");
        }
    }
}

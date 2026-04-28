using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 角色权限关联实体类
/// 实现角色与权限的多对多关系
/// </summary>
public class RolePermission
{
    /// <summary>
    /// 角色ID
    /// </summary>
    public Guid RoleId { get; set; }

    /// <summary>
    /// 权限ID
    /// </summary>
    public Guid PermissionId { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 导航属性：关联角色
    /// </summary>
    public virtual Role? Role { get; set; }

    /// <summary>
    /// 导航属性：关联权限
    /// </summary>
    public virtual Permission? Permission { get; set; }
}

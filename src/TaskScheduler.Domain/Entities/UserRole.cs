using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 用户角色关联实体类
/// 实现用户与角色的多对多关系
/// </summary>
public class UserRole
{
    /// <summary>
    /// 用户ID
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// 角色ID
    /// </summary>
    public Guid RoleId { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 导航属性：关联用户
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// 导航属性：关联角色
    /// </summary>
    public virtual Role? Role { get; set; }
}

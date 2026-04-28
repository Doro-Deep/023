using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 角色实体类
/// 定义系统中的角色，用于权限分级管理
/// 权限等级说明：
/// - 超级管理员(SUPER_ADMIN)：拥有所有权限
/// - 管理员(ADMIN)：可以管理任务、用户、角色
/// - 操作员(OPERATOR)：可以管理任务，但不能管理用户和角色
/// - 查看者(VIEWER)：只能查看任务和日志，不能执行操作
/// </summary>
public class Role
{
    /// <summary>
    /// 角色唯一标识ID
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// 角色编码（英文标识）
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string RoleCode { get; set; } = string.Empty;

    /// <summary>
    /// 角色名称（中文显示名）
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;

    /// <summary>
    /// 角色描述
    /// </summary>
    [MaxLength(200)]
    public string? Description { get; set; }

    /// <summary>
    /// 角色等级（数字越小权限越高）
    /// 1=超级管理员，2=管理员，3=操作员，4=查看者
    /// </summary>
    public int Level { get; set; } = 99;

    /// <summary>
    /// 角色状态：0=禁用，1=启用
    /// </summary>
    public int Status { get; set; } = 1;

    /// <summary>
    /// 排序号
    /// </summary>
    public int SortOrder { get; set; } = 0;

    /// <summary>
    /// 是否系统内置角色（内置角色不可删除）
    /// </summary>
    public bool IsSystem { get; set; } = false;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 导航属性：用户角色关联列表
    /// </summary>
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

    /// <summary>
    /// 导航属性：角色权限关联列表
    /// </summary>
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

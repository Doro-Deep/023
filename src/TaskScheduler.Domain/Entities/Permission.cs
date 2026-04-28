using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 权限实体类
/// 定义系统中的具体权限项，与角色关联实现权限控制
/// </summary>
public class Permission
{
    /// <summary>
    /// 权限唯一标识ID
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// 父权限ID（用于树形结构）
    /// </summary>
    public Guid? ParentId { get; set; }

    /// <summary>
    /// 权限编码（英文标识）
    /// 格式：模块:操作，如 task:create, task:start, user:manage
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string PermissionCode { get; set; } = string.Empty;

    /// <summary>
    /// 权限名称（中文显示名）
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string PermissionName { get; set; } = string.Empty;

    /// <summary>
    /// 权限类型：0=菜单，1=按钮，2=接口
    /// </summary>
    public int PermissionType { get; set; } = 2;

    /// <summary>
    /// 所属模块
    /// </summary>
    [MaxLength(50)]
    public string? Module { get; set; }

    /// <summary>
    /// 权限描述
    /// </summary>
    [MaxLength(200)]
    public string? Description { get; set; }

    /// <summary>
    /// 排序号
    /// </summary>
    public int SortOrder { get; set; } = 0;

    /// <summary>
    /// 权限状态：0=禁用，1=启用
    /// </summary>
    public int Status { get; set; } = 1;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 导航属性：角色权限关联列表
    /// </summary>
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

using Microsoft.EntityFrameworkCore;
using TaskScheduler.Domain.Entities;

namespace TaskScheduler.Infrastructure.Data;

/// <summary>
/// 任务调度系统数据库上下文
/// 负责实体与数据库表的映射，以及数据库连接管理
/// </summary>
public class TaskSchedulerDbContext : DbContext
{
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="options">数据库上下文配置选项</param>
    public TaskSchedulerDbContext(DbContextOptions<TaskSchedulerDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// 任务信息表
    /// </summary>
    public DbSet<TaskInfo> Tasks { get; set; }

    /// <summary>
    /// 任务执行日志表
    /// </summary>
    public DbSet<TaskLog> TaskLogs { get; set; }

    /// <summary>
    /// 用户表
    /// </summary>
    public DbSet<User> Users { get; set; }

    /// <summary>
    /// 角色表
    /// </summary>
    public DbSet<Role> Roles { get; set; }

    /// <summary>
    /// 权限表
    /// </summary>
    public DbSet<Permission> Permissions { get; set; }

    /// <summary>
    /// 用户角色关联表
    /// </summary>
    public DbSet<UserRole> UserRoles { get; set; }

    /// <summary>
    /// 角色权限关联表
    /// </summary>
    public DbSet<RolePermission> RolePermissions { get; set; }

    /// <summary>
    /// 集群节点表
    /// </summary>
    public DbSet<ClusterNode> ClusterNodes { get; set; }

    /// <summary>
    /// 任务锁表（分布式锁）
    /// </summary>
    public DbSet<TaskLock> TaskLocks { get; set; }

    /// <summary>
    /// 配置实体映射关系
    /// </summary>
    /// <param name="modelBuilder">模型构建器</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        #region TaskInfo 任务信息表配置

        modelBuilder.Entity<TaskInfo>(entity =>
        {
            // 表名
            entity.ToTable("Tasks");

            // 主键
            entity.HasKey(e => e.Id);

            // 唯一约束：任务名称+任务组唯一
            entity.HasIndex(e => new { e.TaskName, e.TaskGroup }).IsUnique();

            // 状态枚举配置
            entity.Property(e => e.Status)
                .HasComment("任务状态：0=停止，1=运行中，2=暂停");

            entity.Property(e => e.TaskType)
                .HasComment("任务类型：0=周期性任务(Cron)，1=一次性延时任务");
        });

        #endregion

        #region TaskLog 任务日志表配置

        modelBuilder.Entity<TaskLog>(entity =>
        {
            entity.ToTable("TaskLogs");

            entity.HasKey(e => e.Id);

            // 索引优化查询
            entity.HasIndex(e => e.TaskId);
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.ExecuteStatus);

            // 外键关系
            entity.HasOne(e => e.TaskInfo)
                .WithMany(t => t.TaskLogs)
                .HasForeignKey(e => e.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(e => e.ExecuteStatus)
                .HasComment("执行状态：0=执行中，1=成功，2=失败，3=已取消");
        });

        #endregion

        #region User 用户表配置

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(e => e.Id);

            // 用户名唯一
            entity.HasIndex(e => e.UserName).IsUnique();

            entity.Property(e => e.Status)
                .HasComment("用户状态：0=禁用，1=启用");
        });

        #endregion

        #region Role 角色表配置

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");

            entity.HasKey(e => e.Id);

            // 角色编码唯一
            entity.HasIndex(e => e.RoleCode).IsUnique();

            entity.Property(e => e.Status)
                .HasComment("角色状态：0=禁用，1=启用");

            entity.Property(e => e.Level)
                .HasComment("角色等级：1=超级管理员，2=管理员，3=操作员，4=查看者");
        });

        #endregion

        #region Permission 权限表配置

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("Permissions");

            entity.HasKey(e => e.Id);

            // 权限编码唯一
            entity.HasIndex(e => e.PermissionCode).IsUnique();

            entity.Property(e => e.Status)
                .HasComment("权限状态：0=禁用，1=启用");

            entity.Property(e => e.PermissionType)
                .HasComment("权限类型：0=菜单，1=按钮，2=接口");
        });

        #endregion

        #region UserRole 用户角色关联配置

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");

            // 复合主键
            entity.HasKey(e => new { e.UserId, e.RoleId });

            // 外键关系
            entity.HasOne(e => e.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        #endregion

        #region RolePermission 角色权限关联配置

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermissions");

            // 复合主键
            entity.HasKey(e => new { e.RoleId, e.PermissionId });

            // 外键关系
            entity.HasOne(e => e.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(e => e.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        #endregion

        #region ClusterNode 集群节点配置

        modelBuilder.Entity<ClusterNode>(entity =>
        {
            entity.ToTable("ClusterNodes");

            entity.HasKey(e => e.Id);

            // 节点名称唯一
            entity.HasIndex(e => e.NodeName).IsUnique();

            entity.Property(e => e.Status)
                .HasComment("节点状态：0=离线，1=在线，2=繁忙，3=维护中");
        });

        #endregion

        #region TaskLock 任务锁配置

        modelBuilder.Entity<TaskLock>(entity =>
        {
            entity.ToTable("TaskLocks");

            entity.HasKey(e => e.TaskId);

            // 乐观锁配置
            entity.Property(e => e.Version)
                .IsConcurrencyToken();

            entity.Property(e => e.Status)
                .HasComment("锁状态：0=未锁定，1=已锁定");
        });

        #endregion

        #region 种子数据初始化

        // 初始化默认角色
        var adminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var operatorRoleId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var viewerRoleId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        var superAdminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000004");

        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                Id = superAdminRoleId,
                RoleCode = "SUPER_ADMIN",
                RoleName = "超级管理员",
                Description = "拥有系统所有权限",
                Level = 1,
                Status = 1,
                IsSystem = true,
                CreateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Role
            {
                Id = adminRoleId,
                RoleCode = "ADMIN",
                RoleName = "管理员",
                Description = "可以管理任务、用户、角色",
                Level = 2,
                Status = 1,
                IsSystem = true,
                CreateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Role
            {
                Id = operatorRoleId,
                RoleCode = "OPERATOR",
                RoleName = "操作员",
                Description = "可以管理任务，但不能管理用户和角色",
                Level = 3,
                Status = 1,
                IsSystem = true,
                CreateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Role
            {
                Id = viewerRoleId,
                RoleCode = "VIEWER",
                RoleName = "查看者",
                Description = "只能查看任务和日志，不能执行操作",
                Level = 4,
                Status = 1,
                IsSystem = true,
                CreateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // 初始化默认用户（admin / admin123）
        var adminUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = adminUserId,
                UserName = "admin",
                Password = "E10ADC3949BA59ABBE56E057F20F883", // MD5("admin123")
                PasswordSalt = "",
                RealName = "超级管理员",
                Email = "admin@example.com",
                Status = 1,
                CreateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // 初始化用户角色关联
        modelBuilder.Entity<UserRole>().HasData(
            new UserRole
            {
                UserId = adminUserId,
                RoleId = superAdminRoleId,
                CreateTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        #endregion
    }
}

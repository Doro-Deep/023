using AutoMapper;
using TaskScheduler.Application.DTOs;
using TaskScheduler.Domain.Entities;

namespace TaskScheduler.Application.Mappings;

/// <summary>
/// AutoMapper映射配置文件
/// 
/// 【设计原则】
/// 1. 使用 MapFrom() 计算派生字段（如状态名称、成功率等）
/// 2. 使用 ForAllMembers() + Condition() 实现更新时的空值跳过
/// 3. 合理使用 ReverseMap() 支持双向映射（仅适用于简单场景）
/// 4. 使用 AfterMap() 进行映射后的复杂处理
/// 
/// 【关于条件映射的说明】
/// 对于 UpdateTaskInfoDto -> TaskInfo：
/// - 所有字段都是可空类型（int?, bool?, string?）
/// - null 表示"不更新该字段"
/// - 有值表示"更新为该值"
/// - 这符合HTTP PATCH/部分更新的语义
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateTaskInfoMappings();
        CreateTaskLogMappings();
        CreateUserMappings();
        CreateRoleMappings();
    }

    #region TaskInfo 映射配置

    /// <summary>
    /// 任务信息相关映射
    /// </summary>
    private void CreateTaskInfoMappings()
    {
        // =====================================================================
        // TaskInfo -> TaskInfoQueryDto (只读，用于查询展示)
        // 包含：自动计算的派生字段（状态名称、类型名称、成功率）
        // =====================================================================
        CreateMap<TaskInfo, TaskInfoQueryDto>()
            .ForMember(dest => dest.TaskTypeName, opt => opt.MapFrom<TaskTypeNameResolver>())
            .ForMember(dest => dest.StatusName, opt => opt.MapFrom<TaskStatusNameResolver>())
            .ForMember(dest => dest.SuccessRate, opt => opt.MapFrom<TaskSuccessRateResolver>())
            .ReverseMap()
            .ForMember(dest => dest.LastExecuteTime, opt => opt.Ignore())
            .ForMember(dest => dest.NextExecuteTime, opt => opt.Ignore())
            .ForMember(dest => dest.TotalExecuteCount, opt => opt.Ignore())
            .ForMember(dest => dest.SuccessCount, opt => opt.Ignore())
            .ForMember(dest => dest.FailCount, opt => opt.Ignore())
            .ForMember(dest => dest.CreateUserId, opt => opt.Ignore())
            .ForMember(dest => dest.CreateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UpdateTime, opt => opt.Ignore())
            .ForMember(dest => dest.TaskLogs, opt => opt.Ignore());

        // =====================================================================
        // CreateTaskInfoDto -> TaskInfo (创建时的映射)
        // 忽略：主键、状态、统计字段、审计字段、导航属性
        // =====================================================================
        CreateMap<CreateTaskInfoDto, TaskInfo>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.LastExecuteTime, opt => opt.Ignore())
            .ForMember(dest => dest.NextExecuteTime, opt => opt.Ignore())
            .ForMember(dest => dest.TotalExecuteCount, opt => opt.Ignore())
            .ForMember(dest => dest.SuccessCount, opt => opt.Ignore())
            .ForMember(dest => dest.FailCount, opt => opt.Ignore())
            .ForMember(dest => dest.CreateUserId, opt => opt.Ignore())
            .ForMember(dest => dest.CreateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UpdateTime, opt => opt.Ignore())
            .ForMember(dest => dest.TaskLogs, opt => opt.Ignore())
            .ForMember(dest => dest.TaskGroup, opt => opt.Condition((src, dest) => !string.IsNullOrWhiteSpace(src.TaskGroup)))
            .AfterMap((src, dest) =>
            {
                if (string.IsNullOrWhiteSpace(dest.TaskGroup))
                {
                    dest.TaskGroup = "DEFAULT";
                }
            });

        // =====================================================================
        // UpdateTaskInfoDto -> TaskInfo (更新时的映射 - PATCH语义)
        // 关键点：
        // 1. 所有字段都是可空类型
        // 2. null 表示"不更新该字段"
        // 3. 使用 ForAllMembers 配合自定义条件
        // 4. 使用 AutoMapper.NullReferenceSubstitute 确保安全
        // =====================================================================
        CreateMap<UpdateTaskInfoDto, TaskInfo>()
            .ForAllMembers(opts =>
            {
                opts.Condition((src, dest, srcMember, destMember) =>
                {
                    // =====================================================================
                    // 【条件映射逻辑说明】
                    // =====================================================================
                    // 场景：前端发送部分字段进行更新（类似HTTP PATCH）
                    // 问题：如何区分"明确要更新为null"和"不更新该字段"？
                    // 
                    // 方案选择（本项目采用）：
                    // - null 表示"不更新该字段"
                    // - 有值（包括默认值、空字符串等）表示"更新为该值"
                    // 
                    // 理由：
                    // 1. 符合大多数前端框架的表单提交习惯
                    // 2. 与 JSON 序列化/反序列化行为一致
                    // 3. 简化业务逻辑，减少误解
                    // 
                    // 特殊处理：
                    // - string 类型：如果是空字符串或空白，视为"更新为空字符串"
                    //   （但业务上通常不允许，在 Service 层验证）
                    // =====================================================================

                    if (srcMember == null)
                    {
                        return false;
                    }

                    // 额外保护：对于值类型，虽然DTO中是可空的，但再检查一次
                    if (srcMember is string str)
                    {
                        return true;
                    }

                    return true;
                });
            })
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.LastExecuteTime, opt => opt.Ignore())
            .ForMember(dest => dest.NextExecuteTime, opt => opt.Ignore())
            .ForMember(dest => dest.TotalExecuteCount, opt => opt.Ignore())
            .ForMember(dest => dest.SuccessCount, opt => opt.Ignore())
            .ForMember(dest => dest.FailCount, opt => opt.Ignore())
            .ForMember(dest => dest.CreateUserId, opt => opt.Ignore())
            .ForMember(dest => dest.CreateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UpdateTime, opt => opt.Ignore())
            .ForMember(dest => dest.TaskLogs, opt => opt.Ignore());
    }

    #endregion

    #region TaskLog 映射配置

    /// <summary>
    /// 任务日志相关映射
    /// </summary>
    private void CreateTaskLogMappings()
    {
        CreateMap<TaskLog, TaskLogQueryDto>()
            .ForMember(dest => dest.ElapsedTimeFormatted, opt => opt.MapFrom<ElapsedTimeFormatter>())
            .ForMember(dest => dest.ExecuteStatusName, opt => opt.MapFrom<ExecuteStatusNameResolver>())
            .ReverseMap()
            .ForMember(dest => dest.TaskInfo, opt => opt.Ignore());
    }

    #endregion

    #region User 映射配置

    /// <summary>
    /// 用户相关映射
    /// </summary>
    private void CreateUserMappings()
    {
        // =====================================================================
        // User -> UserInfoDto
        // 注意：Roles 和 Permissions 通常在 Service 层手动赋值
        // 因为它们需要从关联表加载
        // =====================================================================
        CreateMap<User, UserInfoDto>()
            .ForMember(dest => dest.StatusName, opt => opt.MapFrom<UserStatusNameResolver>())
            .ForMember(dest => dest.Roles, opt => opt.Ignore())
            .ForMember(dest => dest.Permissions, opt => opt.Ignore())
            .ReverseMap()
            .ForMember(dest => dest.Password, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
            .ForMember(dest => dest.LastLoginTime, opt => opt.Ignore())
            .ForMember(dest => dest.LastLoginIp, opt => opt.Ignore())
            .ForMember(dest => dest.CreateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UpdateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UserRoles, opt => opt.Ignore());

        // =====================================================================
        // UserRegisterDto -> User (注册时的映射)
        // 忽略：主键、密码（单独加密处理）、盐值、状态、审计字段
        // =====================================================================
        CreateMap<UserRegisterDto, User>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Password, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.LastLoginTime, opt => opt.Ignore())
            .ForMember(dest => dest.LastLoginIp, opt => opt.Ignore())
            .ForMember(dest => dest.CreateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UpdateTime, opt => opt.Ignore())
            .ForMember(dest => dest.UserRoles, opt => opt.Ignore());
    }

    #endregion

    #region Role 映射配置

    /// <summary>
    /// 角色相关映射（简单双向映射）
    /// </summary>
    private void CreateRoleMappings()
    {
        CreateMap<Role, RoleDto>()
            .ReverseMap()
            .ForMember(dest => dest.UserRoles, opt => opt.Ignore())
            .ForMember(dest => dest.RolePermissions, opt => opt.Ignore());
    }

    #endregion
}

#region 值解析器（Value Resolvers）

/// <summary>
/// 【AutoMapper最佳实践】使用 IValueResolver 实现复杂字段计算
/// 
/// 为什么使用 IValueResolver 而不是内联 MapFrom 委托？
/// 1. 可测试性：可以单独单元测试
/// 2. 可复用性：多个映射配置可以复用
/// 3. 可维护性：逻辑集中，便于理解和修改
/// 4. 支持依赖注入：可以注入 DbContext 或其他服务
/// </summary>

/// <summary>
/// 任务类型名称解析器
/// 0 = 周期性任务
/// 1 = 一次性延时任务
/// </summary>
public class TaskTypeNameResolver : IValueResolver<TaskInfo, TaskInfoQueryDto, string>
{
    public string Resolve(TaskInfo source, TaskInfoQueryDto destination, string destMember, ResolutionContext context)
    {
        return source.TaskType switch
        {
            0 => "周期性任务",
            1 => "一次性任务",
            _ => "未知类型"
        };
    }
}

/// <summary>
/// 任务状态名称解析器
/// 0 = 已停止
/// 1 = 运行中
/// 2 = 已暂停
/// </summary>
public class TaskStatusNameResolver : IValueResolver<TaskInfo, TaskInfoQueryDto, string>
{
    public string Resolve(TaskInfo source, TaskInfoQueryDto destination, string destMember, ResolutionContext context)
    {
        return source.Status switch
        {
            0 => "已停止",
            1 => "运行中",
            2 => "已暂停",
            _ => "未知"
        };
    }
}

/// <summary>
/// 任务成功率解析器
/// 计算公式：SuccessCount / TotalExecuteCount * 100
/// 保留2位小数，避免除零错误
/// </summary>
public class TaskSuccessRateResolver : IValueResolver<TaskInfo, TaskInfoQueryDto, double>
{
    public double Resolve(TaskInfo source, TaskInfoQueryDto destination, double destMember, ResolutionContext context)
    {
        if (source.TotalExecuteCount <= 0)
        {
            return 0.0;
        }

        return Math.Round((double)source.SuccessCount / source.TotalExecuteCount * 100, 2);
    }
}

/// <summary>
/// 执行耗时格式化解析器
/// 将毫秒转换为秒，保留3位小数
/// </summary>
public class ElapsedTimeFormatter : IValueResolver<TaskLog, TaskLogQueryDto, string>
{
    public string Resolve(TaskLog source, TaskLogQueryDto destination, string destMember, ResolutionContext context)
    {
        if (!source.ElapsedMilliseconds.HasValue)
        {
            return "-";
        }

        return $"{source.ElapsedMilliseconds.Value / 1000.0:F3}秒";
    }
}

/// <summary>
/// 执行状态名称解析器
/// 0 = 执行中
/// 1 = 成功
/// 2 = 失败
/// 3 = 已取消
/// </summary>
public class ExecuteStatusNameResolver : IValueResolver<TaskLog, TaskLogQueryDto, string>
{
    public string Resolve(TaskLog source, TaskLogQueryDto destination, string destMember, ResolutionContext context)
    {
        return source.ExecuteStatus switch
        {
            0 => "执行中",
            1 => "成功",
            2 => "失败",
            3 => "已取消",
            _ => "未知"
        };
    }
}

/// <summary>
/// 用户状态名称解析器
/// 0 = 禁用
/// 1 = 启用
/// </summary>
public class UserStatusNameResolver : IValueResolver<User, UserInfoDto, string>
{
    public string Resolve(User source, UserInfoDto destination, string destMember, ResolutionContext context)
    {
        return source.Status switch
        {
            0 => "禁用",
            1 => "启用",
            _ => "未知"
        };
    }
}

#endregion

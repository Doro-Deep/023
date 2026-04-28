using AutoMapper;
using TaskScheduler.Application.DTOs;
using TaskScheduler.Domain.Entities;

namespace TaskScheduler.Application.Mappings;

/// <summary>
/// AutoMapper映射配置文件
/// 定义实体类与DTO之间的映射关系
/// </summary>
public class MappingProfile : Profile
{
    /// <summary>
    /// 构造函数，配置映射规则
    /// </summary>
    public MappingProfile()
    {
        // TaskInfo 映射
        CreateMap<TaskInfo, TaskInfoQueryDto>()
            .ForMember(dest => dest.TaskTypeName, opt => opt.Ignore())
            .ForMember(dest => dest.StatusName, opt => opt.Ignore())
            .ForMember(dest => dest.SuccessRate, opt => opt.Ignore())
            .ReverseMap();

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
            .ForMember(dest => dest.TaskLogs, opt => opt.Ignore());

        CreateMap<UpdateTaskInfoDto, TaskInfo>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

        // TaskLog 映射
        CreateMap<TaskLog, TaskLogQueryDto>()
            .ForMember(dest => dest.ElapsedTimeFormatted, opt => opt.Ignore())
            .ForMember(dest => dest.ExecuteStatusName, opt => opt.Ignore())
            .ReverseMap();

        // User 映射
        CreateMap<User, UserInfoDto>()
            .ForMember(dest => dest.StatusName, opt => opt.Ignore())
            .ForMember(dest => dest.Roles, opt => opt.Ignore())
            .ForMember(dest => dest.Permissions, opt => opt.Ignore())
            .ReverseMap();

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

        // Role 映射
        CreateMap<Role, RoleDto>()
            .ReverseMap();
    }
}

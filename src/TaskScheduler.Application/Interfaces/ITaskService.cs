using TaskScheduler.Application.DTOs;
using TaskScheduler.Domain.Entities;

namespace TaskScheduler.Application.Interfaces;

/// <summary>
/// 任务管理服务接口
/// 提供任务的增删改查、启停、暂停/恢复等核心功能
/// </summary>
public interface ITaskService
{
    /// <summary>
    /// 创建新任务
    /// </summary>
    /// <param name="dto">创建任务DTO</param>
    /// <param name="userId">创建人ID</param>
    /// <returns>创建的任务信息</returns>
    Task<TaskInfoQueryDto> CreateTaskAsync(CreateTaskInfoDto dto, Guid? userId = null);

    /// <summary>
    /// 更新任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="dto">更新任务DTO</param>
    /// <returns>更新后的任务信息</returns>
    Task<TaskInfoQueryDto> UpdateTaskAsync(Guid taskId, UpdateTaskInfoDto dto);

    /// <summary>
    /// 删除任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    Task DeleteTaskAsync(Guid taskId);

    /// <summary>
    /// 根据ID获取任务信息
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <returns>任务信息</returns>
    Task<TaskInfoQueryDto?> GetTaskByIdAsync(Guid taskId);

    /// <summary>
    /// 分页查询任务列表
    /// </summary>
    /// <param name="param">查询参数</param>
    /// <returns>分页结果</returns>
    Task<(List<TaskInfoQueryDto> Items, int TotalCount)> GetTaskListAsync(TaskQueryParamDto param);

    /// <summary>
    /// 启动任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    Task StartTaskAsync(Guid taskId);

    /// <summary>
    /// 停止任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    Task StopTaskAsync(Guid taskId);

    /// <summary>
    /// 暂停任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    Task PauseTaskAsync(Guid taskId);

    /// <summary>
    /// 恢复任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    Task ResumeTaskAsync(Guid taskId);

    /// <summary>
    /// 立即执行一次任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    Task TriggerTaskAsync(Guid taskId);

    /// <summary>
    /// 获取所有任务组
    /// </summary>
    /// <returns>任务组列表</returns>
    Task<List<string>> GetAllTaskGroupsAsync();

    /// <summary>
    /// 获取任务统计信息
    /// </summary>
    /// <returns>统计信息</returns>
    Task<TaskStatisticsDto> GetStatisticsAsync();

    /// <summary>
    /// 验证Cron表达式是否有效
    /// </summary>
    /// <param name="cronExpression">Cron表达式</param>
    /// <returns>是否有效</returns>
    bool ValidateCronExpression(string cronExpression);

    /// <summary>
    /// 获取Cron表达式的下几次执行时间
    /// </summary>
    /// <param name="cronExpression">Cron表达式</param>
    /// <param name="count">获取次数</param>
    /// <returns>执行时间列表</returns>
    List<DateTime> GetNextFireTimes(string cronExpression, int count = 5);
}

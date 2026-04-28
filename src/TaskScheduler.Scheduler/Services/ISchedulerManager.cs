using TaskScheduler.Domain.Entities;

namespace TaskScheduler.Scheduler.Services;

/// <summary>
/// 调度管理器接口
/// 封装Quartz.NET调度器的核心操作，提供任务的增删改查、启停等功能
/// </summary>
public interface ISchedulerManager
{
    /// <summary>
    /// 初始化调度器
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 启动调度器
    /// </summary>
    Task StartAsync();

    /// <summary>
    /// 停止调度器
    /// </summary>
    Task StopAsync();

    /// <summary>
    /// 添加任务
    /// </summary>
    /// <param name="taskInfo">任务信息</param>
    Task AddJobAsync(TaskInfo taskInfo);

    /// <summary>
    /// 更新任务
    /// </summary>
    /// <param name="taskInfo">任务信息</param>
    Task UpdateJobAsync(TaskInfo taskInfo);

    /// <summary>
    /// 删除任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    Task DeleteJobAsync(Guid taskId, string taskGroup);

    /// <summary>
    /// 暂停任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    Task PauseJobAsync(Guid taskId, string taskGroup);

    /// <summary>
    /// 恢复任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    Task ResumeJobAsync(Guid taskId, string taskGroup);

    /// <summary>
    /// 立即执行一次任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    Task TriggerJobAsync(Guid taskId, string taskGroup);

    /// <summary>
    /// 检查任务是否存在
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    /// <returns>是否存在</returns>
    Task<bool> CheckExistsAsync(Guid taskId, string taskGroup);

    /// <summary>
    /// 获取任务下次执行时间
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    /// <returns>下次执行时间</returns>
    Task<DateTime?> GetNextFireTimeAsync(Guid taskId, string taskGroup);

    /// <summary>
    /// 获取Cron表达式的下几次执行时间
    /// </summary>
    /// <param name="cronExpression">Cron表达式</param>
    /// <param name="count">获取次数</param>
    /// <returns>执行时间列表</returns>
    List<DateTime> GetNextFireTimes(string cronExpression, int count = 5);

    /// <summary>
    /// 验证Cron表达式是否有效
    /// </summary>
    /// <param name="cronExpression">Cron表达式</param>
    /// <returns>是否有效</returns>
    bool ValidateCronExpression(string cronExpression);

    /// <summary>
    /// 重新加载所有数据库中的任务
    /// 系统启动时调用
    /// </summary>
    Task ReloadAllJobsAsync();
}

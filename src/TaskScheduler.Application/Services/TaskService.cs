using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskScheduler.Application.DTOs;
using TaskScheduler.Application.Interfaces;
using TaskScheduler.Domain.Entities;
using TaskScheduler.Infrastructure.Data;
using TaskScheduler.Infrastructure.Repositories;
using TaskScheduler.Scheduler.Services;

namespace TaskScheduler.Application.Services;

/// <summary>
/// 任务管理服务实现类
/// 实现任务的增删改查、启停、暂停/恢复等核心业务逻辑
/// </summary>
public class TaskService : ITaskService
{
    private readonly IRepository<TaskInfo> _taskRepository;
    private readonly IRepository<TaskLog> _taskLogRepository;
    private readonly IRepository<ClusterNode> _clusterNodeRepository;
    private readonly ISchedulerManager _schedulerManager;
    private readonly TaskSchedulerDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly ILogger<TaskService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public TaskService(
        IRepository<TaskInfo> taskRepository,
        IRepository<TaskLog> taskLogRepository,
        IRepository<ClusterNode> clusterNodeRepository,
        ISchedulerManager schedulerManager,
        TaskSchedulerDbContext dbContext,
        IMapper mapper,
        ILogger<TaskService> logger)
    {
        _taskRepository = taskRepository;
        _taskLogRepository = taskLogRepository;
        _clusterNodeRepository = clusterNodeRepository;
        _schedulerManager = schedulerManager;
        _dbContext = dbContext;
        _mapper = mapper;
        _logger = logger;
    }

    /// <summary>
    /// 创建新任务
    /// </summary>
    public async Task<TaskInfoQueryDto> CreateTaskAsync(CreateTaskInfoDto dto, Guid? userId = null)
    {
        _logger.LogInformation("创建任务: TaskName={TaskName}, Type={TaskType}", dto.TaskName, dto.TaskType);

        // 验证Cron表达式
        if (dto.TaskType == 0)
        {
            if (string.IsNullOrEmpty(dto.CronExpression))
            {
                throw new ArgumentException("周期性任务必须配置Cron表达式");
            }

            if (!_schedulerManager.ValidateCronExpression(dto.CronExpression))
            {
                throw new ArgumentException($"无效的Cron表达式: {dto.CronExpression}");
            }
        }

        // 验证任务名称和组是否唯一
        var exists = await _taskRepository.ExistsAsync(
            t => t.TaskName == dto.TaskName && t.TaskGroup == dto.TaskGroup);

        if (exists)
        {
            throw new InvalidOperationException($"任务名称 '{dto.TaskName}' 在组 '{dto.TaskGroup}' 中已存在");
        }

        // 创建任务实体
        var taskInfo = new TaskInfo
        {
            Id = Guid.NewGuid(),
            TaskName = dto.TaskName,
            TaskGroup = dto.TaskGroup ?? "DEFAULT",
            CronExpression = dto.CronExpression,
            TaskType = dto.TaskType,
            DelaySeconds = dto.DelaySeconds,
            TargetClass = dto.TargetClass,
            TargetMethod = dto.TargetMethod,
            TaskParams = dto.TaskParams,
            Description = dto.Description,
            Status = 0,
            EnableRetry = dto.EnableRetry,
            MaxRetryCount = dto.MaxRetryCount,
            RetryIntervalSeconds = dto.RetryIntervalSeconds,
            Priority = dto.Priority,
            IsClusterTask = dto.IsClusterTask,
            CreateUserId = userId,
            CreateTime = DateTime.Now,
            UpdateTime = DateTime.Now
        };

        await _taskRepository.AddAsync(taskInfo);
        await _taskRepository.SaveChangesAsync();

        _logger.LogInformation("任务创建成功: TaskId={TaskId}", taskInfo.Id);

        return _mapper.Map<TaskInfoQueryDto>(taskInfo);
    }

    /// <summary>
    /// 更新任务
    /// </summary>
    public async Task<TaskInfoQueryDto> UpdateTaskAsync(Guid taskId, UpdateTaskInfoDto dto)
    {
        _logger.LogInformation("更新任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        // 检查任务是否在运行中
        var wasRunning = taskInfo.Status == 1;

        // 更新字段
        if (!string.IsNullOrEmpty(dto.TaskName))
        {
            // 检查名称是否与其他任务冲突
            var nameConflict = await _taskRepository.ExistsAsync(
                t => t.Id != taskId && t.TaskName == dto.TaskName && t.TaskGroup == taskInfo.TaskGroup);

            if (nameConflict)
            {
                throw new InvalidOperationException($"任务名称 '{dto.TaskName}' 已存在");
            }

            taskInfo.TaskName = dto.TaskName;
        }

        if (!string.IsNullOrEmpty(dto.TaskGroup))
        {
            // 检查名称和组是否冲突
            var groupConflict = await _taskRepository.ExistsAsync(
                t => t.Id != taskId && t.TaskName == taskInfo.TaskName && t.TaskGroup == dto.TaskGroup);

            if (groupConflict)
            {
                throw new InvalidOperationException($"任务名称 '{taskInfo.TaskName}' 在组 '{dto.TaskGroup}' 中已存在");
            }

            taskInfo.TaskGroup = dto.TaskGroup;
        }

        if (!string.IsNullOrEmpty(dto.CronExpression))
        {
            if (!_schedulerManager.ValidateCronExpression(dto.CronExpression))
            {
                throw new ArgumentException($"无效的Cron表达式: {dto.CronExpression}");
            }
            taskInfo.CronExpression = dto.CronExpression;
        }

        if (dto.DelaySeconds.HasValue)
            taskInfo.DelaySeconds = dto.DelaySeconds.Value;

        if (!string.IsNullOrEmpty(dto.TargetClass))
            taskInfo.TargetClass = dto.TargetClass;

        if (!string.IsNullOrEmpty(dto.TargetMethod))
            taskInfo.TargetMethod = dto.TargetMethod;

        if (dto.TaskParams != null)
            taskInfo.TaskParams = dto.TaskParams;

        if (dto.Description != null)
            taskInfo.Description = dto.Description;

        if (dto.EnableRetry.HasValue)
            taskInfo.EnableRetry = dto.EnableRetry.Value;

        if (dto.MaxRetryCount.HasValue)
            taskInfo.MaxRetryCount = dto.MaxRetryCount.Value;

        if (dto.RetryIntervalSeconds.HasValue)
            taskInfo.RetryIntervalSeconds = dto.RetryIntervalSeconds.Value;

        if (dto.Priority.HasValue)
            taskInfo.Priority = dto.Priority.Value;

        if (dto.IsClusterTask.HasValue)
            taskInfo.IsClusterTask = dto.IsClusterTask.Value;

        taskInfo.UpdateTime = DateTime.Now;

        _taskRepository.Update(taskInfo);
        await _taskRepository.SaveChangesAsync();

        // 如果任务正在运行，更新调度器中的任务
        if (wasRunning)
        {
            await _schedulerManager.UpdateJobAsync(taskInfo);
        }

        _logger.LogInformation("任务更新成功: TaskId={TaskId}", taskId);

        // 获取下次执行时间
        if (wasRunning)
        {
            var nextFireTime = await _schedulerManager.GetNextFireTimeAsync(taskInfo.Id, taskInfo.TaskGroup);
            taskInfo.NextExecuteTime = nextFireTime;
        }

        return _mapper.Map<TaskInfoQueryDto>(taskInfo);
    }

    /// <summary>
    /// 删除任务
    /// </summary>
    public async Task DeleteTaskAsync(Guid taskId)
    {
        _logger.LogInformation("删除任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        // 先停止任务
        if (taskInfo.Status == 1 || taskInfo.Status == 2)
        {
            await _schedulerManager.DeleteJobAsync(taskInfo.Id, taskInfo.TaskGroup);
        }

        // 删除任务及相关日志
        _taskRepository.Delete(taskInfo);
        await _taskRepository.SaveChangesAsync();

        _logger.LogInformation("任务删除成功: TaskId={TaskId}", taskId);
    }

    /// <summary>
    /// 根据ID获取任务信息
    /// </summary>
    public async Task<TaskInfoQueryDto?> GetTaskByIdAsync(Guid taskId)
    {
        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
            return null;

        // 获取下次执行时间
        if (taskInfo.Status == 1)
        {
            var nextFireTime = await _schedulerManager.GetNextFireTimeAsync(taskInfo.Id, taskInfo.TaskGroup);
            taskInfo.NextExecuteTime = nextFireTime;
        }

        return _mapper.Map<TaskInfoQueryDto>(taskInfo);
    }

    /// <summary>
    /// 分页查询任务列表
    /// </summary>
    public async Task<(List<TaskInfoQueryDto> Items, int TotalCount)> GetTaskListAsync(TaskQueryParamDto param)
    {
        // 构建查询条件
        Expression<Func<TaskInfo, bool>>? predicate = null;

        if (!string.IsNullOrEmpty(param.TaskName))
        {
            predicate = t => t.TaskName.Contains(param.TaskName);
        }

        if (!string.IsNullOrEmpty(param.TaskGroup))
        {
            var groupPredicate = (Expression<Func<TaskInfo, bool>>)(t => t.TaskGroup == param.TaskGroup);
            predicate = predicate == null
                ? groupPredicate
                : PredicateBuilder.And(predicate, groupPredicate);
        }

        if (param.Status.HasValue)
        {
            var statusPredicate = (Expression<Func<TaskInfo, bool>>)(t => t.Status == param.Status.Value);
            predicate = predicate == null
                ? statusPredicate
                : PredicateBuilder.And(predicate, statusPredicate);
        }

        if (param.TaskType.HasValue)
        {
            var typePredicate = (Expression<Func<TaskInfo, bool>>)(t => t.TaskType == param.TaskType.Value);
            predicate = predicate == null
                ? typePredicate
                : PredicateBuilder.And(predicate, typePredicate);
        }

        // 查询数据
        var (items, totalCount) = await _taskRepository.GetPagedAsync(
            param.PageIndex,
            param.PageSize,
            predicate,
            t => t.CreateTime,
            false);

        var taskList = items.ToList();

        // 为运行中的任务获取下次执行时间
        foreach (var task in taskList.Where(t => t.Status == 1))
        {
            var nextFireTime = await _schedulerManager.GetNextFireTimeAsync(task.Id, task.TaskGroup);
            task.NextExecuteTime = nextFireTime;
        }

        var dtoList = _mapper.Map<List<TaskInfoQueryDto>>(taskList);

        return (dtoList, totalCount);
    }

    /// <summary>
    /// 启动任务
    /// </summary>
    public async Task StartTaskAsync(Guid taskId)
    {
        _logger.LogInformation("启动任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        if (taskInfo.Status == 1)
        {
            _logger.LogWarning("任务已在运行中: TaskId={TaskId}", taskId);
            return;
        }

        // 添加到调度器
        await _schedulerManager.AddJobAsync(taskInfo);

        // 更新任务状态
        taskInfo.Status = 1;
        taskInfo.UpdateTime = DateTime.Now;

        // 获取下次执行时间
        var nextFireTime = await _schedulerManager.GetNextFireTimeAsync(taskInfo.Id, taskInfo.TaskGroup);
        taskInfo.NextExecuteTime = nextFireTime;

        _taskRepository.Update(taskInfo);
        await _taskRepository.SaveChangesAsync();

        _logger.LogInformation("任务启动成功: TaskId={TaskId}, NextFireTime={NextFireTime}",
            taskId, nextFireTime);
    }

    /// <summary>
    /// 停止任务
    /// </summary>
    public async Task StopTaskAsync(Guid taskId)
    {
        _logger.LogInformation("停止任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        if (taskInfo.Status == 0)
        {
            _logger.LogWarning("任务已停止: TaskId={TaskId}", taskId);
            return;
        }

        // 从调度器删除
        await _schedulerManager.DeleteJobAsync(taskInfo.Id, taskInfo.TaskGroup);

        // 更新任务状态
        taskInfo.Status = 0;
        taskInfo.NextExecuteTime = null;
        taskInfo.UpdateTime = DateTime.Now;

        _taskRepository.Update(taskInfo);
        await _taskRepository.SaveChangesAsync();

        _logger.LogInformation("任务停止成功: TaskId={TaskId}", taskId);
    }

    /// <summary>
    /// 暂停任务
    /// </summary>
    public async Task PauseTaskAsync(Guid taskId)
    {
        _logger.LogInformation("暂停任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        if (taskInfo.Status != 1)
        {
            _logger.LogWarning("任务不在运行状态，无法暂停: TaskId={TaskId}", taskId);
            return;
        }

        // 暂停调度器中的任务
        await _schedulerManager.PauseJobAsync(taskInfo.Id, taskInfo.TaskGroup);

        // 更新任务状态
        taskInfo.Status = 2;
        taskInfo.UpdateTime = DateTime.Now;

        _taskRepository.Update(taskInfo);
        await _taskRepository.SaveChangesAsync();

        _logger.LogInformation("任务暂停成功: TaskId={TaskId}", taskId);
    }

    /// <summary>
    /// 恢复任务
    /// </summary>
    public async Task ResumeTaskAsync(Guid taskId)
    {
        _logger.LogInformation("恢复任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        if (taskInfo.Status != 2)
        {
            _logger.LogWarning("任务不在暂停状态，无法恢复: TaskId={TaskId}", taskId);
            return;
        }

        // 恢复调度器中的任务
        await _schedulerManager.ResumeJobAsync(taskInfo.Id, taskInfo.TaskGroup);

        // 更新任务状态
        taskInfo.Status = 1;
        taskInfo.UpdateTime = DateTime.Now;

        // 获取下次执行时间
        var nextFireTime = await _schedulerManager.GetNextFireTimeAsync(taskInfo.Id, taskInfo.TaskGroup);
        taskInfo.NextExecuteTime = nextFireTime;

        _taskRepository.Update(taskInfo);
        await _taskRepository.SaveChangesAsync();

        _logger.LogInformation("任务恢复成功: TaskId={TaskId}, NextFireTime={NextFireTime}",
            taskId, nextFireTime);
    }

    /// <summary>
    /// 立即执行一次任务
    /// </summary>
    public async Task TriggerTaskAsync(Guid taskId)
    {
        _logger.LogInformation("立即执行任务: TaskId={TaskId}", taskId);

        var taskInfo = await _taskRepository.GetByIdAsync(taskId);
        if (taskInfo == null)
        {
            throw new KeyNotFoundException($"任务不存在: {taskId}");
        }

        // 检查任务是否已在调度器中
        var exists = await _schedulerManager.CheckExistsAsync(taskInfo.Id, taskInfo.TaskGroup);

        if (!exists)
        {
            // 临时添加到调度器
            await _schedulerManager.AddJobAsync(taskInfo);
        }

        // 触发执行
        await _schedulerManager.TriggerJobAsync(taskInfo.Id, taskInfo.TaskGroup);

        _logger.LogInformation("任务已触发立即执行: TaskId={TaskId}", taskId);
    }

    /// <summary>
    /// 获取所有任务组
    /// </summary>
    public async Task<List<string>> GetAllTaskGroupsAsync()
    {
        var groups = await _dbContext.Tasks
            .Select(t => t.TaskGroup)
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync();

        return groups;
    }

    /// <summary>
    /// 获取任务统计信息
    /// </summary>
    public async Task<TaskStatisticsDto> GetStatisticsAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var stats = new TaskStatisticsDto
        {
            TotalTaskCount = await _taskRepository.CountAsync(),
            RunningTaskCount = await _taskRepository.CountAsync(t => t.Status == 1),
            StoppedTaskCount = await _taskRepository.CountAsync(t => t.Status == 0),
            ActiveNodeCount = await _clusterNodeRepository.CountAsync(n => n.Status == 1)
        };

        // 今日执行统计
        var todayLogs = await _dbContext.TaskLogs
            .Where(l => l.StartTime >= today && l.StartTime < tomorrow)
            .ToListAsync();

        stats.TodayExecuteCount = todayLogs.Count;
        stats.TodaySuccessCount = todayLogs.Count(l => l.ExecuteStatus == 1);
        stats.TodayFailCount = todayLogs.Count(l => l.ExecuteStatus == 2);

        return stats;
    }

    /// <summary>
    /// 验证Cron表达式是否有效
    /// </summary>
    public bool ValidateCronExpression(string cronExpression)
    {
        return _schedulerManager.ValidateCronExpression(cronExpression);
    }

    /// <summary>
    /// 获取Cron表达式的下几次执行时间
    /// </summary>
    public List<DateTime> GetNextFireTimes(string cronExpression, int count = 5)
    {
        return _schedulerManager.GetNextFireTimes(cronExpression, count);
    }
}

/// <summary>
/// 表达式构建辅助类
/// </summary>
internal static class PredicateBuilder
{
    public static Expression<Func<T, bool>> And<T>(
        Expression<Func<T, bool>> first,
        Expression<Func<T, bool>> second)
    {
        var visitor = new ParameterUpdateVisitor(second.Parameters[0], first.Parameters[0]);
        var secondBody = visitor.Visit(second.Body);
        return Expression.Lambda<Func<T, bool>>(
            Expression.AndAlso(first.Body, secondBody), first.Parameters);
    }
}

internal class ParameterUpdateVisitor : ExpressionVisitor
{
    private readonly ParameterExpression _oldParameter;
    private readonly ParameterExpression _newParameter;

    public ParameterUpdateVisitor(ParameterExpression oldParameter, ParameterExpression newParameter)
    {
        _oldParameter = oldParameter;
        _newParameter = newParameter;
    }

    protected override Expression VisitParameter(ParameterExpression node)
    {
        return ReferenceEquals(node, _oldParameter) ? _newParameter : base.VisitParameter(node);
    }
}

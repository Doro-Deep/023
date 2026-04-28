using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskScheduler.Application.DTOs;
using TaskScheduler.Domain.Entities;
using TaskScheduler.Infrastructure.Data;

namespace TaskScheduler.API.Controllers;

/// <summary>
/// 任务日志控制器
/// 提供任务执行日志的查询接口
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TaskLogController : ControllerBase
{
    private readonly TaskSchedulerDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly ILogger<TaskLogController> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public TaskLogController(
        TaskSchedulerDbContext dbContext,
        IMapper mapper,
        ILogger<TaskLogController> logger)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询任务日志列表
    /// </summary>
    /// <param name="param">查询参数</param>
    /// <returns>任务日志列表</returns>
    [HttpGet("list")]
    public async Task<IActionResult> GetList([FromQuery] TaskLogQueryParamDto param)
    {
        try
        {
            var query = _dbContext.TaskLogs.AsQueryable();

            // 应用过滤条件
            if (param.TaskId.HasValue)
            {
                query = query.Where(l => l.TaskId == param.TaskId.Value);
            }

            if (!string.IsNullOrEmpty(param.TaskName))
            {
                query = query.Where(l => l.TaskName.Contains(param.TaskName));
            }

            if (param.ExecuteStatus.HasValue)
            {
                query = query.Where(l => l.ExecuteStatus == param.ExecuteStatus.Value);
            }

            if (param.StartTime.HasValue)
            {
                query = query.Where(l => l.StartTime >= param.StartTime.Value);
            }

            if (param.EndTime.HasValue)
            {
                query = query.Where(l => l.StartTime < param.EndTime.Value.AddDays(1));
            }

            // 获取总记录数
            var totalCount = await query.CountAsync();

            // 分页查询
            var items = await query
                .OrderByDescending(l => l.StartTime)
                .Skip((param.PageIndex - 1) * param.PageSize)
                .Take(param.PageSize)
                .ToListAsync();

            var dtoList = _mapper.Map<List<TaskLogQueryDto>>(items);

            return Ok(new
            {
                Success = true,
                Data = dtoList,
                Total = totalCount,
                PageIndex = param.PageIndex,
                PageSize = param.PageSize
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询任务日志列表失败");
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// 根据ID获取任务日志详情
    /// </summary>
    /// <param name="id">日志ID</param>
    /// <returns>任务日志详情</returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var log = await _dbContext.TaskLogs.FindAsync(id);
            if (log == null)
            {
                return NotFound(new { Success = false, Message = "日志不存在" });
            }

            var dto = _mapper.Map<TaskLogQueryDto>(log);
            return Ok(new { Success = true, Data = dto });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取任务日志详情失败: LogId={LogId}", id);
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// 根据任务ID获取执行日志
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="limit">返回条数</param>
    /// <returns>任务日志列表</returns>
    [HttpGet("task/{taskId}")]
    public async Task<IActionResult> GetByTaskId(Guid taskId, [FromQuery] int limit = 50)
    {
        try
        {
            var logs = await _dbContext.TaskLogs
                .Where(l => l.TaskId == taskId)
                .OrderByDescending(l => l.StartTime)
                .Take(limit)
                .ToListAsync();

            var dtoList = _mapper.Map<List<TaskLogQueryDto>>(logs);
            return Ok(new { Success = true, Data = dtoList });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取任务日志失败: TaskId={TaskId}", taskId);
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// 获取今日执行统计
    /// </summary>
    /// <returns>统计信息</returns>
    [HttpGet("statistics/today")]
    public async Task<IActionResult> GetTodayStatistics()
    {
        try
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var logs = await _dbContext.TaskLogs
                .Where(l => l.StartTime >= today && l.StartTime < tomorrow)
                .ToListAsync();

            var result = new
            {
                TotalCount = logs.Count,
                SuccessCount = logs.Count(l => l.ExecuteStatus == 1),
                FailCount = logs.Count(l => l.ExecuteStatus == 2),
                RunningCount = logs.Count(l => l.ExecuteStatus == 0),
                SuccessRate = logs.Count > 0
                    ? Math.Round((double)logs.Count(l => l.ExecuteStatus == 1) / logs.Count * 100, 2)
                    : 0,
                TotalElapsedSeconds = logs
                    .Where(l => l.ElapsedMilliseconds.HasValue)
                    .Sum(l => l.ElapsedMilliseconds.Value) / 1000.0
            };

            return Ok(new { Success = true, Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取今日统计失败");
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// 清理过期日志
    /// </summary>
    /// <param name="days">保留天数</param>
    /// <returns>操作结果</returns>
    [HttpDelete("cleanup")]
    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    public async Task<IActionResult> Cleanup([FromQuery] int days = 30)
    {
        try
        {
            if (days < 1)
            {
                return BadRequest(new { Success = false, Message = "保留天数必须大于0" });
            }

            var cutoffDate = DateTime.Now.AddDays(-days);
            var logsToDelete = await _dbContext.TaskLogs
                .Where(l => l.CreateTime < cutoffDate)
                .ToListAsync();

            var deletedCount = logsToDelete.Count;

            _dbContext.TaskLogs.RemoveRange(logsToDelete);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("清理过期日志完成，删除 {Count} 条记录", deletedCount);

            return Ok(new
            {
                Success = true,
                Message = $"清理完成，删除 {deletedCount} 条记录",
                DeletedCount = deletedCount
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清理日志失败");
            return StatusCode(500, new { Success = false, Message = "清理日志失败: " + ex.Message });
        }
    }
}

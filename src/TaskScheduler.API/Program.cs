using System.Text;
using AutoMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using TaskScheduler.Application.Interfaces;
using TaskScheduler.Application.Mappings;
using TaskScheduler.Application.Services;
using TaskScheduler.Infrastructure.Data;
using TaskScheduler.Infrastructure.Repositories;
using TaskScheduler.Scheduler.Jobs;
using TaskScheduler.Scheduler.Services;

var builder = WebApplication.CreateBuilder(args);

// 配置Serilog日志
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// 添加服务到容器
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// 配置Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "任务调度平台API",
        Version = "v1",
        Description = "企业级任务调度定时任务平台接口文档"
    });

    // 添加JWT认证
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// 配置数据库连接
builder.Services.AddDbContext<TaskSchedulerDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly("TaskScheduler.Infrastructure")
    );
});

// 配置JWT认证
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey未配置")))
    };
});

// 配置CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 添加SignalR
builder.Services.AddSignalR();

// 配置AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// 注册仓储
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

// 注册调度相关服务
builder.Services.AddSingleton<ISchedulerManager, SchedulerManager>();
builder.Services.AddTransient<GenericJob>();

// 注册业务服务
builder.Services.AddScoped<ITaskService, TaskService>();

// 注册Hosted服务（启动时初始化调度器）
builder.Services.AddHostedService<SchedulerHostedService>();

var app = builder.Build();

// 配置HTTP请求管道
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "任务调度平台API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// 映射SignalR Hub
// app.MapHub<TaskMonitorHub>("/hubs/taskMonitor");

app.Run();

/// <summary>
/// 调度器托管服务
/// 应用启动时初始化并启动调度器
/// </summary>
public class SchedulerHostedService : IHostedService
{
    private readonly ISchedulerManager _schedulerManager;
    private readonly ILogger<SchedulerHostedService> _logger;

    public SchedulerHostedService(
        ISchedulerManager schedulerManager,
        ILogger<SchedulerHostedService> logger)
    {
        _schedulerManager = schedulerManager;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("初始化任务调度引擎...");

        // 初始化调度器
        await _schedulerManager.InitializeAsync();

        // 启动调度器
        await _schedulerManager.StartAsync();

        // 从数据库加载所有已启用的任务
        await _schedulerManager.ReloadAllJobsAsync();

        _logger.LogInformation("任务调度引擎启动完成");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("停止任务调度引擎...");
        await _schedulerManager.StopAsync();
        _logger.LogInformation("任务调度引擎已停止");
    }
}

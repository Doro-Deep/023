-- =============================================
-- 企业级任务调度平台数据库初始化脚本
-- 数据库: SQL Server
-- 创建日期: 2024
-- 说明: 包含所有表结构、索引和初始数据
-- =============================================

-- 使用master数据库
USE master;
GO

-- 如果数据库已存在，删除它（谨慎使用！）
-- IF EXISTS (SELECT name FROM sys.databases WHERE name = N'TaskSchedulerDB')
-- BEGIN
--     ALTER DATABASE TaskSchedulerDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
--     DROP DATABASE TaskSchedulerDB;
-- END
-- GO

-- 创建数据库
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'TaskSchedulerDB')
BEGIN
    CREATE DATABASE TaskSchedulerDB
    ON PRIMARY 
    (
        NAME = N'TaskSchedulerDB',
        FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\DATA\TaskSchedulerDB.mdf',
        SIZE = 10240KB,
        MAXSIZE = UNLIMITED,
        FILEGROWTH = 10240KB
    )
    LOG ON 
    (
        NAME = N'TaskSchedulerDB_log',
        FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\DATA\TaskSchedulerDB_log.ldf',
        SIZE = 5120KB,
        MAXSIZE = 2048GB,
        FILEGROWTH = 10%
    );
END
GO

-- 使用新创建的数据库
USE TaskSchedulerDB;
GO

-- =============================================
-- 1. 创建任务信息表 (Tasks)
-- 存储所有定时任务的配置信息
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Tasks]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Tasks](
        [Id] [uniqueidentifier] NOT NULL,
        [TaskName] [nvarchar](100) NOT NULL,
        [TaskGroup] [nvarchar](50) NOT NULL CONSTRAINT [DF_Tasks_TaskGroup]  DEFAULT ('DEFAULT'),
        [CronExpression] [nvarchar](100) NULL,
        [TaskType] [int] NOT NULL CONSTRAINT [DF_Tasks_TaskType]  DEFAULT ((0)),
        [DelaySeconds] [int] NULL,
        [TargetClass] [nvarchar](200) NOT NULL,
        [TargetMethod] [nvarchar](100) NOT NULL,
        [TaskParams] [nvarchar](max) NULL,
        [Description] [nvarchar](500) NULL,
        [Status] [int] NOT NULL CONSTRAINT [DF_Tasks_Status]  DEFAULT ((0)),
        [EnableRetry] [bit] NOT NULL CONSTRAINT [DF_Tasks_EnableRetry]  DEFAULT ((0)),
        [MaxRetryCount] [int] NOT NULL CONSTRAINT [DF_Tasks_MaxRetryCount]  DEFAULT ((3)),
        [RetryIntervalSeconds] [int] NOT NULL CONSTRAINT [DF_Tasks_RetryIntervalSeconds]  DEFAULT ((60)),
        [Priority] [int] NOT NULL CONSTRAINT [DF_Tasks_Priority]  DEFAULT ((5)),
        [LastExecuteTime] [datetime2](7) NULL,
        [NextExecuteTime] [datetime2](7) NULL,
        [TotalExecuteCount] [bigint] NOT NULL CONSTRAINT [DF_Tasks_TotalExecuteCount]  DEFAULT ((0)),
        [SuccessCount] [bigint] NOT NULL CONSTRAINT [DF_Tasks_SuccessCount]  DEFAULT ((0)),
        [FailCount] [bigint] NOT NULL CONSTRAINT [DF_Tasks_FailCount]  DEFAULT ((0)),
        [IsClusterTask] [bit] NOT NULL CONSTRAINT [DF_Tasks_IsClusterTask]  DEFAULT ((0)),
        [CreateUserId] [uniqueidentifier] NULL,
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Tasks_CreateTime]  DEFAULT (GETUTCDATE()),
        [UpdateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Tasks_UpdateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_Tasks] PRIMARY KEY CLUSTERED 
    (
        [Id] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

    -- 创建唯一索引：任务名称+任务组
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Tasks_TaskName_TaskGroup] ON [dbo].[Tasks]
    (
        [TaskName] ASC,
        [TaskGroup] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]

    -- 创建状态索引
    CREATE NONCLUSTERED INDEX [IX_Tasks_Status] ON [dbo].[Tasks]
    (
        [Status] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
END
GO

-- =============================================
-- 2. 创建任务执行日志表 (TaskLogs)
-- 存储任务的每次执行记录
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskLogs]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[TaskLogs](
        [Id] [uniqueidentifier] NOT NULL,
        [TaskId] [uniqueidentifier] NOT NULL,
        [TaskName] [nvarchar](100) NOT NULL,
        [TaskGroup] [nvarchar](50) NOT NULL CONSTRAINT [DF_TaskLogs_TaskGroup]  DEFAULT ('DEFAULT'),
        [InstanceId] [nvarchar](100) NULL,
        [HostName] [nvarchar](100) NULL,
        [StartTime] [datetime2](7) NOT NULL,
        [EndTime] [datetime2](7) NULL,
        [ElapsedMilliseconds] [bigint] NULL,
        [ExecuteStatus] [int] NOT NULL CONSTRAINT [DF_TaskLogs_ExecuteStatus]  DEFAULT ((0)),
        [RetryCount] [int] NOT NULL CONSTRAINT [DF_TaskLogs_RetryCount]  DEFAULT ((0)),
        [IsRetry] [bit] NOT NULL CONSTRAINT [DF_TaskLogs_IsRetry]  DEFAULT ((0)),
        [Message] [nvarchar](max) NULL,
        [ExceptionDetail] [nvarchar](max) NULL,
        [TaskParamsSnapshot] [nvarchar](max) NULL,
        [TriggerType] [int] NOT NULL CONSTRAINT [DF_TaskLogs_TriggerType]  DEFAULT ((0)),
        [CronExpression] [nvarchar](100) NULL,
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_TaskLogs_CreateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_TaskLogs] PRIMARY KEY CLUSTERED 
    (
        [Id] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

    -- 创建外键索引
    CREATE NONCLUSTERED INDEX [IX_TaskLogs_TaskId] ON [dbo].[TaskLogs]
    (
        [TaskId] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]

    -- 创建时间索引
    CREATE NONCLUSTERED INDEX [IX_TaskLogs_StartTime] ON [dbo].[TaskLogs]
    (
        [StartTime] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]

    -- 创建状态索引
    CREATE NONCLUSTERED INDEX [IX_TaskLogs_ExecuteStatus] ON [dbo].[TaskLogs]
    (
        [ExecuteStatus] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]

    -- 添加外键约束
    ALTER TABLE [dbo].[TaskLogs]  WITH CHECK ADD  CONSTRAINT [FK_TaskLogs_Tasks] FOREIGN KEY([TaskId])
    REFERENCES [dbo].[Tasks] ([Id])
    ON DELETE CASCADE

    ALTER TABLE [dbo].[TaskLogs] CHECK CONSTRAINT [FK_TaskLogs_Tasks]
END
GO

-- =============================================
-- 3. 创建用户表 (Users)
-- 存储系统用户信息
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Users](
        [Id] [uniqueidentifier] NOT NULL,
        [UserName] [nvarchar](50) NOT NULL,
        [Password] [nvarchar](255) NOT NULL,
        [PasswordSalt] [nvarchar](50) NULL,
        [RealName] [nvarchar](50) NULL,
        [Email] [nvarchar](100) NULL,
        [Phone] [nvarchar](20) NULL,
        [Status] [int] NOT NULL CONSTRAINT [DF_Users_Status]  DEFAULT ((1)),
        [LastLoginTime] [datetime2](7) NULL,
        [LastLoginIp] [nvarchar](50) NULL,
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Users_CreateTime]  DEFAULT (GETUTCDATE()),
        [UpdateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Users_UpdateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED 
    (
        [Id] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]

    -- 用户名唯一索引
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Users_UserName] ON [dbo].[Users]
    (
        [UserName] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
END
GO

-- =============================================
-- 4. 创建角色表 (Roles)
-- 存储系统角色信息
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Roles]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Roles](
        [Id] [uniqueidentifier] NOT NULL,
        [RoleCode] [nvarchar](50) NOT NULL,
        [RoleName] [nvarchar](50) NOT NULL,
        [Description] [nvarchar](200) NULL,
        [Level] [int] NOT NULL CONSTRAINT [DF_Roles_Level]  DEFAULT ((99)),
        [Status] [int] NOT NULL CONSTRAINT [DF_Roles_Status]  DEFAULT ((1)),
        [SortOrder] [int] NOT NULL CONSTRAINT [DF_Roles_SortOrder]  DEFAULT ((0)),
        [IsSystem] [bit] NOT NULL CONSTRAINT [DF_Roles_IsSystem]  DEFAULT ((0)),
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Roles_CreateTime]  DEFAULT (GETUTCDATE()),
        [UpdateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Roles_UpdateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED 
    (
        [Id] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]

    -- 角色编码唯一索引
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Roles_RoleCode] ON [dbo].[Roles]
    (
        [RoleCode] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
END
GO

-- =============================================
-- 5. 创建权限表 (Permissions)
-- 存储系统权限信息
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Permissions]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Permissions](
        [Id] [uniqueidentifier] NOT NULL,
        [ParentId] [uniqueidentifier] NULL,
        [PermissionCode] [nvarchar](100) NOT NULL,
        [PermissionName] [nvarchar](50) NOT NULL,
        [PermissionType] [int] NOT NULL CONSTRAINT [DF_Permissions_PermissionType]  DEFAULT ((2)),
        [Module] [nvarchar](50) NULL,
        [Description] [nvarchar](200) NULL,
        [SortOrder] [int] NOT NULL CONSTRAINT [DF_Permissions_SortOrder]  DEFAULT ((0)),
        [Status] [int] NOT NULL CONSTRAINT [DF_Permissions_Status]  DEFAULT ((1)),
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_Permissions_CreateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_Permissions] PRIMARY KEY CLUSTERED 
    (
        [Id] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]

    -- 权限编码唯一索引
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Permissions_PermissionCode] ON [dbo].[Permissions]
    (
        [PermissionCode] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
END
GO

-- =============================================
-- 6. 创建用户角色关联表 (UserRoles)
-- 建立用户和角色的多对多关系
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[UserRoles]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[UserRoles](
        [UserId] [uniqueidentifier] NOT NULL,
        [RoleId] [uniqueidentifier] NOT NULL,
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_UserRoles_CreateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED 
    (
        [UserId] ASC,
        [RoleId] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]

    -- 添加外键约束
    ALTER TABLE [dbo].[UserRoles]  WITH CHECK ADD  CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY([RoleId])
    REFERENCES [dbo].[Roles] ([Id])
    ON DELETE CASCADE

    ALTER TABLE [dbo].[UserRoles] CHECK CONSTRAINT [FK_UserRoles_Roles]

    ALTER TABLE [dbo].[UserRoles]  WITH CHECK ADD  CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY([UserId])
    REFERENCES [dbo].[Users] ([Id])
    ON DELETE CASCADE

    ALTER TABLE [dbo].[UserRoles] CHECK CONSTRAINT [FK_UserRoles_Users]
END
GO

-- =============================================
-- 7. 创建角色权限关联表 (RolePermissions)
-- 建立角色和权限的多对多关系
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RolePermissions]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[RolePermissions](
        [RoleId] [uniqueidentifier] NOT NULL,
        [PermissionId] [uniqueidentifier] NOT NULL,
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_RolePermissions_CreateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_RolePermissions] PRIMARY KEY CLUSTERED 
    (
        [RoleId] ASC,
        [PermissionId] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]

    -- 添加外键约束
    ALTER TABLE [dbo].[RolePermissions]  WITH CHECK ADD  CONSTRAINT [FK_RolePermissions_Permissions] FOREIGN KEY([PermissionId])
    REFERENCES [dbo].[Permissions] ([Id])
    ON DELETE CASCADE

    ALTER TABLE [dbo].[RolePermissions] CHECK CONSTRAINT [FK_RolePermissions_Permissions]

    ALTER TABLE [dbo].[RolePermissions]  WITH CHECK ADD  CONSTRAINT [FK_RolePermissions_Roles] FOREIGN KEY([RoleId])
    REFERENCES [dbo].[Roles] ([Id])
    ON DELETE CASCADE

    ALTER TABLE [dbo].[RolePermissions] CHECK CONSTRAINT [FK_RolePermissions_Roles]
END
GO

-- =============================================
-- 8. 创建集群节点表 (ClusterNodes)
-- 存储分布式部署的节点信息
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ClusterNodes]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ClusterNodes](
        [Id] [uniqueidentifier] NOT NULL,
        [NodeName] [nvarchar](100) NOT NULL,
        [NodeIp] [nvarchar](50) NULL,
        [Port] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_Port]  DEFAULT ((80)),
        [Status] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_Status]  DEFAULT ((0)),
        [Load] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_Load]  DEFAULT ((0)),
        [CurrentTaskCount] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_CurrentTaskCount]  DEFAULT ((0)),
        [MaxConcurrentTasks] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_MaxConcurrentTasks]  DEFAULT ((10)),
        [LastHeartbeatTime] [datetime2](7) NULL,
        [HeartbeatIntervalSeconds] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_HeartbeatIntervalSeconds]  DEFAULT ((30)),
        [StartupTime] [datetime2](7) NULL,
        [Description] [nvarchar](200) NULL,
        [Weight] [int] NOT NULL CONSTRAINT [DF_ClusterNodes_Weight]  DEFAULT ((1)),
        [IsMaster] [bit] NOT NULL CONSTRAINT [DF_ClusterNodes_IsMaster]  DEFAULT ((0)),
        [CreateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_ClusterNodes_CreateTime]  DEFAULT (GETUTCDATE()),
        [UpdateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_ClusterNodes_UpdateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_ClusterNodes] PRIMARY KEY CLUSTERED 
    (
        [Id] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]

    -- 节点名称唯一索引
    CREATE UNIQUE NONCLUSTERED INDEX [IX_ClusterNodes_NodeName] ON [dbo].[ClusterNodes]
    (
        [NodeName] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
END
GO

-- =============================================
-- 9. 创建任务锁表 (TaskLocks)
-- 实现分布式锁，避免集群任务冲突
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskLocks]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[TaskLocks](
        [TaskId] [uniqueidentifier] NOT NULL,
        [LockName] [nvarchar](100) NOT NULL,
        [OwnerNodeId] [uniqueidentifier] NULL,
        [OwnerNodeName] [nvarchar](100) NULL,
        [LockTime] [datetime2](7) NULL,
        [ExpireTime] [datetime2](7) NULL,
        [Version] [int] NOT NULL CONSTRAINT [DF_TaskLocks_Version]  DEFAULT ((0)),
        [Status] [int] NOT NULL CONSTRAINT [DF_TaskLocks_Status]  DEFAULT ((0)),
        [HoldCount] [int] NOT NULL CONSTRAINT [DF_TaskLocks_HoldCount]  DEFAULT ((0)),
        [UpdateTime] [datetime2](7) NOT NULL CONSTRAINT [DF_TaskLocks_UpdateTime]  DEFAULT (GETUTCDATE()),
     CONSTRAINT [PK_TaskLocks] PRIMARY KEY CLUSTERED 
    (
        [TaskId] ASC
    )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
    ) ON [PRIMARY]
END
GO

-- =============================================
-- 初始化数据
-- =============================================

-- 插入默认角色
MERGE INTO [dbo].[Roles] AS Target
USING (VALUES
    ('00000000-0000-0000-0000-000000000004', 'SUPER_ADMIN', '超级管理员', '拥有系统所有权限', 1, 1, 1, 1),
    ('00000000-0000-0000-0000-000000000001', 'ADMIN', '管理员', '可以管理任务、用户、角色', 2, 1, 2, 1),
    ('00000000-0000-0000-0000-000000000002', 'OPERATOR', '操作员', '可以管理任务，但不能管理用户和角色', 3, 1, 3, 1),
    ('00000000-0000-0000-0000-000000000003', 'VIEWER', '查看者', '只能查看任务和日志，不能执行操作', 4, 1, 4, 1)
) AS Source ([Id], [RoleCode], [RoleName], [Description], [Level], [Status], [SortOrder], [IsSystem])
ON Target.[RoleCode] = Source.[RoleCode]
WHEN NOT MATCHED THEN
    INSERT ([Id], [RoleCode], [RoleName], [Description], [Level], [Status], [SortOrder], [IsSystem], [CreateTime], [UpdateTime])
    VALUES (Source.[Id], Source.[RoleCode], Source.[RoleName], Source.[Description], Source.[Level], Source.[Status], Source.[SortOrder], Source.[IsSystem], GETUTCDATE(), GETUTCDATE());
GO

-- 插入默认管理员用户 (用户名: admin, 密码: admin123)
-- 密码使用MD5加密: E10ADC3949BA59ABBE56E057F20F883
MERGE INTO [dbo].[Users] AS Target
USING (VALUES
    ('11111111-1111-1111-1111-111111111111', 'admin', 'E10ADC3949BA59ABBE56E057F20F883', '', '超级管理员', 'admin@example.com', NULL, 1)
) AS Source ([Id], [UserName], [Password], [PasswordSalt], [RealName], [Email], [Phone], [Status])
ON Target.[UserName] = Source.[UserName]
WHEN NOT MATCHED THEN
    INSERT ([Id], [UserName], [Password], [PasswordSalt], [RealName], [Email], [Phone], [Status], [CreateTime], [UpdateTime])
    VALUES (Source.[Id], Source.[UserName], Source.[Password], Source.[PasswordSalt], Source.[RealName], Source.[Email], Source.[Phone], Source.[Status], GETUTCDATE(), GETUTCDATE());
GO

-- 插入用户角色关联
MERGE INTO [dbo].[UserRoles] AS Target
USING (VALUES
    ('11111111-1111-1111-1111-111111111111', '00000000-0000-0000-0000-000000000004')
) AS Source ([UserId], [RoleId])
ON Target.[UserId] = Source.[UserId] AND Target.[RoleId] = Source.[RoleId]
WHEN NOT MATCHED THEN
    INSERT ([UserId], [RoleId], [CreateTime])
    VALUES (Source.[UserId], Source.[RoleId], GETUTCDATE());
GO

PRINT '数据库初始化完成！';
PRINT '默认账号: admin / admin123';

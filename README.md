# My 后端项目模板

基于 .NET 11 和 ASP.NET Core 的分层后端模板，解决方案为 `MySolution.sln`，项目统一使用 `My.XXX` 命名。
当前代码围绕菜单和身份会话实现业务功能，并提供数据库迁移、健康检查、可观测性及自动化测试。

## 已实现功能

- **菜单管理**：新增、修改、删除、分页查询、搜索、菜单树、显示菜单树、排序和层级调整。
- **身份与会话**：区分访问令牌和刷新令牌；校验数据库会话状态、轮换刷新令牌、撤销会话，并读取当前用户信息。
- **访问要求**：菜单和当前用户接口要求有效的访问令牌，令牌续期使用刷新令牌。
- **运行支撑**：统一响应与异常处理、跨域、刷新接口限流、健康检查和遥测。

当前没有提供登录、注册或完整用户与角色管理接口。初次身份认证、用户和会话初始化需要根据业务补充，不能将此模板直接视为完整账号系统。

## 项目结构

| 项目或目录 | 职责 |
| --- | --- |
| `My.XXX.APIs` | 程序入口、控制器、HTTP 契约、JWT 认证、中间件及依赖装配 |
| `My.XXX.Application` | 菜单、会话等应用用例，以及存储和外部能力的接口定义 |
| `My.XXX.Domain` | 菜单层级、排序、删除约束、领域结果；不依赖其他项目 |
| `My.XXX.Persistence` | 基于 LINQ to DB 的数据库访问、事务、持久化模型、迁移和数据库健康检查 |
| `My.XXX.Infrastructure` | AES 加密、会话指标等技术实现 |
| `My.XXX.ServiceDefaults` | 服务发现、HTTP 弹性与通用健康端点，不依赖业务项目 |
| `My.XXX.AppHost` | 本地资源编排、配置注入与迁移完成后的服务启动 |
| `My.XXX.UnitTests` | 领域规则、用例校验和架构边界测试 |
| `My.XXX.IntegrationTests` | 数据库事务、迁移、缓存、配置、HTTP 契约和遥测测试 |
| `observability` | OpenTelemetry Collector 配置示例 |

应用层依赖领域层，通过接口调用存储及外部能力；持久化层和基础设施层提供接口实现，API 项目负责组合各层。HTTP 请求模型、应用模型、领域模型和数据库模型分别定义，通过 Mapperly 等映射代码转换。

## 技术栈

- .NET 11、ASP.NET Core、JWT Bearer、Swagger / OpenAPI。
- LINQ to DB，支持 SQL Server 和 PostgreSQL，默认选择 PostgreSQL。
- FluentResults、Mapperly、Scrutor。
- Serilog、OpenTelemetry，支持日志、链路追踪、指标和可选 OTLP 导出。
- MSTest、Coverlet，以及基于 .NET 11 Alpine 镜像的多阶段 Docker 构建。

依赖版本集中定义在 `Directory.Packages.props`；`global.json` 指定 SDK 起始版本为 `11.0.100`，允许滚动到更高的 .NET 11 功能版本。

## 本地启动

### 方式 A（推荐）：Aspire AppHost 一键启动

需要本机已安装并启动 Docker Desktop、Rancher Desktop 或兼容的容器引擎。首次运行前，在AppHost的用户机密中保存稳定密钥（JWT 密钥至少 32 个 UTF-8 字节；加密密钥为 32 字节的 Base64 编码）：

```powershell
dotnet user-secrets set 'Parameters:jwt-secret' '<JWT签名密钥>' --project My.XXX.AppHost
dotnet user-secrets set 'Parameters:encryption-key' '<32字节密钥的Base64编码>' --project My.XXX.AppHost
```

随后启动 AppHost，自动拉起 PostgreSQL、数据库迁移进程、API 和 Aspire Dashboard：

```powershell
dotnet run --project My.XXX.AppHost
```

首次使用 HTTPS 开发证书时，运行 `dotnet dev-certs https --trust`。启动后打开终端输出的 Dashboard 登录链接，可查看资源状态、跟踪、指标和日志。待 api 显示健康后，从其 HTTP 端点访问 `/swagger`。

AppHost 注入 PostgreSQL 连接，API 在数据库迁移成功后启动。手动启动 API 时需单独执行迁移。

### 方式 B：手动启动（不依赖容器）

### 1. 准备环境

1.1、安装兼容的 .NET 11 SDK，并准备可连接的 SQL Server 或 PostgreSQL 数据库。

1.2、安装最新版Powershell7.7
https://apps.microsoft.com/detail/9mz1snwt0n5d?launch=true&mode=full&hl=zh-CN&gl=CN&ocid=bingwebsearch

在仓库根目录执行：

```powershell
dotnet restore MySolution.sln
dotnet build MySolution.sln
```

### 2. 设置配置

*推荐使用secrets.json 项目文件->管理用户机密*

仓库中的开发配置没有填写数据库连接和 JWT 密钥，需要通过环境变量或其他配置提供程序注入。以下是 PowerShell 示例，请替换数据库连接中的占位值：

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DatabaseProviders__Default = 'PostgreSQL'
$env:ConnectionStrings__Default = 'Host=localhost;Port=5432;Database=mydb;Username=postgres;Password=<数据库密码>'
$env:JwtConfig__Secret = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:APP_ENCRYPTION_KEY = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

上面的随机密钥适合首次本地配置。持续运行或部署时应保存并重复使用密钥，尤其是用于解密已持久化数据保护密钥的 `APP_ENCRYPTION_KEY`。

| 配置项 | 含义与约束 |
| --- | --- |
| `DatabaseProviders:Default` | `SqlServer` 或 `PostgreSQL`，默认 `PostgreSQL` |
| `ConnectionStrings:Default` | 必填业务数据库连接字符串；支持明文或 `enc:v1:` 加密格式 |
| `JwtConfig:Secret` | JWT 签名密钥，至少 32 个 UTF-8 字节 |
| `JwtConfig:Issuer` / `Audience` | 必填签发者与受众；开发配置已提供示例值 |
| `JwtConfig:ExpiryInMinutes` | 访问令牌有效期，开发配置为 20 分钟 |
| `JwtConfig:RefreshExpiryInMinutes` | 刷新有效期，开发配置为 43200 分钟，必须大于访问有效期 |
| `APP_ENCRYPTION_KEY` | 必填，32 字节密钥的 Base64 编码；用于 AES-GCM 和数据保护密钥加密 |
| `AllowedHostArray` | 跨域允许的来源列表 |
| `DataProtection:KeyPath` | 数据保护密钥目录，默认位于应用目录的 `keys` 下 |

### 3. 执行迁移

先创建目标数据库，再执行迁移：

```powershell
dotnet run --project My.XXX.APIs/01My.XXX.APIs.csproj --no-launch-profile -- --migrate
```

迁移分别提供 SQL Server 与 PostgreSQL 脚本，建立菜单、角色菜单、用户、会话及并发控制等表结构。迁移程序使用数据库锁、迁移记录及校验和，避免并发执行或修改已经应用的脚本。

正常启动不会自动迁移。新增数据库变更应添加新的迁移脚本。

### 4. 启动 API

```powershell
dotnet run --project My.XXX.APIs/01My.XXX.APIs.csproj --no-launch-profile -- --urls http://localhost:5000
```

开发环境可访问 `http://localhost:5000/swagger`。开发启动配置默认打开 Swagger，生产与容器启动配置使用存活检查地址。

## 接口概览

| 路径 | 功能 |
| --- | --- |
| `/api/Menu/*` | 菜单增删改查、分页与搜索、菜单树、排序 |
| `POST /api/User/RefreshToken` | 使用刷新令牌续期并轮换令牌 |
| `DELETE /api/User/Session` | 撤销当前会话 |
| `GET /api/User/Me` | 返回当前用户信息 |
| `GET /healthy` | 部署存活探针，不检查外部依赖 |
| `GET /ready` | 部署就绪探针，检查数据库、所需迁移与表结构 |
| `GET /health` | 匿名完整诊断 |
| `GET /alive` | 匿名存活检查，与 `/healthy` 同样不依赖外部服务 |

业务接口要求有效的访问令牌和会话。刷新接口使用独立的 `Refresh` 认证方案。
令牌验证同时检查数据库中的会话和当前用户状态。

通用响应采用 `APIResponse<T>`，包含 `StatusCode`、`Message`、`Data`、`Code` 和 `TraceId`；分页数据使用 `PagedResponse<T>`。响应体中的业务状态码与 HTTP 状态码需要分别理解。撤销会话成功返回 HTTP 204。

## 测试

```powershell
dotnet test My.XXX.UnitTests/My.XXX.UnitTests.csproj
dotnet test My.XXX.IntegrationTests/My.XXX.IntegrationTests.csproj
```

启动容器引擎后，运行 `dotnet test My.XXX.AppHostTests` 验证完整 Aspire 编排。测试会启动临时 PostgreSQL，检查迁移进程退出码以及 API 的 `/ready` 响应。

部分数据库集成测试需要本机 PostgreSQL 工具。测试夹具默认查找 Windows 的 `C:\Program Files\PostgreSQL\15\bin`，也可指定：

```powershell
$env:MY_TEST_POSTGRES_BIN = 'C:\Program Files\PostgreSQL\15\bin'
```

夹具通过 `initdb` 和 `pg_ctl` 创建隔离的本地数据库集群，使用动态端口，在 `.test-artifacts` 下保留数据和日志用于排查。未找到工具时，相关测试标记为无法判定，不代表验证通过。

## 部署与可观测性

仓库的 GitHub Actions 流水线会构建解决方案并运行单元、架构与集成测试；运行器安装 PostgreSQL 工具，数据库测试使用隔离集群。分支保护规则需在托管平台中将此检查设为合并条件。

```powershell
docker build -t my-api .
```

Dockerfile 使用多阶段构建，运行镜像为 .NET 11 Alpine，安装 ICU 与时区数据，以 `app` 用户运行并暴露 8080 端口。
运行时需要注入环境配置，并为数据保护密钥目录提供可写、持久化的存储。

生产模式按 TLS 在入口代理终止的方式设计，应用启用转发头和 HSTS。Swagger 只在开发环境开启。

`OpenTelemetry:Enabled` 默认开启，`OpenTelemetry:OtlpEnabled` 默认关闭；启用导出后可使用标准 `OTEL_*` 环境变量配置收集端。`TraceSampleRatio` 控制追踪采样比例，范围为 0 到 1。采集涵盖 HTTP、数据库、运行时及会话指标；健康检查路径不纳入 HTTP 追踪。收集器配置示例见 `observability/otel-collector.yaml`。

开发环境默认将追踪通过 OTLP/HTTP 发送到本机 Jaeger 的 `http://127.0.0.1:4318/v1/traces`。启动 API 后访问一次 `/swagger/v1/swagger.json`，然后在 [Jaeger 界面](http://localhost:16686) 查询服务 `My.XXX.APIs`。如需修改接收地址，可设置 `OpenTelemetry__JaegerTraceEndpoint`。启用 `OpenTelemetry:OtlpEnabled` 时，日志、指标和追踪统一发送到配置的 OTLP 收集器。

## 开发约定与许可证

文档与代码注释使用中文；C# 类型、方法和公共属性使用 PascalCase，局部变量使用 camelCase。
异步 I/O 使用 `async/await` 并传递 `CancellationToken`，新文件优先使用文件范围命名空间，具体约定见 `AGENTS.md`。

项目采用 MIT 许可证，详见 `LICENSE`。

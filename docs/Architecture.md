# 项目架构

本文依据当前项目代码总结架构及运行机制。项目是基于 .NET 11 的单体 ASP.NET Core 后端，采用按职责拆分的项目结构和向内依赖的设计，以菜单为主要业务范围。部署入口为 `My.XXX.APIs`，各业务模块运行在同一进程中。

## 1. 分层与依赖方向

```mermaid
flowchart TD
    API[APIs：HTTP 适配与组合根] --> APP[Application：应用用例与端口]
    API --> PER[Persistence：数据库适配]
    API --> INF[Infrastructure：外部技术适配]
    API --> DOM[Domain：领域模型与规则]
    PER --> APP
    PER --> DOM
    INF --> APP
    INF --> DOM
    APP --> DOM
    API --> DEFAULTS[ServiceDefaults：通用宿主能力]
    HOST[AppHost：本地编排] --> API
```

图中的箭头表示项目引用方向。持久化层与基础设施层分别实现应用层定义的端口，不相互引用。API 项目可以引用各层完成依赖装配，但控制器、HTTP 映射和响应适配代码不能绕过应用用例直接访问存储。

| 层 | 主要职责 | 代表代码 |
| --- | --- | --- |
| APIs | 路由、HTTP 请求与响应、异常处理、配置与依赖装配 | `Program`、各控制器、`WireMapper` |
| Application | 编排业务流程、写入会话、应用模型、存储与外部能力端口 | `MenuCommandService`、`MenuQueryService`、`IMenuWriteSessionProvider` |
| Domain | 业务状态、输入与状态转换规则、领域错误 | `MenuState`、`MenuHierarchy`、`MenuTransitions`、`DomainResult` |
| Persistence | LINQ to DB 数据访问、数据库事务、持久化映射、迁移和结构检查 | `DBContext`、`MigrationRunner` |
| Infrastructure | 加密服务 | `AesEncryptionKey` |

领域层没有第三方包和其他项目依赖；应用层仅引用领域项目，可使用 FluentResults、Mapperly 和依赖注入等库，但不依赖 ASP.NET Core、数据库驱动或 Redis。存储和事务端口定义在应用层，领域层保持业务规则的独立性。

`ServiceDefaults` 不引用任何业务项目，只提供服务发现、HTTP 弹性与健康端点。`AppHost` 仅引用 API，负责编排本地资源，不进入 API 的部署产物。

## 2. 组合根与运行入口

`Program.CreateApplication` 是正常服务运行的组合根，依次装配配置、Web 服务、数据库、应用服务、仓储和技术适配器。各层通过自己的注册入口提供实现，宿主决定如何组合。

- 数据库上下文和仓储按请求作用域注册。

主要 HTTP 管道顺序为转发头处理、环境相关诊断与 HSTS、开发环境 Swagger、异常处理中间件、静态文件、路由、跨域，最后映射控制器与健康检查。

程序另有 `--migrate` 分支，执行数据库迁移后退出；该分支不会启动 HTTP 服务，正常启动也不会隐式执行迁移。

AppHost 提供 PostgreSQL 连接和加密密钥。API 在数据库迁移成功后启动。

## 3. 模型与映射边界

不同边界使用独立模型，避免数据库列或 HTTP 契约成为领域规则的一部分。

```mermaid
flowchart LR
    HTTP[HTTP 契约] <-->|WireMapper| APP[应用模型]
    APP <-->|ApplicationMapper 与字段映射| DOM[领域模型]
    DOM <-->|PersistenceMapper| DB[持久化模型]
```

- **HTTP 契约**位于 API 的 `Contracts` 下，表达请求、分页和响应结构。
- **应用模型**表达用例输入、查询条件和展示结果，例如 `MenuCreation`、`MenuModification`、`MenuView`、`MenuSearch`。
- **领域模型**表达菜单状态和业务语义。导航信息使用 `MenuDestination`，以 `Address`、`View`、`Resource`、`Operation` 等字段表示目的地。
- **持久化模型**描述数据表及列映射；菜单存储仍使用 `Url`、`Component`、`ControllerName` 等字段，通过映射与领域模型隔离。



## 4. 菜单查询与命令

菜单读写入口分别为 `MenuQueryService` 和 `MenuCommandService`。这是同一服务、同一数据库中的读写职责分离。

### 查询流程

控制器将 HTTP 查询转换为应用输入，应用查询服务通过 `IMenuReadRepository` 获取数据。分页规则由 `PageWindow` 规范化，树结构由应用层的 `MenuTree.Build` 构建，最后映射为 HTTP 响应。

显示菜单树按菜单可见性筛选。

### 写入流程

```mermaid
sequenceDiagram
    participant C as 控制器
    participant U as MenuCommandService
    participant T as DBContext
    participant M as MenuMutations 与领域策略
    participant D as 数据库
    C->>U: 应用输入与 CancellationToken
    U->>U: 校验不依赖数据库的输入
    U->>T: ExecuteMenus
    T->>M: 提供受限写会话
    M->>D: 经写会话读取当前状态
    M->>M: 执行领域规则
    M->>D: 经写会话保存变更
    M-->>T: 成功或失败结果
    T-->>C: 经用例返回结果
```

`MenuMutations` 是内部辅助类，负责协调存储原语与领域策略，不作为公开用例入口。`MenuHierarchy`、`MenuRemoval`、`MenuOrder` 和 `MenuTransitions` 负责父子关系、删除约束、排序及状态变更判断。

## 5. 菜单写入会话

`IMenuWriteSessionProvider.ExecuteMenus` 使用当前作用域的数据库上下文执行回调。回调结束时关闭写入会话，事务由调用方管理。菜单写入使用固定标识 `anonymous`记录操作者。

## 6. 业务接口访问

菜单接口允许匿名读写。

## 8. 错误与 HTTP 边界

领域层使用 `BusinessError` 和 `DomainResult` 表达业务失败；应用层转换为 FluentResults，通过明确结果返回校验及业务错误。

API 的 `ResultResponseExtensions` 将应用结果映射为 HTTP 状态和 `APIResponse<T>`。通用响应包含业务状态、消息、数据、错误码和追踪标识；未预期异常由 `ExceptionHandlingMiddleware` 处理。数据库事务不会把意外异常伪装成业务成功。

控制器通过 `HttpContext.RequestAborted` 向下传递取消令牌。

## 9. 数据库、迁移与运行保障

`DatabaseConfiguration` 统一选择 SQL Server 或 PostgreSQL，并配置 LINQ to DB 与对应连接类型。两种数据库使用独立迁移脚本，覆盖菜单、认证会话、权限修订、稳定权限目录和审计时间字段等结构。应用迁移 `006` 前须停止仍依赖菜单锁表的旧版 API 实例。

`MigrationRunner` 通过数据库会话锁协调迁移，在 `SchemaMigrations` 中记录脚本名及 SHA-256 校验和。已应用脚本内容改变会导致校验失败；兼容检查允许存在较新的附加迁移，支持增量部署。

- ServiceDefaults 统一映射所有探针。部署使用 `/healthy` 判断进程存活，使用 `/ready` 决定是否接收流量。
- `/ready` 检查数据库、必要迁移及业务表结构。
- `/alive` 是 `/healthy` 的兼容路径；`/health` 为全部依赖的完整诊断。部署就绪探针使用 `/ready`。
- AES-GCM 用于Base64 格式的配置密文，以及数据保护密钥的持久化加密。
- Serilog 提供日志，OpenTelemetry 采集 HTTP、数据库、运行时指标；OTLP 导出可配置，健康检查路径排除在 HTTP 追踪之外。
- 容器以非 root 用户运行；生产模式按入口代理终止 TLS 的方式配置转发头与 HSTS。

## 10. 架构验证与扩展方式

单元测试直接覆盖领域策略、菜单写入会话约束和项目依赖。架构测试检查领域层无第三方依赖、项目引用向内、内部 `Mutations` 类不公开，以及领域模型不泄漏 Web 字段名称。

项目依赖检查包含 AppHost 与 ServiceDefaults。GitHub Actions 在 Linux 运行器构建解决方案并运行全部测试，安装 PostgreSQL 工具以执行隔离数据库测试；托管平台的必需检查与分支保护需另行配置。

集成测试覆盖 HTTP 契约、数据库迁移和事务、配置及遥测。`ArchitectureBoundaryTests` 检查控制器与 HTTP 适配器的类型依赖及 IL，包括异步状态机，防止通过静态调用或服务定位绕过用例访问存储。数据库测试通过本机 PostgreSQL 工具建立隔离集群。

新增业务时，建议沿用现有边界：领域层定义状态和规则，应用层定义用例及必要端口，持久化或基础设施层实现端口，API 层定义 HTTP 契约并完成装配。写入应经过公开用例的校验与写入入口；新增表结构使用新迁移；架构边界与关键业务约束加入现有测试体系。

本文描述的是当前代码结构与机制，运行配置和启动命令见 [README](../README.md)。

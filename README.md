<<<<<<< HEAD
# MegaWord-Slash
千词斩
=======
# 千词斩（MegaWord Slash）

一款基于 C/S 架构的桌面背单词软件，采用 WPF 客户端 + ASP.NET WebService 服务端 + SQL Server 数据库的三层分离设计。客户端提供单词学习、词书订阅、学习计划与积分排行等功能，服务端通过 SOAP 接口统一处理业务逻辑与数据访问。

## 功能特性

- **账号体系**：注册、登录、用户名与密码修改、用户名查重、积分统计
- **单词学习**：按每日新词目标与复习目标获取单词、答题判分、斩词（标记掌握）、学习记录追踪
- **词书管理**：词书查询、创建、编辑，单词增删改查与批量导入、按关键词搜索
- **词书订阅**：订阅 / 取消订阅词书、查询订阅状态与订阅列表
- **学习目标与排行**：设置每日新词量与复习量、积分累计、分页排行榜与积分排名
- **辅助功能**：在线发音、有道智云词典接口、个人中心

## 技术栈

| 分类 | 技术 |
| --- | --- |
| 客户端 | WPF、.NET Framework 4.7.2、C# |
| UI 组件 | Material Design in XAML 5.3.0 |
| 服务端 | ASP.NET WebService（ASMX / SOAP）、IIS / IIS Express |
| 数据库 | SQL Server（Windows 身份验证） |
| 数据访问 | ADO.NET（SqlConnection / SqlDataAdapter）、异步查询 |
| 依赖管理 | NuGet（packages.config） |
| 开发工具 | Visual Studio |

## 项目结构

```
千词斩 v1.0 正式版/
├── MegaWord Slash/                  # WPF 客户端（内含 MegaWord Slash.sln 解决方案入口）
│   ├── MainWindow.xaml / .cs        # 主界面
│   ├── LoginWindow / RegisterWindow / PersonalPage
│   ├── App.config                   # 服务端 SOAP 地址配置
│   └── packages.config              # NuGet 依赖清单
├── MegaWord_Slash.Server/           # ASP.NET WebService（MegaWordService.asmx，37 个接口）
├── MegaWord_Slash_BLL/              # 业务逻辑层
├── MegaWord_Slash_DAL/              # 数据访问层（含 DBHelper.cs）
├── MegaWord_Slash_Model/            # 实体模型层
├── MegaWord_Slash_Services/         # 客户端服务层（智能学习、发音、配置等）
├── database/                        # 数据库备份与还原说明
│   └── 数据库.zip                   # SQL Server 数据库备份与还原说明
├── README.md
└── .gitignore
```

> 打开 `MegaWord Slash/MegaWord Slash.sln` 即可加载全部 6 个项目，各项目间的相对引用已配置好，请勿移动目录位置。

## 数据库设计

数据库名为 `MegaWord_Slash`，主要数据表如下：

| 表名 | 说明 |
| --- | --- |
| `Users` | 用户账号、积分、学习目标 |
| `Words` | 单词表（英文、释义、所属词书） |
| `WordBooks` | 词书信息 |
| `UserLearning` | 用户学习记录（掌握程度、答题情况） |
| `UserSubscriptions` | 用户词书订阅关系 |

`database/数据库.zip` 内包含：

- `MegaWord_Slash.bak`：SQL Server 数据库备份文件
- `数据库.txt`：还原步骤说明

## 环境要求

- Windows 10/11 + Visual Studio（支持 .NET Framework 4.7.2）
- .NET Framework 4.7.2 开发工具包
- SQL Server（本地默认实例）
- IIS / IIS Express（需启用 HTTPS，端口 `44373`）

## 快速开始

### 1. 还原数据库

解压 `database/数据库.zip`，在 SQL Server Management Studio 中右键「数据库」→「还原数据库」→ 选择「设备」→ 添加 `MegaWord_Slash.bak` → 确定，还原出 `MegaWord_Slash` 数据库。

数据库连接字符串写在 `MegaWord_Slash_DAL/DBHelper.cs` 中，默认使用本机 Windows 身份验证：

```csharp
private static string _connectionString =
    "Server=localhost;Database=MegaWord_Slash;Integrated Security=True;";
```

如服务器名或验证方式不同，修改此处即可。

### 2. 还原 NuGet 包

用 Visual Studio 打开 `MegaWord Slash/MegaWord Slash.sln`，在「工具 → NuGet 包管理器」中执行「还原 NuGet 包」（或生成解决方案时自动还原）。本项目采用 `packages.config` 方式管理依赖，仓库中不包含 `packages/` 目录。

### 3. 启动服务端

将 `MegaWord_Slash.Server` 发布或配置为 IIS / IIS Express 站点，启用 HTTPS 并绑定端口 `44373`，确保可访问：

```
https://localhost:44373/MegaWordService.asmx
```

### 4. 启动客户端

客户端的 SOAP 服务地址配置在 `MegaWord Slash/App.config`：

```xml
<endpoint address="https://localhost:44373/MegaWordService.asmx"
          binding="basicHttpBinding" bindingConfiguration="MegaWordServiceSoap"
          contract="ServiceReference.MegaWordServiceSoap" name="MegaWordServiceSoap" />
```

确认地址与服务端一致后，将 `MegaWord Slash` 设为启动项目，按 F5 运行即可。

## 说明

- 本项目为课程 / 个人实践项目，服务端与数据库均部署在本机，默认 HTTPS 地址与 Windows 身份验证请按实际环境调整。
- 仓库已通过 `.gitignore` 排除 `bin/`、`obj/`、`packages/`、`.vs/` 等编译产物与本地缓存，仅保留源码、配置和数据库备份。
>>>>>>> 3daa034 (first commit)

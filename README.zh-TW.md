# ghlearning-rediscluster-sample

[![.NET](https://github.com/gordon-hung/ghlearning-rediscluster-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-rediscluster-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-rediscluster-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-rediscluster-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-rediscluster-sample)

[English](README.md) | **繁體中文**

透過 [StackExchange.Redis](https://stackexchange.github.io/StackExchange.Redis/) 使用 **Redis Cluster** 的 ASP.NET Core Web API。Redis 以名為 Redis Cluster 的部署拓撲進行水平擴充，把 key 分散到多個主節點，每個主節點都有一個副本。本範例用每一種 Redis 資料型別儲存天氣預報，並快取一分鐘。

## 技術堆疊

- .NET 11 / ASP.NET Core Web API
- StackExchange.Redis（`IDatabase`）
- Redis Cluster 7.4（六個節點，Docker Compose，使用 `bitnamilegacy/redis-cluster` 映像：Bitnami 已於 2025 年將免費映像移出 `bitnami/*`）
- Swagger UI（Swashbuckle）與 HTTP logging
- xUnit 與 NSubstitute

## Redis 資料型別

每個 controller 在 key 不存在時產生五筆天氣預報，以一分鐘的期限寫入 Redis，再讀回來。

| 路由 | Redis 型別 | 指令 |
|---|---|---|
| `GET /api/string` | String | `SET`（JSON 陣列）/ `GET` |
| `GET /api/hash` | Hash | `HSET` / `HGETALL` |
| `GET /api/list` | List | `RPUSH` / `LRANGE` |
| `GET /api/set` | Set | `SADD` / `SMEMBERS` |
| `GET /api/sortedset` | Sorted set | `ZADD` / `ZRANDMEMBER` |

## 專案結構

| 專案 | 職責 |
|---|---|
| `RedisClusterSample.AppHost` | Web API。`RedisConnectionFactory` 依 `ConnectionStrings:Redis` 建立 `ConnectionMultiplexer` 並提供 `IDatabase`。 |
| `RedisClusterSample.AppHost.UnitTest` | 所有 controller（以 NSubstitute 模擬 `IDatabase`）、`WeatherForecast` 與 `RedisConnectionFactory` 的單元測試，不需要 Redis 伺服器。 |

## 快速開始

先安裝 [.NET 11 SDK](https://dotnet.microsoft.com/download) 與 Docker。

啟動六個節點的 Redis Cluster（連接埠 7000-7005，密碼 `1qaz2wsx` 僅供本機使用）：

```sh
docker compose up -d
```

![Redis Cluster 容器](Images/Docker.png)

接著建置、測試並執行 API：

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project RedisClusterSample.AppHost
```

在 Development 環境開啟 `/swagger` 試用 API，或使用 `RedisClusterSample.AppHost/RedisClusterSample.AppHost.http`。

## 給 AI 代理

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。

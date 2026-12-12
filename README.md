# ca-vs-vsa-library-benchmark

Clean Architecture vs Vertical Slice — 哪种架构让 AI coding agent 更省？我们在图书馆借阅域（Book / Member / Loan）复现并检验了 Milan Jovanović 的 [`ca-vs-vsa-agent-benchmark`](https://github.com/m-jovanovic/ca-vs-vsa-agent-benchmark) 基准：同规格、同隐藏测试、同模型，用**作者原版 harness**（`bench.cs`，零修改）驱动两个对称实现，逐会话记录成本 / token / 轮数 / 时长 / 判定。

![架构图](benchmark-architecture.svg)

> GitHub 对 SVG 动画做静态渲染——在浏览器打开 `benchmark-architecture.svg` 可看流动动画。

## 布局

```
apps/ca/     Clean Architecture：SharedKernel / Domain / Application / Infrastructure / Web.Api（5 项目）
apps/vsa/    Vertical Slice：单项目，Features/ 下一个用例一个文件
spec/        requirements.md（借阅上限/借期/罚金/续借规格）+ tasks/T01–T05（agent 任务票）
acceptance/  黑盒 xUnit 验收：Baseline/ 50 测试可见，Tasks/ 隐藏任务测试
results/     每次 run 的会话明细 + 对比报告（gitignored）
```

## 命令

```bash
dotnet build apps/ca/RoomBookings.slnx      # 两应用都必须零警告（harness 强制）
dotnet test  apps/ca/RoomBookings.slnx      # 可见基线测试（apps/vsa 同理）

# 用作者 harness 跑基准（5 任务 × 2 架构 × N 轮）
dotnet run <author-repo>/harness/bench.cs -- run --task all --runs 5 --model haiku --root <本仓库>
# 免费验证（不跑 agent）：--dry-run；  单应用评分：-- grade --workspace <dir> --task T01
```

## 关键发现（5 轮 × 5 任务 × 2 架构 = 50 会话，含 T05 补跑，正确率 50/50）

| 结论 | 证据 |
|---|---|
| **五项指标方向全部与作者一致，成本 -11.9% vs 作者 -10%、输出 token -8.3% vs 作者 -7%——幅度高度吻合** | `results/20261212-175121/comparison.md` |
| **但归因被推翻**：删一个 `IApplicationDbContext` 接口的精简 CA（lean）比原版 CA 便宜 22%，还反超 VSA 10% —— 输的是包装仪式，不是分层范式 | `results/20261212-165902/comparison.md` |
| **任务形状决定优势（已量化）**：VSA 成本优势随任务形状单调衰减：纯切片 T01 -26% → T02 -16% → 单点修复 T03 -6% → 跨切片报表 T04 持平 → 多规则变更 T05 CA 反超 +6% | 5 轮分任务数据 |
| **单轮结论不可靠（已量化）**：会话成本标准差 ≈ 均值 51%；单轮的 T03 反转、T05 -24% 均被 5 轮均值证伪/翻转 | 同上 |
| **评分器先于结论**：5 个隐藏测试出过 3 个假阴性（JsonElement 比较、跨规则测试、整字典反序列化撞 Guid）——基准测的首先是测试作者 | git log（测试修复提交） |

## 对称性约定（两应用一致）

- MediatR 12.5.0 CQRS（Apache-2.0；v13+ 商业授权，勿升级）、错误即异常 → RFC 9457 ProblemDetails（title = 错误码）
- EF Core InMemory，无迁移无 Docker；时间一律走 DI `TimeProvider`（验收换 `TestClock` 冻结时间）
- net11.0，构建零警告；端点形状 / ProblemDetails title 以任务票为准

## 与作者仓库的差异

- 域从 RoomBooking 换成图书馆借阅（避免照抄，且加入"修复 seeded 缺陷""跨切片报表"两种新任务形状）
- `apps/` 用 .NET 11 SDK、`Library-Ca`/`Library-Vsa` 两个 InMemory 库
- harness、验收组织方式（Baseline 可见 / Tasks 隐藏、TRX 评分、workspace git 基线）与作者完全一致

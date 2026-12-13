# ca-vs-vsa-library-benchmark

<!-- 中文 -->

Clean Architecture vs Vertical Slice — 哪种架构让 AI coding agent 更省？我们在图书馆借阅域（Book / Member / Loan）复现并检验了 Milan Jovanović 的 [`ca-vs-vsa-agent-benchmark`](https://github.com/m-jovanovic/ca-vs-vsa-agent-benchmark) 基准：同规格、同隐藏测试、同模型，用**作者原版 harness**（`bench.cs`，零修改）驱动两个对称实现，逐会话记录成本 / token / 轮数 / 时长 / 判定。

![架构图](benchmark-architecture.svg)

> GitHub 对 SVG 动画做静态渲染——在浏览器打开 `benchmark-architecture.svg` 可看流动动画。

**在线交互版流水线图**（GitHub Pages，含 Live 动画与泳道视图）：
<https://fangqiank.github.io/ca-vs-vsa-library-benchmark/.archify/workflow-bench-pipeline-20261213-071618/bench-pipeline.html>

## 布局

```
apps/ca/     Clean Architecture：SharedKernel / Domain / Application / Infrastructure / Web.Api（5 项目）
apps/vsa/    Vertical Slice：单项目，Features/ 下一个用例一个文件
spec/        requirements.md（借阅上限/借期/罚金/续借规格）+ tasks/T01–T05（agent 任务票）
acceptance/  黑盒 xUnit 验收：Baseline/ 50 测试可见，Tasks/ 隐藏任务测试
harness/jev/ JEV（TypeSafe System One）筛查脚本：隐藏测试一致性 + 任务形状标注
results/     每次 run 的会话明细 + 对比报告（gitignored，仅 comparison.md / test-screening.md / jev-calibration.md 入库）
```

## 命令

```bash
dotnet build apps/ca/RoomBookings.slnx      # 两应用都必须零警告（harness 强制）
dotnet test  apps/ca/RoomBookings.slnx      # 可见基线测试（apps/vsa 同理）

# 用作者 harness 跑基准（5 任务 × 2 架构 × N 轮）
dotnet run <author-repo>/harness/bench.cs -- run --task all --runs 5 --model haiku --root <本仓库>
# 免费验证（不跑 agent）：--dry-run；  单应用评分：-- grade --workspace <dir> --task T01

# JEV 筛查（需 TYPESAFE_API_KEY 环境变量；详见 harness/jev/screen.ts）
cd harness/jev && npm install && npm run screen   # 测试一致性 + 任务形状 → results/test-screening.md
```

## 关键发现（5 轮 × 5 任务 × 2 架构 = 50 会话，含 T05 补跑，正确率 50/50）

| 结论 | 证据 |
|---|---|
| **五项指标方向全部与作者一致，成本 -11.9% vs 作者 -10%、输出 token -8.3% vs 作者 -7%——幅度高度吻合** | `results/20261212-175121/comparison.md` |
| **但归因被推翻**：删一个 `IApplicationDbContext` 接口的精简 CA（lean，实验后已从仓库移除，见 `d31bbd0`）比原版 CA 便宜 22%，还反超 VSA 10% —— 输的是包装仪式，不是分层范式 | `results/20261212-165902/comparison.md` |
| **任务形状决定优势**：VSA 成本优势从纯切片 T01 -26% → T02 -16% → 单点修复 T03 -6% → 跨切片报表 T04 持平 → 多规则变更 T05 -12% | 5 轮分任务数据 |
| **单轮结论不可靠（已量化）**：会话成本标准差 ≈ 均值 51%；同一任务三次测量给出 -24% / +6% / -12% 三个答案 | 同上 |
| **评分器先于结论**：5 个隐藏测试出过 3 个假阴性（JsonElement 永不等于 C# 原语、一个测试违反两条规则、反序列化目标类型与响应形状不匹配）——基准测的首先是测试作者 | git log（测试修复提交） |
| **Wolverine 迁移可行**：MediatR→Wolverine 7（MIT）对称迁移后补跑完成的完整单轮数据集：**12/12 有效会话全对**（4 个配额/路由故障会话已补跑替换），基线 50/50 两应用全绿；聚合成本 VSA -3.4%（MediatR 时代 -11.9%）——单轮样本落在噪声带内（σ≈均值 51%），不构成架构结论 | `results/20261213-072555/comparison.md` |
| **四架构对照（Wolverine 时代单轮）：VSA 优势反转**——同框架配对下 VSA 比 CA 单轮测得贵 24%（后被 5 轮修正为 +4.1%，见下行）；两个零库变体无一致优势（zero-vsa ≈ vsa，zero-ca 比 ca 贵 13%，与 lean 时代 -22% 相反）；四架构正确率 16/16 打平。**"VSA 更省"是"架构×框架×实现重量"的局部观测值，不是架构属性**——换任何变量结论即反转，任务级排序 5 里 3 反 | `results/20261213-100338/comparison.md` |
| **Wolverine 5 轮确认：VSA 优势归零（50 会话 50/50 全对）**——vsa vs ca 聚合 **+4.1%（噪声带内）**，MediatR 时代的 -11.9%/-10% 优势消失；σ 收敛至均值 20-40%，任务级只有两端出噪声带：T01 纯切片 VSA 仍 -23%（与 MediatR 时代 -26% 一致），T05 多规则变更翻转（-12% → +12.7%）；单轮的 +24% 被证实是噪声放大 | `results/20261213-203427-wolverine5/comparison.md` |
| **JEV（TypeSafe System One）筛查**：任务形状标注 5/5 命中人工分析，独立佐证"任务偏科"脚注；但校准验证显示 JEV 抓不到机制级测试缺陷（坏测试 0.78-0.81 vs 修后 0.74-0.78，无区分度）——评分 oracle 必须是真实执行 | `results/test-screening.md` · `results/jev-calibration.md` |

## 对称性约定（两应用一致）

- Wolverine CQRS（WolverineFx 7.0.2，MIT；handler 为无标记接口的约定式 `Handle` 方法）、错误即异常 → RFC 9457 ProblemDetails（title = 错误码）
- EF Core InMemory，无迁移无 Docker；时间一律走 DI `TimeProvider`（验收换 `TestClock` 冻结时间）
- net11.0，构建零警告；端点形状 / ProblemDetails title 以任务票为准

## 与作者仓库的差异

- 域从 RoomBooking 换成图书馆借阅（避免照抄，且加入"修复 seeded 缺陷""跨切片报表"两种新任务形状）
- `apps/` 用 .NET 11 SDK、`Library-Ca`/`Library-Vsa` 两个 InMemory 库
- harness、验收组织方式（Baseline 可见 / Tasks 隐藏、TRX 评分、workspace git 基线）与作者完全一致

---

<!-- English -->

Clean Architecture vs Vertical Slice — which architecture is cheaper for AI coding agents? We reproduced and stress-tested Milan Jovanović's [`ca-vs-vsa-agent-benchmark`](https://github.com/m-jovanovic/ca-vs-vsa-agent-benchmark) on a library-lending domain (Book / Member / Loan): same spec, same hidden tests, same model, both implementations driven by the **author's original harness** (`bench.cs`, unmodified), recording cost / tokens / turns / duration / verdict per session.

![Architecture](benchmark-architecture.svg)

> GitHub renders SVG animations statically — open `benchmark-architecture.svg` in a browser for the animated flows.

**Interactive pipeline diagram online** (GitHub Pages, with Live animation and lane view):
<https://fangqiank.github.io/ca-vs-vsa-library-benchmark/.archify/workflow-bench-pipeline-20261213-071618/bench-pipeline.html>

## Layout

```
apps/ca/     Clean Architecture: SharedKernel / Domain / Application / Infrastructure / Web.Api (5 projects)
apps/vsa/    Vertical Slice: single project, one file per use case under Features/
spec/        requirements.md (borrow limits / loan periods / fines / renewals) + tasks/T01–T05 (agent tickets)
acceptance/  Black-box xUnit suite: Baseline/ 50 visible tests, Tasks/ hidden per-task tests
harness/jev/ JEV (TypeSafe System One) screening: hidden-test consistency + task-shape labeling
results/     Per-run session details + reports (gitignored; only comparison.md / test-screening.md / jev-calibration.md committed)
```

## Commands

```bash
dotnet build apps/ca/RoomBookings.slnx      # both apps must build warning-free (harness enforces it)
dotnet test  apps/ca/RoomBookings.slnx      # visible baseline suite (same for apps/vsa)

# Run the benchmark via the author's harness (5 tasks × 2 architectures × N rounds)
dotnet run <author-repo>/harness/bench.cs -- run --task all --runs 5 --model haiku --root <this repo>
# Free checks (no agent): --dry-run;  grade one app: -- grade --workspace <dir> --task T01

# JEV screening (needs a TYPESAFE_API_KEY env var; see harness/jev/screen.ts)
cd harness/jev && npm install && npm run screen   # test consistency + task shapes → results/test-screening.md
```

## Key findings (5 rounds × 5 tasks × 2 architectures = 50 sessions incl. T05 rerun, 50/50 correct)

| Finding | Evidence |
|---|---|
| **All five metrics agree with the author's direction; cost -11.9% vs author -10%, output tokens -8.3% vs -7% — magnitudes closely match** | `results/20261212-175121/comparison.md` |
| **But the attribution is refuted**: a lean CA (dropping just the `IApplicationDbContext` wrapper; removed from the repo after the experiment, see `d31bbd0`) is 22% cheaper than the original CA and 10% cheaper than VSA — the gap is implementation ceremony, not the paradigm | `results/20261212-165902/comparison.md` |
| **Task shape decides the advantage**: VSA's cost edge fades from pure-slice T01 -26% → T02 -16% → single-fix T03 -6% → cross-slice report T04 ≈ 0 → multi-rule T05 -12% | per-task 5-round data |
| **Single-round conclusions are unreliable (quantified)**: per-session cost SD ≈ 51% of the mean; the same task measured three times gave -24% / +6% / -12% | same |
| **The grader comes before the conclusion**: 3 of 5 hidden tests had false negatives (JsonElement never equals a C# primitive, one test breaking two rules, deserialization target not matching the response shape) — a benchmark first tests its test author | git log (test-fix commits) |
| **Wolverine migration is viable**: after the symmetric MediatR→Wolverine 7 (MIT) migration, the completed single-round dataset scores **12/12 valid sessions correct** (4 quota/router-failed sessions replaced by reruns) with both apps green on the 50-test baseline; aggregate cost VSA -3.4% vs the MediatR-era -11.9% — single-round noise (σ ≈ 51% of mean), not an architecture conclusion | `results/20261213-072555/comparison.md` |
| **Four-architecture comparison (Wolverine era, single round): the VSA advantage reverses** — under the same framework pairing VSA measured **24% more expensive than CA** in a single round (later corrected to +4.1% by the 5-round run, see next row); both zero-library variants show no consistent edge (zero-vsa ≈ vsa, zero-ca 13% pricier than ca, opposite of the lean-era -22%); correctness is 16/16 flat across all four. **"VSA is cheaper" is a local observation of architecture × framework × implementation weight, not a property of the architecture** — flip any variable and the conclusion flips; per-task ordering disagrees on 3 of 5 tasks | `results/20261213-100338/comparison.md` |
| **Wolverine 5-round confirms: the VSA advantage is gone (50/50 sessions correct)** — aggregate vsa vs ca **+4.1% (inside the noise band)**; the MediatR-era -11.9%/-10% edge is gone; σ tightened to 20-40% of mean, and only the two ends leave the band: pure-slice T01 keeps VSA 23% cheaper (matching the MediatR-era -26%), multi-rule T05 flips (-12% → +12.7%); the single-round +24% proves to be noise amplification | `results/20261213-203427-wolverine5/comparison.md` |
| **JEV (TypeSafe System One) screening**: task-shape labels matched the manual analysis 5/5, independently supporting the task-bias footnote; but calibration against the historically broken test shows JEV cannot detect mechanism-level test bugs (broken 0.78-0.81 vs fixed 0.74-0.78, no discrimination) — the grading oracle must remain real execution | `results/test-screening.md` · `results/jev-calibration.md` |

## Symmetry conventions (identical in both apps)

- Wolverine CQRS (WolverineFx 7.0.2, MIT; handlers are convention-based `Handle` methods without marker interfaces), errors as exceptions → RFC 9457 ProblemDetails (title = error code)
- EF Core InMemory, no migrations, no Docker; all time via DI `TimeProvider` (swapped for a frozen `TestClock` in acceptance tests)
- net11.0, warning-free builds; endpoint shapes / ProblemDetails titles follow the task tickets

## Differences from the author's repo

- Domain swapped from RoomBooking to library lending (avoiding a copy, and adding two new task shapes: "fix a seeded bug" and "cross-slice report")
- `apps/` target .NET 11 with separate `Library-Ca` / `Library-Vsa` InMemory databases
- Harness and acceptance organization (visible Baseline / hidden Tasks, TRX grading, workspace git baselines) are identical to the author's

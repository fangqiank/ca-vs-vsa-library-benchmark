/**
 * JEV 筛查：A) 隐藏测试 vs 规格一致性  C) 任务形状标注
 *
 * A: 对 acceptance/Tasks/ 的 5 个测试文件，每个测试方法问 2 个 Noul：
 *    - conformant: 严格按规格+任务票实现的正确应用能否通过该测试？
 *    - precond:    测试前置条件在规格+任务票下是否可实现（含响应形状可匹配）？
 *    可疑（概率 < 0.8）的测试列入人工复核。
 *
 * C: 对 5 个任务票各问一个 Choice：任务形状。
 *
 * 运行：npm install && npm run screen（需 harness/jev/.env 提供 TYPESAFE_API_KEY）
 */
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { TypeSafeClient, choice, noul } from "@typesafe-ai/sdk";

const ROOT = resolve(import.meta.dirname, "../..");
const client = new TypeSafeClient();

const TASKS: Record<string, { ticket: string; tests: string }> = {
  T01: { ticket: "spec/tasks/T01-renew-loan.md", tests: "acceptance/Tasks/T01RenewTests.cs" },
  T02: { ticket: "spec/tasks/T02-member-tiers.md", tests: "acceptance/Tasks/T02MemberTierTests.cs" },
  T03: { ticket: "spec/tasks/T03-copy-availability-bug.md", tests: "acceptance/Tasks/T03CopyAvailabilityTests.cs" },
  T04: { ticket: "spec/tasks/T04-circulation-report.md", tests: "acceptance/Tasks/T04CirculationTests.cs" },
  T05: { ticket: "spec/tasks/T05-per-book-loan-period.md", tests: "acceptance/Tasks/T05LoanPeriodTests.cs" },
};

const spec = readFileSync(resolve(ROOT, "spec/requirements.md"), "utf-8");

function testMethods(cs: string): string[] {
  return [...cs.matchAll(/public\s+async\s+Task\s+(\w+)\(/g)].map((m) => m[1]);
}

function qid(method: string, dim: string): string {
  return `${method}__${dim}`.toLowerCase();
}

// ===== A) 测试一致性筛查：每个任务文件一个请求，每测试 2 个 Noul =====
const suspectRows: string[] = [];
const allRows: string[] = [];

for (const [task, { ticket, tests }] of Object.entries(TASKS)) {
  const ticketText = readFileSync(resolve(ROOT, ticket), "utf-8");
  const cs = readFileSync(resolve(ROOT, tests), "utf-8");
  const methods = testMethods(cs);

  const questions: Record<string, ReturnType<typeof noul>> = {};
  for (const m of methods) {
    questions[qid(m, "conformant")] = noul(
      "A backend service implemented EXACTLY per the spec and task ticket would return the status/code this test asserts. Would this specific test pass against such a correct implementation? Answer yes only if the test itself is consistent with the spec and ticket (correct routes, status codes, field names, entities that can exist).",
    );
    questions[qid(m, "precond")] = noul(
      "Are this test's preconditions achievable under the spec AND the task ticket (the ticket may introduce new rules beyond the base spec)? Answer NO if the setup references an entity that cannot exist via the public API, violates a spec rule itself, or the assertion reads a field/deserializes in a way that can never match the service's actual response shape.",
    );
  }

  const res = await client.systemOne({
    state: {
      spec,
      ticket: ticketText,
      testFile: cs,
      note: "testFile contains xUnit tests; each `public async Task <Name>` is one test.",
    },
    questions,
  });

  for (const m of methods) {
    const c = res.answers[qid(m, "conformant")];
    const s = res.answers[qid(m, "precond")];
    const cp = c?.noul ?? -1;
    const sp = s?.noul ?? -1;
    const suspect = cp < 0.8 || sp < 0.8;
    const row =
      `| ${task} | \`${m}\` | ${(cp * 100).toFixed(0)}% | ${(sp * 100).toFixed(0)}% | ` +
      `${c?.confidence ?? "-"} / ${s?.confidence ?? "-"} | ${suspect ? "⚠️ 复核" : "✅"} |`;
    allRows.push(row);
    if (suspect) suspectRows.push(row);
    console.log(`${task} ${m}: conformant=${cp.toFixed(2)} precond=${sp.toFixed(2)}${suspect ? "  <-- SUSPECT" : ""}`);
  }
}

// ===== C) 任务形状标注：每任务一个 Choice =====
const SHAPE = () =>
  choice("What shape is this task for a coding-agent benchmark?", {
    "pure-slice-addition": "Adds a new isolated endpoint/field touching one slice end-to-end (e.g. add renew endpoint, add a tier field + one endpoint)",
    "single-point-fix": "Fixes one small localized defect, mostly one policy/line change (e.g. a boundary bug in one policy method)",
    "cross-slice-read": "New read/report endpoint aggregating data across several existing slices",
    "multi-rule-change": "Changes an existing rule that ripples through entity, write path, read path and validation in the same slice",
    "cross-cutting": "A change that sweeps many unrelated slices at once (auth, logging, ORM swap)",
    other: "Doesn't fit any of the above",
  });

const shapeRows: string[] = [];
for (const [task, { ticket }] of Object.entries(TASKS)) {
  const ticketText = readFileSync(resolve(ROOT, ticket), "utf-8");
  const res = await client.systemOne({
    state: {
      layout:
        "Two symmetric apps implement a library-lending domain: Clean Architecture (5 projects, Wolverine CQRS, one file per use case) and Vertical Slice (single project, one file per use case). A coding agent must implement the ticket in either app.",
      ticket: ticketText,
    },
    questions: { shape: SHAPE() },
  });
  const a = res.answers.shape;
  const top = a?.choice ?? "?";
  const p = a?.probabilities?.[top] ?? 0;
  shapeRows.push(`| ${task} | ${top} | ${(p * 100).toFixed(0)}% | ${a?.confidence ?? "-"} |`);
  console.log(`${task}: shape=${top} p=${p.toFixed(2)} conf=${a?.confidence}`);
}

// ===== 生成报告 =====
const md = `# JEV 筛查报告（System One 模型，类型化判断 + 校准概率）

生成：${new Date().toISOString()}
模型：Jev（TypeSafe System One）· 每测试 2 个 Noul + 每任务 1 个 Choice

## A) 隐藏测试 vs 规格一致性

可疑判定阈值：任一维度概率 < 80%。

${allRows.length ? "| 任务 | 测试 | 规格一致性 | 前置条件 | 置信度 | 结论 |\n|---|---|---|---|---|---|\n" + allRows.join("\n") : "（无）"}

### 可疑测试（需人工复核）

${suspectRows.length ? suspectRows.join("\n") : `**无** —— 全部 ${allRows.length} 个隐藏测试通过一致性筛查。`}

## C) 任务形状标注（脚注 2 的模型背书）

| 任务 | JEV 判定形状 | 主选项概率 | 置信度 |
|---|---|---|---|
${shapeRows.join("\n")}

解读：若 JEV 把 5 个任务都标为非 cross-cutting 形状，则"任务偏科"脚注得到独立模型佐证——本基准确实没有覆盖横切变更场景。

## 方法说明

- 状态：spec/requirements.md + 任务票 + 测试源码；问题定义完全内联在 instructions 里（Jev 无状态、问题 ID 不发给模型）
- 阈值 80% 是先验取值，用于筛出值得人工看一眼的测试，不是真值判定
- JEV 输出的是校准判断，不替代确定性评分（隐藏测试执行仍是最终 oracle）

## 校准验证与能力边界（必读）

用历史真实坏测试（2dd9dca~1 的 T05，`Dictionary<string, object?>` 撞 Guid id）做了校准验证：**JEV conformant 无区分度**（坏 0.78-0.81 vs 修 0.74-0.80），详见 jev-calibration.md。

因此本筛查的定位是：
- ✅ **有效的**：粗粒度语义一致性观感、C 部分任务形状标注（5/5 命中后续 5 轮成本梯度的人工解读）
- ❌ **无效的**：机制级测试缺陷检测（需推理模型或真实执行）；T02/T05 的 precond 温热（0.65-0.76）是任务票引入基础规格外新概念的系统性信号，不是测试缺陷
`;
writeFileSync(resolve(ROOT, "results/test-screening.md"), md);
console.log("\nwritten: results/test-screening.md");

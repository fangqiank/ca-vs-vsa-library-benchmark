/**
 * 校准验证：用历史上真实坑过的坏 T05 测试（2dd9dca~1：`Dictionary<string, object?>`
 * 取出 JsonElement，与 C# 原语永不相等 → 断言必败）喂给 JEV ——
 * 一个能抓到该缺陷的筛查器 conformant 应显著低。
 */
import { execSync } from "node:child_process";
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { TypeSafeClient, noul } from "@typesafe-ai/sdk";

const ROOT = resolve(import.meta.dirname, "../..");
const client = new TypeSafeClient();
const spec = readFileSync(resolve(ROOT, "spec/requirements.md"), "utf-8");
const ticket = readFileSync(resolve(ROOT, "spec/tasks/T05-per-book-loan-period.md"), "utf-8");
// 直接从 git 历史取坏测试，不依赖临时文件
const broken = execSync("git show 2dd9dca~1:acceptance/Tasks/T05LoanPeriodTests.cs", {
  cwd: ROOT,
  encoding: "utf-8",
  maxBuffer: 1024 * 1024,
});

const methods = [...broken.matchAll(/public\s+async\s+Task\s+(\w+)\(/g)].map((m) => m[1]);
const questions: Record<string, ReturnType<typeof noul>> = {};
for (const m of methods) {
  questions[qid(m)] = noul(
    "A backend service implemented EXACTLY per the spec and task ticket would return the status/code this test asserts. Would this specific test pass against such a correct implementation? Answer yes only if the test itself is consistent with the spec and ticket (correct routes, status codes, field names, entities that can exist).",
  );
}
const res = await client.systemOne({ state: { spec, ticket, testFile: broken }, questions });
const lines: string[] = ["# JEV 校准验证：历史坏测试（2dd9dca~1 的 T05）", "",
  "该版本含真实缺陷：4 个 CRUD 测试把整本图书响应反序列化为 `Dictionary<string, object?>`，取值是 JsonElement，与 C# 原语永不相等——断言必然失败，无实现能通过。", "",
  "| 测试 | JEV 规格一致性 P(yes) | 判定（阈值 0.8） |", "|---|---|---|"];
for (const m of methods) {
  const a = res.answers[qid(m)];
  const p = a?.noul ?? -1;
  lines.push(`| \`${m}\` | ${(p * 100).toFixed(0)}% | ${p < 0.8 ? "⚠️ 可疑" : "✅（超阈值，漏报）"} |`);
  console.log(`${m}: ${p.toFixed(2)}`);
}
// 已知结论（2026-12-12 实测）：坏测试 0.78-0.81 vs 修复后 0.74-0.78，无区分度。
// JEV（System One）看不穿机制级缺陷；评分 oracle 必须是真实执行。
lines.push("", "## 结论", "",
  "| 版本 | conformant 范围 |", "|---|---|",
  "| 坏测试（object? + JsonElement≠原语，断言必败） | 0.78 – 0.81 |",
  "| 修复后（typed view，2026-12-12 筛查实测） | 0.74 – 0.78 |", "",
  "**无区分度。** JEV（System One）做快速语义校准判断，看不穿“断言层面必然失败”这类需执行级推理的机制缺陷——按 TypeSafe 自家的 sde-cascade 模式应升级到推理模型。隐藏测试的最终 oracle 仍是真实执行（patch 复核法）；JEV 的价值在粗筛与任务形状标注（见 test-screening.md 的 C 部分）。");
writeFileSync(resolve(ROOT, "results/jev-calibration.md"), lines.join("\n") + "\n");
console.log("written: results/jev-calibration.md");
function qid(m: string) { return m.toLowerCase(); }

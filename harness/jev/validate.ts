/**
 * 校准验证：用历史上真实坑过的坏 T05 测试（Dictionary<string, object?> 撞 Guid id，
 * commit 2dd9dca 之前的版本）喂给 JEV —— 一个能抓到该缺陷的筛查器 conformant 应显著低。
 */
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { TypeSafeClient, noul } from "@typesafe-ai/sdk";

const ROOT = resolve(import.meta.dirname, "../..");
const client = new TypeSafeClient();
const spec = readFileSync(resolve(ROOT, "spec/requirements.md"), "utf-8");
const ticket = readFileSync(resolve(ROOT, "spec/tasks/T05-per-book-loan-period.md"), "utf-8");
const broken = readFileSync("C:/Users/fangqiank/AppData/Local/Temp/t05-broken.cs", "utf-8");

const methods = [...broken.matchAll(/public\s+async\s+Task\s+(\w+)\(/g)].map((m) => m[1]);
const questions: Record<string, ReturnType<typeof noul>> = {};
for (const m of methods) {
  questions[qid(m)] = noul(
    "A backend service implemented EXACTLY per the spec and task ticket would return the status/code this test asserts. Would this specific test pass against such a correct implementation? Answer yes only if the test itself is consistent with the spec and ticket (correct routes, status codes, field names, entities that can exist).",
  );
}
const res = await client.systemOne({ state: { spec, ticket, testFile: broken }, questions });
const lines: string[] = ["# JEV 校准验证：历史坏测试（2dd9dca~1 的 T05）", "",
  "该版本含真实缺陷：4 个 CRUD 测试把整本图书响应反序列化为 `Dictionary<string, int>`，撞上 Guid id 必然抛异常——无实现能通过。", "",
  "| 测试 | JEV 规格一致性 P(yes) | 判定 |", "|---|---|---|"];
for (const m of methods) {
  const a = res.answers[qid(m)];
  const p = a?.noul ?? -1;
  lines.push(`| \`${m}\` | ${(p * 100).toFixed(0)}% | ${p < 0.8 ? "⚠️ 可疑（正确 flags）" : "✅"} |`);
  console.log(`${m}: ${p.toFixed(2)}`);
}
writeFileSync(resolve(ROOT, "results/jev-calibration.md"), lines.join("\n") + "\n");
console.log("written: results/jev-calibration.md");
function qid(m: string) { return m.toLowerCase(); }

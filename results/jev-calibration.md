# JEV 校准验证：历史坏测试（2dd9dca~1 的 T05）

该版本含真实缺陷：4 个 CRUD 测试把整本图书响应反序列化为 `Dictionary<string, int>`，撞上 Guid id 必然抛异常——无实现能通过。

| 测试 | JEV 规格一致性 P(yes) | 判定 |
|---|---|---|
| `New_books_default_to_14_day_period` | 79% | ⚠️ 可疑（正确 flags） |
| `Create_with_custom_period_stores_it` | 80% | ✅ |
| `Update_without_period_keeps_current` | 80% | ✅ |
| `Update_can_change_period` | 80% | ✅ |
| `Create_rejects_invalid_period` | 81% | ✅ |
| `Borrow_uses_the_books_period` | 79% | ⚠️ 可疑（正确 flags） |
| `Period_captured_at_borrow_time` | 78% | ⚠️ 可疑（正确 flags） |
| `Renew_extends_by_the_books_period` | 80% | ✅ |

## 结论：JEV 抓不到这类缺陷（负结果，有价值）

| 版本 | conformant 范围 |
|---|---|
| 坏测试（Dictionary<string,int> 撞 Guid，必然失败） | 0.78 – 0.81 |
| 修复后（typed view） | 0.74 – 0.80 |

**无区分度。** JEV（System One）做的是快速语义校准判断，看不穿"反序列化机制必然抛异常"这种需要执行级推理的缺陷——按 TypeSafe 自家的 sde-cascade 模式，这类检查应升级到推理模型（Claude/GPT 级），JEV 只适合粗筛。

对本基准的启示：**隐藏测试的最终 oracle 仍必须是真实执行**（patch 复核法）；JEV 的价值在别处——见 test-screening.md 的 C 部分（任务形状标注 5/5 命中人工分类）。

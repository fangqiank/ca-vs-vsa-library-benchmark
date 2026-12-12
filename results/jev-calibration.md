# JEV 校准验证：历史坏测试（2dd9dca~1 的 T05）

该版本含真实缺陷：4 个 CRUD 测试把整本图书响应反序列化为 `Dictionary<string, int>`，撞上 Guid id 必然抛异常——无实现能通过。

| 测试 | JEV 规格一致性 P(yes) | 判定 |
|---|---|---|
| `New_books_default_to_14_day_period` | 80% | ✅ |
| `Create_with_custom_period_stores_it` | 80% | ✅ |
| `Update_without_period_keeps_current` | 80% | ✅ |
| `Update_can_change_period` | 79% | ⚠️ 可疑（正确 flags） |
| `Create_rejects_invalid_period` | 78% | ⚠️ 可疑（正确 flags） |
| `Borrow_uses_the_books_period` | 81% | ✅ |
| `Period_captured_at_borrow_time` | 81% | ✅ |
| `Renew_extends_by_the_books_period` | 77% | ⚠️ 可疑（正确 flags） |

## 结论

| 版本 | conformant 范围 |
|---|---|
| 坏测试（Dictionary<string,int> 撞 Guid，必然失败） | 0.78 – 0.81 |
| 修复后（typed view） | 0.74 – 0.80 |

**无区分度。** JEV（System One）做快速语义校准判断，看不穿“反序列化机制必然抛异常”这类需执行级推理的缺陷——按 TypeSafe 自家的 sde-cascade 模式应升级到推理模型。隐藏测试的最终 oracle 仍是真实执行（patch 复核法）；JEV 的价值在粗筛与任务形状标注（见 test-screening.md 的 C 部分）。

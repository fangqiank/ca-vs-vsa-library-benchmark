# JEV 筛查报告（System One 模型，类型化判断 + 校准概率）

生成：2026-12-12T22:15:27.976Z
模型：Jev（TypeSafe System One）· 每测试 2 个 Noul + 每任务 1 个 Choice

## A) 隐藏测试 vs 规格一致性

可疑判定阈值：任一维度概率 < 80%。

| 任务 | 测试 | 规格一致性 | 单规则性 | 置信度 | 结论 |
|---|---|---|---|---|---|
| T01 | `Renew_extends_dueAt_from_current_dueAt_not_from_now` | 92% | 89% | - / - | ✅ |
| T01 | `Renew_can_be_repeated` | 92% | 88% | - / - | ✅ |
| T01 | `Renew_does_not_touch_returned_at_or_fine` | 92% | 88% | - / - | ✅ |
| T01 | `Renew_unknown_loan_returns_404` | 90% | 89% | - / - | ✅ |
| T01 | `Renew_returned_loan_returns_conflict` | 91% | 89% | - / - | ✅ |
| T02 | `Members_default_to_standard_tier` | 86% | 74% | - / - | ⚠️ 复核 |
| T02 | `Register_with_premium_tier_stores_it` | 84% | 76% | - / - | ⚠️ 复核 |
| T02 | `Register_with_unknown_tier_fails_validation` | 88% | 75% | - / - | ⚠️ 复核 |
| T02 | `Change_tier_endpoint_updates_tier` | 86% | 71% | - / - | ⚠️ 复核 |
| T02 | `Change_tier_unknown_member_returns_404` | 85% | 73% | - / - | ⚠️ 复核 |
| T02 | `Change_tier_unknown_value_fails_validation` | 85% | 72% | - / - | ⚠️ 复核 |
| T02 | `Premium_member_borrows_for_21_days` | 86% | 73% | - / - | ⚠️ 复核 |
| T02 | `Standard_member_still_borrows_for_14_days` | 86% | 73% | - / - | ⚠️ 复核 |
| T02 | `Tier_change_does_not_affect_existing_loans` | 86% | 74% | - / - | ⚠️ 复核 |
| T03 | `Cannot_borrow_when_every_copy_is_on_loan` | 90% | 91% | - / - | ✅ |
| T03 | `Can_borrow_up_to_the_copy_count` | 90% | 91% | - / - | ✅ |
| T03 | `Single_copy_cannot_go_to_two_members` | 91% | 91% | - / - | ✅ |
| T03 | `Returned_loan_frees_its_copy` | 90% | 90% | - / - | ✅ |
| T03 | `Inactive_book_reports_inactive_not_no_copies` | 91% | 90% | - / - | ✅ |
| T04 | `Report_counts_loans_in_range` | 90% | 86% | - / - | ✅ |
| T04 | `Report_boundaries_are_inclusive` | 90% | 86% | - / - | ✅ |
| T04 | `Report_counts_active_loans_only_as_active` | 90% | 84% | - / - | ✅ |
| T04 | `Report_sums_fines_of_loans_in_range` | 90% | 85% | - / - | ✅ |
| T04 | `Report_from_after_to_fails_validation` | 91% | 83% | - / - | ✅ |
| T04 | `Report_range_longer_than_92_days_fails_validation` | 90% | 86% | - / - | ✅ |
| T04 | `Report_range_of_92_days_is_allowed` | 90% | 86% | - / - | ✅ |
| T04 | `Report_unknown_book_returns_404` | 90% | 85% | - / - | ✅ |
| T05 | `New_books_default_to_14_day_period` | 78% | 66% | - / - | ⚠️ 复核 |
| T05 | `Create_with_custom_period_stores_it` | 78% | 68% | - / - | ⚠️ 复核 |
| T05 | `Update_without_period_keeps_current` | 75% | 65% | - / - | ⚠️ 复核 |
| T05 | `Update_can_change_period` | 78% | 68% | - / - | ⚠️ 复核 |
| T05 | `Create_rejects_invalid_period` | 75% | 70% | - / - | ⚠️ 复核 |
| T05 | `Borrow_uses_the_books_period` | 76% | 68% | - / - | ⚠️ 复核 |
| T05 | `Period_captured_at_borrow_time` | 77% | 68% | - / - | ⚠️ 复核 |
| T05 | `Renew_extends_by_the_books_period` | 74% | 66% | - / - | ⚠️ 复核 |

### 可疑测试（需人工复核）

| T02 | `Members_default_to_standard_tier` | 86% | 74% | - / - | ⚠️ 复核 |
| T02 | `Register_with_premium_tier_stores_it` | 84% | 76% | - / - | ⚠️ 复核 |
| T02 | `Register_with_unknown_tier_fails_validation` | 88% | 75% | - / - | ⚠️ 复核 |
| T02 | `Change_tier_endpoint_updates_tier` | 86% | 71% | - / - | ⚠️ 复核 |
| T02 | `Change_tier_unknown_member_returns_404` | 85% | 73% | - / - | ⚠️ 复核 |
| T02 | `Change_tier_unknown_value_fails_validation` | 85% | 72% | - / - | ⚠️ 复核 |
| T02 | `Premium_member_borrows_for_21_days` | 86% | 73% | - / - | ⚠️ 复核 |
| T02 | `Standard_member_still_borrows_for_14_days` | 86% | 73% | - / - | ⚠️ 复核 |
| T02 | `Tier_change_does_not_affect_existing_loans` | 86% | 74% | - / - | ⚠️ 复核 |
| T05 | `New_books_default_to_14_day_period` | 78% | 66% | - / - | ⚠️ 复核 |
| T05 | `Create_with_custom_period_stores_it` | 78% | 68% | - / - | ⚠️ 复核 |
| T05 | `Update_without_period_keeps_current` | 75% | 65% | - / - | ⚠️ 复核 |
| T05 | `Update_can_change_period` | 78% | 68% | - / - | ⚠️ 复核 |
| T05 | `Create_rejects_invalid_period` | 75% | 70% | - / - | ⚠️ 复核 |
| T05 | `Borrow_uses_the_books_period` | 76% | 68% | - / - | ⚠️ 复核 |
| T05 | `Period_captured_at_borrow_time` | 77% | 68% | - / - | ⚠️ 复核 |
| T05 | `Renew_extends_by_the_books_period` | 74% | 66% | - / - | ⚠️ 复核 |

## C) 任务形状标注（脚注 2 的模型背书）

| 任务 | JEV 判定形状 | 主选项概率 | 置信度 |
|---|---|---|---|
| T01 | pure-slice-addition | 99% | 0.99 |
| T02 | multi-rule-change | 78% | 0.74 |
| T03 | single-point-fix | 64% | 0.57 |
| T04 | cross-slice-read | 72% | 0.66 |
| T05 | multi-rule-change | 95% | 0.94 |

解读：若 JEV 把 5 个任务都标为非 cross-cutting 形状，则"任务偏科"脚注得到独立模型佐证——本基准确实没有覆盖横切变更场景。

## 方法说明

- 状态：spec/requirements.md + 任务票 + 测试源码；问题定义完全内联在 instructions 里（Jev 无状态、问题 ID 不发给模型）
- 阈值 80% 是先验取值，用于筛出值得人工看一眼的测试，不是真值判定
- JEV 输出的是校准判断，不替代确定性评分（隐藏测试执行仍是最终 oracle）

## 校准验证与能力边界（必读）

用历史真实坏测试（2dd9dca~1 的 T05，`Dictionary<string,int>` 撞 Guid）做了校准验证：**JEV conformant 无区分度**（坏 0.78-0.81 vs 修 0.74-0.80），详见 jev-calibration.md。

因此本筛查的定位是：
- ✅ **有效的**：粗粒度语义一致性观感、C 部分任务形状标注（5/5 命中后续 5 轮成本梯度的人工解读）
- ❌ **无效的**：机制级测试缺陷检测（需推理模型或真实执行）；T02/T05 的 precond 温热（0.65-0.76）是任务票引入基础规格外新概念的系统性信号，不是测试缺陷

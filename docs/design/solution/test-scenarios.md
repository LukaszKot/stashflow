# Stashflow: Given/When/Then scenarios

**Date**: 2026-12-06
**Status**: approved by the owner (2026-12-06).
**Source**: design-level EventStorming (stage 3) commands, invariants and decisions. Command IDs are from `solution-plan.md` §3.

Each scenario becomes a failing test before its story is implemented (stage 7). **Level** says where it runs: U = domain unit, I = API integration (Testcontainers), E = Playwright end to end.

## Budgeting

| ID | Command | Given | When | Then | Level |
|---|---|---|---|---|---|
| T-BUD-01 | BUD-01 | a cycle of the user is in *Budgeting* | the user starts budgeting for another label | 409 "finish or discard the current budgeting first" (DH2) | I |
| T-BUD-02 | BUD-01 | no cycle in *Budgeting*; rule versions effective 2026-11-01 and 2026-12-05 | budgeting starts on 2026-12-06 | the cycle records the 2026-12-05 version | U |
| T-BUD-03 | BUD-03 | 3 active accounts, 2 with a snapshot | the user confirms balances | 409, listing the account with no snapshot or *unchanged* mark (DH1) | I |
| T-BUD-04 | BUD-03 / BUD-04 | all accounts have snapshots; 500 in transit out of *Company* | balances are confirmed | the reconciliation's expected balance for *Company* excludes the 500, and the destination's expected balance excludes it too | U |
| T-BUD-05 | BUD-04 | a *Current* account's difference is −3,800; a Manual broker's is +1,200 | the reconciliation is proposed | *Current* → Unexplained (Undefined), broker → Valuation | U |
| T-BUD-06 | BUD-04 | a card statement wasn't paid in full by its due day; interest rate known | the reconciliation is proposed | part of the card's growth up to the estimated interest → *Interest & fees* | U |
| T-BUD-07 | BUD-05 | a difference of −3,800 | the user reattributes 4,000 | 400 (more than the difference) | U |
| T-BUD-08 | BUD-06 | a proposal exists, and a snapshot changed after it | the user accepts | 409 "re-propose" | I |
| T-BUD-09 | BUD-06 → MSG-01 → LED-M1 → MSG-02 → BUD-M1 | a reconciliation is accepted | messages are processed (in-memory transport) | Ledger has the reconciliation movements, the previous cycle is *Closed*, and a draft plan exists. **Before** MSG-02 is handled, no draft plan exists | I |
| T-BUD-10 | BUD-07 | the §4 case study inputs | the plan is computed | the allocations and transfer instructions match the spec's §4 exactly (golden test) | U |
| T-BUD-11 | BUD-07 | personal → savings 10% (rule 1), savings → personal 500 drawdown (rule 2), and a personal 5% rule (rule 3) | the plan is computed | rule 1's *Inflow* base excludes the 500, rule 3's includes it, and the engine terminates (loop golden test, H21) | U |
| T-BUD-12 | BUD-07 | a fixed rule wants 4,000 but 3,078.75 is left; shortfall policy `CoverFromCushion`; the cushion holds 2,000 | the plan is computed | a cushion → source transfer instruction of 921.25, and the rule gets 4,000 | U |
| T-BUD-13 | BUD-07 | a shortfall of 921.25 with `CoverFromCushion`; the cushion holds 500 | the plan is computed | a 500 cushion transfer, the rule is reduced by 421.25, and a warning | U |
| T-BUD-14 | BUD-07 | an envelope owes 800 to the card; payback source `AllocationOnly`; debt policy `RepayFirst(100)`; allocation 702.50 | the plan is computed | 702.50 goes to the card, nothing goes to the vault, and 97.50 of debt remains | U |
| T-BUD-15 | BUD-07 | the same, with payback source `OwnMoneyFirst`; the vault holds 300 | the plan is computed | vault → card 300 first, then 500 of the allocation goes to the card, and 202.50 to the vault | U |
| T-BUD-16 | BUD-08 | an approved plan | the user adds a one-off item | 409 "plan is approved" (DH10) | I |
| T-BUD-17 | BUD-08 | a draft plan | the user adds a one-off payment of 300 from *Large expenses* | the draft is recalculated and includes the payment | I |
| T-BUD-18 | BUD-15 | a draft plan exists | a version effective today is published | the draft is recalculated with the new version | I |
| T-BUD-19 | BUD-15 | the plan is approved | a version effective today is published | the plan is unchanged; the next budgeting uses the new version (DH10) | I |
| T-BUD-20 | BUD-15 | a closed cycle used v1 | v2 is published with `EffectiveFrom` before that cycle | the closed cycle still references v1 (DH3) | I |
| T-BUD-21 | BUD-11 | a draft with an unresolved *ask* shortfall | the user approves | 409, listing the open choices | I |
| T-BUD-22 | BUD-11 → MSG-03 → LED-M2 → MSG-04 → BUD-M2 | a draft with 4 transfer instructions, 1 dated payment and 1 no-bank-action allocation | the user approves, and the messages are processed | the plan is *Approved*/*Executing* and MSG-03 is in Budgeting's outbox **in the approval transaction**. Then 5 Transfers and 1 envelope move appear in Ledger, and the plan is *Executed* with the cycle *Open* | I |
| T-BUD-23 | LED-M2 → MSG-04 | an approved plan references an account archived after the plan was computed | Ledger handles MSG-03 | no Transfers are created, `ApprovedPlanExecutionFailed` gives the reason, and the plan is *ExecutionFailed*. After the account is fixed, **BUD-18 Retry** executes it | I |
| T-BUD-24 | BUD-12 | a draft plan | the user discards it | the cycle is *Open* with no Transfers | I |
| T-BUD-25 | BUD-17 | a subscription rule in a published version | the user cancels the subscription | a new version is published with `activeTo = today` on that rule; the old version is unchanged | I |
| T-BUD-26 | BUD-17 | a subscription | the user marks it used | `SubscriptionUsage.LastUsedOn = today`, and no new rule version | U |

## Ledger

| ID | Command | Given | When | Then | Level |
|---|---|---|---|---|---|
| T-LED-01 | LED-07 | *Photography* has 0 on the card and 500 in its vault | an expense of 1,200 on the card is charged to *Photography* | the card/*Photography* position is −1,200 (debt, creditor = card), the response offers *payback now* of 500 (vault → card), and the movement is balanced | U |
| T-LED-02 | LED-07 | an expense paid from a vault where the envelope holds 100 | an expense of 300 is charged to that envelope | 400 "debt only on a card or current account; split it" (DH7) | U |
| T-LED-03 | LED-07 | an expense of 200 split 50/50 between *Food* and a friend's Receivable | it's recorded | 100 expense + Receivable +100 (an asset, not debt) (DH8) | U |
| T-LED-04 | LED-07 | current Unallocated 50 | an expense of 200 from Unallocated | the response offers a *cover transfer* of 150 | U |
| T-LED-05 | LED-08 | an expense in a closed cycle | the user corrects it | a correcting movement is posted in the open cycle, referencing the original, and the original is unchanged | I |
| T-LED-06 | LED-11 | an accepted payback offer of 500 | the transfer is created | a Transfer with Origin = Expense, status *Released*, amount 500 | U |
| T-LED-07 | LED-12 | a released transfer of 1,000 | it's initiated with actual 1,000 | the source is −1,000, In-transit is +1,000, and the movement is balanced | U |
| T-LED-08 | LED-13 | an initiated EUR transfer of 1,000 PLN | it settles with 232.10 EUR arrived | In-transit is 0, the destination is +232.10 EUR, and the FX difference goes to External | U |
| T-LED-09 | LED-16 | an initiated transfer | it's reversed | In-transit is 0, the source is restored, and the status is *Released* (DH6) | U |
| T-LED-10 | LED-15 | an initiated transfer | the user skips it | 409 (only *Released* can be skipped) | U |
| T-LED-11 | LED-14 | a released transfer | it's completed (instant) | two balanced movements, status *Settled* | U |
| T-LED-12 | LED-17 | a released payment *VAT due* 5,750 | it's paid with 5,750 | an Expense from *VAT due* to the tax office, status *Paid* | U |
| T-LED-13 | LED-Q1 | transfer A (Company → Personal) initiated, transfer B (Personal → Bank B) released, personal Unallocated 0 | the checklist is read | B shows *waiting for funds*; after A settles, B shows *ready* (computed, not stored) | I |
| T-LED-14 | LED-Q1 | a transfer initiated 4 business days ago | the warnings are read | it's listed (DH5) | I |
| T-LED-15 | any | any sequence of movements | positions are rebuilt from scratch | they equal the incrementally maintained positions (property test) | U |
| T-LED-16 | LED-10 | a snapshot on 2026-12-06 exists, and the reconciliation isn't accepted | a new value is entered for the same date | it replaces the old one | I |

## Forecasting

| ID | Command | Given | When | Then | Level |
|---|---|---|---|---|---|
| T-FC-01 | FC-Q1 | a scenario with income = last cycle's income, undefined spend 0, returns 0 | a 1-cycle forecast runs | the projected balances equal the last plan's closing state (consistency) | U |
| T-FC-02 | FC-Q1 | an open transfer of 1,000 not yet settled | a forecast runs | it starts with the transfer assumed settled (DH9) | U |
| T-FC-03 | FC-Q1 | a version effective from 2027-01-01 | a 3-cycle forecast from December runs | cycle 1 uses the old version, and cycles 2–3 the new one | U |

## Investments

| ID | Command | Given | When | Then | Level |
|---|---|---|---|---|---|
| T-INV-01 | INV-P1 | targets A 50%, B 30%, C 20%; values 6,000 / 2,000 / 2,000; contribution 1,053.75 | fill-underweight is asked for | all of it goes to B (furthest below target) | U |
| T-INV-02 | INV-03 | a Synced account; IBKR fixture | holdings are synced | holdings match the fixture, and the value = Σ quantity × markPrice | I (contract) |

## Access

| ID | Command | Given | When | Then | Level |
|---|---|---|---|---|---|
| T-ACC-01 | every endpoint | user B's unshared account | user A calls any endpoint with its id | 404 (no information leak) | I (generated per endpoint) |
| T-ACC-02 | LED-* write | A is a viewer on a shared account | A records an expense on it | 403 | I |
| T-ACC-03 | ACC-03 | an account shared 50/50 | the split is set to 60/30 | 400 (Σ ≠ 100%) | U |
| T-ACC-04 | ACC-02 | an invitation for x@example.com | y@example.com accepts it | 403 (the email claim must match) | I |
| T-ACC-05 | ACC-04 → MSG-07 → BUD-M3 | B has a rule targeting the shared account | B is removed and the message is processed | B's rule is disabled and flagged (H8) | I |
| T-ACC-06 | LED-02 → MSG-05 → ACC-M1 | the owner opens an account | the account is created | it's visible to the owner **immediately** (Ledger's `OwnerUserId`). After MSG-05, Access lets the owner invite members to it | I |

## Messaging (ADR-0004)

PA-412 tests these against a test-only module in `Stashflow.Messaging.Tests`, because the messages they name (MSG-03, MSG-04, MSG-06) don't exist yet. T-MSG-01, 02, 03 and 05 are asserted again with the real messages in the stories that add them (e.g. T-BUD-22).

| ID | Covers | Given | When | Then | Level |
|---|---|---|---|---|---|
| T-MSG-01 | outbox atomicity | approving a plan, while the database fails on commit | BUD-11 | neither the plan change nor the MSG-03 outbox row persists | I |
| T-MSG-02 | inbox deduplication | MSG-03 was handled once | the same MessageId is delivered again | it's acknowledged, no new Transfers are created, and MSG-04 isn't published twice | I |
| T-MSG-03 | no ordering assumed | MSG-04 arrives for a plan, and a duplicate MSG-02 arrives late | both are handled | the state is unchanged by the late duplicate, and no exception | I |
| T-MSG-04 | dead-lettering | a handler throws on every attempt | the message is delivered 10 times | it's in the dead-letter queue (emulator), and the dead-letter metric > 0 | I (emulator) |
| T-MSG-05 | dispatcher fan-out | `UserRegistered` is in Access's outbox | the dispatcher runs | it's sent to `sbq-ledger` and `sbq-forecasting`, and both destinations are marked dispatched | I |
| T-MSG-06 | sweep | the fast path failed after commit | the sweep runs | the pending messages are dispatched | I |
| T-MSG-07 | scheduled delivery | a message with `PublishAt` 3 days ahead is in the outbox | the dispatcher runs, and time passes | it's dispatched (marked) at once but reaches the queue only when due; the emulator variant isn't processed before `PublishAt` | I, I (emulator) |

## End to end

| ID | Flow | Level |
|---|---|---|
| T-E2E-01 | Start budgeting → enter balances → accept reconciliation (wait for "posting…") → review per account → approve (wait for "creating transfers…") → initiate and settle the company transfer → the personal transfers become *ready* | E |
| T-E2E-02 | Record a card expense for a hobby → accept *payback now* → settle → the envelope debt is cleared | E |
| T-E2E-03 | Owner shares an account with a viewer → the viewer sees it with the ownership-% total and can't edit | E |

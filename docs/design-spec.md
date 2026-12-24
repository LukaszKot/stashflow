# Stashflow — Design Specification

**Date**: 2026-12-06 (revised: budgeting cycle, single plan approval, Transfer aggregate, settlement)
**Status**: draft (for review)
**Owner**: Łukasz Kot (with Claude Code)
**Jira**: TBD (no epic yet)

## 1. Purpose

Stashflow models personal (and sole-trader) money as a **graph**:

- the nodes are your accounts, the funds ("envelopes") inside them, and outside parties (income sources, expense categories, tax office, people);
- the edges are the money flows between them.

Money moves in a **monthly cycle**. A cycle starts with **budgeting**, sometime after the client has paid the invoice (not on a fixed date):

1. Enter balances. That closes the previous cycle: anything you can't explain becomes **undefined expenses**.
2. Stashflow applies your **flow rules** to the whole graph upfront, for example "top the reserve up to a % of the company balance", "a % of net revenue to tax" or "a % of income to each hobby".
3. You review the draft plan **account by account**, in the order money flows through *your* setup. For the owner that's the company account, then the personal account, then the rest. A retiree might start from savings and investments, and someone else might fund spending from income and investments at once. Along the way you change rules, add one-off items or override amounts as needed, and every change recalculates the draft.
4. You **approve the plan as a whole**. That releases a short, **batched list of bank transfers**, and the plan becomes **immutable**. You start the transfers as money becomes available: some arrive at once, others take a few days.

For the rest of the cycle you record expenses. An expense can create the need for a transfer, which is added to the checklist outside the plan. Rule changes take effect from the next budgeting. The next budgeting ends the cycle and starts a new one, so the process is a loop.

On top of that ledger, Stashflow gives you:

- **reports**: Sankey cash flow, net worth, envelopes, spending;
- a **forecast**, e.g. "how much will the F1 savings account hold in June 2027?" under pessimistic, base and optimistic scenarios.

It's built as a **multi-tenant SaaS**, following the portfolio's "designed as if it could serve many users" principle (`platform` ADR-0002). In practice it serves the owner, it's free and there's no public sign-up. Users can **share individual accounts** with each other, for example a couple's joint savings account.

## 2. Decisions taken during requirements

| Topic | Decision |
|---|---|
| Cycle | **Monthly and rolling.** Budgeting starts a cycle. You start it by hand, after the client's payment arrives. It closes the previous cycle and plans the new one. The cycle then stays open (expenses, extra transfers, rule changes for the next budgeting) until the next budgeting. |
| Budgeting | **Calculated upfront for the whole graph and reviewed account by account** (a view in rule order, not a fixed chain). While it's a draft, any change recalculates the whole plan. **One approval for the whole plan** releases all its transfers, and then the plan is **immutable**. |
| Rule order and loops | **One ordered pass.** All rules form a single ordered list, and each rule runs once per budgeting. Stashflow suggests the order by following your flows, and you can reorder it. **Flows between accounts may loop** (e.g. personal → savings and savings → personal), and that's valid. A rule only sees money that has arrived from rules earlier in the list. There's no iteration, so a loop can never run forever. |
| Transfers | A **Transfer** is its own aggregate, created when the plan is approved or by an expense mid-cycle. It goes **Released → Initiated → Settled** (or Skipped, or Reversed), and it can outlive its cycle. Nothing gets copied into the next cycle. Money in transit is tracked. A transfer whose source doesn't yet hold the money waits for the transfer that funds it, unless the money is already there. Settling takes the first few days of the cycle. |
| Data input | **Manual** in the MVP: balances and key events entered in the budgeting wizard. **PSD2 balance sync comes after the MVP** (F20), through Enable Banking's free *restricted mode* (your own accounts only), behind `IBalanceSource`. It starts with a spike to check whether your banks are covered. |
| Granularity | **Balance snapshots + key events**. Not a full transaction ledger. Whatever a snapshot can't explain becomes an `Unexplained` movement ("undefined expenses"). |
| Envelopes vs accounts | **Both.** An envelope is a logical fund that can live in its own account (1:1, e.g. a dedicated savings vault per hobby) or share an account with other envelopes (many:1, e.g. "large expenses" kept on the current account). An envelope can go negative, which is debt. |
| Rule engine | **Typed rules, executed in order**: fixed amount, % of a chosen base, remainder, top-up-to-target and portfolio split, with conditions, caps, a debt policy, a shortfall policy and rounding. No formula DSL. |
| % base | **Set per rule**: inflow, net inflow, inflow tax portion, balance or remainder. |
| One-off items | One-off payments or transfers can be added to the plan **during budgeting**. After approval, extras are Transfers or expenses recorded directly, outside the plan. |
| Currency | **Multi-currency, PLN base.** Each account has a currency. Reports convert to PLN at NBP rates for the snapshot date. |
| Investments | **Hybrid**, set per account (F13): **Synced** (positions and prices from a broker integration), **Holdings** (quantities entered by hand, prices from a quote integration) or **Manual** (a value entered each cycle). |
| Taxes | **Generic rules**, no Polish tax engine. Ryczałt, VAT and ZUS are ordinary rules. Inflows can carry a VAT portion, so rules can use a net or tax base. Tax amounts **build up in "due" envelopes** on the company account and are paid as dated checklist items. |
| Reserve and large expenses | **Top up to a % of the balance** (`TopUpTo`), so these funds stay proportional instead of growing every cycle. |
| Hobby debt | **Repay first, configurable per envelope**: repay all of it, cap the repayment at X% of the allocation, or ask every cycle. **Creditors are only the credit card or the current account** that paid. Envelopes never lend to each other. |
| Batching | Combine planned flows per **(source transfer endpoint → destination transfer endpoint, currency)** into one transfer, with a breakdown per envelope and a list of internal moves (e.g. a bank's main account → its vaults). |
| Credit card | **Just an account** (type `CreditCard`), not a separate kind of entity. Its extra attributes: limit, statement day, due day, optional interest rate. A zero balance means nothing negative in net worth. Used limit is a negative balance. The unused limit never counts. A statement not paid by the due day costs interest, recorded under *Interest & fees*. |
| Budgeting reviews | Subscription review, loans/IOU review, card statement check. |
| Forecast | Rules replayed cycle by cycle on the expected income, with scenarios, planned one-off expenses and investment return rates. |
| Rule history | **Effective-dated rule set versions.** A published version is an immutable snapshot, effective from a **date**, so rules can change mid-cycle. Budgeting uses the version in effect on the day it starts. Publishing during budgeting recalculates the draft plan. Publishing after approval takes effect from the next budgeting. Closed cycles keep the version they used. |
| Tenancy | Tenant = user. Accounts can be **shared** with other users, with roles (owner, editor, viewer) and an **ownership %** per member. The owner creates invitees' identities in the shared tenant by hand. Self-service sign-up stays disabled. |
| Repository | **Public**, like `meal-math`. No secrets, tenant IDs or real financial data in the repo or its history. The spec's example and the golden test use **made-up figures**. The owner's real rule set is entered through the UI and lives only in the database. |
| Name | **Stashflow** (confirmed). |
| iOS | Quick expense entry (with proportional split), balances and envelopes view, the transfer checklist (initiate, settle). Online only. |
| Backfill | Past cycles entered by hand in the same wizard, with a "backfill" flag (rules not applied). |
| Reports | Sankey, net worth and balances over time, envelope status, forecast, spending analysis, total cash flow. |
| Goals | **No goal entity.** The forecast shows the projected balance of any account or envelope per cycle and scenario, and you judge whether it's enough. |
| MVP | **The core loop**: accounts, envelopes, typed rules, budgeting (reconcile → plan → approve → transfer checklist), dashboard and Sankey. Everything else comes in later phases (§10). |

## 3. Vocabulary

- **Account**: a real place money sits: a bank current account, savings vault, credit card, brokerage, crypto wallet, cash, or a loan to or from a person. It has one currency.
  - **Assets**: Current, Savings, Vault, Investment, Crypto, Cash, Receivable.
  - **Liabilities**: CreditCard, Payable.
  - An account can have a **parent**, e.g. savings vaults under their bank's main account.
  - An account that can send and receive bank transfers is a **transfer endpoint**. A vault isn't one; its parent is.
- **Envelope**: a logical fund, e.g. *Hobby: Photography*, *Reserve*, *Cushion*, *Large expenses*, *VAT due* or *F1 2027*.
  - Every account has a system **Unallocated** envelope.
  - An envelope's money can sit in one or several accounts. Each (account, envelope) pair is a **position**.
- **Debt**: an envelope whose total is below zero. For example, a hobby purchase put on the credit card leaves *Hobby: Photography* at −800 PLN on the card. Every debt has a **creditor**: the credit card or current account that fronted the money, i.e. the account holding the envelope's negative position.
- **Movement**: anything that changes positions:
  - Inflow, Expense, Transfer, EnvelopeMove;
  - Valuation (market moves), FxRevaluation;
  - Unexplained (reconciliation difference), Opening.
  It has signed **legs**, one per (account, envelope).
- **Rule**: "move *amount* from *source* to *destination*, if *conditions* hold". Rules are grouped into a **rule set version**: an immutable snapshot once published, with an `EffectiveFrom` date.
- **Cycle**: one month of money (`yyyy-MM`, labelled with the month the income belongs to). It's **rolling**, and its status moves through:
  - **Budgeting**: it starts by closing the previous cycle, then plans and approves accounts;
  - **Open**: transfers settle, and you record expenses and make changes;
  - **Closed**: the next budgeting has reconciled it.
- **Budgeting**: the start of a cycle. It runs reconcile → draft plan (reviewed account by account) → approve the plan, which releases the transfers.
- **Plan**: the result of running the rules on a cycle's opening state, plus one-off items. It's a list of **allocations** (envelope level), shown per account in rule order and batched into **transfer instructions** (bank level). It's a draft until approved, and immutable after.
- **Transfer**: one bank transfer or dated payment to make, created from the approved plan or by an expense mid-cycle. It's tracked until it settles.
- **In transit**: money in a transfer that's been initiated but hasn't arrived yet.
- **Scenario**: a set of forecast assumptions: income, undefined spend, returns, one-off expenses.

## 4. The case study as a graph

This example has the same shape as the owner's real setup:

- a company account with taxes, fixed costs and a reserve;
- a personal current account and a credit card;
- hobby vaults at a second bank, a cushion, a large-expenses fund and an investment portfolio.

**All figures and percentages here are made up.** The repo is public, so the real configuration lives only in the database (§2). This example is the acceptance fixture for the rule engine (§7.4).

```mermaid
flowchart LR
  Client([Client invoice]) -->|gross incl. VAT| CO[Company account]
  subgraph CO_env [Company account envelopes]
    VAT[VAT due 100% of inflow tax]
    PIT[Income tax 8.5% of net inflow]
    ZUS[Social insurance 2000 fixed]
    RES[Reserve: top up to 15% of balance, protected]
  end
  CO --> VAT & PIT & ZUS & RES
  CO -->|bookkeeper 250, office 150| EXP_CO([Business costs])
  VAT & PIT & ZUS -->|on due date| TAX([Tax office / ZUS])
  CO -->|remainder| PA[Personal current]

  PA -->|2%| CUSH[Cushion · Bank B vault]
  PA -->|6% fill most underweight| PF{{Portfolio}}
  PF --> BRA[Broker A] & BRB[Broker B] & CRY[Crypto wallet]
  PA -->|6 × 4%, debt first| HOB[6 hobby envelopes · Bank B vaults]
  PA -->|top up to 8%| LRG[Large expenses · stays on current]
  PA --> LIV([Food, rent, transport · undefined])
  PA -->|subscriptions| SUBS([Subscriptions])
  CC[Credit card] -->|charges split to envelopes| HOB
  PA -->|pay statement by due day| CC
  PA <-->|lend / borrow| P([People: receivable / payable])
  HOB -->|hobby expenses| HEXP([Hobby spending])
  BRA & BRB <-->|rebalance| CRY
```

**Worked example.** Used as an engine test, numbers in PLN:

- The client pays **30,750** gross: 25,000 net + 5,750 VAT.
- Company account opening: **2,000**, all of it in *Reserve*. The tax "due" envelopes are at 0, because last cycle's taxes were already paid.
- Personal current opening: **1,000**, all of it in *Large expenses*. Unallocated is 0.
- *Hobby: Photography* owes **800** to the credit card.

| # | Account | Rule | Base | Amount | Destination |
|---|---|---|---|---|---|
| 1 | 1 Company | 100% of `InflowTax` | 5,750 | 5,750.00 | Envelope *VAT due* (company) |
| 2 | 1 Company | 8.5% of `InflowNet` | 25,000 | 2,125.00 | Envelope *Income tax due* (company) |
| 3 | 1 Company | Fixed | — | 2,000.00 | Envelope *ZUS due* (company) |
| 4 | 1 Company | Fixed, payee | — | 250.00 + 150.00 | Expense: bookkeeper, office |
| 5 | 1 Company | `TopUpTo` 15% of `Balance` | 32,750 | 2,912.50 (target 4,912.50, holds 2,000) | Envelope *Reserve* (company, protected) |
| 6 | 1 Company | `Remainder` | — | 17,562.50 | Personal current / Unallocated |
| 7 | 2 Personal | 2% of `Inflow` | 17,562.50 | 351.25 | *Cushion* (Bank B vault) |
| 8 | 2 Personal | 6% of `Inflow`, PortfolioSplit fill-underweight | 17,562.50 | 1,053.75 | Most underweight of Broker A / Broker B / Crypto wallet |
| 9–14 | 2 Personal | 4% of `Inflow` each, round down 0.01 | 17,562.50 | 6 × 702.50 | Each hobby. *Photography* goes to the card instead of its vault (repay-first), which leaves 97.50 of debt. |
| 15 | 2 Personal | `TopUpTo` 8% of `Balance` | 18,562.50 | 485.00 (target 1,485, holds 1,000) | *Large expenses* (stays on current, no transfer) |

The transfers the engine must produce, all released together when you approve the plan:

- **Company**:
  1. **Company → Personal current: 17,562.50.**
  2. **Dated tax items** (not batched): *VAT due* 5,750, *Income tax due* 2,125 and *ZUS due* 2,000, each paid from its envelope on the due day set on its payee.
- **Personal** (each item shows *waiting for funds* until transfer 1 settles, because personal Unallocated holds 0 before it arrives):
  3. **Personal current → Bank B main: 3,863.75**, which is cushion 351.25 + 5 × 702.50. It's followed by 6 internal Bank B moves (main → vault).
  4. **Personal current → Credit card: 702.50**, the repayment of *Photography* debt. It's marked "pay by due day", and it can also be held on current and paid with the statement.
  5. **Personal current → the most underweight investment account: 1,053.75.**

*Large expenses* +485.00 needs no bank action. That leaves 11,457.50 Unallocated on current for living costs. At the next budgeting, the part you didn't record becomes undefined expenses.

## 5. Features

Each feature has acceptance criteria that can be verified. **[MVP]** marks the core loop.

### F1. Accounts and institutions [MVP]
- You can create, edit and archive accounts with:
  - name and institution;
  - type and currency;
  - parent account (for vaults);
  - transfer-endpoint flag;
  - an optional display group, e.g. "Personal (current + card)", shown as one combined row.
- A **credit card is an ordinary account** of type `CreditCard`, with extra attributes: limit, statement day, due day, the account it's paid from, and an optional interest rate (F12).
- Receivable and Payable accounts are linked to a **counterparty** (a person).
- Archiving keeps history. An archived account must have a zero balance, or you confirm a closing movement.

### F2. Envelopes [MVP]
- You can create, edit and archive envelopes with: name, kind (General, Hobby, Reserve, Cushion, LargeExpense, TaxLiability, Savings), home account, colour and a **protected** flag. Protected envelopes are excluded from `Remainder`, and spending from them asks for confirmation.
- Every account has a system *Unallocated* envelope, which can't be deleted.
- Invariant (enforced on every write): **an account's balance = the sum of its positions**.
- You can move money between envelopes inside one account (EnvelopeMove, no bank action) or across accounts (a Transfer with envelope legs).

### F3. Balance snapshots and opening balances [MVP]
- For each account and date, you enter a balance in the account's currency.
- The first snapshot of an account creates an *Opening* movement into Unallocated. You can then split it across envelopes.
- Backfill mode lets you enter past cycles' snapshots and events without running rules.

### F4. Key events [MVP]
- **Inflow**: amount, optional tax (VAT) portion, source counterparty and date. This gives `Gross`, `Tax` and `Net`.
- **Expense**:
  - the account paid from, category, date, description;
  - an **envelope split**, either as amounts or as weights (proportional, e.g. 2 hobbies at 50/50). A part can also go to a **person's Receivable** when they owe you that share (F14). That's an asset, not envelope debt;
  - no funding choice: the envelope parts always go through F11.
- **Transfer** between your own accounts, including foreign exchange. For FX you enter the actual amount received.
- **Loan to or from a person** (F14).
- **Valuation**: a manual market value for investment accounts in Manual mode.

### F5. Flow rules and rule set versions [MVP]
- Rules belong to a **rule set version** with `EffectiveFrom` (a **date**: mid-cycle, in the future, or in the past; closed cycles are never affected). Drafts can be edited and dry-run. A **published** version is an immutable snapshot: every change becomes a new version, and several versions can be published within one cycle.
- **Which version applies**: budgeting uses the version in effect on the day it **starts**, and its plan records that version. Publishing a version that's in effect now **during budgeting** recalculates the draft plan. Once the plan is approved, it's immutable, and new versions take effect from the **next budgeting**.
- Each rule has:
  - **Source**: an account, optionally narrowed to one envelope in it. The default is the account's Unallocated.
  - **Amount**, one of:
    - `Fixed(value, currency)`;
    - `Percent(pct, base)`;
    - `Remainder(keepMinimum?)`;
    - `TopUpTo(target)`, where the target is fixed or `Percent` of a base, and the amount is `max(0, target − destination balance)`.
  - **Base**, one of:
    - `Inflow`: everything arriving in the source this cycle **so far in the rule order**: external inflows, plus allocations from rules earlier in the list (settled or not). Money sent to the source by a later rule (e.g. through a loop) isn't included. It lands in the source's Unallocated, where later rules on the same account or the next budgeting can use it;
    - `InflowExternal`;
    - `InflowNet` (gross − tax);
    - `InflowTax`;
    - `Balance`: the source's ledger balance at the start of budgeting, plus inflows in this plan. If the source is narrowed to an envelope, it's that envelope's balance after the earlier rules.
    - `Remainder`: the source's Unallocated after the earlier rules, excluding protected envelopes.
    Bases come from the **ledger** (positions and recorded movements), not from raw snapshots, so a transfer that has already settled is never counted twice.
  - **Destination**: one of
    - an envelope (its position goes to the envelope's home account);
    - an account (its Unallocated);
    - a **payee**: an external counterparty plus category, which plans an Expense. It can have a **due day** and a month offset (0 = this month, 1 = next month), which makes it a dated checklist item, and its money stays in the source envelope until you mark it paid. Tax payments use this: source *VAT due*, 100% of `Balance`, payee Tax office, due on the 25th of the next month;
    - a **portfolio group** (F13).
  - **Conditions** (optional): `baseAbove`, `sourceBalanceAbove`, `monthsOfYear` (e.g. quarterly), `activeFrom`/`activeTo`.
  - **Caps** (optional): `min`, `max`.
  - **Debt policy**, used when the destination envelope is in debt:
    - `RepayFirst(capPct = 100)`: the amount up to the cap goes to the creditor (the card or current account holding the negative position), and the rest goes to the envelope's home account;
    - `Ignore`;
    - `AskEachCycle`.
  - **Rounding**: down to 0.01, 1 or 10, in the source currency. The default is 0.01.
  - **Subscription metadata** (optional): `isSubscription`, `reviewEveryMonths` (F15). Each rule also has a stable **`RuleKey`** that's carried across versions; overrides, choices and subscription usage reference it.
- **Execution order**:
  - All rules of a rule set version form **one ordered list** (`Order` is global, not per account). Each rule runs **once** per budgeting, in that order. One-off items run right after the last rule of their account.
  - **Suggested order**: when you add a rule, Stashflow places it by following the flows. A rule goes after the rules that send money into its source, wherever the flows don't loop. Where they do loop, it keeps your order. You can always reorder by hand.
  - **Loops are valid.** Flows such as personal → savings (10%) and savings → personal (a fixed drawdown) can coexist, and so can an account funded from income and investments at once. Because each rule runs once, a loop is just two rules at different positions in the list, so it can't recurse. The plan view shows a note on every rule whose source receives money from a later rule.
  - Rules of one account don't have to be contiguous. E.g. one personal rule can run before a savings drawdown and another after it, so the second one sees the drawdown.
  - The budgeting review shows the plan **per account**, placing each account at its first rule in the list.
- **Validation**:
  - The sum of percentages on the same base is shown, with a warning above 100%.
  - If the base isn't enough, rules run in order and later rules get less. The plan flags any rule that got less than its full amount: a **shortfall**.
- **Shortfall policy**: set per rule, and overridable per cycle in the account's review. It says how a shortfall on that rule is handled:
  - `Reduce` (default): the rule gets less, and so may the rules after it.
  - `CoverFromCushion`: the plan adds a transfer from a chosen *Cushion* envelope's account to the source account for the missing amount, and the rule gets its full amount. It's a plain transfer, not a loan: the cushion goes down, and its own rule (e.g. a `TopUpTo`) refills it later. If the cushion doesn't hold enough, the rest falls back to `Reduce` and is flagged.
  - `CoverWithCard`: the credit card bridges the gap until the next budgeting, in one of two ways, chosen per case:
    - **Pay less of the statement**: this cycle's card statement payment from the source account (F12) is reduced by the missing amount. That amount stays on the card and is paid at the next budgeting. Works for any rule, as long as the plan includes a statement payment from the same account.
    - **Pay by card**: works for any rule.
      - For a **payee rule** (e.g. a subscription or the bookkeeper), the payment is made with the card instead of from the source account.
      - For a **transfer rule** (e.g. to a hobby vault), the plan adds a transfer **card → source account** for the missing amount (a card-to-account transfer or cash advance), and the rule then runs in full. Stashflow shows a warning that the card issuer may charge fees or interest from day one, but doesn't block it.
      - Either way the card goes negative by that amount and is paid with the next statement.
    Either way the card statement check (F12) warns if this means the next statement won't be free to roll.
  - `Ask`: the account's review asks which of the above to use.

### F6. Budgeting (the start of a cycle) [MVP]
A cycle is **rolling**. You start budgeting yourself, sometime after the client's payment arrives. Budgeting first closes the previous cycle, then plans the new one. Each step can be left and resumed later.

1. **Start budgeting**: confirm the cycle label (the month the income belongs to). It isn't possible while another cycle is still in *Budgeting*: approve that plan, or **discard** it, first. Discarding opens that cycle with no planned transfers. A cycle with no income can still be budgeted, and the rules then run on zero inflow. Stashflow pre-fills expected inflows and recurring payees from the rule set version in effect today.
2. **Close the previous cycle**:
   - Enter balances **once, before initiating any of this budgeting's transfers**, plus any missing key events. **Every active account** needs a balance, or a one-click **unchanged** mark.
   - **Reconcile** (F8). Money still **in transit** from the previous cycle is part of the expected balances.
   - When you accept the reconciliation, the previous cycle becomes **Closed**. It freezes along with its rule version and plan.
   - Transfers that haven't settled yet, and unpaid dated payments (e.g. taxes), simply stay open on the checklist. They're Transfers in their own right, so nothing is copied.
3. **Plan the whole graph upfront**: Stashflow runs the engine once over all accounts, in rule order (F5), and shows the draft **per account** in that order. In the case study (§4) that's the company account, then personal.
4. **Review account by account** (a view only, with no per-account approval). For each account you can:
   - check its allocations, each with its explanation (rule, base, %, rounding, shortfall);
   - **change rules** (publishing a new version, F5) or override amounts or skip rules for this cycle only;
   - **add one-off items** for this cycle: a payment to a payee or a transfer, from an envelope or Unallocated, optionally with a due date;
   - resolve `AskEachCycle` debt choices, the payback source of envelopes set to ask (F11), and how each shortfall is covered (F5);
   Any change **recalculates the whole draft plan** (in rule order).
5. **Reviews**, any time during budgeting: subscriptions (F15), loans/IOUs (F14) and the card statement (F12).
6. **Approve the plan**, as a whole. That creates a **Transfer** for every transfer instruction and dated payment (F7), applies the no-bank-action envelope moves, and makes the plan **immutable**. The Transfers and envelope moves are created by Ledger **asynchronously** (outbox → Service Bus, ADR-0004), usually within seconds: the UI shows *creating transfers…* until Ledger confirms. Then the cycle is **Open**. If Ledger can't execute the plan (e.g. an account was archived in the meantime), the plan shows the reasons and a *Retry*. The same applies to accepting the reconciliation: the draft plan appears once Ledger confirms the reconciliation movements.
7. For the rest of the cycle you record expenses (F4). An expense can **create a transfer** outside the plan (F11), and you can add any extra transfer by hand. New rule versions apply from the next budgeting.

### F7. Transfers: checklist and settlement [MVP]
- **Batching**:
  - Each allocation maps from its source position to its destination position.
  - Each position maps to its account's **transfer endpoint**: the account itself, or its nearest ancestor that is a transfer endpoint.
  - Allocations are grouped by (source endpoint, destination endpoint, currency) and summed.
- An allocation whose source and destination share an endpoint (e.g. *Large expenses* kept on current) needs **no bank action**. It's applied as an EnvelopeMove when the plan is approved.
- Each transfer instruction lists:
  - its envelope breakdown;
  - the **internal moves** needed inside the destination (e.g. a bank's main account → its vaults);
  - a suggested transfer title, e.g. `Stashflow 2026-12: cushion+hobbies`.
- A **Transfer** is its own aggregate. It's created:
  - for every transfer instruction and dated payment when the plan is **approved**;
  - by an **expense** that needs money moved now (F11);
  - **by hand**, as an extra transfer.
  It isn't tied to the cycle's lifetime: a transfer still in transit or a tax payment due later stays open across budgetings. The checklist shows all open Transfers.
- **States**:
  - **Released**: on the checklist. It's shown as **ready**, or as **waiting for funds** when the source's Unallocated doesn't yet hold the amount because the transfer that funds it is still in transit. That's computed from positions, not stored, so it updates the moment the funding transfer settles. You can initiate it anyway.
  - **Initiated**: you sent it in your banking app. The source leg is posted, and the money sits **in transit**. You enter the actual amount if it differs.
  - **Settled**: it arrived and the destination leg is posted. Instant transfers can be marked *initiated and settled* in one step.
  - **Skipped**: not done this cycle. The allocation is dropped and its money stays in the source's Unallocated.
  - **Reverse**: an initiated transfer that the bank rejected, or that was sent by mistake, can be reversed. The in-transit money goes back to the source, and the transfer is *Released* again, so you can skip it or initiate it again. Those are the only state changes backwards; nothing else changes a Transfer's amount once it exists.
  - **In-transit warning**: a dashboard warning for any transfer initiated more than 3 business days ago that hasn't settled.
- If the actual amount differs (FX spread, rounding), the destination gets what actually arrived. The difference stays in, or is taken from, the source account's Unallocated.
- Tax and payee items with a due day are Transfers of kind *Payment*, listed with their due dates. They stay open until marked paid.

### F8. Reconciliation and undefined expenses [MVP]
- For each account: `expected = position at the previous budgeting + recorded movements since (including settled transfers) − money still in transit out of it`, and `diff = snapshot − expected`. Money in transit into the account isn't expected yet.
- The default classification of `diff` depends on the account type:
  - Current, Cash: **Unexplained expense** (category *Undefined*), taken from Unallocated;
  - Credit card: card spending is entered selectively (hobbies, money owed to you), and the rest of the balance change is an **Unexplained expense**. If the previous statement wasn't paid in full by its due day, the growth up to the estimated interest (F12) is proposed as *Interest & fees* instead;
  - the company account: unexplained expense in its own category, *Business – undefined*, which reports keep apart from personal spending;
  - Investment, Crypto in Manual mode: **Valuation** change. A broker or exchange account's value is cash + holdings, and buying instruments is internal to the account (not tracked). An exchange and a hardware wallet are separate accounts, and moving coins between them is a transfer;
  - foreign-currency accounts: the FX effect is split out first, as FxRevaluation.
- You can reattribute part of an unexplained amount to categories or envelopes (e.g. "300 of it was a hobby expense").

### F9. Dashboard and cash flow [MVP]
- **Tiles**: net worth (PLN), liquid cash, total envelope debt, money in transit, this cycle's income, outflow, savings rate, undefined expenses.
- **Total cash flow per cycle**:
  - income (external inflows);
  - outflows by category (incl. taxes, interest and undefined);
  - net saving;
  - movement between asset classes.
  Shown as a table and as bars.
- **Sankey** for a cycle, with two views:
  - **physical**: income sources → accounts → expense categories and other accounts;
  - **envelope**: income → envelopes → spending.
  Nodes link through to their movements.

### F10. Multi-currency
- `Money(amount, currency)` everywhere. Amounts are stored as `decimal(19,4)` and shown rounded to the currency's minor unit.
- Daily FX rates come from the **NBP API** (table A mid rates, `api.nbp.pl`, free, no key). They're fetched on demand and cached per date.
- On days without a table (weekends and holidays), the last published rate is used.
- Every report converts at the rate for the snapshot or movement date. Net worth for a cycle uses the rate on the day its budgeting started.

### F11. Envelope debt and payback
There's **one rule** for expenses charged to an envelope, with no per-expense choice:

1. **The envelope goes into debt.** An expense paid from account A and charged to envelope E reduces E's position at A. E's money usually sits elsewhere, e.g. in its vault, so the position at A goes negative. That's **envelope debt**, and A is the creditor. A must be **the credit card or a current account**. An expense paid from any other account (vault, savings, investment, cash) must be covered by E's money already in that account. Otherwise it's **rejected**, with a hint to split it or charge part to Unallocated.
2. **A payback is scheduled.** Every envelope debt automatically puts a payback on the next budgeting's plan. **Where the money comes from** is set per envelope (`PaybackSource`), and you can override it for one cycle in the account's review (F6 step 4):
   - **New allocation only** (default): the debt stays as it is, which keeps the leveraged position. It's repaid only from E's future allocations, under the rule's debt policy (repay first with cap, or ask each cycle). The money in E's vault is never touched. Use this, for example, when the vault money is invested and withdrawing it has consequences.
   - **Own money first**: E's money held elsewhere pays the debt back (e.g. vault → card), up to what's there. The new allocation covers the rest.
   - **Ask each cycle**: the account's review asks which of the two to use for each indebted envelope.
   - Any debt still not covered stays scheduled for the following budgeting.
3. **Pay back now (optional)**: when an expense puts an envelope into debt and the envelope holds money elsewhere (e.g. its vault), Stashflow offers a **payback transfer now** (vault → paying account). Accepting creates a Transfer outside the plan, and the debt clears when it settles. Declining leaves the debt for the next budgeting's payback rules. Similarly, if the expense takes the paying current account's Unallocated below zero, Stashflow offers a **cover transfer** from an account or envelope you choose (e.g. the cushion).
4. **The paybacks are batched** with the other transfers (F7). For example, several hobby paybacks from Bank B vaults to the card become one transfer, plus internal vault moves.

Proportional splits across several envelopes apply this to each part.

Envelopes never lend to each other. Using the cushion because the current account ran short is a plain Transfer (cushion vault → current). The *Cushion* envelope goes down, and its own rule (e.g. a `TopUpTo`) refills it.

### F12. Credit card account
A credit card is an ordinary account of type `CreditCard` (§3, F1). What sets it apart is the way its balance is read and a few extra attributes:

- **Balance**: 0 when no limit is used, which adds nothing negative to net worth. A used limit is a **negative balance**, counted as a liability. The **unused limit never counts** in net worth or liquid cash.
- **Attributes**: limit, statement day, due day, paid-from account, optional annual interest rate.
- **Statement check** (budgeting reviews, dashboard):
  - the statement balance and its due date;
  - how much of it is **envelope debt** (with scheduled paybacks) and how much is plain spending;
  - any amount **deferred on the card** to cover a shortfall (F5);
  - whether the plan pays the statement in full by the due day ("roll is free"), or leaves part of it unpaid ("will cost interest", with an estimate if the rate is known).
- Each budgeting's plan includes a **statement payment** allocation (paying account → card) for the statement balance due before the next budgeting. A `CoverWithCard` shortfall can reduce it.
- **Interest**: if a statement isn't paid in full by its due day, the next reconciliation proposes the matching part of the card's growth as *Interest & fees* (F8). You can also record interest by hand as an expense in that category.
- Paying the card is a Transfer. It settles envelope debt only through the debt policy, so paying the card doesn't by itself clear envelope debt.

### F13. Investments and portfolio
- Investment and crypto accounts have a valuation mode:
  - **Manual**: you enter the value each cycle, and the difference becomes a Valuation movement;
  - **Holdings**: instruments with quantities, priced from feeds;
  - **Synced**: holdings and prices pulled from the broker.
- Supported integrations, chosen per account or instrument. Which integration each real account uses is configuration in the database, not part of this spec.

  | Integration | Mode | Notes |
  |---|---|---|
  | **IBKR Flex Web Service** | Synced | A saved Activity Flex Query (*Open Positions* + *Cash*), read with a read-only Flex token. The data is end of day, which is enough for monthly budgeting. Called on demand, within the limit of 1 request/s and 10/min per token. The token expires after at most 1 year, so the app warns 30 days before. |
  | **CoinGecko** | Holdings | Crypto prices (Demo key, vs_currency PLN). Quantities are entered by hand, which also covers hardware wallets with no account API. Reading public addresses from block explorers is out of scope. |
  | **Exchange quote source** (to be chosen) | Holdings | End-of-day prices for exchange-listed ETFs and stocks (e.g. XETRA, GPW). Chosen by a spike in phase 8. |
  | **Manual** | Manual | Any broker without an API. For example, XTB shut down its xStation API on 2025-03-14. |

- **Quote-source spike** (phase 8). Candidates, in order of preference:
  1. reuse IBKR Flex `markPrice` for any ISIN that's also held in a synced account, since it costs no extra integration;
  2. free end-of-day sources that list the needed exchanges.
  The spike checks each candidate's coverage, terms of use and stability, then records a fixture. If none is reliable, those accounts stay on manual value.
- Price sources sit behind `IPriceSource`, and holdings sync behind `IHoldingsSource`. Both are cached per day.
- **Portfolio group**: target % per account or asset class, plus a drift threshold.
  - `PortfolioSplit` rules allocate their amount **to the most underweight target first**, i.e. they rebalance with new money only.
  - A **rebalance panel** suggests buy/sell transfers between investment accounts when drift is above the threshold. You can add them as one-off items during budgeting, or as extra Transfers later, but they're never automatic.

### F14. Loans and IOUs
- Lending money to a person is a Transfer from your account to that person's **Receivable** account. Borrowing is a Transfer from their **Payable** account to yours.
- Each loan can have a due date and a note.
- The budgeting review lists non-zero balances with their age and due date. A repayment is a Transfer the other way.
- "Someone owes me for a card charge" is an expense on the card where the "envelope" part is the person's Receivable, i.e. a split with a counterparty.

### F15. Subscriptions
- A subscription is a payee rule (fixed, monthly or yearly) with subscription metadata.
- The budgeting review lists subscriptions whose last use is older than `reviewEveryMonths`. For each one you can mark it **used** or **snooze** it. Both are stored as *SubscriptionUsage*, outside the immutable rule versions. Or you can **cancel** it, which publishes a new rule set version with `activeTo = today` on that rule.
- Reports show the total subscription cost per month and per year.

### F16. Forecast
- **Scenario** assumptions:
  - **income** per inflow source: Fixed, AvgLastN, or set per month;
  - **undefined spend** per account: Fixed or AvgLastN;
  - **annual return %** per investment account or asset class, compounded monthly;
  - **FX**: held at the last rate;
  - **planned one-off expenses** (month, envelope, amount), e.g. "iPhone, 2027-03, Large expenses, 5,500".
  Three scenarios (pessimistic, base, optimistic) are seeded, and you can edit them.
- **Engine**:
  - The forecast replays the **same `PlanEngine`** cycle by cycle, starting from **current positions**. Open Transfers (released or initiated, not yet settled) are assumed to settle.
  - Each simulated budgeting is assumed to happen on the same day of the month as the last real one, and uses the version in effect on that date. Every planned transfer is assumed to settle within the cycle.
- **Output** (information only, it never changes rules):
  - the projected balance per account and per envelope, per cycle, per scenario;
  - answers questions like "how much will the F1 savings account hold in 2027-06?" by reading one account's line at one month.

### F17. Reports
- **Net worth and balances over time**: stacked area by account type or by account, with liabilities shown below zero.
- **Envelope status**: balance and debt per envelope, and allocations vs spending per envelope over time.
- **Forecast**: the projected balance of a chosen account or envelope as a fan (the 3 scenario lines) up to a chosen month.
- **Spending**: by category and by hobby envelope, the trend of undefined expenses, subscription cost, interest and fees.
- **Portfolio**: actual vs target allocation, and drift over time.
- Every chart can be exported as CSV.

### F18. Account sharing
- An account's owner can invite another Stashflow user by email, choosing a **role** and an **ownership %**:
  - **Owner** manages members;
  - **Editor** can enter snapshots and events and target the account in their own rules;
  - **Viewer** can only read.
- Ownership percentages across members add up to 100%.
- What members see:
  - The shared account and its envelopes appear for all members.
  - An envelope can be **joint** (no owner) or **personal** (one member's, still visible to all members).
- Totals:
  - Each user's net worth and reports count **ownership % × the balance** of shared accounts.
  - A household toggle shows them at 100%.
- Rules belong to their author. Each member's budgeting plans only their own rules. Both can target the shared account, e.g. a % of each person's income to joint savings.
- **Snapshots belong to the account**, not to a cycle. Each member's budgeting uses the latest snapshot on or before its start date. Reconciliation of a shared account is done once per snapshot, by any editor, and everyone sees the result.
- When a member is removed, their rules that target the account are disabled and flagged for review.
- The invitee must already have an identity in the shared tenant. Self-service sign-up stays disabled, so the owner creates it by hand.

### F19. iOS app (Swift)
- **Quick expense**: account, amount, category, envelope split (amounts or weights), note. Online only.
- **Balances and envelopes**: read-only list of accounts and envelopes with debts and money in transit, cached for viewing while offline.
- **Transfer checklist**: mark transfers initiated, settled, skipped or reversed, and edit the actual amount. Accept an offered payback or cover transfer after a quick expense. Budgeting itself (reconcile, review, approve) stays on the web.

### F20. Bank balance sync (PSD2)
- **Provider: Enable Banking, restricted mode.**
  - It's free and self-serve, with no contract.
  - Production access is limited to accounts you've linked and whitelisted yourself in Enable Banking's Control Panel.
  - It's meant for personal use, which fits while Stashflow serves only the owner, the same reasoning as Meal Math's Garmin Personal tier.
  - GoCardless Bank Account Data (Nordigen) isn't an option: it hasn't taken new sign-ups since mid-2025.
- **Scope**: **balances only**. They pre-fill the budgeting snapshots (F3), which you still confirm. Transactions aren't imported (granularity decision, §2). Later, a synced balance could also suggest that an in-transit transfer has settled.
- **Consent**: bank consent lasts at most 90–180 days, depending on the bank. Stashflow shows each connection's expiry and a "reconnect" action, and falls back to manual entry when a connection lapses.
- **Credentials**: the Enable Banking application private key goes in Key Vault.
- **Code**: sits behind `IBalanceSource`, with `ManualBalanceSource` (the default) and `EnableBankingBalanceSource`.
- **Starts with a spike**:
  - check coverage and the consent flow for each bank the owner uses. Enable Banking's Poland market covers the major banks, e.g. PKO BP, ING Bank Śląski, Pekao, mBank, Santander and Revolut, with redirect-based SCA through each bank's app. Coverage for banks in other countries is checked in that country's market;
  - check whether savings vaults show up as separate accounts;
  - record a sanitized response as a test fixture.
  If the spike fails for a bank, that bank stays manual.
- **If a second real user is ever onboarded**, restricted mode no longer applies. It would need Enable Banking's contracted (paid) mode, so this isn't planned.

## 6. Out of scope for v1 (candidates for later)

- Transaction import (PSD2 transactions, statement CSV/MT940).
- Full transaction ledger, auto-categorisation.
- A Polish tax engine: ZUS and health contribution tables, annual ryczałt settlement, VAT calendars.
- A formula DSL for rules.
- Monte Carlo forecasting.
- Executing transfers through bank APIs. Stashflow **never moves money**.
- Push notifications, widgets and Live Activities. Reminders such as "card due", "budgeting" or "transfer still in transit after 3 days" can be added later.
- Households as a tenant concept (account-level sharing covers the need).

## 7. Domain model

### 7.1 Tenancy and access
- **Tenant = user**: `UserProfile.Id` is the Entra External ID `oid`.
  - Tenant-owned aggregates (envelopes without an account scope, rule sets, cycles, scenarios, counterparties, categories) carry `OwnerUserId`. EF Core global query filters scope them to the current user.
- **Account-scoped data** (accounts, positions, snapshots, movements, envelopes homed in the account) is reachable when the current user **owns** the account (`Account.OwnerUserId`, Ledger) or has an `AccountMembership` for it (Access module, shares only).
  - The request pipeline loads the user's shared-with-me set (cached per request) once. A global filter applies `OwnerUserId = me OR AccountId IN sharedWithMe`, and writes check the role.
  - Access keeps an ownership registry, fed asynchronously by Ledger (`RegisterAccountOwner`, ADR-0004), for owner-only actions such as inviting.
- The user's identity comes from the token only, never from the request body.
- Integration tests prove both of these:
  - user A can't read or modify user B's unshared data;
  - a viewer can't write to a shared account.

### 7.2 Entities (aggregate roots in bold)

```
── Access ─────────────────────────────────────────────────────────────────────
**UserProfile**      Id (= Entra oid), DisplayName, Email, BaseCurrency = PLN, TimeZone
**AccountMembership** AccountId, UserId, Role(Owner|Editor|Viewer), OwnershipPct
**AccountInvitation** Id, AccountId, Email, Role, OwnershipPct, TokenHash, ExpiresAt, AcceptedAt?
── Ledger ─────────────────────────────────────────────────────────────────────
**Institution**      Id, OwnerUserId, Name
**Account**          Id, InstitutionId?, ParentAccountId?, Name, Type, Currency,
                     IsTransferEndpoint, DisplayGroup?, ValuationMode(Balance|Manual|Holdings|Synced),
                     CounterpartyId? (Receivable/Payable), ArchivedAt?
  CreditCardTerms    Limit, StatementDay, DueDay, PaidFromAccountId, AnnualInterestPct?   (Type = CreditCard only)
**Envelope**         Id, HomeAccountId, OwnerUserId? (null = joint), Name, Kind,
                     IsProtected, IsSystemUnallocated, PaybackSource(AllocationOnly|OwnMoneyFirst|AskEachCycle),
                     Color, ArchivedAt?
**Position**         AccountId, EnvelopeId, Balance (Money, account currency)   ← projection
**Counterparty**     Id, OwnerUserId, Name, Kind(Person|Company|TaxOffice|Merchant|IncomeSource)
**Category**         Id, OwnerUserId, Name, ParentId?, IsSystem (Undefined, Business – undefined,
                     Taxes, Interest & fees, Valuation, FX)
**Cycle**            Id, OwnerUserId, Label (yyyy-MM), Status(Budgeting|Open|Closed), RuleSetVersionId,
                     IsBackfill, BudgetingStartedAt, OpenedAt?, ClosedAt?
**BalanceSnapshot**  Id, AccountId, AsOf, Balance, IsUnchangedMark, EnteredByUserId   (belongs to the account; budgeting picks the latest ≤ its start)
**Movement**         Id, CycleId?, Date, Kind, Description, CategoryId?, CounterpartyId?,
                     Source(Manual|Plan|Reconciliation|Backfill), CreatedByUserId,
                     GrossAmount?, TaxAmount? (inflows), TransferInstructionId?
  MovementLeg        AccountId | InTransit, EnvelopeId, Amount (signed, account currency), AmountBase (PLN),
                     FxRate, PostedAt
**RuleSet**          Id, OwnerUserId, Name
**RuleSetVersion**   Id, RuleSetId, Status(Draft|Published), EffectiveFrom (date), PublishedAt?, Notes
  Rule               Id, RuleKey (stable across versions), Order, Name, Enabled, SourceAccountId, SourceEnvelopeId?,
                     AmountSpec (JSON, typed), DestinationSpec (JSON, typed),
                     Conditions (JSON), MinCap?, MaxCap?, DebtPolicy, ShortfallPolicy, Rounding,
                     Subscription? { ReviewEveryMonths }
**SubscriptionUsage** RuleKey, OwnerUserId, LastUsedOn?, SnoozedUntil?   (review state kept outside immutable versions)
**Plan**             Id, CycleId, RuleSetVersionId, Status(Draft|Approved|Discarded), ComputedAt, ApprovedAt?, InputsHash
  OneOffItem         AccountId, FromEnvelopeId, Kind(Payment|Transfer), PayeeCounterpartyId? | ToAccountId?,
                     ToEnvelopeId?, CategoryId?, Amount, DueDate?, Description
  Allocation         RuleId? | OneOffItemId?, FromAccountId, FromEnvelopeId, ToAccountId?, ToEnvelopeId?,
                     PayeeCounterpartyId?, Amount, Explanation (JSON), Shortfall, Override?
  TransferInstruction FromEndpointId, ToEndpointId, Currency, Amount, AllocationIds[], InternalMoves (JSON), DueDate?
**Transfer**         Id, OwnerUserId, Kind(Transfer|Payment), Origin(Plan|Expense|Manual), PlanId?, TransferInstructionId?,
                     ExpenseMovementId?, FromEndpointId, ToEndpointId | PayeeCounterpartyId, Currency, Amount,
                     EnvelopeBreakdown (JSON), InternalMoves (JSON), DueDate?,
                     Status(Released|Initiated|Settled|Skipped|Paid),   ("waiting for funds" is computed; Paid for Kind = Payment)
                     ActualAmount?, InitiatedAt?, SettledAt?
**PortfolioGroup**   Id, OwnerUserId, Name, DriftThresholdPct
  PortfolioTarget    AccountId | AssetClass, TargetPct
**Instrument**       Id, Symbol, Name, AssetClass, Currency, PriceSource, ExternalId
**Holding**          AccountId, InstrumentId, Quantity, AsOf
**PriceQuote**       InstrumentId, Date, Price, Currency, Source            (cache)
**FxRate**           Currency, Date, MidToPln, Source(NBP)                   (cache)
**BankConnection**   Id, OwnerUserId, InstitutionId, Provider(EnableBanking), SessionRef, ConsentValidUntil,
                     Status, AccountLinks[{ AccountId, ExternalAccountUid }]
**BrokerConnection** Id, OwnerUserId, InstitutionId, Provider(IbkrFlex), QueryId, TokenSecretName (Key Vault),
                     TokenExpiresOn, LastSyncAt, Status, AccountLinks[{ AccountId, ExternalAccountId }]
**PlannedExpense**   Id, OwnerUserId, Month, EnvelopeId, AccountId, Amount, Description   (forecast only)
**Scenario**         Id, OwnerUserId, Name, HorizonMonths, Assumptions (JSON, typed)
```

`AmountSpec`, `DestinationSpec`, `Conditions` and scenario `Assumptions` are stored as JSON columns with a version discriminator and mapped to C# records (a discriminated union per spec type). That lets new rule types arrive without schema migrations. The rule editor and the engine use the same records.

### 7.3 Key invariants and rules
- `Σ positions(account) = account balance`, and `Σ legs(movement) per currency = 0` for internal movements. External movements (Inflow, Expense, Unexplained, Valuation) balance against a system **External** node, so the Sankey and cash flow come straight from the legs.
- **In transit**: an initiated transfer posts its source leg at once, and its destination leg when it settles. In between, the money sits on a system **In-transit** node per user, which is shown on the dashboard and counted in net worth.
- An envelope's total = Σ of its positions. A negative total is **debt**. Its creditors are the accounts holding its negative positions, which can only be a credit card or a current account.
- A non-Unallocated envelope can have a negative position (debt) only on a **credit card** or **current account** (F11). Otherwise the write is rejected.
- Every envelope debt has a scheduled payback until it's cleared, and every plan includes paybacks before new allocations reach the envelope's home account.
- **Rule order**: one global order per rule set version, and each rule runs exactly once per plan, so loops between accounts are valid and the engine always terminates.
- **Plan lifecycle**: a draft plan is recalculated on every change. **One approval** makes it immutable, and Ledger then creates all its Transfers asynchronously (Approved → Executing → Executed, or ExecutionFailed).
- **Module boundaries**: a transaction never spans two modules. Cross-module writes are integration messages through each module's outbox and Azure Service Bus Basic, deduplicated by the receiver's inbox (ADR-0004). Cross-module reads are synchronous queries. At most one plan per user is a draft at a time.
- **Transfer lifecycle**: Released → Initiated → Settled, or Skipped. Reverse goes Initiated → Released. A Transfer's amount never changes after creation (the actual amount is recorded alongside). Transfers aren't owned by a cycle, so they can stay open across budgetings.
- Plan bases come from the ledger (positions + recorded movements + inflows from earlier rules in the order), never from raw snapshots, so nothing is counted twice.
- Closed cycles are immutable. A correction is a new movement in the open cycle, with a reference to the original.
- `Position` is a projection rebuilt from movements, so it can always be recomputed and checked against them in tests.
- Money math rounds only at rule outputs (per the rule's rounding) and at display. FX conversion uses the movement date rate, stored on the leg.

### 7.4 PlanEngine (pure domain service)
```
PlanEngine.Run(OpeningState state, RuleSetVersion rules, CycleInputs inputs, OneOffItem[] oneOffs, PlanOverrides? overrides)
  → PlanResult { Allocations[] (grouped per account in rule order), Shortfalls[], Warnings[], ClosingStateIfExecuted }

TransferBatcher.Batch(PlanResult, AccountGraph) → TransferInstruction[]
Forecaster.Run(OpeningState, RuleSetTimeline, Scenario, PlannedExpenses, horizon)
  → per cycle: PlanEngine.Run(...) + synthetic inflows/undefined spend/returns
```
- There's no I/O. The engine is deterministic and fully unit-tested, including the worked example in §4 as a golden test (amounts, transfers and the waiting-for-funds state).
- While the plan is a draft, every change re-runs `PlanEngine` over the whole graph. Nothing has been released yet, so there's nothing to freeze.
- Loops need no special handling: the engine walks one ordered list once. A golden test covers a loop (personal → savings %, savings → personal drawdown) to pin down that a rule sees only inflows from earlier rules.
- Budgeting and the forecast share one engine, so a forecast is always "what the rules would do".

## 8. Architecture

### 8.1 Overview

```
 React SPA (Static Web App, Free) ─┐
                                   ├─ HTTPS + JWT ──► stashflow-api (Container App, min 0) ──► free-tier SQL DB
 iOS app (SwiftUI) ────────────────┘   (Entra External ID)  │ REST /api/v1               (shared logical server)
                                                            ├─► NBP API (FX, on demand, cached)
                                                            ├─► IBKR Flex Web Service, CoinGecko (phase 8, on demand, cached)
                                                            ├─► Enable Banking (PSD2 balances, phase 5, on demand)
                                                            ├─► Key Vault (Flex token, Enable Banking key, CoinGecko key)
                                                            └─► Service Bus Basic (module queues: outbox → queue → inbox, ADR-0004)
                          stashflow-migrations (Container Apps Job, manual trigger from CI)
                          Application Insights (sampled) → shared Log Analytics
```

Stashflow uses the platform's shared pieces:

- the shared Container Apps environment (`platform` ADR-0004);
- a free-tier database on the shared SQL server (ADR-0005);
- the shared External ID tenant (ADR-0002);
- per-app onboarding (ADR-0007).

It's the same pattern as Tempo and Meal Math. There are **no scheduled jobs in v1**: FX rates, prices, broker positions and bank balances are fetched on demand (when you start budgeting or open a report) and cached, so the database wakes only when you use the app. See ADR-0001.

### 8.2 Components

| Component | Tech | Notes |
|---|---|---|
| `stashflow-api` | .NET 11, ASP.NET Core, EF Core, Azure SQL | Container app, `minReplicas = 0`, image from GHCR. REST only. JWT bearer only. CORS allows only the Static Web App's origin. Data Protection keys aren't persisted: the API uses bearer tokens only, so nothing depends on them (ADR-0001). Connects to SQL with its managed identity. |
| `stashflow-migrations` | .NET 11 console host, own image from GHCR | Container Apps Job, started by CI before each rollout. Migrations run inside Azure, as ADR-0005 requires. |
| Web | React + TypeScript (Vite), MSAL.js, TanStack Query, **Apache ECharts** (Sankey, stacked area, fan) | Static Web Apps Free. The rule editor is a typed form per rule type. Budgeting is a stepper: reconcile, then the draft plan per account, then approve. |
| iOS | Swift / SwiftUI, MSAL for iOS, Swift Charts (balances only) | Three features (F19). URLSession client generated from or checked against OpenAPI. |
| Database | Azure SQL free-tier serverless on the shared server | Auto-pauses after inactivity. The first request after a pause has a resume delay. |
| Messaging | Azure Service Bus **Basic**, own namespace, one queue per receiving module | Transactional outbox + inbox in each module's schema. RBAC only (Data Sender/Receiver for the API identity). A KEDA scale rule wakes the API for waiting messages. Dead-letter alert. See ADR-0004. |
| Secrets | Azure Key Vault + the API's managed identity (Key Vault Secrets User) | Created when the first integration lands: IBKR Flex token, Enable Banking private key, CoinGecko Demo key. Nothing secret in the repo. |

### 8.3 API (REST, `/api/v1`, user from token)

```
GET/POST/PUT/DELETE  /institutions[/{id}]
GET/POST/PUT/DELETE  /accounts[/{id}]                     (DELETE = archive)
GET/POST/DELETE      /accounts/{id}/members[/{userId}]    (owner only)
POST                 /accounts/{id}/invitations           POST /invitations/{token}/accept
GET/POST/PUT/DELETE  /envelopes[/{id}]
GET                  /positions?asOf=                      (incl. in-transit)
GET/POST/PUT/DELETE  /counterparties[/{id}]  /categories[/{id}]
GET                  /cycles  /cycles/{label}
POST                 /cycles                               { label, isBackfill } → starts budgeting
PUT                  /cycles/{label}/snapshots             [{ accountId, balance | unchanged, asOf }]
POST                 /cycles/{label}/snapshots/prefill     → balances from bank and broker connections, for confirmation
POST                 /cycles/{label}/reconcile             → proposed Unexplained/Valuation/FX/Interest movements
POST                 /cycles/{label}/reconcile/accept      → previous cycle Closed
GET/POST/PUT/DELETE  /cycles/{label}/movements[/{id}]      (inflow, expense w/ envelope splits, transfer, valuation, loan)
GET                  /cycles/{label}/plan                  → draft or approved plan, per account, with transfer instructions
GET/POST/PUT/DELETE  /cycles/{label}/plan/one-offs[/{id}]  (draft only)
PUT                  /cycles/{label}/plan/overrides        (draft only)
POST                 /cycles/{label}/plan/approve          → creates Transfers; plan becomes immutable
POST                 /cycles/{label}/plan/discard
GET/POST             /transfers                            (open by default; POST = an extra transfer by hand)
POST                 /transfers/{id}/initiate | /settle | /skip | /reverse   { actualAmount? }
GET/POST             /rulesets  /rulesets/{id}/versions
GET/PUT              /rulesets/{id}/versions/{vid}         (rules array; validation errors returned)
POST                 /rulesets/{id}/versions/{vid}/publish { effectiveFrom }
POST                 /rulesets/{id}/versions/{vid}/dry-run { label } → PlanResult (no persistence)
GET/POST/PUT/DELETE  /portfolio-groups[/{id}]  /instruments[/{id}]  /holdings
GET                  /portfolio-groups/{id}/rebalance      → suggestions
GET/POST/DELETE      /connections/bank[/{id}]              (Enable Banking auth start / callback / disconnect)
GET/POST/DELETE      /connections/broker[/{id}]            (IBKR Flex: query id + token, stored in Key Vault)
GET/POST/PUT/DELETE  /planned-expenses[/{id}]  /scenarios[/{id}]
POST                 /forecast                              { scenarioIds[], horizon } → series
GET                  /reports/cashflow?from=&to=
GET                  /reports/sankey?cycle=&view=physical|envelope
GET                  /reports/net-worth?from=&to=&household=
GET                  /reports/envelopes?from=&to=
GET                  /reports/spending?from=&to=
GET                  /reviews?cycle=                        subscriptions, loans, card statement
POST                 /subscriptions/{ruleId}/used | /cancel | /snooze
```

The API publishes an OpenAPI document. The React and Swift clients are generated from it.

### 8.4 Security and privacy
- Financial data is sensitive. It isn't a GDPR special category, but the app treats it with the same care:
  - Azure SQL encryption at rest (TDE, on by default) and TLS only;
  - no personal data in logs (amounts and names are never logged);
  - App Insights telemetry scrubbing.
- Tenant and access isolation as in §7.1, with an integration test per endpoint.
- Invitations: single-use tokens, stored hashed, valid for 7 days, bound to the invited email (the `email` claim is checked when accepting).
- Least-privilege managed identity: a contained SQL user in Stashflow's database only.

### 8.5 Cost posture
- Compute scales to zero. There's no scheduled job, so the database wakes only on use, which keeps usage far inside the free allowance.
- Static Web Apps Free. NBP, IBKR Flex, CoinGecko Demo (key required) and Enable Banking restricted mode are free.
- Key Vault Standard: charged per operation, which costs next to nothing at a few calls a month.
- Service Bus Basic: $0.05 per million operations, no base fee (Azure Retail Prices, West Europe, 2026-12-06), so about a cent a month at this volume.
- Application Insights with sampling and short retention.

## 9. Repository layout

A modular monolith with one module per bounded context (ADR-0003, `docs/design/contexts/context-map.md`). The full layout, commands → endpoints, data model, infrastructure and test strategy are in `docs/design/solution/solution-plan.md`.

```
stashflow/
  api/src/BuildingBlocks/Stashflow.SharedKernel
  api/src/Modules/{Access,Integrations,Ledger,Investments,Budgeting,Forecasting,Reporting}/
      Stashflow.<Module>.{Domain,Application,Infrastructure,Contracts}
  api/src/Hosts/{Stashflow.Api,Stashflow.Migrations}
  api/tests/   domain unit (golden tests), API integration (Testcontainers), architecture, contract
  web/  ios/  e2e/  infra/main/  .github/workflows/  docs/
```

## 10. Delivery phases

Tracked in Jira project **PA** with the label `stashflow`: one epic per phase.

1. **Foundation**: repo, CI, Terraform, app registration, auth end to end, tenancy and access filters (with the Access module's `AccountMembership` from day one, even before sharing ships).
2. **Ledger** [MVP]: F1, F2, F3, F4, F10 (NBP), in-transit node, backfill.
3. **Rules and budgeting** [MVP]:
   - F5, F6, F7, F8;
   - envelope debt and scheduled paybacks with the debt policy (F11);
   - `PortfolioSplit` using manual values (F13, the split part only).
   The §4 golden test passes.
4. **Dashboard and Sankey** [MVP]: F9. **← MVP ends here.**
5. **Bank sync**: F20. It starts with the Enable Banking coverage spike, and banks that fail it stay manual.
6. **Credit card account**: F12 (statement check, interest).
7. **Forecast**: F16, plus the forecast part of F17.
8. **Investments**: F13, in three parts:
   - IBKR Flex sync;
   - CoinGecko crypto holdings;
   - the exchange quote-source spike, with manual entry as the fallback.
   Plus the rebalance panel and the portfolio parts of F17.
9. **Reviews**: F14, F15.
10. **Reports**: the rest of F17.
11. **Sharing**: F18.
12. **iOS**: F19.

## 11. Platform dependencies (changes outside this repo)

- **Onboarding through `platform` bootstrap** (ADR-0007): add `stashflow` to the `apps` list. This creates the resource group, state container and CI identity. The owner applies it locally.
- **`platform/infra/main`**: create the Stashflow database on the shared SQL server and its users (the API's managed identity, the migration job's identity and the owner). Also add the grants on the Container Apps environment and the Log Analytics workspace (`app_grants.tf`).
- **`platform/workspace.dsl`**: add a `Stashflow` software system with containers (web, iOS, API, migration job, database, Key Vault) and the external systems NBP, CoinGecko, IBKR Flex Web Service and Enable Banking.
- GitHub Variables in `stashflow`: tenant outputs, environment ID and resource group, SQL server FQDN, CI principal.
- The **Apple Developer account** already exists (Tempo), which covers phase 12.
- The request said "`../portfolio` container app". I couldn't find that repo, so this spec assumes the `platform` repo's shared Container Apps environment.

## 12. Open questions

None blocking. Resolved with the owner and folded in above:

- reserve and large expenses top up to a % of the balance;
- taxes build up in "due" envelopes;
- debt creditors are only the card or current account;
- investment integrations: Synced, Holdings or Manual (F13);
- invitees are created by hand;
- the repo is public, with made-up figures and no mapping of the owner's accounts to institutions;
- PSD2 is in scope after the MVP (F20);
- the name is Stashflow;
- the big-picture EventStorming decisions (H1–H15) in `docs/design/eventstorming/big-picture.md`, and on 2026-12-04:
  - the budgeting cycle;
  - single plan approval (reviewed per account), immutable after approval;
  - Transfer as its own aggregate, created at approval or by mid-cycle expenses;
  - transfer settlement and money in transit;
  - the credit card as a plain account;
  - one-off items in the draft plan only.

Settled during implementation and recorded here when done:

1. **Bank coverage**: the F20 spike, for each of the owner's banks.
2. **Exchange quote source**: the phase 8 spike (F13).

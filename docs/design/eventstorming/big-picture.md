# Stashflow: Big-picture EventStorming

**Date**: 2026-12-04
**Status**: approved by the owner (2026-12-06).
**Pipeline stage**: 2 of 7 (`agentic-development/docs/plan.md` §6)
**Input**: `docs/design-spec.md` (2026-12-03), ADR-0001, ADR-0002

> **Format note.** The plan's target format for EventStorming is Miragon `.storm` (§6.2), but spike E2-0 hasn't chosen a format yet. Until it does, this board is Markdown with Mermaid diagrams, which renders in VS Code and on GitHub. It will be converted when ADR D9 is accepted.

## Legend

| Sticky | Colour | Meaning |
|---|---|---|
| 🟧 Domain event | orange | Something that happened, in past tense |
| 🟧⭐ Pivotal event | orange, bold border | Marks a phase change in the timeline |
| 🟨 Actor | yellow | A person who triggers things |
| 🩷 External system | pink | Something outside Stashflow that we call or that drives us |
| 🟪 Policy | lilac | "Whenever X, then Y". Only the ones that shape the big picture |
| 🟥 Hotspot | red | An open question, conflict or risk |

```mermaid
flowchart LR
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000
  classDef policy fill:#d7b8ff,stroke:#6a1b9a,color:#000
  classDef hotspot fill:#ff5c7a,stroke:#8b0000,color:#fff
  E[Domain event]:::event --- P[Pivotal event]:::pivotal --- A[Actor]:::actor --- S[External system]:::system --- PO[Policy]:::policy --- H[Hotspot]:::hotspot
```

## Actors

| Actor | Role |
|---|---|
| **Owner** | Runs budgeting, makes the transfers in banking apps, records expenses, configures rules. Acts in two hats: *sole trader* (company account) and *person* (personal money). |
| **Co-member** | Another Stashflow user invited to a shared account, as editor or viewer. |
| **Client** | Pays the owner's invoices. Not a user; the source of company inflows. |
| **Counterparty (person)** | Someone the owner lends to or borrows from. Not a user. |

## External systems

| System | Direction | Used for |
|---|---|---|
| **Entra External ID** (shared tenant) | inbound auth | Sign-in, identity of members |
| **Banking apps** (manual) | outside, done by hand | Where the owner actually *executes* transfers. Stashflow never moves money. |
| **Enable Banking** (PSD2) | outbound, on demand | Balance prefill |
| **IBKR Flex Web Service** | outbound, on demand | Broker positions and prices |
| **CoinGecko** | outbound, on demand | Crypto prices |
| **Exchange quote source** (to be decided) | outbound, on demand | ETF/stock prices |
| **NBP API** | outbound, on demand | FX mid rates |
| **Tax office / ZUS** | outside | Receives tax payments. Stashflow tracks only the obligation and the payment, not filings. |

## Timeline

The domain has one **recurring heartbeat**, the monthly **cycle**: budgeting starts it, transfers settle over the first days, the cycle stays open for the rest of the month, and the next budgeting ends it. Setup comes before it, and a few lifecycles run beside it. The timeline reads left to right. ⭐ marks pivotal events.

### Phase 0: Setup (once, then occasionally)

```mermaid
flowchart LR
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000

  O((Owner)):::actor
  ENTRA[Entra External ID]:::system
  O --> ENTRA --> e1[User signed in for the first time]:::event

  subgraph REF [Reference data: any time, any order, often created inline]
    e5[Counterparty added]:::event
    e6[Category defined]:::event
  end

  e1 --> REF
  e1 --> e2[Institution added]:::event
  e2 -->|bank / broker accounts| e3[Account opened]:::event
  e1 -.->|cash: no institution| e3
  e5 -->|loans to/from a person| e3
  e3 --> e4[Envelope created]:::event
  e3 --> e7[Opening balance recorded]:::event --> e8[Backfill cycle recorded]:::event
  e2 --> e14[Bank connection established]:::event
  e2 --> e15[Broker connection established]:::event
  e3 & e14 --> e16[Account linked to connection]:::event
  e3 & e15 --> e16
  e3 --> e11[Portfolio targets set]:::event
  e3 & e4 --> e9[Rule set version drafted]:::event --> e10[Rule set version published]:::pivotal
```

Arrows in this phase mean **"needs to exist first"**, not "happens next". Events with no arrow between them are independent.

| Event | Notes |
|---|---|
| User signed in for the first time | Creates the user profile, i.e. the tenant |
| Institution added | A bank, broker or exchange. Accounts are held at it, and bank or broker connections are made with it. |
| Account opened / Account archived | Held at an institution, except cash and loans to or from people. Account type, currency, parent vault, transfer endpoint, display group, card terms. |
| Envelope created / renamed / archived | The system *Unallocated* envelope is created with every account |
| Counterparty added, Category defined | Persons, tax office, clients, merchants. *Undefined* is a system category. |
| Opening balance recorded | The first snapshot of an account; goes into Unallocated, then gets split |
| Backfill cycle recorded | A past cycle entered without running rules |
| Rule set version drafted → **published** ⭐ | A draft can be edited and dry-run. Publishing freezes it as an immutable snapshot, effective from a date (possibly mid-month or in the future). |
| Portfolio targets set | Input to `PortfolioSplit` rules and rebalance suggestions |
| Bank connection established, Broker connection established | Made once per institution (one consent or token). The lifecycle is in Phase 5. |
| Account linked to connection | Maps the external account returned by the connection to a Stashflow account |

### Phase 1: Budgeting, the start of a cycle (the heartbeat)

Sometime after the client's payment arrives, you start budgeting. That closes the previous cycle and computes a draft plan, which you review account by account (the order follows your own rule order, not a fixed chain, and flows may loop). Then you **approve the whole plan once**: that releases all its transfers, and the plan becomes immutable.

```mermaid
flowchart LR
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000
  classDef policy fill:#d7b8ff,stroke:#6a1b9a,color:#000

  C((Client)):::actor --> i1[Income received]:::pivotal
  i1 --> O((Owner)):::actor --> b1[Budgeting started]:::pivotal
  b1 --> pol1[[Whenever budgeting starts, prefill balances from connections]]:::policy
  pol1 --> EB[Enable Banking]:::system & IB[IBKR Flex]:::system & CG[CoinGecko / quotes]:::system
  EB & IB & CG --> b2[Balances prefilled]:::event
  b2 --> b3[Balance snapshot recorded]:::event --> b4[Balances confirmed]:::pivotal
  NBP[NBP API]:::system --> fx[FX rates fetched]:::event --> b5
  b4 --> b5[Reconciliation proposed]:::event
  b5 --> b6[Unexplained expense recognised]:::event & b7[Valuation change recognised]:::event & b8[FX revaluation recognised]:::event & b8i[Card interest recognised]:::event
  b6 --> b9[Unexplained amount reattributed]:::event
  b9 --> b10[Previous cycle closed]:::pivotal
  b10 --> pol2[[Whenever a cycle closes, carry unsettled transfers and unpaid dated items forward]]:::policy
  b10 --> b11[Plan computed for all accounts]:::event
  b11 --> st[["Draft plan, reviewed per account in rule order (a view, loops allowed)"]]:::policy
  st --> a1[Rule set version published]:::event & a2[One-off item added]:::event & a3[Allocation overridden]:::event & a4[Shortfall detected]:::event & a5[Debt repayment decided]:::event
  a4 --> s1[Rule reduced]:::event & s2[Shortfall covered from cushion]:::event & s3[Shortfall covered with card]:::event
  a1 & a2 & a3 --> pol3[[Whenever the draft changes, recalculate the whole plan]]:::policy --> a6[Draft plan recalculated]:::event
  st --> a7[Plan approved]:::pivotal
  a7 --> pol4[[Whenever the plan is approved, create a Transfer per instruction; the plan becomes immutable]]:::policy --> a8[Transfers released]:::event
  a7 --> rv[Subscriptions / loans / card statement reviewed]:::event
  a7 --> b12[Cycle opened]:::pivotal
```

| # | Event | Notes |
|---|---|---|
| 1 | **Income received** ⭐ | Gross, with an optional VAT portion. Your cue to start budgeting, not an automatic trigger. |
| 2 | **Budgeting started** ⭐ | You confirm the cycle label (the month the income belongs to). It uses the rule version in effect today. A cycle with no income can still be budgeted. |
| 3 | Balances prefilled | Only accounts with a live connection. The rest are entered by hand. |
| 4 | Balance snapshot recorded → **Balances confirmed** ⭐ | Entered once, before any of this budgeting's transfers |
| 5 | FX rates fetched, Prices fetched | Cached per date |
| 6 | Reconciliation proposed | `diff = snapshot − expected`, per account. Money in transit is part of the expected balance. |
| 7 | Unexplained expense / Valuation change / FX revaluation / Card interest recognised | The default depends on the account type. Interest only if a statement wasn't paid in full by its due day. |
| 8 | Unexplained amount reattributed | "300 of it was a hobby" |
| 9 | **Previous cycle closed** ⭐ | Frozen with its rule version and plan. Unsettled transfers and unpaid dated items carry over. |
| 10 | Plan computed for all accounts | One engine run over the whole graph: a **draft**, shown per account in rule order |
| 11 | Rule set version published / One-off item added / Allocation overridden | Done while reviewing the draft. Each one recalculates the whole plan, in rule order. |
| 12 | Shortfall detected → Rule reduced / Covered from cushion / Covered with card | By the rule's shortfall policy, overridable in the review |
| 13 | Debt repayment decided | For `AskEachCycle` debt policies and payback sources |
| 14 | Draft plan recalculated | Nothing is released yet, so nothing needs freezing |
| 15 | **Plan approved** ⭐ | One approval for the whole plan. It creates a Transfer for every transfer instruction and dated payment, and the plan becomes immutable. |
| 16 | Subscriptions / loans / card statement reviewed | Any time during budgeting |
| 17 | **Cycle opened** ⭐ | The plan is approved (or discarded) |

### Phase 2: Transfers settle (the first days of the cycle)

```mermaid
flowchart LR
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000
  classDef policy fill:#d7b8ff,stroke:#6a1b9a,color:#000

  r[Transfers released]:::event --> w[Transfer waiting for funds]:::event
  r --> O((Owner)):::actor --> BA[Banking apps · manual]:::system --> t1[Transfer initiated]:::event
  t1 --> it[Money in transit]:::event --> t2[Transfer settled]:::event
  t1 --> t2i[Transfer initiated and settled · instant]:::event
  O --> t3[Transfer skipped]:::event
  t2 --> pol1[[Whenever a transfer settles, release transfers waiting for its funds]]:::policy --> w2[Transfer ready]:::event
  w --> w2
  O --> d1[Dated payment made]:::event --> TAX[Tax office / ZUS]:::system
```

| Event | Notes |
|---|---|
| Transfer waiting for funds | The source doesn't yet hold the money, because the transfer that funds it is still in transit. You can initiate it anyway. |
| Transfer initiated | Sent in a banking app. The source leg is posted, and the money is in transit. The actual amount is entered if it differs. |
| Transfer settled | It arrived and the destination leg is posted. Instant transfers are initiated and settled in one step. |
| Transfer skipped | Not done this cycle. The money stays in the source's Unallocated. |
| Transfer ready | The money it waited for has arrived |
| Dated payment made | VAT, income tax and ZUS paid from their due envelopes on the due day. It can be a few weeks into the cycle, or carried over. |

### Phase 3: Cycle open (the rest of the month, any order)

```mermaid
flowchart LR
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000
  classDef policy fill:#d7b8ff,stroke:#6a1b9a,color:#000

  O((Owner · iOS/web)):::actor --> x1[Expense recorded]:::event
  x1 --> x2[Expense split across envelopes]:::event
  x2 --> x3[Envelope went into debt]:::event
  x3 --> pol1[[Whenever an envelope goes into debt, schedule a payback]]:::policy
  pol1 --> x4[Envelope payback scheduled]:::event
  x3 --> pol3[[Offer a payback or cover transfer now]]:::policy --> x5[Transfer created from expense]:::event
  O --> l1[Money lent]:::event --> l2[Loan repaid]:::event
  O --> l3[Money borrowed]:::event
  O --> t1[Transfer created by hand]:::event
  O --> r1[Rule set version published · applies from next budgeting]:::event
  CARD[Card terms]:::system --> cs[Card statement issued]:::event --> cd[Card payment due]:::event
  O --> s1[Subscription marked used]:::event
  O --> nb[Next budgeting started]:::pivotal
```

| Event | Notes |
|---|---|
| Expense recorded | Paid-from account, category. It's on iOS. |
| Expense split across envelopes | By amount or weight |
| Envelope went into debt | Always, for an expense charged to an envelope: a negative position on the paying card or current account |
| Transfer created from expense | Optional: accept an offered **payback now** (vault → paying account) or **cover** transfer (when the paying account runs short). It's a Transfer outside the immutable plan. |
| Envelope payback scheduled | The next budgeting's plan pays the debt back from the envelope's **payback source**. The default is *new allocation only*, which keeps the leveraged position and leaves the vault untouched. Alternatives are *own money first* (vault → card) or *ask each cycle*. You can override it per cycle. |
| Money lent / borrowed / Loan repaid | Transfers to or from a person's receivable or payable account |
| Transfer created by hand | E.g. "used the cushion": a plain transfer from vault to current, tracked like any other Transfer |
| Rule set version published | The approved plan is immutable, so the version applies from the next budgeting |
| Card statement issued, Card payment due | Derived from the card's attributes (statement day, due day). Not received from the issuer. |
| Subscription marked used | Updates `lastUsedOn` |
| **Next budgeting started** ⭐ | Ends this cycle; the loop continues in Phase 1 |

### Phase 4: Looking ahead

```mermaid
flowchart LR
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000

  pc[Previous cycle closed]:::pivotal --> f1[Forecast run]:::event --> f2[Balances projected]:::event
  pc --> r1[Portfolio drift detected]:::event --> r2[Rebalance suggested]:::event --> r3[Rebalance added as one-off item]:::event
  O((Owner)):::actor --> f4[Planned expense scheduled]:::event
  O --> f6[Scenario defined or adjusted]:::event
  O --> f5[Rule set version published with a future effective date]:::event
  f4 & f6 & f5 --> f1
```

| Event | Notes |
|---|---|
| Scenario defined or adjusted | A named set of forecast assumptions: income per source, undefined spending, investment returns, exchange rates. Pessimistic, base and optimistic are seeded. Forecast only; it never affects budgeting. |
| Planned expense scheduled | A known future one-off expense (month, envelope, amount), for the forecast |
| Forecast run | Per scenario. It replays PlanEngine cycle by cycle. |
| Balances projected | Per account and envelope, per cycle and scenario. Information only. |
| Portfolio drift detected → Rebalance suggested → Rebalance added as one-off item | Never automatic |
| Rule set version published with a future effective date | "ZUS goes up on 2027-01-01" |

### Phase 5: Sharing (beside the timeline)

| Event | Notes |
|---|---|
| Account share invited | Email, role, ownership % |
| Invitation accepted / expired / revoked | The email claim must match |
| Member role changed, Ownership split changed | Must add up to 100% |
| Member removed | Their own rules targeting the account become invalid (H8) |

### Phase 6: Connection lifecycle (beside the timeline)

| Event | Notes |
|---|---|
| Bank connection established / consent expiring / consent expired / reconnected | Consent lasts 90–180 days |
| Broker connection established / token expiring / token expired | The Flex token lasts at most 1 year |
| External source unavailable | Falls back to the last cache or manual entry, never blocks budgeting |

## Pivotal events and phases

```mermaid
flowchart LR
  classDef pivotal fill:#ffb057,stroke:#7a3d00,stroke-width:4px,color:#000
  A[Rule set version published]:::pivotal --> B[Income received]:::pivotal --> C[Budgeting started]:::pivotal --> D[Balances confirmed]:::pivotal --> E[Previous cycle closed]:::pivotal --> F[Plan approved]:::pivotal --> G[Cycle opened]:::pivotal
  G -->|transfers settle, expenses, changes| B
```

## Decisions (resolved hotspots)

All hotspots raised so far were resolved by the owner on 2026-12-04. H1–H15 were answered using the first draft's terms (period, close). H16 renames them to **cycle** and **budgeting**. The answers are now part of the model, so the diagrams no longer show them. This log keeps them for traceability, as the stage's exit criterion requires. New open questions go on the diagrams as hotspot stickies until they're answered.

| # | Question | Why it matters | Resolution (owner, 2026-12-04) |
|---|---|---|---|
| H1 | What can change in a **published** rule version, and when do rule changes apply? | Editing a version that an open close already planned with would silently change the plan, and rules can change mid-month | **Nothing**: a published version is an immutable snapshot. Every change is a new version, effective from a **date** (mid-month allowed). A close uses the version in effect on the day it starts. A plan records its version and is recomputed only when you ask. |
| H2 | Which **period** does a mid-month expense belong to? | The spec has periods as "Open → Closed" during the close, but expenses happen all month | A period is **open from the previous close until its own close**. Mid-month entries go into the open period. |
| H3 | What **starts** the close: income arriving or a calendar date? What if there's no income in a month? | Income varies and dates drift. A month with no income still needs a close (undefined spend, cards). | You start the close by hand. It's labelled by the month the income belongs to. A close with no income runs the rules on zero inflow. |
| H4 | **Dated payments** (taxes) fall after the close | Can a period close with unpaid items? Where are they ticked? | Close is allowed. Dated items carry into the next open period's checklist until marked paid. |
| H5 | Is the snapshot taken **before or after** executing the transfers? | It decides what reconciliation compares | Before (as in the spec). Executed transfers are trusted from the ticks. The next close's reconciliation catches any mismatch. |
| H6 | The **actual amount differs** from the planned one (FX spread, a typo) | Who absorbs the difference? | The actual amount is recorded. The difference stays in the source's Unallocated. |
| H7 | Should "goal at risk" **feed back** into rules? | E.g. auto-raise the F1 allocation | **Withdrawn**: there's no goal entity (owner, 2026-12-04). The forecast only projects balances and never changes rules. |
| H8 | A member leaves a shared account | Their rules still target it | Their rules targeting it are disabled and flagged for review. |
| H9 | Shared account, **different close days** | Whose snapshot wins? | Snapshots belong to the account, not the period. Each user's period uses the latest snapshot on or before its close date. |
| H10 | Card spending: per expense or just **statement balance**? | Hobby attribution needs per-expense entries, while undefined spend can come from the card diff | Both: entered expenses are attributed, and the rest of the card diff is unexplained. |
| H11 | Investment **cash vs holdings** | Money transferred to a broker sits as cash until bought | The broker account balance covers cash + holdings. Buying is internal to the broker and not tracked. |
| H12 | **Crypto route** (exchange → hardware wallet) | Is the exchange an account? | Yes, an account (Crypto type). Exchange → wallet is a transfer. |
| H13 | **Company account** unexplained diff | Is it business spending or something to investigate? | It's unexplained, in a separate *Business – undefined* category. |
| H14 | How is an expense charged to an envelope **funded**? | The per-expense funding choice (use the envelope's money vs leverage) added a decision to every expense | **No choice at expense entry.** The envelope always goes into debt on the paying card or current account, and a payback is scheduled automatically. **Where the payback comes from is the owner's decision**: set per envelope (default *new allocation only*, keeping the leveraged position; or *own money first*; or *ask at each close*), and overridable per close. |
| H15 | What happens when there isn't enough money for all rules (a **shortfall**)? | Omitting expenses isn't always acceptable: taxes and ZUS must be paid | **A shortfall policy per rule**, overridable per close: *reduce* (default), *cover from cushion* (a plain transfer from the cushion vault), *cover with card* (pay less of the statement, or pay by card: a payee paid with the card, or a card → account transfer with a fee warning, never blocked), or *ask*. |
| H16 | What is the **shape of the monthly cycle**? | The first draft put planning and transfers inside the "close" of the old period, but budgeting actually starts the new cycle and transfers take days | **Budgeting starts a cycle**: it closes the previous cycle (balances, reconcile), then plans the new one. The cycle stays open while transfers settle and for the rest of the month. The next budgeting ends it. This refines H2–H5: "period" is now **cycle**, and "close" is now **budgeting**. |
| H17 | Is budgeting **one approval or staged**? (*superseded by H22*) | The owner budgets the company account first, transfers to personal, then does the next account | **Calculated upfront for the whole graph, approved account by account.** The order follows the rule order (H21), not a fixed chain. Any change recalculates the whole plan, and changed approved stages need re-approval. Initiated transfers are frozen. |
| H18 | Transfers **don't settle at once** | Some arrive instantly, others take days, and some accounts depend on money from others | Each transfer goes **Planned → Initiated → Settled** (or Skipped), with money **in transit** tracked. Transfers wait for the transfer that funds them but can be forced. Reconciliation counts money in transit. |
| H19 | Is the credit card a **special entity**? | It has extra behaviour (limit, statement, interest) | **No, just an account** of type `CreditCard` with extra attributes. Zero balance = nothing negative. Used limit = negative balance. The unused limit never counts. An unpaid statement costs interest under *Interest & fees*. |
| H20 | Can **one-off items** be added? (*mid-cycle part superseded by H22*) | Some cycles need an extra payment or transfer | Yes: one-off items per account for the current cycle, during budgeting or later in the cycle (only transfers not yet initiated are affected). |
| H21 | Is the **flow between accounts a fixed chain**, and can it **loop**? | Setups differ: company → personal → savings for the owner, savings → personal for a retiree, income and investments at once for others. Flows can also loop. | **No fixed chain, and loops are valid.** All rules form one ordered list (suggested by following the flows, reorderable). Each rule runs once per budgeting and sees only money from rules earlier in the list, so loops can't recurse. Account stages follow the list. |
| H22 | When are transfers released, and can the plan change afterwards? | Per-account approval, early release and recalculation of approved plans made the model complex | **One approval for the whole plan** (the review stays per account as a view). It releases all transfers as separate **Transfer** aggregates, and the plan becomes **immutable**. Rule changes after approval apply from the next budgeting. Mid-cycle expenses can create Transfers outside the plan. This supersedes the staging parts of H17 and the mid-cycle one-off items of H20. |

## Candidate subdomains

| Subdomain | Type | Contents | Analysis-pattern hypothesis (Fowler) |
|---|---|---|---|
| **Allocation planning** | **Core** | Rule sets and versions, PlanEngine, budgeting (draft plan, one-off items, single approval), Transfers (batching, settlement), debt and shortfall policies | *Posting rules* (rules generate entries), *Proposed vs Implemented action* (allocation → executed transfer), *Temporal property* (effective-dated versions) |
| **Forecasting** | **Core** | Scenarios, planned expenses, forecast replay | *Scenario*, *Plan* |
| **Ledger** | Supporting | Accounts (incl. the credit card as a plain account), envelopes, positions, movements, money in transit, snapshots, reconciliation | *Account*, *Entry*, *Transaction*, *Summary account*, *Snapshot*, *Quantity/Money* |
| **Investments** | Supporting | Holdings, instruments, valuation, portfolio targets, rebalance suggestions | *Portfolio*, *Quantity*, *Measurement* (price) |
| **Obligations and reviews** | Supporting | Loans/IOUs, subscriptions, card statement check | *Accountability* (party owes party), *Contract* (lightweight) |
| **Reporting** | Supporting | Cash flow, Sankey, net worth, spending (read models only) | *Summary account* (balance sheet / income statement) |
| **Sharing and access** | Supporting | Memberships, invitations, roles, ownership % | *Party*, *Accountability* |
| **Market and bank data** | Generic | FX (NBP), prices, PSD2 balances, broker sync. Anti-corruption layer per source | |
| **Identity** | Generic | Entra External ID | |

## Spec coverage (exit criterion: every feature appears as events)

| Feature | Events |
|---|---|
| F1 Accounts | Institution added, Account opened/archived |
| F2 Envelopes | Envelope created/renamed/archived, Envelope move recorded |
| F3 Snapshots | Opening balance recorded, Balance snapshot recorded, Balances confirmed, Backfill cycle recorded |
| F4 Key events | Income received, Expense recorded, Ad-hoc transfer recorded, Valuation recorded |
| F5 Rules | Rule set version drafted/published (mid-cycle or future date), Shortfall detected, Rule reduced, Shortfall covered from cushion/with card |
| F6 Budgeting | Budgeting started … Plan approved … Cycle opened (Phase 1), One-off item added, Draft plan recalculated |
| F7 Transfers | Transfers released, Transfer created from expense or by hand, Transfer waiting for funds/ready/initiated/settled/skipped, Dated payment made (Phase 2) |
| F8 Reconciliation | Reconciliation proposed, Unexplained/Valuation/FX recognised, Unexplained amount reattributed, Previous cycle closed |
| F9 Dashboard | Read models over movements, in-transit and closed cycles (no own events) |
| F10 Multi-currency | FX rates fetched, FX revaluation recognised |
| F11 Envelope debt | Expense split across envelopes, Envelope went into debt, Envelope payback scheduled, Debt repayment decided |
| F12 Credit card account | Card statement issued, Card payment due, Shortfall covered with card, Card statement reviewed, Card interest recognised |
| F13 Investments | Prices fetched, Valuation change recognised, Portfolio targets set, Portfolio drift detected, Rebalance suggested/executed |
| F14 Loans | Money lent/borrowed, Loan repaid, Loans reviewed |
| F15 Subscriptions | Subscription marked used/kept/cancelled/snoozed |
| F16 Forecast | Scenario defined or adjusted, Planned expense scheduled, Forecast run, Balances projected |
| F17 Reports | Read models (no own events) |
| F18 Sharing | Phase 4 |
| F19 iOS | No own events: the same commands as web (Expense recorded, Transfer initiated/settled/skipped) |
| F20 Bank sync | Phase 5, Balances prefilled |

## Next stage

Stage 3 (design-level EventStorming) was **approved by the owner on 2026-12-06** (decisions DH1–DH11) for the four core processes:

1. [`budgeting.md`](budgeting.md): Cycle, Plan (draft, one-offs, single approval, discard), RuleSet, reconciliation
2. [`transfer-settlement.md`](transfer-settlement.md): the Transfer aggregate: release → initiate → in transit → settle, plus skip and reverse
3. [`envelope-debt.md`](envelope-debt.md): expense split, envelope debt, payback through PlanEngine
4. [`forecast.md`](forecast.md): scenarios and planned expenses (the forecast itself is a query)

Design level refined three big-picture items. *Transfer waiting for funds* is computed, not a stored state. *Envelope payback scheduled* is implied by the debt itself. *Forecast run* and *Balances projected* are a query, not events.

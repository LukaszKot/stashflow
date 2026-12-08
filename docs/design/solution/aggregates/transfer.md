# Aggregate Design Canvas: Transfer (Ledger)

*Template: [DDD Crew Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas), CC BY-SA 4.0.*

## 1. Name
**Transfer**. One bank transfer or dated payment the owner has to make, tracked until it's done.

## 2. Description
Created by plan approval, by accepting an expense's transfer offer, or by hand. It records the planned amount, the actual amount, and where the money is: still at the source, in transit, or arrived. It isn't owned by a cycle.

## 3. State transitions

```mermaid
stateDiagram-v2
  [*] --> Released: Create (plan approval · expense offer · manual)
  Released --> Initiated: Initiate
  Initiated --> Settled: Settle
  Released --> Settled: Complete (instant)
  Released --> Skipped: Skip
  Initiated --> Released: Reverse
  Released --> Paid: Mark payment paid (Kind = Payment)
  Settled --> [*]
  Skipped --> [*]
  Paid --> [*]
```

## 4. Enforced invariants
- The planned amount is > 0 and **never changes** after creation.
- Kind *Transfer* has source and destination endpoints. Kind *Payment* has a source envelope and a payee. A payment can only be *Paid*, never initiated or settled.
- Only the transitions above are allowed. Anything else is a 409.
- The actual (sent) amount is set on Initiate. The arrived amount, set on Settle, can differ from it.
- Each transfer can be reversed any number of times, but only from *Initiated*.

## 5. Corrective policies (in-module, same transaction)
- *Initiated* → post the outgoing Movement (source −sent, In-transit +sent).
- *Settled* → post the incoming Movement (In-transit −sent, destination +arrived, difference → External).
- *Reversed* → post the reversal (In-transit −sent, source +sent).
- *Paid* → post the Expense (due envelope → payee).

## 6. Handled commands → created events

| Command (ID) | Event |
|---|---|
| Create transfer (LED-11, LED-P4) | TransferReleased |
| Initiate (LED-12) | TransferInitiated |
| Settle (LED-13) | TransferSettled |
| Complete (LED-14) | TransferInitiated, TransferSettled |
| Skip (LED-15) | TransferSkipped |
| Reverse (LED-16) | TransferReversed |
| Mark payment paid (LED-17) | PaymentMade |

## 7. Throughput
Tiny: tens of transfers a month for one user. Concurrent edits (web and iOS ticking the same transfer) are caught by the row version and returned as a 409.

## 8. Size
One row with no child collections. The envelope breakdown and internal moves are JSON value objects.

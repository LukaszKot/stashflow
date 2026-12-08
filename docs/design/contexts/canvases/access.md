# Bounded Context Canvas: Access

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Decide who can see and change which account, and what share of it they own, so every other module can filter and total correctly.

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Supporting** | Engagement | Custom-built, small |

**Domain roles:** *Gateway* (the identity from Entra), *Enforcer* (access set and roles).

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web) | Invite member, Accept invitation, Change role, Change ownership split, Remove member | Command |
| Every module | `IAccessQueries.GetSharedWithMe`, `GetOwnershipShares` | Query (R2) |
| Ledger | `RegisterAccountOwner` / `UnregisterAccount` (MSG-05) | Integration command on `sbq-access` |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Entra External ID | Token claims | Conformist (R1) |
| Ledger, Forecasting | `UserRegistered` (MSG-06) | Integration event via outbox |
| Budgeting | `MemberRemoved` (MSG-07) | Integration event via outbox |

## Ubiquitous language

**User**, **member**, **role** (owner, editor, viewer), **ownership %**, **invitation**, **access set**, **household view**.

## Business decisions

- Ownership percentages per account add up to 100%.
- Invitations are single-use, stored hashed, valid for 7 days, and bound to the invited email.
- Invitees are created in the shared tenant by hand; there's no self-service sign-up.
- When a member is removed, their rules targeting the account are disabled and flagged. Budgeting reacts to the `MemberRemoved` event (H8).

## Verification metrics

- A cross-tenant integration test for every endpoint: user A can't read or modify user B's unshared data.

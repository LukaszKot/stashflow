# Infrastructure

There's one Terraform config, `main/`. It runs only in GitHub Actions (`.github/workflows/terraform.yml`):
- on pull requests that touch `infra/main/**`: `fmt -check`, `validate` and `plan`;
- on push to `main`: the same, then `apply`.

It's never planned or applied locally against real infrastructure. To check a change locally without touching Azure:

```sh
cd infra/main
terraform init -backend=false
terraform fmt -check -recursive
terraform validate
```

This repo has no bootstrap. `platform`'s bootstrap creates the resource group `rg-stashflow`, the state container and the GitHub Actions OIDC identity (platform ADR-0007, PA-408). The identity has:
- Contributor and User Access Administrator on `rg-stashflow`;
- Storage Blob Data Contributor on its own state container only;
- access to the shared Container Apps environment and Log Analytics workspace (PA-507).

CI signs in with OIDC and has no client secret. The azurerm provider and backend request their own federated token (`ARM_USE_OIDC`), so the workflow has no `azure/login` step.

## GitHub Actions settings

This repo is public, and so are its Actions logs. Identifiers are therefore **Secrets**, which GitHub masks in logs. Plain resource names are **Variables**. Plans aren't posted as PR comments, because comments aren't masked. No values are committed here.

| Name | Kind | Source in `platform` |
|---|---|---|
| `AZURE_CLIENT_ID` | Secret | bootstrap output `apps["stashflow"].github_actions_client_id` |
| `AZURE_TENANT_ID` | Secret | bootstrap output `azure_tenant_id` |
| `AZURE_SUBSCRIPTION_ID` | Secret | bootstrap output `azure_subscription_id` |
| `TFSTATE_STORAGE_ACCOUNT` | Secret | bootstrap output `tfstate_storage_account_name` |
| `CONTAINER_APPS_ENVIRONMENT_ID` | Secret | `infra/main` output `container_apps_environment_id` |
| `LOG_ANALYTICS_WORKSPACE_ID` | Secret | `infra/main` output `log_analytics_workspace_id` |
| `ALERT_EMAIL` | Secret | the `ALERT_EMAIL` GitHub Actions variable |
| `AZURE_RESOURCE_GROUP` | Variable | bootstrap output `apps["stashflow"].resource_group_name` |
| `TFSTATE_RESOURCE_GROUP` | Variable | bootstrap output `tfstate_resource_group_name` |
| `TFSTATE_CONTAINER` | Variable | bootstrap output `apps["stashflow"].tfstate_container_name` |

## Outputs

| Output | What it is |
|---|---|
| `api_fqdn` | The API's public hostname |
| `web_default_host_name` | The web app's default hostname |
| `service_bus_namespace` | The Service Bus namespace's name |
| `api_identity_client_id`, `migrations_identity_client_id` | Client IDs of the two managed identities. Sensitive. `platform` creates the database users from them (PA-409) |

Non-sensitive outputs are in the `Terraform apply` step log of the run on `main`. To read a client ID:

```sh
az identity show -g rg-stashflow -n id-stashflow-api --query clientId -o tsv
az identity show -g rg-stashflow -n id-stashflow-migrations --query clientId -o tsv
```

## Container apps

`container_apps.tf` puts two things into platform's shared environment, in West Europe:
- `ca-stashflow-api`, the API. It scales between 0 and 1 replicas and runs as `id-stashflow-api`.
- `caj-stashflow-migrate`, a manually triggered job that runs the migrations image as `id-stashflow-migrations`. It isn't retried.

Terraform sets only the first image (`:latest`) and then ignores it, so CI can roll out `sha-` tags (PA-415). The images are public GHCR packages, so no registry credentials are needed.

The API gets `Messaging__ServiceBus__FullyQualifiedNamespace`, and `AZURE_CLIENT_ID` so that `DefaultAzureCredential` picks its user-assigned identity.

**Scale rules**
- `http`: 10 concurrent requests. Container Apps drops its default HTTP rule once an app has any other rule, and requests would then no longer wake the API.
- One KEDA `azure-servicebus` rule per queue, authenticated as `id-stashflow-api`. KEDA checks each queue every 30 seconds.

The app depends on the Service Bus role assignments, so its first revision can read the queues. A new role can still take a few minutes to work. If the first apply hangs or fails on the app, re-run it.

## Service Bus

`service_bus.tf` creates one Basic namespace and one queue per receiving module (ADR-0004): `sbq-access`, `sbq-ledger`, `sbq-budgeting` and `sbq-forecasting`.

- **Access.** Keys are off (`local_auth_enabled = false`). `id-stashflow-api` has Azure Service Bus Data Sender and Data Receiver on the namespace. That's enough for the KEDA rules too: Data Receiver includes reading the queue's properties.
- **Message lifetime.** Queues use Basic's default and maximum, 14 days. For a scheduled message it counts from the scheduled time. Expired messages are dead-lettered.
- **Messages keep the API running.** A message wakes the API within about 30 seconds and keeps a replica running until it's completed or dead-lettered.

### Dead-lettered messages

A message is dead-lettered after 10 failed deliveries, or when it expires. To handle one:
1. Give your own account Azure Service Bus Data Receiver and Data Sender on the namespace.
2. In the portal, open the namespace, then **Service Bus Explorer**, pick the queue and open its **Dead-letter** tab. The message's properties hold the reason.
3. Fix the cause and deploy it.
4. Re-send the message from the same tab. Keep its `MessageId`, so the inbox can still skip work that was already done.
5. Remove your role again.

## Data Protection storage

`data_protection.tf` creates a storage account with a private container, `dataprotection`, for the API's ASP.NET Data Protection keys (platform ADR-0004). `id-stashflow-api` has Storage Blob Data Contributor on that container only. The API doesn't use it yet.

## Monitoring

`monitoring.tf` creates `appi-stashflow` on the shared Log Analytics workspace. The API doesn't send telemetry to it yet. The provider setting `disable_generated_rule` stops Azure from adding its own alert rule outside Terraform.

The action group `ag-stashflow` emails `ALERT_EMAIL`. Azure may ask you to confirm the address first.

| Alert | Fires when |
|---|---|
| `alert-stashflow-api-5xx` | the API returned a 5xx response in the last 15 minutes |
| `alert-stashflow-migration-failed` | an execution of `caj-stashflow-migrate` failed |
| `alert-stashflow-dead-lettered` | any queue has dead-lettered messages. It stays on until they're gone |

## Static Web App

`static_web_app.tf` creates `stapp-stashflow` on the Free tier, in West Europe because Static Web Apps isn't available in Poland Central. Deploying to it is PA-415.

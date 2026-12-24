locals {
  container_apps_location = "westeurope"
}

resource "azurerm_user_assigned_identity" "api" {
  name                = "id-stashflow-api"
  resource_group_name = data.azurerm_resource_group.app.name
  location            = data.azurerm_resource_group.app.location
}

resource "azurerm_user_assigned_identity" "migrations" {
  name                = "id-stashflow-migrations"
  resource_group_name = data.azurerm_resource_group.app.name
  location            = data.azurerm_resource_group.app.location
}

resource "azurerm_container_app" "api" {
  name                         = "ca-stashflow-api"
  resource_group_name          = data.azurerm_resource_group.app.name
  container_app_environment_id = var.container_apps_environment_id
  revision_mode                = "Single"
  workload_profile_name        = "Consumption"

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.api.id]
  }

  ingress {
    external_enabled           = true
    target_port                = 8080
    allow_insecure_connections = false

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 0
    max_replicas = 1

    container {
      name   = "api"
      image  = "ghcr.io/lukaszkot/stashflow-api:latest"
      cpu    = 0.25
      memory = "0.5Gi"

      env {
        name  = "AZURE_CLIENT_ID"
        value = azurerm_user_assigned_identity.api.client_id
      }

      env {
        name  = "Messaging__ServiceBus__FullyQualifiedNamespace"
        value = "${azurerm_servicebus_namespace.main.name}.servicebus.windows.net"
      }
    }

    http_scale_rule {
      name                = "http"
      concurrent_requests = "10"
    }

    dynamic "custom_scale_rule" {
      for_each = azurerm_servicebus_queue.module

      content {
        name             = custom_scale_rule.value.name
        custom_rule_type = "azure-servicebus"
        identity_id      = azurerm_user_assigned_identity.api.id
        metadata = {
          namespace = azurerm_servicebus_namespace.main.name
          queueName = custom_scale_rule.value.name
        }
      }
    }
  }

  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }

  depends_on = [azurerm_role_assignment.api_service_bus]
}

resource "azurerm_container_app_job" "migrate" {
  name                         = "caj-stashflow-migrate"
  resource_group_name          = data.azurerm_resource_group.app.name
  location                     = local.container_apps_location
  container_app_environment_id = var.container_apps_environment_id
  workload_profile_name        = "Consumption"
  replica_timeout_in_seconds   = 1800
  replica_retry_limit          = 0

  manual_trigger_config {}

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.migrations.id]
  }

  template {
    container {
      name   = "migrations"
      image  = "ghcr.io/lukaszkot/stashflow-migrations:latest"
      cpu    = 0.25
      memory = "0.5Gi"
    }
  }

  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }
}

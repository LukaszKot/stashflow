resource "azurerm_application_insights" "main" {
  name                = "appi-stashflow"
  resource_group_name = data.azurerm_resource_group.app.name
  location            = data.azurerm_resource_group.app.location
  workspace_id        = var.log_analytics_workspace_id
  application_type    = "web"
  retention_in_days   = 30
}

resource "azurerm_monitor_action_group" "owner" {
  name                = "ag-stashflow"
  resource_group_name = data.azurerm_resource_group.app.name
  short_name          = "stashflow"

  email_receiver {
    name                    = "owner-email"
    email_address           = var.alert_email
    use_common_alert_schema = true
  }
}

resource "azurerm_monitor_metric_alert" "api_5xx" {
  name                = "alert-stashflow-api-5xx"
  resource_group_name = data.azurerm_resource_group.app.name
  scopes              = [azurerm_container_app.api.id]
  description         = "ca-stashflow-api returned a 5xx response in the last 15 minutes."
  severity            = 2
  frequency           = "PT5M"
  window_size         = "PT15M"

  criteria {
    metric_namespace = "Microsoft.App/containerApps"
    metric_name      = "Requests"
    aggregation      = "Total"
    operator         = "GreaterThan"
    threshold        = 0

    dimension {
      name     = "statusCodeCategory"
      operator = "Include"
      values   = ["5xx"]
    }
  }

  action {
    action_group_id = azurerm_monitor_action_group.owner.id
  }
}

resource "azurerm_monitor_metric_alert" "migration_failed" {
  name                = "alert-stashflow-migration-failed"
  resource_group_name = data.azurerm_resource_group.app.name
  scopes              = [azurerm_container_app_job.migrate.id]
  description         = "An execution of caj-stashflow-migrate failed."
  severity            = 1
  frequency           = "PT5M"
  window_size         = "PT15M"

  criteria {
    metric_namespace = "Microsoft.App/jobs"
    metric_name      = "Executions"
    aggregation      = "Total"
    operator         = "GreaterThan"
    threshold        = 0

    dimension {
      name     = "state"
      operator = "Include"
      values   = ["Failed"]
    }
  }

  action {
    action_group_id = azurerm_monitor_action_group.owner.id
  }
}

resource "azurerm_monitor_metric_alert" "dead_lettered" {
  name                = "alert-stashflow-dead-lettered"
  resource_group_name = data.azurerm_resource_group.app.name
  scopes              = [azurerm_servicebus_namespace.main.id]
  description         = "A Stashflow queue has dead-lettered messages. See infra/README.md."
  severity            = 2
  frequency           = "PT5M"
  window_size         = "PT15M"

  criteria {
    metric_namespace = "Microsoft.ServiceBus/namespaces"
    metric_name      = "DeadletteredMessages"
    aggregation      = "Maximum"
    operator         = "GreaterThan"
    threshold        = 0
  }

  action {
    action_group_id = azurerm_monitor_action_group.owner.id
  }
}

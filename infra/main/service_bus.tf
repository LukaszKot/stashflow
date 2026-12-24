resource "azurerm_servicebus_namespace" "main" {
  name                = "sb-stashflow-${random_string.suffix.result}"
  resource_group_name = data.azurerm_resource_group.app.name
  location            = data.azurerm_resource_group.app.location
  sku                 = "Basic"
  local_auth_enabled  = false
  minimum_tls_version = "1.2"
}

resource "azurerm_servicebus_queue" "module" {
  for_each = toset(["access", "ledger", "budgeting", "forecasting"])

  name                                 = "sbq-${each.key}"
  namespace_id                         = azurerm_servicebus_namespace.main.id
  max_delivery_count                   = 10
  dead_lettering_on_message_expiration = true
}

resource "azurerm_role_assignment" "api_service_bus" {
  for_each = toset([
    "Azure Service Bus Data Sender",
    "Azure Service Bus Data Receiver",
  ])

  scope                = azurerm_servicebus_namespace.main.id
  role_definition_name = each.value
  principal_id         = azurerm_user_assigned_identity.api.principal_id
  principal_type       = "ServicePrincipal"
}

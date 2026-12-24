output "api_fqdn" {
  description = "The API's public ingress FQDN."
  value       = azurerm_container_app.api.ingress[0].fqdn
}

output "web_default_host_name" {
  description = "The web app's default hostname on Azure Static Web Apps."
  value       = azurerm_static_web_app.web.default_host_name
}

output "service_bus_namespace" {
  description = "The Service Bus namespace's name."
  value       = azurerm_servicebus_namespace.main.name
}

output "api_identity_client_id" {
  description = "Client ID of id-stashflow-api, for its database user (PA-409)."
  value       = azurerm_user_assigned_identity.api.client_id
  sensitive   = true
}

output "migrations_identity_client_id" {
  description = "Client ID of id-stashflow-migrations, for its database user (PA-409)."
  value       = azurerm_user_assigned_identity.migrations.client_id
  sensitive   = true
}

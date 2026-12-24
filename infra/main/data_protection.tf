resource "azurerm_storage_account" "data_protection" {
  name                            = "ststashflow${random_string.suffix.result}"
  resource_group_name             = data.azurerm_resource_group.app.name
  location                        = data.azurerm_resource_group.app.location
  account_tier                    = "Standard"
  account_kind                    = "StorageV2"
  account_replication_type        = "LRS"
  min_tls_version                 = "TLS1_2"
  https_traffic_only_enabled      = true
  allow_nested_items_to_be_public = false
}

resource "azurerm_storage_container" "data_protection" {
  name                  = "dataprotection"
  storage_account_id    = azurerm_storage_account.data_protection.id
  container_access_type = "private"
}

resource "azurerm_role_assignment" "api_data_protection_blob_contributor" {
  scope                = azurerm_storage_container.data_protection.id
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = azurerm_user_assigned_identity.api.principal_id
  principal_type       = "ServicePrincipal"
}

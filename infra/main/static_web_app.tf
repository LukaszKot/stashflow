resource "azurerm_static_web_app" "web" {
  name                         = "stapp-stashflow"
  resource_group_name          = data.azurerm_resource_group.app.name
  location                     = "westeurope"
  sku_tier                     = "Free"
  sku_size                     = "Free"
  preview_environments_enabled = true

  lifecycle {
    ignore_changes = [repository_branch, repository_url]
  }
}

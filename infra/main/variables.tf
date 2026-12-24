variable "resource_group_name" {
  description = "The app's resource group, created by platform's bootstrap. Set from the AZURE_RESOURCE_GROUP GitHub Actions variable."
  type        = string
}

variable "container_apps_environment_id" {
  description = "The shared Container Apps environment's resource ID, from platform's container_apps_environment_id output. Set from the CONTAINER_APPS_ENVIRONMENT_ID GitHub Actions secret."
  type        = string

  validation {
    condition     = length(var.container_apps_environment_id) > 0
    error_message = "container_apps_environment_id is empty. Set the CONTAINER_APPS_ENVIRONMENT_ID GitHub Actions secret."
  }
}

variable "log_analytics_workspace_id" {
  description = "The shared Log Analytics workspace's resource ID, from platform's log_analytics_workspace_id output. Set from the LOG_ANALYTICS_WORKSPACE_ID GitHub Actions secret."
  type        = string

  validation {
    condition     = length(var.log_analytics_workspace_id) > 0
    error_message = "log_analytics_workspace_id is empty. Set the LOG_ANALYTICS_WORKSPACE_ID GitHub Actions secret."
  }
}

variable "alert_email" {
  description = "Where Stashflow's alerts go. Set from the ALERT_EMAIL GitHub Actions secret."
  type        = string
  sensitive   = true

  validation {
    condition     = length(var.alert_email) > 0
    error_message = "alert_email is empty. Set the ALERT_EMAIL GitHub Actions secret."
  }
}

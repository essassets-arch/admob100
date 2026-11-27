variable "aws_region" {
  type    = string
  default = "ap-south-1"
}

variable "environment" {
  type    = string
  default = "staging"
}

variable "project_name" {
  type    = string
  default = "carrom-clash"
}

variable "api_port" {
  type    = number
  default = 4201
}

variable "ecs_desired_count" {
  type    = number
  default = 2
}

variable "container_image" {
  type        = string
  description = "Immutable ECR image URI pinned by git SHA (never :latest)"
  default     = "REPLACE_WITH_ECR_IMAGE_URI"
}

variable "acm_certificate_arn" {
  type        = string
  description = "Optional ACM certificate ARN for HTTPS :443 listener + :80->:443 redirect"
  default     = ""
}

variable "cors_allowed_origins" {
  type    = string
  default = "https://play.carromclash.app,https://carromclash.app"
}

variable "db_master_username" {
  type    = string
  default = "carrom_admin"
}

variable "alarm_sns_topic_arn" {
  type    = string
  default = ""
}

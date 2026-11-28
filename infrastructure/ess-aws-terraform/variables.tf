variable "aws_region" {
  type    = string
  default = "ap-south-1" # Mumbai — <20ms RTT for Indian & GCC players
}

variable "environment" {
  type    = string
  default = "prod"
}

variable "vpc_cidr" {
  type    = string
  default = "10.20.0.0/16"
}

variable "super_admin_image" {
  type    = string
  default = "ess/ess-super-admin:latest"
}

variable "platform_core_image" {
  type    = string
  default = "ess/ess-platform-core-api:latest"
}

variable "pod_nonogram_image" {
  type    = string
  default = "ess/nonogram-aws-api:latest"
}

variable "pod_carrom_image" {
  type    = string
  default = "ess/carrom-aws-api:latest"
}

variable "acm_certificate_arn" {
  type    = string
  default = ""
}

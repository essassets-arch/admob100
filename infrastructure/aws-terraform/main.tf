terraform {
  required_version = ">= 1.8.0"
  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 5.80"
    }
  }
}

provider "aws" {
  region = var.aws_region
  default_tags {
    tags = {
      Project     = "InkClash"
      AppId       = "001"
      Company     = "EmperorSmartSolutions"
      Environment = var.environment
      ManagedBy   = "Terraform"
    }
  }
}

variable "aws_region" {
  description = "Primary AWS region (Option A default: ap-south-1; clone module for us-east-1 / eu-central-1 multi-region scale)"
  type        = string
  default     = "ap-south-1"
}

variable "environment" {
  description = "Deployment stage (staging | prod)"
  type        = string
  default     = "prod"
}

variable "project_slug" {
  type    = string
  default = "inkclash"
}

variable "api_image_uri" {
  description = "ECR image URI for services/nonogram-aws-api"
  type        = string
  default     = "public.ecr.aws/docker/library/node:22-alpine"
}

variable "desired_task_count" {
  type    = number
  default = 2
}

variable "max_task_count" {
  type    = number
  default = 20
}

variable "db_master_username" {
  type    = string
  default = "inkclash_admin"
}

variable "alarm_email" {
  description = "Ops alert email for CloudWatch alarms"
  type        = string
  default     = "ops@emperorsmartsolutions.com"
}

variable "acm_certificate_arn" {
  description = "ACM TLS certificate ARN for HTTPS/WSS :443 listener (required for production custom domain)"
  type        = string
  default     = ""
}

variable "cors_allowed_origins" {
  description = "Comma-separated HTTPS origins allowed by Fastify CORS"
  type        = string
  default     = "https://play.inkclash.app"
}

output "alb_dns_name" {
  value       = aws_lb.api_alb.dns_name
  description = "HTTPS/WSS API & Live Duel Gateway Load Balancer endpoint"
}

output "addressables_cdn_domain" {
  value       = aws_cloudfront_distribution.liveops_cdn.domain_name
  description = "Global CloudFront CDN domain for Unity Addressables OTA bundles"
}

output "aurora_writer_endpoint" {
  value       = aws_rds_cluster.aurora_pg.endpoint
  description = "Aurora PostgreSQL Multi-AZ writer endpoint"
}

output "valkey_primary_endpoint" {
  value       = aws_elasticache_replication_group.valkey.primary_endpoint_address
  description = "ElastiCache Valkey/Redis primary endpoint for matchmaking & leaderboards"
}

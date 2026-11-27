output "alb_dns_name" {
  value = aws_lb.api.dns_name
}

output "ecr_repository_url" {
  value = aws_ecr_repository.api.repository_url
}

output "aurora_cluster_endpoint" {
  value = aws_rds_cluster.aurora.endpoint
}

output "valkey_primary_endpoint" {
  value = aws_elasticache_replication_group.valkey.primary_endpoint_address
}

output "liveops_cloudfront_domain" {
  value = aws_cloudfront_distribution.liveops.domain_name
}

output "secrets_manager_arn" {
  value = aws_secretsmanager_secret.app_secrets.arn
}

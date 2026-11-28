output "alb_dns_name" {
  value = aws_lb.main.dns_name
}

output "aurora_endpoint" {
  value = aws_rds_cluster.aurora_pg.endpoint
}

output "valkey_primary_endpoint" {
  value = aws_elasticache_replication_group.valkey.primary_endpoint_address
}

output "assets_s3_bucket" {
  value = aws_s3_bucket.game_assets.bucket
}

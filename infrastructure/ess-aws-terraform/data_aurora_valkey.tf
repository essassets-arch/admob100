# Multi-AZ Aurora PostgreSQL (logical schema isolation per game pod + platform_core) & ElastiCache Valkey
resource "aws_db_subnet_group" "aurora" {
  name       = "ess-${var.environment}-aurora-subnets"
  subnet_ids = aws_subnet.private[*].id
}

resource "aws_rds_cluster" "aurora_pg" {
  cluster_identifier              = "ess-${var.environment}-aurora-pg"
  engine                          = "aurora-postgresql"
  engine_mode                     = "provisioned"
  engine_version                  = "16.4"
  database_name                   = "ess_platform"
  master_username                 = "ess_admin"
  manage_master_user_password     = true # Stored strictly in AWS Secrets Manager
  storage_encrypted               = true
  backup_retention_period         = 14
  deletion_protection             = var.environment == "prod"
  skip_final_snapshot             = var.environment != "prod"
  final_snapshot_identifier       = var.environment == "prod" ? "ess-${var.environment}-final-snap" : null
  db_subnet_group_name            = aws_db_subnet_group.aurora.name
  serverlessv2_scaling_configuration {
    min_capacity = 0.5
    max_capacity = 16.0
  }
}

resource "aws_rds_cluster_instance" "aurora_writer" {
  identifier         = "ess-${var.environment}-aurora-writer"
  cluster_identifier = aws_rds_cluster.aurora_pg.id
  instance_class     = "db.serverless"
  engine             = aws_rds_cluster.aurora_pg.engine
  engine_version     = aws_rds_cluster.aurora_pg.engine_version
}

resource "aws_elasticache_subnet_group" "valkey" {
  name       = "ess-${var.environment}-valkey-subnets"
  subnet_ids = aws_subnet.private[*].id
}

resource "aws_elasticache_replication_group" "valkey" {
  replication_group_id       = "ess-${var.environment}-valkey"
  description                = "ESS Multi-Game Valkey Cluster (game:{gameId}:* keyspaces & sliding-window rate limits)"
  engine                     = "valkey"
  engine_version             = "7.2"
  node_type                  = "cache.t4g.small"
  num_cache_clusters         = 2
  automatic_failover_enabled = true
  at_rest_encryption_enabled = true
  transit_encryption_enabled = true
  subnet_group_name          = aws_elasticache_subnet_group.valkey.name
}

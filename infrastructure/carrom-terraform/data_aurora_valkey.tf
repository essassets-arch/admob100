resource "aws_kms_key" "data" {
  description             = "KMS key for Carrom Clash Aurora PostgreSQL & Valkey encryption"
  enable_key_rotation     = true
  deletion_window_in_days = 14
}

resource "aws_db_subnet_group" "aurora" {
  name       = "${var.project_name}-${var.environment}-aurora-subnets"
  subnet_ids = aws_subnet.private_data[*].id
}

resource "aws_rds_cluster" "aurora" {
  cluster_identifier              = "${var.project_name}-${var.environment}-aurora"
  engine                          = "aurora-postgresql"
  engine_mode                     = "provisioned"
  engine_version                  = "16.4"
  database_name                   = "carrom_clash"
  master_username                 = var.db_master_username
  manage_master_user_password     = true
  db_subnet_group_name            = aws_db_subnet_group.aurora.name
  vpc_security_group_ids          = [aws_security_group.data.id]
  storage_encrypted               = true
  kms_key_id                      = aws_kms_key.data.arn
  backup_retention_period         = 14
  deletion_protection             = var.environment == "production"
  skip_final_snapshot             = var.environment != "production"
  final_snapshot_identifier       = "${var.project_name}-${var.environment}-final"
  enabled_cloudwatch_logs_exports = ["postgresql"]

  serverlessv2_scaling_configuration {
    min_capacity = 0.5
    max_capacity = 8.0
  }
}

resource "aws_rds_cluster_instance" "aurora_nodes" {
  count              = 2
  identifier         = "${var.project_name}-${var.environment}-aurora-${count.index}"
  cluster_identifier = aws_rds_cluster.aurora.id
  instance_class     = "db.serverless"
  engine             = aws_rds_cluster.aurora.engine
  engine_version     = aws_rds_cluster.aurora.engine_version
}

resource "aws_elasticache_subnet_group" "valkey" {
  name       = "${var.project_name}-${var.environment}-valkey-subnets"
  subnet_ids = aws_subnet.private_data[*].id
}

resource "aws_elasticache_replication_group" "valkey" {
  replication_group_id       = "${var.project_name}-${var.environment}-valkey"
  description                = "Carrom Clash ElastiCache Valkey ZSET leaderboards & matchmaking"
  engine                     = "valkey"
  engine_version             = "7.2"
  node_type                  = "cache.t4g.small"
  num_cache_clusters         = 2
  automatic_failover_enabled = true
  multi_az_enabled           = true
  subnet_group_name          = aws_elasticache_subnet_group.valkey.name
  security_group_ids         = [aws_security_group.data.id]
  at_rest_encryption_enabled = true
  transit_encryption_enabled = true
  kms_key_id                 = aws_kms_key.data.arn
}

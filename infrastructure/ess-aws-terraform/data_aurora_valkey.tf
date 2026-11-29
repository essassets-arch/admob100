# Multi-AZ Aurora PostgreSQL (logical schema isolation per game pod + platform_core) & ElastiCache Valkey
resource "aws_security_group" "data_tier" {
  name        = "ess-${var.environment}-data-tier-sg"
  description = "Allow PostgreSQL (5432) and Valkey (6379) strictly from ESS ECS Fargate tasks"
  vpc_id      = aws_vpc.ess.id

  ingress {
    from_port       = 5432
    to_port         = 5432
    protocol        = "tcp"
    security_groups = [aws_security_group.ecs_tasks.id]
  }
  ingress {
    from_port       = 6379
    to_port         = 6379
    protocol        = "tcp"
    security_groups = [aws_security_group.ecs_tasks.id]
  }
  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }
}

resource "aws_db_subnet_group" "aurora" {
  name       = "ess-${var.environment}-aurora-subnets"
  subnet_ids = aws_subnet.private[*].id
}

resource "random_password" "aurora_master" {
  length  = 28
  special = false
}

resource "aws_rds_cluster" "aurora_pg" {
  cluster_identifier              = "ess-${var.environment}-aurora-pg"
  engine                          = "aurora-postgresql"
  engine_mode                     = "provisioned"
  engine_version                  = "16.4"
  database_name                   = "ess_platform"
  master_username                 = "ess_admin"
  master_password                 = random_password.aurora_master.result
  storage_encrypted               = true
  backup_retention_period         = 14
  deletion_protection             = var.deployment_tier == "ha"
  skip_final_snapshot             = var.deployment_tier != "ha"
  final_snapshot_identifier       = var.deployment_tier == "ha" ? "ess-${var.environment}-final-snap" : null
  db_subnet_group_name            = aws_db_subnet_group.aurora.name
  vpc_security_group_ids          = [aws_security_group.data_tier.id]
  serverlessv2_scaling_configuration {
    min_capacity = 0.5
    max_capacity = var.deployment_tier == "ha" ? 16.0 : 4.0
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
  node_type                  = var.deployment_tier == "ha" ? "cache.t4g.small" : "cache.t4g.micro"
  num_cache_clusters         = var.deployment_tier == "ha" ? 2 : 1
  automatic_failover_enabled = var.deployment_tier == "ha"
  at_rest_encryption_enabled = true
  transit_encryption_enabled = true
  subnet_group_name          = aws_elasticache_subnet_group.valkey.name
  security_group_ids         = [aws_security_group.data_tier.id]
}

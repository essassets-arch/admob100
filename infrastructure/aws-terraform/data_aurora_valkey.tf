resource "aws_security_group" "data_sg" {
  name        = "${var.project_slug}-${var.environment}-data-sg"
  description = "Least-privilege ingress from ECS tasks only to Aurora PostgreSQL & Valkey"
  vpc_id      = aws_vpc.main.id

  ingress {
    from_port       = 5432
    to_port         = 5432
    protocol        = "tcp"
    security_groups = [aws_security_group.ecs_sg.id]
  }
  ingress {
    from_port       = 6379
    to_port         = 6379
    protocol        = "tcp"
    security_groups = [aws_security_group.ecs_sg.id]
  }
  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }
}

resource "aws_db_subnet_group" "aurora" {
  name       = "${var.project_slug}-${var.environment}-aurora-subnets"
  subnet_ids = aws_subnet.private[*].id
}

resource "aws_rds_cluster" "aurora_pg" {
  cluster_identifier                  = "${var.project_slug}-${var.environment}-aurora-pg"
  engine                              = "aurora-postgresql"
  engine_mode                         = "provisioned"
  engine_version                      = "16.6"
  database_name                       = "inkclash"
  master_username                     = var.db_master_username
  manage_master_user_password         = true # Stored & rotated automatically in AWS Secrets Manager
  db_subnet_group_name                = aws_db_subnet_group.aurora.name
  vpc_security_group_ids              = [aws_security_group.data_sg.id]
  storage_encrypted                   = true
  backup_retention_period             = 14
  deletion_protection                 = true
  skip_final_snapshot                 = false
  final_snapshot_identifier           = "${var.project_slug}-${var.environment}-final-snap"
  iam_database_authentication_enabled = true

  serverlessv2_scaling_configuration {
    min_capacity = 0.5
    max_capacity = 16.0
  }
}

resource "aws_rds_cluster_instance" "aurora_instances" {
  count                = 2 # Multi-AZ HA (Writer + Reader failover)
  identifier           = "${var.project_slug}-${var.environment}-pg-${count.index}"
  cluster_identifier   = aws_rds_cluster.aurora_pg.id
  instance_class       = "db.serverless"
  engine               = aws_rds_cluster.aurora_pg.engine
  engine_version       = aws_rds_cluster.aurora_pg.engine_version
  publicly_accessible  = false
  performance_insights_enabled = true
}

resource "aws_elasticache_subnet_group" "valkey" {
  name       = "${var.project_slug}-${var.environment}-valkey-subnets"
  subnet_ids = aws_subnet.private[*].id
}

resource "aws_elasticache_replication_group" "valkey" {
  replication_group_id       = "${var.project_slug}-${var.environment}-valkey"
  description                = "InkClash ELO Matchmaking, Global ZSET Leaderboards & Distributed Rate Limits"
  engine                     = "valkey"
  engine_version             = "8.0"
  node_type                  = "cache.r7g.large"
  num_cache_clusters         = 2
  automatic_failover_enabled = true
  multi_az_enabled           = true
  at_rest_encryption_enabled = true
  transit_encryption_enabled = true
  subnet_group_name          = aws_elasticache_subnet_group.valkey.name
  security_group_ids         = [aws_security_group.data_sg.id]
}

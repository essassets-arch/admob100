# Shared ECS Cluster hosting ONE Master Super Admin + ONE Platform Core + Isolated Per-Game Real-Time Pods
resource "aws_ecs_cluster" "ess" {
  name = "ess-${var.environment}-cluster"
  setting {
    name  = "containerInsights"
    value = var.deployment_tier == "ha" ? "enabled" : "disabled"
  }
}

resource "aws_security_group" "alb" {
  name        = "ess-${var.environment}-alb-sg"
  description = "Public HTTPS/HTTP ingress for ESS Application Load Balancer"
  vpc_id      = aws_vpc.ess.id
  ingress {
    from_port   = 80
    to_port     = 80
    protocol    = "tcp"
    cidr_blocks = ["0.0.0.0/0"]
  }
  ingress {
    from_port   = 443
    to_port     = 443
    protocol    = "tcp"
    cidr_blocks = ["0.0.0.0/0"]
  }
  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }
}

resource "aws_security_group" "ecs_tasks" {
  name        = "ess-${var.environment}-ecs-tasks-sg"
  description = "ECS Fargate tasks accept traffic STRICTLY from the ALB (zero direct internet ingress!)"
  vpc_id      = aws_vpc.ess.id

  ingress {
    from_port       = 3300
    to_port         = 4300
    protocol        = "tcp"
    security_groups = [aws_security_group.alb.id]
  }
  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }
}

resource "aws_lb" "main" {
  name               = "ess-${var.environment}-alb"
  internal           = false
  load_balancer_type = "application"
  security_groups    = [aws_security_group.alb.id]
  subnets            = aws_subnet.public[*].id
  idle_timeout       = 300 # Long-lived WebSocket room support
}

# Separate Target Groups -> Viral traffic on Carrom NEVER impacts Nonogram or Platform Core!
locals {
  ecs_services = {
    super_admin   = { port = 3300, image = var.super_admin_image, health = "/" }
    platform_core = { port = 4250, image = var.platform_core_image, health = "/health" }
    pod_carrom    = { port = 4201, image = var.pod_carrom_image, health = "/health" }
  }
}

resource "aws_lb_target_group" "services" {
  for_each    = local.ecs_services
  name        = "ess-${var.environment}-${replace(each.key, "_", "-")}"
  port        = each.value.port
  protocol    = "HTTP"
  target_type = "ip"
  vpc_id      = aws_vpc.ess.id
  health_check {
    path                = each.value.health
    healthy_threshold   = 2
    unhealthy_threshold = 3
    interval            = 20
  }
}

resource "aws_cloudwatch_log_group" "services" {
  for_each          = local.ecs_services
  name              = "/ecs/ess-${var.environment}/${each.key}"
  retention_in_days = 14
}

# Cryptographically random runtime secrets stored strictly in AWS Secrets Manager (zero weak defaults!)
resource "random_password" "jwt_access" {
  length  = 48
  special = false
}

resource "random_password" "jwt_refresh" {
  length  = 48
  special = false
}

resource "random_password" "admin_jwt" {
  length  = 48
  special = false
}

resource "random_password" "carrom_jwt" {
  length  = 48
  special = false
}

resource "random_password" "internal_hmac" {
  length  = 40
  special = false
}

resource "random_password" "super_admin_pass" {
  length           = 20
  special          = true
  override_special = "!@#%^*_-+"
}

resource "aws_secretsmanager_secret" "platform_secrets" {
  name                    = "ess/${var.environment}/platform-core/runtime-secrets"
  recovery_window_in_days = 7
}

resource "aws_secretsmanager_secret_version" "platform_secrets_initial" {
  secret_id = aws_secretsmanager_secret.platform_secrets.id
  secret_string = jsonencode({
    JWT_SECRET               = random_password.carrom_jwt.result
    JWT_ACCESS_SECRET        = random_password.jwt_access.result
    JWT_REFRESH_SECRET       = random_password.jwt_refresh.result
    ADMIN_JWT_SECRET         = random_password.admin_jwt.result
    ESS_INTERNAL_SERVICE_KEY = random_password.internal_hmac.result
    ADMIN_SUPER_EMAIL        = "founder@${var.root_domain}"
    ADMIN_SUPER_PASSWORD     = random_password.super_admin_pass.result
    DATABASE_URL             = "postgresql://ess_admin:${random_password.aurora_master.result}@${aws_rds_cluster.aurora_pg.endpoint}:5432/ess_platform?sslmode=require"
    REDIS_URL                = "rediss://${aws_elasticache_replication_group.valkey.primary_endpoint_address}:6379"
  })
  lifecycle {
    ignore_changes = [secret_string]
  }
}

resource "aws_iam_role" "ecs_exec" {
  name = "ess-${var.environment}-ecs-exec-role"
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Action    = "sts:AssumeRole"
      Effect    = "Allow"
      Principal = { Service = "ecs-tasks.amazonaws.com" }
    }]
  })
}

resource "aws_iam_role_policy_attachment" "ecs_exec_policy" {
  role       = aws_iam_role.ecs_exec.name
  policy_arn = "arn:aws:iam::aws:policy/service-role/AmazonECSTaskExecutionRolePolicy"
}

resource "aws_iam_role_policy" "ecs_secrets_read" {
  name = "ess-${var.environment}-ecs-secrets-read"
  role = aws_iam_role.ecs_exec.id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect   = "Allow"
      Action   = ["secretsmanager:GetSecretValue"]
      Resource = [aws_secretsmanager_secret.platform_secrets.arn]
    }]
  })
}

resource "aws_ecs_task_definition" "services" {
  for_each                 = local.ecs_services
  family                   = "ess-${var.environment}-${each.key}"
  network_mode             = "awsvpc"
  requires_compatibilities = ["FARGATE"]
  cpu                      = var.deployment_tier == "ha" ? "512" : "256"
  memory                   = var.deployment_tier == "ha" ? "1024" : "512"
  execution_role_arn       = aws_iam_role.ecs_exec.arn

  container_definitions = jsonencode([{
    name                   = each.key
    image                  = each.value.image
    essential              = true
    readonlyRootFilesystem = false
    portMappings           = [{ containerPort = each.value.port, protocol = "tcp" }]
    environment = [
      { name = "NODE_ENV", value = "production" },
      { name = "HOST", value = "0.0.0.0" },
      { name = "PORT", value = tostring(each.value.port) },
      { name = "CORS_ALLOWED_ORIGINS", value = "https://admin.${var.root_domain},https://carrom.${var.root_domain},https://${var.root_domain}" },
      { name = "PLATFORM_CORE_URL", value = "https://api.${var.root_domain}" }
    ]
    secrets = each.key == "super_admin" ? [] : [
      { name = "JWT_SECRET", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:JWT_SECRET::" },
      { name = "JWT_ACCESS_SECRET", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:JWT_ACCESS_SECRET::" },
      { name = "JWT_REFRESH_SECRET", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:JWT_REFRESH_SECRET::" },
      { name = "ADMIN_JWT_SECRET", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:ADMIN_JWT_SECRET::" },
      { name = "ESS_INTERNAL_SERVICE_KEY", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:ESS_INTERNAL_SERVICE_KEY::" },
      { name = "ADMIN_SUPER_EMAIL", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:ADMIN_SUPER_EMAIL::" },
      { name = "ADMIN_SUPER_PASSWORD", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:ADMIN_SUPER_PASSWORD::" },
      { name = "DATABASE_URL", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:DATABASE_URL::" },
      { name = "REDIS_URL", valueFrom = "${aws_secretsmanager_secret.platform_secrets.arn}:REDIS_URL::" }
    ]
    logConfiguration = {
      logDriver = "awslogs"
      options = {
        "awslogs-group"         = aws_cloudwatch_log_group.services[each.key].name
        "awslogs-region"        = var.aws_region
        "awslogs-stream-prefix" = each.key
      }
    }
  }])
}

resource "aws_ecs_service" "services" {
  for_each        = local.ecs_services
  name            = "ess-${var.environment}-${each.key}"
  cluster         = aws_ecs_cluster.ess.id
  task_definition = aws_ecs_task_definition.services[each.key].arn
  desired_count   = var.deployment_tier == "ha" ? 2 : 1
  launch_type     = "FARGATE"

  deployment_circuit_breaker {
    enable   = true
    rollback = true
  }

  network_configuration {
    # Launch tier uses public subnets + ALB-only SG (saves ~$35/mo NAT Gateway while blocking direct internet ingress!)
    subnets          = aws_subnet.public[*].id
    security_groups  = [aws_security_group.ecs_tasks.id]
    assign_public_ip = true
  }

  load_balancer {
    target_group_arn = aws_lb_target_group.services[each.key].arn
    container_name   = each.key
    container_port   = each.value.port
  }
}

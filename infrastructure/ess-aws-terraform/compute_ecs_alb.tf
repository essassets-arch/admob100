# Shared ECS Cluster hosting ONE Master Super Admin + ONE Platform Core + Isolated Per-Game Real-Time Pods
resource "aws_ecs_cluster" "ess" {
  name = "ess-${var.environment}-cluster"
  setting {
    name  = "containerInsights"
    value = "enabled"
  }
}

resource "aws_security_group" "alb" {
  name   = "ess-${var.environment}-alb-sg"
  vpc_id = aws_vpc.ess.id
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
    pod_nonogram  = { port = 4200, image = var.pod_nonogram_image, health = "/health" }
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

resource "aws_secretsmanager_secret" "platform_secrets" {
  name = "ess/${var.environment}/platform-core/runtime-secrets"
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

resource "aws_ecs_task_definition" "services" {
  for_each                 = local.ecs_services
  family                   = "ess-${var.environment}-${each.key}"
  network_mode             = "awsvpc"
  requires_compatibilities = ["FARGATE"]
  cpu                      = "512"
  memory                   = "1024"
  execution_role_arn       = aws_iam_role.ecs_exec.arn

  container_definitions = jsonencode([{
    name      = each.key
    image     = each.value.image
    essential = true
    readonlyRootFilesystem = false
    portMappings = [{ containerPort = each.value.port, protocol = "tcp" }]
    environment  = [{ name = "NODE_ENV", value = var.environment }, { name = "PORT", value = tostring(each.value.port) }]
    secrets = [{
      name      = "ESS_RUNTIME_SECRETS_JSON"
      valueFrom = aws_secretsmanager_secret.platform_secrets.arn
    }]
  }])
}

resource "aws_ecs_service" "services" {
  for_each        = local.ecs_services
  name            = "ess-${var.environment}-${each.key}"
  cluster         = aws_ecs_cluster.ess.id
  task_definition = aws_ecs_task_definition.services[each.key].arn
  desired_count   = var.environment == "prod" ? 2 : 1
  launch_type     = "FARGATE"

  deployment_circuit_breaker {
    enable   = true
    rollback = true
  }

  network_configuration {
    subnets          = aws_subnet.private[*].id
    security_groups  = [aws_security_group.alb.id]
    assign_public_ip = false
  }

  load_balancer {
    target_group_arn = aws_lb_target_group.services[each.key].arn
    container_name   = each.key
    container_port   = each.value.port
  }
}

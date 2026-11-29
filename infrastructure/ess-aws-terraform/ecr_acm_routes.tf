# ECR Repositories, ACM TLS Certificate (Hostinger DNS validated), HTTPS ALB Host Routing & $200 Credit Budget Alerts

locals {
  ecr_repos = toset([
    "ess-super-admin",
    "ess-platform-core-api",
    "carrom-aws-api",
  ])
}

resource "aws_ecr_repository" "services" {
  for_each             = local.ecr_repos
  name                 = each.value
  image_tag_mutability = "MUTABLE"
  image_scanning_configuration {
    scan_on_push = true
  }
}

resource "aws_ecr_lifecycle_policy" "keep_recent" {
  for_each   = aws_ecr_repository.services
  repository = each.value.name
  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep last 5 images to minimize ECR storage cost"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 5
      }
      action = { type = "expire" }
    }]
  })
}

# ACM SSL Certificate covering admin., api., and carrom. under emperorsmartsolutions.com
resource "aws_acm_certificate" "ess_domains" {
  domain_name = "carrom.${var.root_domain}"
  subject_alternative_names = [
    "admin.${var.root_domain}",
    "api.${var.root_domain}",
  ]
  validation_method = "DNS"
  lifecycle {
    create_before_destroy = true
  }
}

# HTTP :80 -> HTTPS :443 automatic redirect
resource "aws_lb_listener" "http_redirect" {
  load_balancer_arn = aws_lb.main.arn
  port              = 80
  protocol          = "HTTP"
  default_action {
    type = "redirect"
    redirect {
      port        = "443"
      protocol    = "HTTPS"
      status_code = "HTTP_301"
    }
  }
}

# HTTPS :443 Listener (activated once ACM cert is validated via Hostinger CNAME)
resource "aws_lb_listener" "https" {
  count             = var.acm_certificate_arn != "" ? 1 : 0
  load_balancer_arn = aws_lb.main.arn
  port              = 443
  protocol          = "HTTPS"
  ssl_policy        = "ELBSecurityPolicy-TLS13-1-2-2021-06"
  certificate_arn   = var.acm_certificate_arn

  default_action {
    type             = "forward"
    target_group_arn = aws_lb_target_group.services["pod_carrom"].arn
  }
}

resource "aws_lb_listener_rule" "admin_host" {
  count        = var.acm_certificate_arn != "" ? 1 : 0
  listener_arn = aws_lb_listener.https[0].arn
  priority     = 10
  action {
    type             = "forward"
    target_group_arn = aws_lb_target_group.services["super_admin"].arn
  }
  condition {
    host_header { values = ["admin.${var.root_domain}"] }
  }
}

resource "aws_lb_listener_rule" "api_host" {
  count        = var.acm_certificate_arn != "" ? 1 : 0
  listener_arn = aws_lb_listener.https[0].arn
  priority     = 20
  action {
    type             = "forward"
    target_group_arn = aws_lb_target_group.services["platform_core"].arn
  }
  condition {
    host_header { values = ["api.${var.root_domain}"] }
  }
}

resource "aws_lb_listener_rule" "carrom_host" {
  count        = var.acm_certificate_arn != "" ? 1 : 0
  listener_arn = aws_lb_listener.https[0].arn
  priority     = 30
  action {
    type             = "forward"
    target_group_arn = aws_lb_target_group.services["pod_carrom"].arn
  }
  condition {
    host_header { values = ["carrom.${var.root_domain}"] }
  }
}

# AWS Budgets Guard — alerts emperorsmartsolutions@gmail.com at $25, $50, and $100 so $200 signup credit stays safe!
resource "aws_budgets_budget" "ess_monthly_guard" {
  name         = "ess-${var.environment}-monthly-credit-guard"
  budget_type  = "COST"
  limit_amount = "100"
  limit_unit   = "USD"
  time_unit    = "MONTHLY"

  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                  = 25
    threshold_type             = "PERCENTAGE"
    notification_type          = "ACTUAL"
    subscriber_email_addresses = [var.billing_alert_email]
  }
  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                  = 50
    threshold_type             = "PERCENTAGE"
    notification_type          = "ACTUAL"
    subscriber_email_addresses = [var.billing_alert_email]
  }
  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                  = 100
    threshold_type             = "PERCENTAGE"
    notification_type          = "FORECASTED"
    subscriber_email_addresses = [var.billing_alert_email]
  }
}

output "acm_dns_validation_records" {
  description = "Add these CNAME records in Hostinger DNS for emperorsmartsolutions.com to issue free AWS TLS"
  value = [
    for dvo in aws_acm_certificate.ess_domains.domain_validation_options : {
      domain = dvo.domain_name
      name   = dvo.resource_record_name
      type   = dvo.resource_record_type
      value  = dvo.resource_record_value
    }
  ]
}

output "ecr_repository_urls" {
  value = { for k, r in aws_ecr_repository.services : k => r.repository_url }
}

# Emperor Smart Solutions (ESS) — Ultra-Lean Survival Stack (~$15.90/mo in AWS Mumbai ap-south-1)
# Runs 100% FREE across your full 180-day $100-$120 AWS credit window!
# Stack: 1x EC2 t4g.small (ARM64, 2 vCPU, 2 GB RAM, 20 GB gp3) + Elastic IP + ECR + S3 Daily Backups + AWS Budgets (+$20 credit!)
# Zero public SSH port 22 — managed strictly via AWS SSM Session Manager + Caddy Auto-HTTPS (Let's Encrypt).

terraform {
  required_version = ">= 1.7.0"
  backend "s3" {
    bucket  = "ess-prod-tfstate-772530610652"
    key     = "ess-aws-survival/terraform.tfstate"
    region  = "ap-southeast-2"
    encrypt = true
  }
  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 5.80"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.6"
    }
  }
}

provider "aws" {
  region = var.aws_region
  default_tags {
    tags = {
      Studio    = "EmperorSmartSolutions"
      Portfolio = "AdMob100"
      ManagedBy = "Terraform"
      Tier      = "ultra-lean-survival"
    }
  }
}

variable "aws_region" {
  type    = string
  default = "ap-southeast-2"
}

variable "aws_profile" {
  type    = string
  default = "ess-prod"
}

variable "root_domain" {
  type    = string
  default = "emperorsmartsolutions.com"
}

variable "billing_alert_email" {
  type    = string
  default = "emperorsmartsolutions@gmail.com"
}

data "aws_caller_identity" "current" {}

data "aws_vpc" "default" {
  default = true
}

data "aws_ami" "al2023_arm64" {
  most_recent = true
  owners      = ["amazon"]
  filter {
    name   = "name"
    values = ["al2023-ami-2023*-arm64"]
  }
  filter {
    name   = "virtualization-type"
    values = ["hvm"]
  }
}

# 1. Private ECR Repositories (keep latest 3 images -> ~$0.05/mo)
locals {
  ecr_repos = toset([
    "ess-super-admin",
    "carrom-admin",
    "ess-platform-core-api",
    "carrom-aws-api",
    "flipora-pod",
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

resource "aws_ecr_lifecycle_policy" "keep_3" {
  for_each   = aws_ecr_repository.services
  repository = each.value.name
  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep last 3 images to minimize ECR storage cost"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 3
      }
      action = { type = "expire" }
    }]
  })
}

# 2. Encrypted S3 Bucket for Daily Automated PostgreSQL Backups & Game Assets
resource "aws_s3_bucket" "backups" {
  bucket_prefix = "ess-prod-survival-backups-"
}

resource "aws_s3_bucket_public_access_block" "backups" {
  bucket                  = aws_s3_bucket.backups.id
  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_s3_bucket_versioning" "backups" {
  bucket = aws_s3_bucket.backups.id
  versioning_configuration {
    status = "Enabled"
  }
}

resource "aws_s3_bucket_server_side_encryption_configuration" "backups" {
  bucket = aws_s3_bucket.backups.id
  rule {
    apply_server_side_encryption_by_default {
      sse_algorithm = "AES256"
    }
  }
}

resource "aws_s3_bucket_lifecycle_configuration" "backups_expire" {
  bucket = aws_s3_bucket.backups.id
  rule {
    id     = "expire-old-db-dumps"
    status = "Enabled"
    filter {}
    expiration {
      days = 30
    }
  }
}

# 3. Hardened IAM Role for EC2 (SSM zero-SSH management + ECR pull + S3 backup write)
resource "aws_iam_role" "ec2_role" {
  name = "ess-survival-ec2-role"
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Service = "ec2.amazonaws.com" }
      Action    = "sts:AssumeRole"
    }]
  })
}

resource "aws_iam_role_policy_attachment" "ssm_core" {
  role       = aws_iam_role.ec2_role.name
  policy_arn = "arn:aws:iam::aws:policy/AmazonSSMManagedInstanceCore"
}

resource "aws_iam_role_policy_attachment" "ecr_readonly" {
  role       = aws_iam_role.ec2_role.name
  policy_arn = "arn:aws:iam::aws:policy/AmazonEC2ContainerRegistryReadOnly"
}

resource "aws_iam_role_policy" "s3_backups_access" {
  name = "ess-survival-s3-backups"
  role = aws_iam_role.ec2_role.id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect   = "Allow"
      Action   = ["s3:PutObject", "s3:GetObject", "s3:ListBucket"]
      Resource = [aws_s3_bucket.backups.arn, "${aws_s3_bucket.backups.arn}/*"]
    }]
  })
}

resource "aws_iam_instance_profile" "ec2_profile" {
  name = "ess-survival-ec2-profile"
  role = aws_iam_role.ec2_role.name
}

# 4. Hardened Security Group — ONLY HTTP (80) & HTTPS (443) open; ZERO public SSH/DB/Redis ports!
resource "aws_security_group" "web_only" {
  name        = "ess-survival-web-only-sg"
  description = "Allow only HTTP (80) & HTTPS (443) to Caddy reverse proxy; zero public SSH/Postgres/Redis"
  vpc_id      = data.aws_vpc.default.id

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

# 5. Cryptographically Random Production Secrets (injected once on boot into /opt/ess/.env chmod 600)
resource "random_password" "pg_pass" {
  length  = 28
  special = false
}

resource "random_password" "redis_pass" {
  length  = 28
  special = false
}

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
  length           = 18
  special          = true
  override_special = "!@#%^*_-"
}

# 6. Single ARM64 Graviton EC2 t4g.small (2 vCPU / 2 GB RAM / 20 GB encrypted gp3 SSD)
resource "aws_instance" "ess_host" {
  ami                         = data.aws_ami.al2023_arm64.id
  instance_type               = "t4g.small"
  iam_instance_profile        = aws_iam_instance_profile.ec2_profile.name
  vpc_security_group_ids      = [aws_security_group.web_only.id]
  associate_public_ip_address = true

  metadata_options {
    http_tokens = "required" # IMDSv2 enforced (CIS benchmark!)
  }

  root_block_device {
    volume_type           = "gp3"
    volume_size           = 20
    encrypted             = true
    delete_on_termination = false
  }

  user_data = <<-EOF
    #!/bin/bash
    set -euo pipefail

    # 1. Create 2GB swapfile for extra headroom under traffic spikes
    fallocate -l 2G /swapfile || dd if=/dev/zero of=/swapfile bs=1M count=2048
    chmod 600 /swapfile
    mkswap /swapfile
    swapon /swapfile
    echo '/swapfile none swap sw 0 0' >> /etc/fstab

    # 2. Install Docker + Compose plugin + AWS CLI + cron
    dnf update -y
    dnf install -y docker cronie
    systemctl enable --now docker crond

    mkdir -p /usr/local/lib/docker/cli-plugins
    curl -sSL "https://github.com/docker/compose/releases/download/v2.32.4/docker-compose-linux-aarch64" \
      -o /usr/local/lib/docker/cli-plugins/docker-compose
    chmod +x /usr/local/lib/docker/cli-plugins/docker-compose

    mkdir -p /opt/ess/caddy_data /opt/ess/caddy_config /opt/ess/backups

    # 3. Write hardened .env (chmod 600)
    cat > /opt/ess/.env <<'ENVEOF'
    AWS_REGION=${var.aws_region}
    AWS_ACCOUNT_ID=${data.aws_caller_identity.current.account_id}
    ECR_BASE=${data.aws_caller_identity.current.account_id}.dkr.ecr.${var.aws_region}.amazonaws.com
    ROOT_DOMAIN=${var.root_domain}
    BACKUP_BUCKET=${aws_s3_bucket.backups.bucket}
    POSTGRES_USER=ess_admin
    POSTGRES_PASSWORD=${random_password.pg_pass.result}
    POSTGRES_DB=ess_platform
    REDIS_PASSWORD=${random_password.redis_pass.result}
    DATABASE_URL=postgresql://ess_admin:${random_password.pg_pass.result}@postgres:5432/ess_platform
    REDIS_URL=redis://:${random_password.redis_pass.result}@redis:6379
    JWT_SECRET=${random_password.carrom_jwt.result}
    JWT_ACCESS_SECRET=${random_password.jwt_access.result}
    JWT_REFRESH_SECRET=${random_password.jwt_refresh.result}
    ADMIN_JWT_SECRET=${random_password.admin_jwt.result}
    ESS_INTERNAL_SERVICE_KEY=${random_password.internal_hmac.result}
    ADMIN_SUPER_EMAIL=founder@${var.root_domain}
    ADMIN_SUPER_PASSWORD=${random_password.super_admin_pass.result}
    CORS_ALLOWED_ORIGINS=https://admin.${var.root_domain},https://carrom-admin.${var.root_domain},https://carrom.${var.root_domain},https://flipora.${var.root_domain},https://${var.root_domain}
    PLATFORM_CORE_URL=http://platform_core:4250
    IMAGE_TAG=latest
    ENVEOF
    chmod 600 /opt/ess/.env

    # 4. Write Caddyfile (Automatic Let's Encrypt HTTPS + wss:// WebSockets + HTTP health fallback)
    cat > /opt/ess/Caddyfile <<'CADDYEOF'
    {
      email ${var.billing_alert_email}
    }

    admin.${var.root_domain} {
      encode zstd gzip
      handle /v1/* {
        reverse_proxy platform_core:4250
      }
      handle /health {
        reverse_proxy platform_core:4250
      }
      handle {
        reverse_proxy super_admin:3300
      }
    }

    api.${var.root_domain} {
      encode zstd gzip
      reverse_proxy platform_core:4250
    }

    carrom.${var.root_domain} {
      encode zstd gzip
      reverse_proxy carrom_api:4201
    }

    carrom-admin.${var.root_domain} {
      encode zstd gzip
      handle /v1/* {
        reverse_proxy carrom_api:4201
      }
      handle /health {
        reverse_proxy carrom_api:4201
      }
      handle {
        reverse_proxy carrom_admin:3310
      }
    }

    flipora.${var.root_domain} {
      encode zstd gzip
      reverse_proxy flipora_pod:4202
    }

    :80 {
      handle /health {
        reverse_proxy carrom_api:4201
      }
      handle /app-ads.txt {
        reverse_proxy carrom_api:4201
      }
      handle {
        redir https://{host}{uri} 301
      }
    }
    CADDYEOF

    # 5. Write Production Docker Compose Stack
    cat > /opt/ess/docker-compose.yml <<'COMPOSEEOF'
    x-logging: &default-logging
      driver: "json-file"
      options:
        max-size: "10m"
        max-file: "3"

    services:
      postgres:
        image: postgres:16-alpine
        restart: unless-stopped
        logging: *default-logging
        environment:
          POSTGRES_USER: $${POSTGRES_USER}
          POSTGRES_PASSWORD: $${POSTGRES_PASSWORD}
          POSTGRES_DB: $${POSTGRES_DB}
        volumes:
          - pg_data:/var/lib/postgresql/data
        healthcheck:
          test: ["CMD-SHELL", "pg_isready -U $${POSTGRES_USER} -d $${POSTGRES_DB}"]
          interval: 10s
          timeout: 5s
          retries: 5

      redis:
        image: redis:7-alpine
        restart: unless-stopped
        logging: *default-logging
        command: ["redis-server", "--requirepass", "$${REDIS_PASSWORD}", "--maxmemory", "192mb", "--maxmemory-policy", "allkeys-lru", "--save", "60", "100"]
        volumes:
          - redis_data:/data
        healthcheck:
          test: ["CMD", "redis-cli", "-a", "$${REDIS_PASSWORD}", "ping"]
          interval: 10s
          timeout: 5s
          retries: 5

      platform_core:
        image: $${ECR_BASE}/ess-platform-core-api:$${IMAGE_TAG}
        restart: unless-stopped
        logging: *default-logging
        depends_on:
          postgres:
            condition: service_healthy
          redis:
            condition: service_healthy
        environment:
          NODE_ENV: production
          HOST: 0.0.0.0
          PORT: 4250
          DATABASE_URL: $${DATABASE_URL}?schema=platform_core
          REDIS_URL: $${REDIS_URL}
          JWT_ACCESS_SECRET: $${JWT_ACCESS_SECRET}
          JWT_REFRESH_SECRET: $${JWT_REFRESH_SECRET}
          ADMIN_JWT_SECRET: $${ADMIN_JWT_SECRET}
          ESS_INTERNAL_SERVICE_KEY: $${ESS_INTERNAL_SERVICE_KEY}
          ADMIN_SUPER_EMAIL: $${ADMIN_SUPER_EMAIL}
          ADMIN_SUPER_PASSWORD: $${ADMIN_SUPER_PASSWORD}
          CORS_ALLOWED_ORIGINS: $${CORS_ALLOWED_ORIGINS}

      carrom_api:
        image: $${ECR_BASE}/carrom-aws-api:$${IMAGE_TAG}
        restart: unless-stopped
        logging: *default-logging
        depends_on:
          postgres:
            condition: service_healthy
          redis:
            condition: service_healthy
        environment:
          NODE_ENV: production
          HOST: 0.0.0.0
          PORT: 4201
          DATABASE_URL: $${DATABASE_URL}?schema=carrom_021
          REDIS_URL: $${REDIS_URL}
          JWT_SECRET: $${JWT_SECRET}
          ADMIN_JWT_SECRET: $${ADMIN_JWT_SECRET}
          ADMIN_SUPER_EMAIL: $${ADMIN_SUPER_EMAIL}
          ADMIN_SUPER_PASSWORD: $${ADMIN_SUPER_PASSWORD}
          FCM_SERVICE_ACCOUNT_JSON: $${FCM_SERVICE_ACCOUNT_JSON:-}
          ESS_INTERNAL_SERVICE_KEY: $${ESS_INTERNAL_SERVICE_KEY}
          PLATFORM_CORE_URL: $${PLATFORM_CORE_URL}
          CORS_ALLOWED_ORIGINS: $${CORS_ALLOWED_ORIGINS}
          PUBLIC_API_BASE_URL: https://carrom.${var.root_domain}
          ADMOB_SSV_ENFORCE: $${ADMOB_SSV_ENFORCE:-false}
          GOOGLE_CLIENT_IDS: $${GOOGLE_CLIENT_IDS:-}
          GOOGLE_OAUTH_CLIENT_ID: $${GOOGLE_OAUTH_CLIENT_ID:-}
          GOOGLE_OAUTH_CLIENT_SECRET: $${GOOGLE_OAUTH_CLIENT_SECRET:-}
          SNAPCHAT_CLIENT_ID: $${SNAPCHAT_CLIENT_ID:-}
          SNAPCHAT_CLIENT_SECRET: $${SNAPCHAT_CLIENT_SECRET:-}
          FACEBOOK_APP_ID: $${FACEBOOK_APP_ID:-}
          FACEBOOK_APP_SECRET: $${FACEBOOK_APP_SECRET:-}

      flipora_pod:
        image: $${ECR_BASE}/flipora-pod:$${IMAGE_TAG}
        restart: unless-stopped
        logging: *default-logging
        mem_limit: 256m
        environment:
          NODE_ENV: production
          HOST: 0.0.0.0
          PORT: 4202
          GAME_ID: flipora_022
          PLATFORM_CORE_URL: $${PLATFORM_CORE_URL}
          ESS_INTERNAL_SERVICE_KEY: $${ESS_INTERNAL_SERVICE_KEY}

      super_admin:
        image: $${ECR_BASE}/ess-super-admin:$${IMAGE_TAG}
        restart: unless-stopped
        logging: *default-logging

      carrom_admin:
        image: $${ECR_BASE}/carrom-admin:$${IMAGE_TAG}
        restart: unless-stopped
        logging: *default-logging

      caddy:
        image: caddy:2.9-alpine
        restart: unless-stopped
        logging: *default-logging
        ports:
          - "80:80"
          - "443:443"
        volumes:
          - /opt/ess/Caddyfile:/etc/caddy/Caddyfile:ro
          - /opt/ess/caddy_data:/data
          - /opt/ess/caddy_config:/config
        depends_on:
          - super_admin
          - carrom_admin
          - platform_core
          - carrom_api
          - flipora_pod

    volumes:
      pg_data:
      redis_data:
    COMPOSEEOF

    # 6. Install daily 03:00 UTC encrypted PostgreSQL -> S3 backup cron job with gzip integrity check
    cat > /opt/ess/backup-db.sh <<'BKPEOF'
    #!/bin/bash
    set -euo pipefail
    source /opt/ess/.env
    TS=$(date -u +%Y%m%d_%H%M%S)
    FILE="/opt/ess/backups/ess_pg_$${TS}.sql.gz"
    docker compose -f /opt/ess/docker-compose.yml exec -T postgres pg_dump -U "$${POSTGRES_USER}" "$${POSTGRES_DB}" | gzip > "$${FILE}"
    gzip -t "$${FILE}"
    test -s "$${FILE}"
    aws s3 cp "$${FILE}" "s3://$${BACKUP_BUCKET}/daily/ess_pg_$${TS}.sql.gz" --sse AES256 --region "$${AWS_REGION}"
    rm -f "$${FILE}"
    BKPEOF
    chmod 700 /opt/ess/backup-db.sh
    echo "0 3 * * * root /opt/ess/backup-db.sh >> /var/log/ess-backup.log 2>&1" > /etc/cron.d/ess-db-backup
    chmod 644 /etc/cron.d/ess-db-backup
  EOF

  tags = {
    Name = "ess-prod-survival-mumbai"
  }

  lifecycle {
    ignore_changes = [ami, user_data]
  }
}

resource "aws_eip" "ess_static_ip" {
  domain   = "vpc"
  instance = aws_instance.ess_host.id
  tags     = { Name = "ess-prod-survival-eip" }
}

# 7. AWS Budgets Guard — alerts emperorsmartsolutions@gmail.com at $10, $15, $25 AND unlocks +$20 bonus credit!
resource "aws_budgets_budget" "survival_guard" {
  name         = "ess-survival-monthly-credit-guard"
  budget_type  = "COST"
  limit_amount = "25"
  limit_unit   = "USD"
  time_unit    = "MONTHLY"

  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                  = 40
    threshold_type             = "PERCENTAGE"
    notification_type          = "ACTUAL"
    subscriber_email_addresses = [var.billing_alert_email]
  }
  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                  = 60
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

output "server_static_ip" {
  description = "Point Hostinger A records (admin, api, carrom) for emperorsmartsolutions.com to this static IP"
  value       = aws_eip.ess_static_ip.public_ip
}

output "ec2_instance_id" {
  value = aws_instance.ess_host.id
}

output "ecr_repository_urls" {
  value = { for k, r in aws_ecr_repository.services : k => r.repository_url }
}

output "backup_s3_bucket" {
  value = aws_s3_bucket.backups.bucket
}

output "super_admin_email" {
  value = "founder@${var.root_domain}"
}

output "super_admin_password" {
  value     = random_password.super_admin_pass.result
  sensitive = true
}

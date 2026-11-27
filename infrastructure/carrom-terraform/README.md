# Carrom Clash — AWS Production Infrastructure (Terraform IaC)

Completely isolated AWS ECS Fargate + Aurora PostgreSQL Serverless v2 + ElastiCache Valkey + WAFv2 + S3/CloudFront OAC stack for **Carrom Clash** (`api_port = 4201`).

## Security & Reliability Guardrails
- Private data subnets for Aurora PostgreSQL (`:5432`) and ElastiCache Valkey (`:6379`); zero public internet exposure.
- KMS encryption at rest + TLS in transit; Aurora 14-day backup retention + `deletion_protection` in production.
- Secrets injected via AWS Secrets Manager (`JWT_SECRET`, `DATABASE_URL`, `GOOGLE_CLIENT_IDS`, `APPLE_CLIENT_IDS`) with least-privilege IAM `secretsmanager:GetSecretValue`.
- AWS WAFv2 per-IP rate limiting + `AWSManagedRulesCommonRuleSet`.
- ECS Fargate `deployment_circuit_breaker` with automatic rollback on failed `/ready` healthchecks.
- S3 LiveOps/WebGL bucket fully private behind CloudFront Origin Access Control (OAC).

## Provisioning & Rollback
```bash
terraform init
terraform validate
terraform plan -var="environment=staging" -var="container_image=<ECR_URI>:<SHA>"
terraform apply -var="environment=staging" -var="container_image=<ECR_URI>:<SHA>"
```
Rollback: re-apply previous immutable `<SHA>` container image tag (or rely on ECS circuit-breaker auto-rollback) and restore pre-migration Aurora snapshot if schema rollback is required.
